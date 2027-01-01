"""Read-only fault controls for the P02 candidate contract."""
from pathlib import Path
from tempfile import TemporaryDirectory
import shutil
import sys

from check_cmvp_fit import BASE, check_cases, check_inputs, git


def reject(name, callback):
    try:
        callback()
    except ValueError as exc:
        print("PASS rejected", name, str(exc)[:95])
        return
    raise AssertionError(name)


def mutate(suffix, old, new):
    def read(path):
        raw = git("show", BASE + ":" + path)
        if not path.endswith(suffix):
            return raw
        assert old in raw
        return raw.replace(old, new, 1)
    return read


if __name__ == "__main__":
    check_inputs(lambda p: git("show", BASE + ":" + p))
    for name, suffix, old, new in (
        ("identity", "SO_Punch.asset.meta", b"guid: 6", b"guid: 1"),
        ("range", "SO_QuickJab.asset", b"_from: 0.1", b"_from: 0.2"),
        ("owner", "ActionClipDefinition.cs", b"_duration", b"_other"),
        ("scene", "SC_AnimationLab.unity", b"6bde763b", b"00000000"),
        ("take", "MDL_RobotExpressive.fbx.meta", b"guid: c", b"guid: 0"),
    ):
        reject(name, lambda: check_inputs(mutate(suffix, old, new)))

    if len(sys.argv) == 2:
        src = Path(sys.argv[1])
        ranges = (src / "RangeReplay.csv").exists()
        check_cases(src, ranges)
        with TemporaryDirectory() as tmp:
            folder = Path(tmp)
            for name in ("fit-status.tsv", "FitEditMode.xml", "FitPlayMode.xml"):
                shutil.copyfile(src / name, folder / name)
            if ranges:
                trace = folder / "RangeReplay.csv"
                lines = (src / trace.name).read_text().splitlines()
                for label, col, invalid in (("time", 3, "nan"), ("pose", 7, "30"),
                                            ("order", 1, "2"), ("source", 5, "0")):
                    trial = lines.copy()
                    fields = trial[1].split(",")
                    fields[col] = invalid
                    trial[1] = ",".join(fields)
                    trace.write_text("\n".join(trial))
                    reject(label, lambda: check_cases(folder, True))
                shutil.copyfile(src / trace.name, trace)
            xml = folder / "FitPlayMode.xml"
            original = xml.read_bytes()
            xml.write_bytes(original.replace(b"SingleClockDrivesTwoDurations", b"Unrelated"))
            reject("wrong playback case", lambda: check_cases(folder, ranges))
            xml.write_bytes(original)
            (folder / "fit-status.tsv").write_text("FitEditMode\t0\nFitPlayMode\t1\n")
            reject("failed playback exit", lambda: check_cases(folder, ranges))
