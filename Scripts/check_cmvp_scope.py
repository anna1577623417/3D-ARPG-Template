"""Audit the candidate register and real comparison evidence. Never approve a feature."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import subprocess
import sys
from xml.etree.ElementTree import ParseError

from verify_cmvp import audit, require, verify


def read_table(path):
    with path.open(encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f))


def unique(rows, key, expected):
    keys = {r[key] for r in rows}
    require(len(rows) == len(keys) and keys == expected, f"missing, extra or duplicate {key}")
    return keys


def dependencies(graph):
    done = set()
    while len(done) < len(graph):
        ready = {k for k, deps in graph.items() if set(deps) <= done} - done
        require(ready, f"cycle or unknown dependency: {sorted(set(graph) - done)}")
        done |= ready


def check(root, evidence, sha):
    scope = json.loads((root / "Scope.json").read_text())
    registry = json.loads((root / "Providers.json").read_text())
    require(scope["subject"] == sha and scope["revision"] == registry["revision"], "stale source or registry")
    require(scope["approval"] is None and scope["specification"] == "Proposed", "expected draft")
    require(len(scope["modules"]) == 18 and len(scope["ads"]) == 22, "scope count changed")
    dependencies(scope["phaseDependencies"])
    ids = unique(scope["paths"], "id", {f"AAM-{i:02}" for i in range(1, 17)})
    bundles = unique(scope["bundles"], "id", {f"AB{i:02}" for i in range(1, 13)})
    unique(scope["packages"], "id", {f"W{i:02}" for i in range(12)})
    contracts = read_table(root / "Acceptance.csv")
    unique(contracts, "contract", {f"EV{group:02}-AC{i:02}" for group, n in
                                  enumerate((16, 28, 40), 1) for i in range(1, n + 1)})
    for c in contracts:
        recovered = c["contract"].startswith("EV01")
        require(bool(c["originalTopic"]) == recovered and bool(c["requiredLayers"]) == recovered
                and c["acceptance"] == ("NOT RUN" if recovered else "BLOCKED"),
                f"source status drift: {c['contract']}")
    features = read_table(root / "Features.csv")
    unique(features, "id", ids)
    actual = set()
    for name in ("EditMode", "PlayMode", "Scaffold"):
        actual.update(audit.unity_cases(evidence / (name + ".xml"), "EditMode" if name == "EditMode" else "PlayMode"))
    linked = 0
    for r in features:
        require(r["relatedBundle"] in bundles and r["ownerPhase"] in scope["phaseDependencies"],
                f"unknown target: {r['id']}")
        require(r["formalAcceptance"] == "NOT RUN", "comparison cannot approve a formal path")
        tests = r["comparisonCases"].split("|") if r["comparisonCases"] else []
        require(set(tests) <= actual and r["comparisonResult"] == ("PASS" if tests else "NOT RUN"),
                f"unverified comparison: {r['id']}")
        linked += bool(tests)

    def source(path):
        return subprocess.check_output(["git", "show", f"{sha}:{path}"])

    for table, key in (("CodeMap.csv", "path"), ("Assets.csv", "asset")):
        for row in read_table(root / table):
            name = row[key]
            require(hashlib.sha256(source(name)).hexdigest() == row["sha256"], name)
            if key == "asset":
                require(b"guid: " + row["guid"].encode() in source(name + ".meta"), f"GUID drift: {name}")
    unique(registry["providers"], "id", {"ClipDriver", "TimedPress", "ObservedWindows", "ExistingKVRouting"})
    for provider in registry["providers"]:
        path = provider["implementation"]
        text = (Path(__file__).parent / Path(path).name).read_bytes() if path == registry["fixture"] else source(path)
        require(provider["symbol"].encode() in text and provider["exit"] and provider["excludes"]
                and (evidence / provider["proof"]).is_file(), f"unbound {path}")
        if provider["kind"] != "Real":
            require(path == registry["fixture"] or path.startswith("Assets/Arpg/Tests/"), "production double")
    print(f"PASS scope links: {linked}/16 comparison paths, 0 formal approvals, 16/84 named criteria")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("docs", type=Path)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--sha", required=True)
    args = parser.parse_args()
    try:
        verify(args.evidence, args.sha, Path(__file__).with_name("CmvpBaseline.json"))
        check(args.docs, args.evidence, args.sha)
    except (OSError, ValueError, TypeError, LookupError, csv.Error, ParseError, subprocess.CalledProcessError) as error:
        sys.exit(f"FAIL scope {error}")
