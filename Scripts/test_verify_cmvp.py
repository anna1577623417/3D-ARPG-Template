"""Run the CMVP CLI controls on disposable copies of a complete evidence set."""
import argparse
import csv
from hashlib import sha256
import json
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory
import xml.etree.ElementTree as ET

from verify_cmvp import ARTIFACTS as REPORTS

VERIFY = Path(__file__).with_name("verify_cmvp.py")



def save_report(data, file, tree):
    tree.write(file, encoding="utf-8")
    data["sha256"][file.name] = sha256(file.read_bytes()).hexdigest()


def save_contract(data, folder, contract):
    file = folder / "contract.json"
    file.write_text(json.dumps(contract), encoding="utf-8")
    data["contractSha256"] = sha256(file.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--sha", required=True)
    parser.add_argument("--contract", required=True, type=Path)
    args = parser.parse_args()

    def check(label, change=None):
        with TemporaryDirectory() as folder:
            root = Path(folder)
            for name in REPORTS:
                shutil.copyfile(args.evidence / name, root / name)
            contract = root / "contract.json"
            shutil.copyfile(args.contract, contract)
            manifest = root / "manifest.json"
            shutil.copyfile(args.evidence / manifest.name, manifest)
            if change:
                data = json.loads(manifest.read_bytes())
                change(data, root)
                manifest.write_text(json.dumps(data), encoding="utf-8")
            command = [sys.executable, str(VERIFY), folder, "--sha", args.sha,
                       "--contract", str(contract)]
            run = subprocess.run(command, capture_output=True, text=True)
            if run.returncode != int(change is not None) or (change and "FAIL" not in run.stderr):
                raise AssertionError(f"{label} returned {run.returncode}\n{run.stdout}{run.stderr}")
            print(f"PASS {label}" if not change else f"PASS rejected {label}")

    check("complete reports")
    check("wrong SHA", lambda d, _: d.update(subject="0" * 40))
    check("wrong contract", lambda d, _: d.update(contractSha256="0" * 64))
    check("failed compile", lambda d, _: d["exit"].update(Compile=1))
    check("missing exit", lambda d, _: d["exit"].pop("Layout"))
    check("boolean exit", lambda d, _: d["exit"].update(Route=False))
    check("missing report", lambda _, p: (p / "Route.xml").unlink())

    def mutate_file(name, old, new):
        def change(data, folder):
            path = folder / name
            raw = path.read_bytes()
            assert old in raw
            path.write_bytes(raw.replace(old, new, 1))
            data["sha256"][name] = sha256(path.read_bytes()).hexdigest()
        return change

    def leak(data, folder):
        file = folder / "Profile.csv"
        lines = file.read_text().splitlines()
        lines[-1] = lines[-1].rsplit(",", 1)[0] + ",999"
        file.write_text("\n".join(lines) + "\n")
        data["sha256"][file.name] = sha256(file.read_bytes()).hexdigest()

    def alter_profile(field, value):
        def change(data, folder):
            path = folder / "Profile.csv"
            with path.open(newline="") as f:
                rows = list(csv.DictReader(f))
            rows[0][field] = value
            with path.open("w", newline="") as f:
                writer = csv.DictWriter(f, fieldnames=list(rows[0]))
                writer.writeheader()
                writer.writerows(rows)
            data["sha256"][path.name] = sha256(path.read_bytes()).hexdigest()
        return change

    if "replay_ms" in (args.evidence / "Profile.csv").read_text().splitlines()[0]:
        check("nonfinite timing", alter_profile("replay_ms", "nan"))
        check("false total", alter_profile("elapsed_ms", "9999"))
        check("negative format cost", alter_profile("format_ms", "-1"))
        check("trace rows when disabled", alter_profile("rows", "46"))
    check("graph survives retirement", leak)
    check("wrong editor", mutate_file("Version.log", b"6000.7", b"6000.0"))
    check("missing profile arm", mutate_file("Profile.csv", b",True,", b",False,"))
    check("invalid owner handoff", mutate_file("Trace.csv", b",allow,", b",deny,"))
    check("dropped cue", mutate_file("Trace.csv", b",Cue,", b",Other,"))
    check("wrong probe", mutate_file("Scaffold.xml", b".CmvpScaffoldTests.ClipPress_", b".CmvpScaffoldTests.BadPress_"))
    check("status diverges", mutate_file("status.tsv", b"Compile\t0", b"Compile\t1"))

    def altered_report(_, folder):
        with (folder / "PlayMode.xml").open("ab") as report:
            report.write(b"\n")

    def reduced_contract(data, folder):
        contract = json.loads(args.contract.read_bytes())
        contract["cases"]["PlayMode"] = contract["route"]
        save_contract(data, folder, contract)
        save_report(data, folder / "PlayMode.xml", ET.parse(folder / "Route.xml"))

    def substitute_route(data, folder):
        contract = json.loads(args.contract.read_bytes())
        route = contract["route"]
        replacement = next(name for name in contract["cases"]["PlayMode"] if name not in route)
        tree = ET.parse(folder / "Route.xml")
        case = tree.find(".//test-case")
        route[route.index(case.get("fullname"))] = replacement
        case.set("fullname", replacement)
        save_contract(data, folder, contract)
        save_report(data, folder / "Route.xml", tree)

    def empty_route(data, folder):
        tree = ET.parse(folder / "Route.xml")
        root = tree.getroot()
        for parent in root.findall(".//test-case/.."):
            for case in parent.findall("test-case"):
                parent.remove(case)
        root.attrib.update(passed="0", total="0", testcasecount="0")
        save_report(data, folder / "Route.xml", tree)

    check("changed bytes in valid XML", altered_report)
    check("targeted run as full contract", reduced_contract)
    check("different route in both report and contract", substitute_route)
    check("empty route", empty_route)

    last = ET.parse(args.evidence / "Route.xml").findall(".//test-case")[-1].get("fullname")
    for label, name, selector, key, value in (
        ("wrong mode", "EditMode.xml", ".//property[@name='platform']", "value", "PlayMode"),
        ("same count replacement", "PlayMode.xml", ".//test-case", "fullname", "Other"),
        ("failed TRX case", "Dotnet.trx", ".//{*}UnitTestResult", "outcome", "Failed"),
        ("replaced TRX case", "Dotnet.trx", ".//{*}UnitTestResult", "testName", "Other"),
        ("wrong route mode", "Route.xml", ".//property[@name='platform']", "value", "EditMode"),
        ("wrong route", "Route.xml", ".//test-case", "fullname", "Other"),
        ("duplicate route", "Route.xml", ".//test-case", "fullname", last),
        ("skipped route", "Route.xml", ".//test-case", "result", "Skipped"),
    ):
        def change_xml(data, folder):
            file = folder / name
            tree = ET.parse(file)
            tree.find(selector).set(key, value)
            save_report(data, file, tree)

        check(label, change_xml)


if __name__ == "__main__":
    main()
