"""Attempt to promote, drop or miswire evidence on disposable register copies."""
import argparse
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

CHECK = Path(__file__).with_name("check_cmvp_scope.py")
CASES = (
    ("Features.csv", "false acceptance", "NOT RUN", "PASS", "cannot approve"),
    ("Features.csv", "unrelated test", "ActionDefinition_WhenSavedAndReloaded",
     "Other_Case", "unverified comparison"),
    ("Acceptance.csv", "duplicated ID", "EV02-AC11", "EV02-AC10", "duplicate contract"),
    ("Scope.json", "self dependency", '"P00": []', '"P00": ["P00"]', "cycle or unknown"),
    ("Scope.json", "other revision", "CMVP-A-01", "CMVP-A-02", "stale source"),
    ("Providers.json", "real marked as double", '"kind": "Real"', '"kind": "TestDouble"',
     "production double"),
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("docs", type=Path)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--sha", required=True)
    args = parser.parse_args()
    for filename, label, old, new, expected in CASES:
        with tempfile.TemporaryDirectory() as folder:
            for source in args.docs.iterdir():
                if source.suffix in (".csv", ".json"):
                    shutil.copyfile(source, Path(folder) / source.name)
            file = Path(folder) / filename
            original = file.read_text()
            if old not in original:
                sys.exit(f"{label}: mutation target absent")
            file.write_text(original.replace(old, new, 1))
            result = subprocess.run([sys.executable, str(CHECK), folder, args.evidence,
                                     "--sha", args.sha], capture_output=True, text=True)
            if result.returncode != 1 or expected not in result.stderr:
                sys.exit(f"{label}: wrong outcome {result.returncode} {result.stderr}")
            print(f"PASS rejected {label}")


if __name__ == "__main__":
    main()
