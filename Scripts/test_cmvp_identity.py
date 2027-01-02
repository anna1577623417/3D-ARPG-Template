"""Mutate disposable copies of the three identity reports. Never modify Editor results."""
from pathlib import Path
from tempfile import TemporaryDirectory
import shutil
import sys
import xml.etree.ElementTree as ET

from check_cmvp_identity import check


def controls(source):
    sha = (source / "subject.txt").read_text().strip()
    check(source, sha)
    with TemporaryDirectory() as temp:
        root = Path(temp)
        for original in source.iterdir():
            if original.suffix in (".tsv", ".xml", ".trx", ".json", ".txt", ".csv") or original.name in (
                    "Layout.log", "Version.log", "SDK.log"):
                shutil.copyfile(original, root / original.name)
        check(root, sha)

        def reject(name, file, data):
            path = root / file
            path.write_bytes(data)
            try:
                check(root, sha)
            except ValueError as exc:
                print("PASS rejected", name, str(exc)[:90])
            else:
                raise AssertionError(name)
            finally:
                shutil.copyfile(source / file, path)

        for label, file, xpath, attr, value in (
            ("bad aggregate", "OwnerFault.xml", ".", "result", "Passed"),
            ("wrong target", "OwnerFault.xml", ".//test-case", "fullname", "Other"),
            ("unexpected error", "OwnerFault.xml", ".//test-case/failure/message", None, "compile failed"),
            ("wrong platform", "OwnerFault.xml", ".//property[@name='platform']", "value", "EditMode"),
            ("wrong baseline", "Identity.xml", ".//test-case", "fullname", "Other"),
            ("missing recovery", "IdentityRestored.xml", ".//test-case", "result", "Skipped"),
        ):
            xml = ET.parse(source / file)
            node = xml.find(xpath)
            if attr:
                node.set(attr, value)
            else:
                node.text = value
            reject(label, file, ET.tostring(xml.getroot()))
        ledger = "identity-status.tsv"
        data = (source / ledger).read_bytes()
        reject("unrelated failure", ledger, data.replace(b"OwnerFault\t2", b"OwnerFault\t198"))
        reject("green control", ledger, data.replace(b"OwnerFault\t2", b"OwnerFault\t0"))
        check(root, sha)


if __name__ == "__main__":
    controls(Path(sys.argv[1]))
