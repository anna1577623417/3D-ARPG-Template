"""Audit the two-process authoring experiment without editing any Unity asset."""
from collections import Counter
from pathlib import Path
import csv
import sys

from check_cmvp_fit import check_cases
from verify_cmvp import audit, require, verify


def check_samples(rows):
    expected = [
        ("A", "shared", 2, .5, .375),
        ("B", "shared", 2, 1.5, .625),
        ("B", "edited", 1, .5, .375),
        ("A", "retained", 2, 1, .5),
        ("B", "rejected", 1, .75, .53125),
        ("A", "restarted", 1, 0, .5),
        ("A", "tail", 1, .5, .625),
    ]
    require(len(rows) == len(expected), "incomplete author trace")
    ids = {}
    for row, (actor, stage, duration, time, source) in zip(rows, expected):
        require(len(row) == 7 and row[:2] == [actor, stage], "wrong actor or stage")
        owner = int(row[2])
        if stage == "shared":
            require(owner > 0, "invalid initial owner")
            ids[actor] = owner
        elif stage in ("edited", "restarted"):
            require(owner > ids[actor], "owner did not change")
            ids[actor] = owner
        else:
            require(owner == ids[actor], "unexpected ownership change")
        actual_duration, elapsed, sampled, height = map(float, row[3:])
        require((actual_duration, elapsed) == (duration, time), "wrong clock")
        require(abs(sampled - source) <= 1e-7 and abs(height - 2 * source) <= .001,
                "wrong source time or animated pose")


def check(folder, sha):
    if not (folder / "manifest.json").exists():
        for step in (folder / "status.tsv").read_text().splitlines():
            name, code, _ = step.split("\t")
            require(code == "0", f"baseline incomplete: {name} exit {code}")
        raise ValueError("baseline manifest missing")
    verify(folder, sha, Path(__file__).with_name("CmvpBaseline.json"), True)
    check_cases(folder, True)
    steps = [r.split("\t") for r in (folder / "author-status.tsv").read_text().splitlines()]
    require(all(len(r) == 3 for r in steps) and [r[:2] for r in steps] ==
            [["AuthorEditMode", "0"], ["AuthorPlayMode", "0"]], "author exits")
    for mode, cases in [
        ("EditMode", ["PersistTwoActionsForNextEditorProcess", "IdentifyInvalidFieldsBeforePublication"]),
        ("PlayMode", ["ReloadShareEditRejectAndRestart"]),
    ]:
        prefix = "Arpg.Tests.Animation.CmvpAuthor" + mode + "Tests."
        require(audit.unity_cases(folder / ("Author" + mode + ".xml"), mode) ==
                Counter(prefix + name for name in cases), "unexpected author cases")
    with (folder / "Author.csv").open(newline="", encoding="utf-8-sig") as f:
        reader = csv.reader(f)
        require(next(reader) == "actor stage id duration_s elapsed_s source_s height".split(), "trace header")
        check_samples(list(reader))
    print("PASS authoring: 2 EditMode, 1 PlayMode, 7 observations")


if __name__ == "__main__":
    try:
        check(Path(sys.argv[1]), sys.argv[2])
    except (OSError, ValueError, LookupError, StopIteration, csv.Error) as error:
        sys.exit(f"FAIL author evidence: {error}")
