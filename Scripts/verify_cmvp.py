"""Check Phase A regression and KV route evidence against a trusted SHA and contract."""
import argparse
import csv
import math
from collections import Counter
from hashlib import sha256
from importlib import import_module
from io import BytesIO
import json
from pathlib import Path
import re
from statistics import median
import sys
import xml.etree.ElementTree as ET

audit = import_module("audit-regression-reports")
require = audit.require
MINIMUM = {"Dotnet": 30, "EditMode": 67, "PlayMode": 189, "Route": 3}
ROUTE = (
    "Arpg.Tests.Animation.ClipPlaybackTests.CharacterPreview_StepsThroughGaitChainAndCancellation",
    "Arpg.Tests.Animation.ClipPlaybackTests.CharacterPreview_WhenActionIsCancelled_UsesLatestResolvedMovement",
    "Arpg.Tests.Animation.ClipPlaybackTests.LabRuntimeBinding_KeepsRegularGraphAndExercisesActionLifecycle",
)


def unique_keys(pairs):
    obj = dict(pairs)
    require(len(obj) == len(pairs), "duplicate JSON key")
    return obj


STEPS = ("Layout", "SDK", "Version", "Restore", "Dotnet", "Compile", "EditMode",
         "PlayMode", "Route", "Scaffold")
ARTIFACTS = ("subject.txt", "status.tsv", "Layout.log", "Version.log", "SDK.log",
             "Dotnet.trx", "EditMode.xml", "PlayMode.xml", "Route.xml",
             "Scaffold.xml", "Trace.csv", "Profile.csv")


def snapshot(folder, contract):
    rows = [line.split("\t") for line in (folder / "status.tsv").read_text().splitlines()]
    require(tuple(row[0] for row in rows) == STEPS and all(len(row) == 3 for row in rows),
            "expected exactly one complete ordered run")
    return dict(subject=(folder / "subject.txt").read_text().strip(),
                contractSha256=sha256(contract.read_bytes()).hexdigest(),
                exit={name: int(code) for name, code, when in rows},
                sha256={name: sha256((folder / name).read_bytes()).hexdigest() for name in ARTIFACTS})


def probe(folder, require_breakdown):
    cases = audit.unity_cases(folder / "Scaffold.xml", "PlayMode")
    prefix = "Arpg.Tests.Animation.CmvpScaffoldTests."
    require(cases == Counter([prefix + "ClipPress_ChangesOwnerOnlyInsideInputWindow"]),
            "wrong scaffold test")
    with (folder / "Trace.csv").open(newline="") as f:
        rows = list(csv.DictReader(f))
    ids = set()
    require({r["press_progress"] for r in rows} == {"0.6", "0.7", "0.8"}, "wrong stimuli")
    for at in ("0.6", "0.7", "0.8"):
        sample = [r for r in rows if r["press_progress"] == at]
        accepted = at != "0.8"
        steps = ["start", "midpoint"]
        steps += (["allow", "finished", "start", "midpoint", "stale_rejected"]
                  if accepted else ["deny"])
        steps += ["finished", "released"]
        require([r["observation"] for r in sample if r["observation"] != "marker"] == steps,
                f"{at} wrong transitions")
        for action in ("A", "B") if accepted else ("A",):
            run = [r for r in sample if r["action"] == action]
            duration = 2 if action == "A" else 1
            cancelled = accepted and action == "A"
            require(run, "missing action")
            require(all((r["observation"] == "marker") == bool(r["marker"]) for r in run),
                    "marker and observation disagree")
            owner = run[0]["owner"]
            require(int(owner) > 0 and owner not in ids, "reused action ID")
            ids.add(owner)
            require(all(r["owner"] == owner and float(r["duration_s"]) == duration for r in run),
                    "wrong owner or duration")
            cues = ["attack+", "attack-", "Cue", "input+"]
            if not cancelled:
                cues.append("input-")
            require([r["marker"] for r in run if r["observation"] == "marker"] == cues,
                    "unexpected cue sequence")
            end = run[-1]
            require(end["status"] == ("Cancelled" if cancelled else "Completed")
                    and all(end[k] == "False" for k in ("bound", "attack", "input", "pending")),
                    "owner or window not released")
            require(run[0]["observation"] == "start" and run[0]["progress"] == "0"
                    and run[0]["bound"] == "True", "invalid action start")
            require(float(end["progress"]) == (float(at) if cancelled else 1), "invalid terminal progress")
            for r in run:
                progress = float(r["progress"])
                require(0 <= progress <= 1 and abs(float(r["elapsed_s"]) - duration * progress) < 1e-6
                        and abs(float(r["position_y"]) - 2 * progress) <= .001, "unexpected pose")
                if r["observation"] == "midpoint":
                    require(progress == .5, "wrong midpoint")
                if r["observation"] in ("allow", "deny"):
                    require(action == "A" and progress == float(at)
                            and r["pending"] == r["input"] == str(accepted), "wrong decision")
        require(all(r["action"] in (("A", "B") if accepted else ("A",)) for r in sample),
                "unexpected action")
    check_profile(folder / "Profile.csv", require_breakdown)


def check_profile(path, require_breakdown):
    with path.open(newline="") as f:
        reader = csv.DictReader(f)
        costs = list(reader)
    original = "pair,trace,actions,elapsed_ms,before,at_stop,next_frame"
    expanded = original.replace(",before", ",replay_ms,format_ms,write_ms,rows,before")
    detailed = reader.fieldnames == expanded.split(",")
    require(detailed or (not require_breakdown and reader.fieldnames == original.split(",")),
            "wrong profile schema")
    pairs = 40 if detailed else 10
    expected = [(n, str((n + arm) % 2 == 0)) for n in range(1, pairs + 1) for arm in (0, 1)]
    require([(int(r["pair"]), r["trace"]) for r in costs] == expected,
            "missing, duplicated or reordered trace on/off trial")
    for row in costs:
        require(None not in row and int(row["before"]) == int(row["next_frame"]) >= 0
                and int(row["at_stop"]) >= int(row["before"]), "invalid graph counts")
        elapsed = float(row["elapsed_ms"])
        require(int(row["actions"]) == 5 and 0 < elapsed < math.inf, "invalid profile measurement")
        if detailed:
            enabled = row["trace"] == "True"
            replay, fmt, write = (float(row[k]) for k in ("replay_ms", "format_ms", "write_ms"))
            require(replay > 0 and fmt >= 0 and write >= 0
                    and math.isclose(elapsed, replay + fmt + write, abs_tol=1e-8),
                    "invalid split timing")
            require(int(row["rows"]) == (46 if enabled else 0)
                    and (fmt > 0 and write > 0 if enabled else fmt == write == 0),
                    "wrong trace cost or sample count")
    return costs


def timing_summary(costs):
    # Per five starts; nearest-rank p95. Keep outliers, including GC or scheduling pauses.
    results = {}
    for arm in ("False", "True"):
        rows = [r for r in costs if r["trace"] == arm]
        metrics = {}
        for name in ("elapsed_ms", "replay_ms", "format_ms", "write_ms"):
            values = sorted(float(r[name]) for r in rows)
            metrics[name] = dict(median=median(values), p95=values[math.ceil(.95 * len(values)) - 1],
                                 maximum=values[-1])
        results[arm] = metrics
    off, on = (results[arm]["elapsed_ms"]["p95"] for arm in ("False", "True"))
    return dict(arms=results, p95IncreaseMs=on - off, p95IncreasePercent=100 * (on / off - 1),
                needsReview=on - off > .2 and on > 1.2 * off)


def verify(folder, sha, contract_file, require_breakdown=False):
    manifest = json.loads((folder / "manifest.json").read_bytes(), object_pairs_hook=unique_keys)
    require(re.fullmatch("[0-9a-f]{40}", sha) and manifest["subject"] == sha, "wrong subject SHA")
    raw = contract_file.read_bytes()
    require(sha256(raw).hexdigest() == manifest["contractSha256"], "wrong contract digest")
    contract = json.loads(raw, object_pairs_hook=unique_keys)
    exits = manifest["exit"]
    require(isinstance(exits, dict), "invalid exit table")
    missing = {"Layout", "Compile", *MINIMUM} - exits.keys()
    require(not missing, f"missing exits {sorted(missing)}")
    for step, code in exits.items():
        require(type(code) is int and code == 0, f"{step} exit {code!r}")

    require(manifest == snapshot(folder, contract_file), "status or evidence mismatch")
    require((folder / "Version.log").read_text().strip() == "6000.7.0b11", "wrong editor")
    require((folder / "SDK.log").read_text().strip() == "8.0.416", "wrong SDK")
    probe(folder, require_breakdown)
    cases = contract["cases"]
    require(isinstance(contract["route"], list) and Counter(contract["route"]) == Counter(ROUTE),
            "wrong route in contract")
    require(set(ROUTE).issubset(cases["PlayMode"]), "route missing from full PlayMode contract")
    counts = {}
    for suite, minimum in MINIMUM.items():
        name = "Dotnet.trx" if suite == "Dotnet" else f"{suite}.xml"
        report = (folder / name).read_bytes()
        require(sha256(report).hexdigest() == manifest["sha256"][name], f"{name} changed during verification")
        expected = contract["route"] if suite == "Route" else cases[suite]
        require(isinstance(expected, list) and len(expected) >= minimum,
                f"{suite} contract requires at least {minimum} cases")
        try:
            if suite == "Dotnet":
                actual = audit.dotnet_cases(BytesIO(report))
                require(all(isinstance(row, list) and len(row) == 2 for row in expected),
                        "expected [class, method] pairs")
                # This project's NUnit adapter repeats the parameterized method as testName.
                expected = [(cls, method, method) for cls, method in expected]
            else:
                mode = "PlayMode" if suite == "Route" else suite
                actual = audit.unity_cases(BytesIO(report), mode)
        except (ValueError, ET.ParseError) as error:
            raise ValueError(f"{name} {error}") from error
        baseline = Counter(expected)
        require(len(baseline) == len(expected), f"{suite} duplicate case in contract")
        if actual != baseline:
            raise ValueError(f"{name} missing {list((baseline - actual).elements())[:3]}, "
                             f"unexpected {list((actual - baseline).elements())[:3]}")
        counts[suite] = sum(actual.values())
    return dict(counts, Scaffold=1)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--sha", required=True)
    parser.add_argument("--contract", type=Path, required=True)
    parser.add_argument("--record", action="store_true", help="create a new manifest on first run only")
    parser.add_argument("--require-breakdown", action="store_true",
                        help="require 40 paired trials with separate capture, formatting and output timings")
    args = parser.parse_args()
    try:
        if args.record:
            manifest = snapshot(args.evidence, args.contract)
            with (args.evidence / "manifest.json").open("x") as f:
                json.dump(manifest, f, indent=2)
                f.write("\n")
        counts = verify(args.evidence, args.sha, args.contract, args.record or args.require_breakdown)
        if args.require_breakdown:
            print(json.dumps(timing_summary(check_profile(args.evidence / "Profile.csv", True)), indent=2))
    except (OSError, ValueError, TypeError, LookupError, ET.ParseError, csv.Error) as error:
        print(f"FAIL CMVP {error}", file=sys.stderr)
        return 1
    print(f"PASS CMVP evidence {args.sha}", *(f"{k}={v}" for k, v in counts.items()))
    return 0


if __name__ == "__main__":
    sys.exit(main())
