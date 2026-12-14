"""Verify a KV snapshot and optionally restore the private preview set before Unity opens."""
import argparse
import hashlib
import json
from pathlib import Path
import zipfile

root = Path(__file__).resolve().parents[1]
manifest = root / "Docs/Testing/Migration"
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--preview", type=Path)
parser.add_argument("--knowledge", type=Path)
args = parser.parse_args()


def verify(folder, entries):
    for name, digest in entries.items():
        path = folder / name
        if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != digest:
            raise SystemExit(f"Missing or changed: {name}")
    print(f"Verified {len(entries)} files in {folder}")


def load(name):
    return json.loads((manifest / (name + ".json")).read_text(encoding="utf-8"))


verify(root, load("project"))
if args.knowledge:
    verify(args.knowledge, load("knowledge"))
else:
    print("Knowledge: NOT CHECKED")
if not args.preview:
    print("Local preview: NOT CHECKED")
    raise SystemExit(0)
expected = load("preview")
with zipfile.ZipFile(args.preview) as archive:
    if sorted(archive.namelist()) != sorted(expected):
        raise SystemExit("Unexpected preview file set")
    pending = {}
    for name, digest in expected.items():
        path = root / name
        if not path.resolve().is_relative_to(root) or path.is_symlink() or path.parent.is_symlink():
            raise SystemExit(f"Unsafe destination: {name}")
        if archive.getinfo(name).file_size > 32 * 1024 * 1024:
            raise SystemExit(f"Oversize entry: {name}")
        data = archive.read(name)
        if hashlib.sha256(data).hexdigest() != digest:
            raise SystemExit(f"Invalid preview: {name}")
        if path.exists():
            if path.read_bytes() != data:
                raise SystemExit(f"Refusing to overwrite: {name}")
        else:
            pending[path] = data
    for path, data in pending.items():
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open("xb") as stream:
            stream.write(data)
verify(root, expected)
