"""Compare EditMode direct sampling to a separate PlayMode KV graph, with an analytic control."""
from collections import Counter
import csv
from hashlib import sha256
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

from check_cmvp_author import check as check_author
from verify_cmvp import audit, require


def compare(preview, replay):
    require(len(preview) == len(replay) == 65, "expected both endpoints plus 63 interior samples")
    errors = []
    for step, pair in enumerate(zip(preview, replay)):
        heights = []
        for row in pair:
            require(len(row) == 4 and int(row[0]) == step, "unexpected sample order")
            elapsed, source, height = map(float, row[1:])
            p = step / 64
            require(elapsed == p, "wrong edited time")
            require(abs(source - (.25 + .5 * p * p)) <= 1e-7, "wrong nonlinear map")
            require(abs(height - (.5 + p * p)) <= .001, "wrong transform")
            heights.append(height)
        errors.append(abs(heights[0] - heights[1]))
    peak = max(errors)
    require(peak <= .001, "preview and KV disagree")
    return dict(samples=len(errors), peakLocalY=peak, firstPeakStep=errors.index(peak))


def read(path):
    with path.open(encoding="utf-8-sig", newline="") as f:
        reader = csv.reader(f)
        require(next(reader, []) == ["step", "elapsed_s", "source_s", "height"], "unexpected CSV header")
        return list(reader)


def check(folder, sha):
    check_author(folder, sha)
    status = [s.split("\t") for s in (folder / "edit-status.tsv").read_text().splitlines()]
    require(all(len(s) == 3 for s in status) and [s[:2] for s in status] ==
            [["DraftEditMode", "0"], ["DraftPlayMode", "0"]], "incomplete edit run")
    for mode, names in [
        ("EditMode", ["EmptyInputsReportFields", "UndoRedoSaveAndSample"]),
        ("PlayMode", ["ReloadEditedClipThroughCharacterPlayer"]),
    ]:
        prefix = "Arpg.Tests.Animation.CmvpEdit" + mode + "Tests."
        actual = audit.unity_cases(folder / ("Draft" + mode + ".xml"), mode)
        require(actual == Counter(prefix + n for n in names), "unexpected cases: " + mode)
    paths = [folder / name for name in ("Preview.csv", "Replay.csv")]
    result = compare(*(read(p) for p in paths))
    return dict(subject=sha, sha256={p.name: sha256(p.read_bytes()).hexdigest() for p in paths}, **result)


if __name__ == "__main__":
    try:
        print(json.dumps(check(Path(sys.argv[1]), sys.argv[2]), sort_keys=True))
    except (OSError, ValueError, LookupError, csv.Error, ET.ParseError) as err:
        sys.exit(f"FAIL duration edit evidence: {err}")
