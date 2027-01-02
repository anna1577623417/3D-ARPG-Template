"""Check isolation controls against a complete CMVP run, including an expected red test."""
from collections import Counter
from pathlib import Path
from statistics import median
import json
import sys
import xml.etree.ElementTree as ET

from verify_cmvp import audit, check_profile, require, timing_summary, verify


PREFIX = "Arpg.Tests.Animation.CmvpIdentityTests."
CASES = Counter(PREFIX + s for s in (
    "SharedClipIndependentClocks", "RecreatedBindingDemonstratesLocalIdCollision",
    "InvalidReplacePreservesClockPoseAndPendingCue", "CompletionPreservesSuccessor",
    "MarkerReentryCannotAdvanceOrLeakOldBatch", "DisableAndRestartRetireGraphs"))


def check_failure(root):
    require(root.tag == "test-run" and root.get("result") == "Failed(Child)", "no failing control")
    audit.counts_match(root, dict(total=1, testcasecount=1, passed=0, failed=1,
                                 skipped=0, inconclusive=0))
    platforms = root.findall("test-suite/properties/property[@name='platform']")
    require({p.get("value") for p in platforms} == {"PlayMode"}, "wrong control platform")
    cases = root.findall(".//test-case")
    require(len(cases) == 1 and cases[0].get("fullname") == PREFIX + "CompletionPreservesSuccessor"
            and cases[0].get("result") == "Failed", "wrong fault case")
    require("lost-successor-output" in cases[0].findtext("failure/message", ""),
            "wrong failure reason")


def paired_summary(rows):
    by_pair = {(int(r["pair"]), r["trace"]): float(r["elapsed_ms"]) for r in rows}
    differences = [by_pair[n, "True"] - by_pair[n, "False"] for n in range(1, 41)]
    return dict(pairedMedianMs=median(differences), slowerPairs=sum(d > 0 for d in differences),
                **timing_summary(rows))


def check(folder, sha):
    verify(folder, sha, Path(__file__).with_name("CmvpBaseline.json"), True)
    steps = [r.split("\t") for r in (folder / "identity-status.tsv").read_text().splitlines()]
    require(all(len(r) == 3 for r in steps) and [r[:2] for r in steps] ==
            [["Identity", "0"], ["OwnerFault", "2"], ["IdentityRestored", "0"]],
            "wrong identity trial sequence or exits")
    for name in ("Identity", "IdentityRestored"):
        require(audit.unity_cases(folder / (name + ".xml"), "PlayMode") == CASES,
                "unexpected identity coverage in " + name)
    check_failure(ET.parse(folder / "OwnerFault.xml").getroot())
    return dict(subject=sha, baselineCases=sum(CASES.values()), fault="lost-successor-output",
                restoredCases=sum(CASES.values()), generationProtection="NOT IMPLEMENTED",
                timing=paired_summary(check_profile(folder / "Profile.csv", True)))


if __name__ == "__main__":
    print(json.dumps(check(Path(sys.argv[1]), sys.argv[2]), indent=2))
