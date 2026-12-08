#!/usr/bin/env python3
"""Validate a reviewed Docs-to-Knowledge manifest against local Git objects."""

import argparse
from collections import defaultdict
import csv
import json
from pathlib import Path, PurePosixPath
import re
import subprocess
import sys


DEFAULT_AUDIT = Path(__file__).resolve().parents[1] / "Knowledge/DevLogs/Infrastructure/KNOW-001"


def git_files(ref, prefix=None):
    command = ["git", "ls-tree", "-r", "-z", ref]
    if prefix is not None:
        command += ["--", prefix]
    result = subprocess.run(command, check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    files = {}
    for record in result.stdout.decode("utf-8").split("\0"):
        if record:
            header, path = record.split("\t", 1)
            mode, kind, sha = header.split()
            if kind == "blob" and mode in {"100644", "100755"}:
                files[path] = sha
    return files


def rows_from(path, required):
    with path.open(encoding="utf-8", newline="") as stream:
        reader = csv.DictReader(stream)
        if not required <= set(reader.fieldnames or ()):
            raise ValueError(f"Missing required columns in {path.name}")
        return list(reader)


def valid_path(path, root):
    return (
        path.startswith(root + "/")
        and "\\" not in path
        and all(part not in {"", ".", ".."} for part in path.split("/"))
        and not any(ord(char) < 32 or ord(char) == 127 for char in path)
    )


def validate(audit, candidate_ref):
    config = json.loads((audit / "SourceRefs.json").read_text(encoding="utf-8"))
    if not config["sources"] or not config["collision_refs"]:
        raise ValueError("SourceRefs.json requires source and collision refs")
    for sha in (*config["sources"].values(), *config["collision_refs"].values()):
        if not re.fullmatch(r"[0-9a-f]{40}", sha):
            raise ValueError("Source and collision refs must be pinned Git commit SHAs")

    sources = {name: git_files(sha, "Docs") for name, sha in config["sources"].items()}
    collision_trees = {column: git_files(sha, "Knowledge") for column, sha in config["collision_refs"].items()}
    fields = {"source_path", "source_refs", "source_blob", "target_path", "disposition"}
    mapping = rows_from(audit / "MigrationMap.csv", fields | collision_trees.keys())
    references = rows_from(
        audit / "ReferenceAudit.csv",
        {"kind", "source_state", "resolved_path", "proposed_target"},
    )
    errors = []
    seen = {name: {} for name in sources}
    active = defaultdict(list)
    for row in mapping:
        old, new = row["source_path"], row["target_path"]
        if not valid_path(old, "Docs") or not valid_path(new, "Knowledge"):
            errors.append(f"INVALID_PATH: {old!r} -> {new!r}")
            continue
        for source in row["source_refs"].split(";"):
            if source not in sources:
                errors.append(f"UNKNOWN_SOURCE: {source} {old}")
                continue
            if old in seen[source]:
                errors.append(f"DUPLICATE_SOURCE: {source} {old}")
            seen[source][old] = row["source_blob"]
        for column, tree in collision_trees.items():
            if row[column] != ("yes" if new in tree else "no"):
                errors.append(f"STALE_COLLISION_FLAG: {column} {new}")
        if row["disposition"] != "historical_revision":
            active[old].append(row)

    for source, files in sources.items():
        actual = seen[source]
        for missing in sorted(files.keys() - actual.keys()):
            errors.append(f"MISSING_SOURCE: {source} {missing}")
        for extra in sorted(actual.keys() - files.keys()):
            errors.append(f"UNTRACKED_SOURCE: {source} {extra}")
        for path in sorted(files.keys() & actual.keys()):
            if files[path] != actual[path]:
                errors.append(f"SOURCE_BLOB_CHANGED: {source} {path}")

    destinations = defaultdict(set)
    casefold_paths = {}
    for old in sorted(set().union(*sources.values()) | active.keys()):
        selections = active[old]
        if len(selections) != 1:
            errors.append(f"ACTIVE_SELECTION_COUNT: {old} {len(selections)}")
        for row in selections:
            new = row["target_path"]
            destinations[new].add(old)
            previous = casefold_paths.setdefault(new.casefold(), new)
            if previous != new:
                errors.append(f"CASE_COLLISION: {previous} <> {new}")

    expected = {path: set(aliases) for path, aliases in config["consolidations"].items()}
    actual = {path: aliases for path, aliases in destinations.items() if len(aliases) > 1}
    for path in sorted(expected.keys() | actual.keys()):
        if actual.get(path) != expected.get(path):
            errors.append(f"UNREVIEWED_CONSOLIDATION: {path}")

    for row in references:
        selections = active.get(row["resolved_path"])
        if row["source_state"] == "resolved" and selections and len(selections) == 1:
            if row["proposed_target"] != selections[0]["target_path"]:
                errors.append(f"STALE_REFERENCE_TARGET: {row['resolved_path']}")

    if candidate_ref:
        candidate_tree = subprocess.run(
            ["git", "rev-parse", "--verify", "--end-of-options", candidate_ref + "^{tree}"],
            check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
        ).stdout.decode("ascii").strip()
        candidate = git_files(candidate_tree, "Knowledge")
        for path in sorted(destinations):
            if path not in candidate:
                errors.append(f"MISSING_TARGET: {path}")
        for selections in active.values():
            for row in selections:
                old, new = row["source_path"], row["target_path"]
                if (old.startswith("Docs/Testing/") and PurePosixPath(old).suffix.lower() != ".md"
                        and new in candidate and candidate[new] != row["source_blob"]):
                    errors.append(f"EVIDENCE_BLOB_CHANGED: {new}")

    for error in sorted(set(errors)):
        print(error, file=sys.stderr)
    suffix = "; candidate objects checked" if candidate_ref else "; manifest only"
    print(f"{len(mapping)} rows, {len(destinations)} targets, {len(set(errors))} errors{suffix}")
    return 1 if errors else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--audit-dir", type=Path, default=DEFAULT_AUDIT)
    parser.add_argument("--candidate-ref", help="Optional local Git tree or commit holding proposed destinations")
    args = parser.parse_args()
    try:
        return validate(args.audit_dir, args.candidate_ref)
    except subprocess.CalledProcessError as error:
        print(error.stderr.decode("utf-8", errors="replace").strip(), file=sys.stderr)
        return 2
    except (KeyError, OSError, ValueError, TypeError) as error:
        print(f"Cannot read audit input: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
