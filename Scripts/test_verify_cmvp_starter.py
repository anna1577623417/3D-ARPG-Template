"""Exercise the numeric Starter checks on in-memory copies of a real trace."""
import csv
from pathlib import Path
import sys

from verify_cmvp_starter import analyze


def main(folder):
    with (folder / "Starter.csv").open(newline="") as f:
        rows = list(csv.DictReader(f))
    analyze(rows)
    print("PASS original Starter samples")

    def reject(label, mutation):
        trial = [row.copy() for row in rows]
        mutation(trial)
        try:
            analyze(trial)
        except ValueError as exc:
            print(f"PASS rejected {label} ({exc})")
            return
        raise AssertionError(label)

    reject("missing sample", lambda r: r.pop(37))
    reject("frozen mesh", lambda r: r[32].update(mesh_rms="0"))
    reject("NaN", lambda r: r[15].update(leftY="nan"))
    reject("periodic hitch", lambda r: [x.update(mesh_rms="1") for x in r[31::30]])
    reject("lost phase", lambda r: r[132].update(phase="0"))
    reject("wrong decision", lambda r: r[360].update(request="ALLOW"))
    reject("stale action accepted", lambda r: r[132].update(stale="False"))
    reject("leaked input window", lambda r: r[132].update(input="True"))
    reject("missing cancel", lambda r: r[132].update(events=""))
    reject("missing Cross", lambda r: [x.update(left_hand_m="0", right_hand_m="0") for x in r[132:192]])
    reject("feet off control", lambda r: r[75].update(left_foot_m=".03"))
    reject("layer not retired", lambda r: r[-1].update(weight=".5"))


if __name__ == "__main__":
    main(Path(sys.argv[1]))
