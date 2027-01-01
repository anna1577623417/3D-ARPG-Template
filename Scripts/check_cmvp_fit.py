"""P02 preflight on a Git revision, plus optional post-run checks on private copies."""
from collections import Counter
from hashlib import sha256
from pathlib import Path
import argparse
import csv
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

from verify_cmvp import audit, require, verify

BASE = "7fe2936261d2579fd385d0b2602628ab102c31c2"
DOCS = Path(__file__).resolve().parents[1] / "Docs/Testing/CmvpPhaseA"
CASES = {
    "EditMode": ['ReadExistingSettings("Punch")', 'ReadExistingSettings("QuickJab")',
                 "FitPreservesTrackAndDoesNotAccumulate", "CroppedRampWithDwell",
                 "InvalidEditsCannotReplacePublishedPlan", "SaveUnloadAndResolveSharedSource"],
    "PlayMode": ["SingleClockDrivesTwoDurations"],
}


def git(*args):
    return subprocess.check_output(["git", *args])


def check_inputs(read):
    with (DOCS / "Assets.csv").open() as f:
        assets = [r for r in csv.DictReader(f) if r["asset"].endswith((".asset", ".cs"))]
    require(len(assets) == 3, "missing P01 asset contract")
    for row in assets:
        path = row["asset"]
        data = read(path)
        meta = path + ".meta"
        guid = re.search(rb"^guid: ([a-f0-9]{32})$", read(meta), re.M)
        require(guid and guid[1].decode() == row["guid"], f"GUID drift {path}")
        require(sha256(data).hexdigest() == row["sha256"], f"content drift {path}")
        require(read(meta) == git("show", BASE + ":" + meta), f"metadata drift {path}")
        for consumer in row["serializedConsumers"].split("|"):
            require(guid[1] in read(consumer), f"lost reference in {consumer}")
    model = "Assets/ThirdParty/Quaternius/RobotExpressive/MDL_RobotExpressive.fbx"
    for path in (model, model + ".meta"):
        require(read(path) == git("show", BASE + ":" + path), f"clip source drift {path}")


def check_cases(folder):
    steps = (folder / "fit-status.tsv").read_text().splitlines()
    require([line.split("\t")[:2] for line in steps] == [["Fit" + m, "0"] for m in CASES],
            "incomplete or failed Fit run")
    for mode, names in CASES.items():
        prefix = "Arpg.Tests.Animation.CmvpFit" + mode + "Tests."
        actual = audit.unity_cases(folder / ("Fit" + mode + ".xml"), mode)
        require(actual == Counter(prefix + n for n in names), f"{mode} case mismatch {list(actual)}")
        print(f"PASS Fit {mode} {len(names)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("revision")
    parser.add_argument("--project", type=Path)
    parser.add_argument("--reports", type=Path)
    args = parser.parse_args()
    rev = git("rev-parse", "--verify", "--end-of-options", args.revision + "^{commit}").decode().strip()
    check_inputs(lambda path: git("show", rev + ":" + path))
    print("PASS tracked inputs", rev)
    if args.project:
        check_inputs(lambda path: (args.project / path).read_bytes())
        print("PASS exported inputs after tests")
    if args.reports:
        print(verify(args.reports, rev, Path(__file__).with_name("CmvpBaseline.json"), True))
        check_cases(args.reports)


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, ET.ParseError, subprocess.CalledProcessError) as exc:
        sys.exit(f"FAIL Fit {exc}")
