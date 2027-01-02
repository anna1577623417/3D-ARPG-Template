"""P02 preflight on a Git revision, plus optional post-run checks on private copies."""
from collections import Counter
from hashlib import sha256
from pathlib import Path
import argparse
import csv
import math
import json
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


RANGES = {
    "EditMode": ["SourceAndActionIntervalsComposeOnce", "SharedSourcePreservesBothOldMaps",
                 "UnlockedTimingNeverFallsBackToFit", "RecoverBrokenPairAfterReload"],
    "PlayMode": ["CompareTwoMigratedActionsAgainstOriginalPlayback"],
}


def check_trace(rows):
    require(len(rows) == 128, "expected 64 steps for each action")
    length = float(rows[63]["old_source_s"])
    require(math.isfinite(length) and length > 0, "invalid source length")
    summary = {}
    for index, (name, duration) in enumerate((("Punch", .8333334), ("QuickJab", .35))):
        peaks = {}
        previous = -1
        for step, row in enumerate(rows[64 * index:64 * (index + 1)], 1):
            require(row["action"] == name and int(row["step"]) == step, "missing or reordered pose")

            def number(field):
                v = float(row[field])
                require(math.isfinite(v) and v >= 0, "invalid " + field)
                return v

            require(abs(number("duration_s") - duration) < 1e-7 and
                    abs(number("elapsed_s") - duration * step / 64) < 1e-7, "wrong action time")
            old = number("old_source_s")
            require(old > previous and abs(old - number("new_source_s")) < 1e-7, "source mismatch")
            progress = step / 64
            fraction = progress if index == 0 else .1 + .55 * (2 * progress + progress**2) / 3
            require(abs(old / length - fraction) < 1e-7, "wrong reference trajectory")
            previous = old
            for key, value in (("arm_motion_deg", number("arm_motion_deg")),
                               ("source_error_s", abs(old - number("new_source_s"))),
                               ("max_angle_deg", number("max_angle_deg")),
                               ("max_position_m", number("max_position_m"))):
                if key not in peaks or value > peaks[key]["value"]:
                    peaks[key] = dict(value=value, step=step, elapsed_s=number("elapsed_s"))
            require(number("max_angle_deg") < .1 and number("max_position_m") < .0001,
                    "pose mismatch")
        require(peaks["arm_motion_deg"]["value"] > 1, "static reference")
        summary[name] = peaks
    return summary


def check_cases(folder, ranges=False):
    steps = (folder / "fit-status.tsv").read_text().splitlines()
    require([line.split("\t")[:2] for line in steps] == [["Fit" + m, "0"] for m in CASES],
            "incomplete or failed Fit run")
    for mode, names in CASES.items():
        if ranges:
            names = names + RANGES[mode]
        prefix = "Arpg.Tests.Animation.CmvpFit" + mode + "Tests."
        actual = audit.unity_cases(folder / ("Fit" + mode + ".xml"), mode)
        require(actual == Counter(prefix + n for n in names), f"{mode} case mismatch {list(actual)}")
        print(f"PASS Fit {mode} {len(names)}")

    if ranges:
        with (folder / "RangeReplay.csv").open(newline="") as f:
            reader = csv.DictReader(f)
            require(reader.fieldnames == "action step duration_s elapsed_s old_source_s new_source_s arm_motion_deg max_angle_deg max_position_m".split(), "wrong trace header")
            summary = check_trace(list(reader))
            print(json.dumps(summary, sort_keys=True))
            return summary


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("revision")
    parser.add_argument("--project", type=Path)
    parser.add_argument("--reports", type=Path)
    parser.add_argument("--ranges", action="store_true", help="require the Move 11–20 tests and trace")
    parser.add_argument("--summary", type=Path, help="new path for verified range peaks")
    args = parser.parse_args()
    if args.summary and not (args.reports and args.ranges):
        parser.error("--summary requires --reports and --ranges")
    rev = git("rev-parse", "--verify", "--end-of-options", args.revision + "^{commit}").decode().strip()
    check_inputs(lambda path: git("show", rev + ":" + path))
    print("PASS tracked inputs", rev)
    if args.project:
        check_inputs(lambda path: (args.project / path).read_bytes())
        print("PASS exported inputs after tests")
    if args.reports:
        print(verify(args.reports, rev, Path(__file__).with_name("CmvpBaseline.json"), True))
        summary = check_cases(args.reports, args.ranges)
        if args.summary:
            with args.summary.open("x") as output:
                json.dump(dict(subject=rev, peaks=summary, traceSha256=sha256(
                    (args.reports / "RangeReplay.csv").read_bytes()).hexdigest()), output, indent=2)
                output.write("\n")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, ET.ParseError, subprocess.CalledProcessError) as exc:
        sys.exit(f"FAIL Fit {exc}")
