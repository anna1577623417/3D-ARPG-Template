"""Check non-sequential direct sampling against KV and an independent analytic curve."""
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET
import csv

from check_cmvp_edit import check as check_edit, read
from verify_cmvp import audit, require


def compare(scrub, sequence):
    order = [(37 * n + 32) % 65 for n in range(65)] + [64, 0, 32]
    require(len(scrub) == len(order) and len(sequence) == 65, "missing samples")
    for rows, steps in ((scrub, order), (sequence, range(65))):
        for row, step in zip(rows, steps):
            require(len(row) == 4 and int(row[0]) == step, "wrong order")
            elapsed, source, height = map(float, row[1:])
            p = step / 64
            require(elapsed == 2 * p, "wrong clock")
            require(abs(source - (.375 + .25 * p * p)) <= 1e-7, "wrong source time")
            require(abs(height - (.75 + .5 * p * p)) <= .001, "wrong local Y")

    errors = [abs(float(sample[3]) - float(sequence[i][3])) for sample, i in zip(scrub, order)]
    repeats = [abs(float(scrub[n][3]) - float(scrub[order.index(order[n])][3])) for n in range(65, 68)]
    require(max(errors) <= .001 and max(repeats) <= .001, "path-dependent pose")
    return dict(scrubs=len(scrub), uniqueSteps=len(set(order)), peakReplayError=max(errors),
                peakRepeatError=max(repeats), quarterSourceSeconds=float(sequence[16][2]))


def check(folder, sha):
    check_edit(folder, sha)
    steps = [s.split("\t") for s in (folder / "timing-status.tsv").read_text().splitlines()]
    require(all(len(s) == 3 for s in steps) and [s[:2] for s in steps] ==
            [["TimingEditMode", "0"], ["TimingPlayMode", "0"]], "incomplete timing trials")
    for mode, names in [
        ("EditMode", ["ReportAllFieldsAndRecoverLostSource", "SelectOnlyOneTargetAndRejectInvalidSibling",
                      "CommitUndoRedoAndScrub"]),
        ("PlayMode", ["SequentialPlaybackAndIndependentRestart"]),
    ]:
        prefix = "Arpg.Tests.Animation.CmvpTiming" + mode + "Tests."
        cases = audit.unity_cases(folder / ("Timing" + mode + ".xml"), mode)
        require(cases == Counter(prefix + name for name in names), "wrong cases: " + mode)
    paths = [folder / name for name in ("Scrub.csv", "Sequence.csv")]
    return dict(subject=sha, sha256={p.name: sha256(p.read_bytes()).hexdigest() for p in paths},
                **compare(*(read(p) for p in paths)))


if __name__ == "__main__":
    try:
        print(json.dumps(check(Path(sys.argv[1]), sys.argv[2]), sort_keys=True))
    except (OSError, ValueError, LookupError, csv.Error, ET.ParseError) as exc:
        sys.exit(f"FAIL timing evidence: {exc}")
