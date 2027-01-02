"""Exercise byte-level recovery of P02 fixtures in an isolated export. No Unity writes."""
import csv
from hashlib import sha256
import json
from pathlib import Path
import subprocess
import tempfile

from check_cmvp_fit import BASE, DOCS, check_inputs, git, require


def rehearse(folder):
    with (DOCS / "Assets.csv").open() as rows:
        assets = [row["asset"] for row in csv.DictReader(rows)]
    assets.append("Assets/ThirdParty/Quaternius/RobotExpressive/MDL_RobotExpressive.fbx")
    files = [name + suffix for name in assets for suffix in ("", ".meta")]
    require(len(set(files)) == 14, "unexpected fixture contract")

    def restore(paths):
        archive = git("archive", BASE, "--", *paths)
        subprocess.run(["tar", "xf", "-", "-C", str(folder)], input=archive, check=True)

    def read(path):
        return (folder / path).read_bytes()

    expected = {name: sha256(git("show", BASE + ":" + name)).hexdigest() for name in files}

    def validate():
        check_inputs(read)
        for name in files:
            require(sha256(read(name)).hexdigest() == expected[name], "drift " + name)

    restore(files)
    validate()
    trials = []
    for suffix, before, after in (
        ("SO_Punch.asset", b"_from: 0", b"_from: 0.2"),
        ("SO_QuickJab.asset.meta", b"guid: 85", b"guid: 05"),
        ("SC_AnimationLab.unity", b"6bde763b", b"00000000"),
        ("SO_QuickJab.asset", None, None),
        ("MDL_RobotExpressive.fbx.meta", None, None),
    ):
        target, = [path for path in files if path.endswith(suffix)]
        if before is None:
            (folder / target).unlink()
        else:
            data = read(target)
            require(data.count(before) == 1, "ambiguous mutation")
            (folder / target).write_bytes(data.replace(before, after))
        try:
            validate()
        except (ValueError, FileNotFoundError) as exc:
            cause = type(exc).__name__
        else:
            raise AssertionError(f"did not detect damaged {target}")
        restore([target])
        validate()
        trials.append(dict(file=target, fault="loss" if before is None else "mutation",
                           caught=cause, restored=True))
    return dict(subject=BASE, scope="temporary Git export, no Unity deserialization",
                sha256=expected, trials=trials)


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as root:
        print(json.dumps(rehearse(Path(root)), indent=2))
