"""Read-only checks for the 7.3 s, 60 Hz private Starter PlayMode fixture."""
import argparse
from collections import Counter
import csv
from hashlib import sha256
import json
import math
from pathlib import Path
import re
from statistics import median
import sys
import xml.etree.ElementTree as ET

from verify_cmvp import audit, require


def analyze(rows):
    require(len(rows) == 438, "expected 438 samples")
    require(len({r["vertices"] for r in rows}) == 1 and int(rows[0]["vertices"]) > 0, "mesh changed")
    require([r["request"] for r in rows if r["request"] != "-"] == ["ALLOW", "DENY"]
            and rows[132]["request"] == "ALLOW" and rows[360]["request"] == "DENY", "wrong press")
    require([r["frame"] for r in rows if r["stale"] != "False"] == ["132"]
            and rows[132]["stale"] == "True", "wrong stale handle check")
    ids = [int(rows[i]["owner"]) for i in (48, 132, 258)]
    require(0 < ids[0] < ids[1] < ids[2], "reused owner")
    segments = [(48, 132, "JAB", 2), (132, 192, "CROSS", 1), (258, 379, "JAB", 2)]
    diffs, feet, hands, cues = [], [], [], []
    attack = window = False
    for i, r in enumerate(rows):
        def value(name):
            v = float(r[name])
            require(math.isfinite(v), f"invalid {name} at {i}")
            return v

        require(r["frame"] == str(i) and abs(value("t") - i / 60) < 1e-7, f"bad timestamp at {i}")
        require(r["bound"] == "True" and 0 <= value("weight") <= 1, f"lost binding or weight at {i}")
        phase = value("phase")
        require(0 <= phase < 1 and abs(math.remainder(phase - i / 48, 1)) < 1e-5, f"gait drift at {i}")
        value("leftY")
        value("rightY")
        for owner, (start, stop, name, duration) in zip(ids, segments):
            if start <= i < stop:
                progress = (i - start) / (duration * 60)
                status = "Running"
                break
        else:
            owner, name, duration, progress, status = 0, "RUN", 0, 0, "Run"
        require((int(r["owner"]), r["clip"], r["status"]) == (owner, name, status)
                and value("duration") == duration and abs(value("progress") - progress) < 1e-6
                and abs(value("elapsed") - progress * duration) < 1e-6, f"wrong owner or clock at {i}")
        if r["events"]:
            for cue in r["events"].split("|"):
                cues.append(cue)
                label = cue.partition(".")[2]
                if label in ("Cancelled", "Completed"):
                    attack = window = False
                elif label in ("attack+", "attack-"):
                    attack = label == "attack+"
                elif label in ("input+", "input-"):
                    window = label == "input+"
        require(r["attack"] == str(attack) and r["input"] == str(window), f"orphaned window at {i}")
        diff = value("mesh_rms")
        if i:
            require(diff > 1e-6, f"stationary skin at sample {i}")
            diffs.append(diff)
        else:
            require(diff == 0, "unexpected initial displacement")
        for points, part in ((hands, "hand"), (feet, "foot")):
            a, b = value(f"left_{part}_m"), value(f"right_{part}_m")
            require(min(a, b) >= 0, "negative bone distance")
            points.append(max(a, b))
    expected = []
    for index, owner in enumerate(ids):
        labels = ["BeginB" if index == 1 else "BeginA", "attack+", "attack-", "Cue", "input+"]
        labels += ["Cancelled"] if index == 0 else ["input-", "Completed"]
        expected.extend(f"{owner}.{label}" for label in labels)
    require(cues == expected, "wrong marker or terminal sequence")
    require(rows[360]["input"] == "False" and rows[131]["input"] == "True", "wrong window state")
    peaks = [max(hands[a:b]) for a, b, _, _ in segments]
    require(min(peaks) > .05, "missing upper body response")
    require(max(feet) <= .02, f"feet diverged from control by {max(feet)} m")
    for a, b in [(0, 48), (210, 258), (397, 438)]:
        require(max(hands[a:b]) < .001 and all(float(r["weight"]) == 0 for r in rows[a:b]),
                f"control mismatch in run segment {a}..{b - 1}")
    boundaries = diffs[30::30]  # 30 -> 31 through 420 -> 421
    ratio = median(boundaries) / median(diffs)
    require(ratio < 2, f"periodic skin hitch ratio {ratio}")
    return dict(samples=len(rows), vertices=int(rows[0]["vertices"]), events=len(cues), owners=ids,
                max_hand_delta_m=peaks, max_foot_delta_m=max(feet), mesh_rms_min=min(diffs),
                mesh_rms_median=median(diffs), mesh_rms_peak=max(diffs), boundaries=len(boundaries),
                boundary_ratio=ratio, status="PASS")


def verify(folder, sha):
    require(re.fullmatch("[a-f0-9]{40}", sha) and (folder / "subject.txt").read_text().strip() == sha,
            "wrong Starter subject")
    require((folder / "Version.log").read_text().strip() == "6000.7.0b11", "wrong Editor")
    require(re.fullmatch(r"Starter\t0\t\S+", (folder / "status.tsv").read_text().strip()), "bad exit")
    # This probe asserts the cycle length and limb response for one specific rig and take set.
    for file, digest in (
        ("inputs.sha256", "2f61d2573b359574a9e76a1f88b7bb5aa249c3419ad63ca015b52f08b73a1697"),
        ("inputs.guid", "ab1e3f1c90608bc7716d2e1a8f8310449d8214abd2bc7c78b4c6c870edb598b2"),
    ):
        entries = sorted((folder / file).read_text().splitlines())
        require(sha256("\n".join(entries).encode()).hexdigest() == digest, f"wrong fixture {file}")
    name = "Arpg.Tests.Animation.CmvpStarterTests.RunPunch_TracksSkinAndHandsAgainstSamePhaseRun"
    require(audit.unity_cases(folder / "Starter.xml", "PlayMode") == Counter([name]), "wrong Starter test")
    with (folder / "Starter.csv").open(newline="") as f:
        return analyze(list(csv.DictReader(f)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--sha", required=True)
    parser.add_argument("--previous-trace", type=Path, help="optional 18-column HUD trace from the same fixture")
    args = parser.parse_args()
    try:
        result = verify(args.folder, args.sha)
        if args.previous_trace:
            with (args.folder / "Starter.csv").open(newline="") as current, args.previous_trace.open(newline="") as old:
                expected = [row[:18] for row in csv.reader(current)]
                require(list(csv.reader(old)) == expected, "HUD trace and PlayMode route disagree")
            result["matchedHudColumns"] = 18
            result["previousTraceSha256"] = sha256(args.previous_trace.read_bytes()).hexdigest()
        print(json.dumps(result, indent=2))
    except (ValueError, TypeError, LookupError, OSError, ET.ParseError, csv.Error) as error:
        sys.exit(f"FAIL Starter {error}")
