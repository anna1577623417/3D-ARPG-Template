#!/usr/bin/env python3
"""Validate versioned Unity asset paths, metadata and project assembly edges."""
import json
import re
import subprocess
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]
paths = set(subprocess.check_output(
    ["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", "Assets"],
    cwd=ROOT,
).decode().rstrip("\0").split("\0")) - {""}
paths = {path for path in paths if (ROOT / path).is_file()}
directories = {str(parent) for path in paths for parent in PurePosixPath(path).parents}
errors = []
prefixes = {".unity": "SC_", ".prefab": "PF_", ".mat": "MAT_", ".fbx": "MDL_",
            ".anim": "ANIM_", ".inputactions": "IA_", ".uxml": "UXML_", ".uss": "USS_"}
owners = ("Assets/Arpg/", "Assets/ARPG/")
scene_exception = "Assets/Arpg/Sandbox/Sandbox.unity"
guids = {}
case_paths = {}


def report(rule, path, detail):
    errors.append(f"{rule}: {path}: {detail}")


for path in sorted(paths | (directories - {".", "Assets"})):
    previous = case_paths.setdefault(path.casefold(), path)
    if previous != path:
        report("CASE_COLLISION", path, previous)
    if path.endswith(".meta"):
        asset = path[:-5]
        if asset not in paths and asset not in directories:
            report("ORPHAN_META", path, asset)
        matches = re.findall(r"^guid: ([0-9a-f]{32})\s*$", (ROOT / path).read_text(encoding="utf-8"), re.M)
        if len(matches) != 1:
            report("META_GUID_INVALID", path, "expected one Unity GUID")
        else:
            previous = guids.setdefault(matches[0], asset)
            if previous != asset:
                report("DUPLICATE_GUID", path, previous)
        continue
    if path + ".meta" not in paths:
        report("MISSING_META", path, "track the file or folder metadata")
    if not path.startswith(owners):
        continue
    basename = PurePosixPath(path).name
    if not re.fullmatch(r"[A-Za-z][A-Za-z0-9_.]*", basename):
        report("ASSET_NAME", path, "use an ASCII name without spaces or punctuation")
    prefix = prefixes.get(PurePosixPath(path).suffix.lower())
    if prefix and not basename.startswith(prefix) and path != scene_exception:
        report("ASSET_PREFIX", path, f"expected {prefix}")


def isolated(path):
    return any(part in {"Sandbox", "Tests", "TestAssets"} for part in PurePosixPath(path).parts)


assemblies = {}
definitions = {}
for path in sorted(paths):
    if not path.endswith((".asmdef", ".asmref")):
        continue
    try:
        definition = json.loads((ROOT / path).read_text(encoding="utf-8-sig"))
        definitions[path] = definition
        if path.endswith(".asmdef"):
            name = definition["name"]
            previous = assemblies.setdefault(name, path)
            if previous != path:
                report("DUPLICATE_ASSEMBLY", path, previous)
    except (ValueError, KeyError, TypeError) as error:
        report("ASSEMBLY_INVALID", path, str(error))

for path, definition in definitions.items():
    references = definition.get("references", []) if path.endswith(".asmdef") else [definition.get("reference")]
    if not isinstance(references, list) or not all(isinstance(item, str) for item in references):
        report("ASSEMBLY_INVALID", path, "invalid reference list")
        continue
    for reference in references:
        target = guids.get(reference[5:]) if reference.startswith("GUID:") else assemblies.get(reference)
        if target and path.startswith(owners) and not isolated(path) and isolated(target):
            report("ASSEMBLY_DEPENDENCY", path, f"production assembly references {target}")

for error in errors:
    print(error)
print(f"Layout: {len(paths)} asset files, {len(errors)} violations")
raise SystemExit(bool(errors))
