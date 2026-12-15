"""Exercise the report auditor through its CLI using disposable copies of real reports."""
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
FIXTURE = ROOT / "Docs/Testing/ActionKineVanceHandoffLab"


class RegressionReportAudit(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.candidate = Path(directory.name)
        for name in ("EditMode.xml", "PlayMode.xml", "Dotnet.trx"):
            shutil.copyfile(FIXTURE / name, self.candidate / name)

    def check(self, suite=None):
        run = subprocess.run([sys.executable, str(ROOT / "Scripts/audit-regression-reports.py"),
                              str(FIXTURE), str(self.candidate)], capture_output=True, text=True)
        self.assertEqual(run.returncode, int(suite is not None), run.stderr)
        self.assertEqual(run.stdout.count("PASS "), 3 if suite is None else 2)
        if suite:
            self.assertIn(f"FAIL {suite}:", run.stderr)

    def change_attribute(self, file, selector, attribute, value):
        path = self.candidate / file
        tree = ET.parse(path)
        tree.find(selector).set(attribute, value)
        tree.write(path, encoding="utf-8", xml_declaration=True)

    def test_complete_reports(self):
        self.check()

    def test_targeted_green_run(self):
        shutil.copyfile(FIXTURE / "TargetedPlayMode.xml", self.candidate / "PlayMode.xml")
        self.check("PlayMode")

    def test_wrong_mode(self):
        shutil.copyfile(FIXTURE / "EditMode.xml", self.candidate / "PlayMode.xml")
        self.check("PlayMode")

    def test_unity_skipped_leaf_under_green_summary(self):
        self.change_attribute("PlayMode.xml", ".//test-case", "result", "Skipped")
        self.check("PlayMode")

    def test_unity_count_mismatch(self):
        self.change_attribute("EditMode.xml", ".", "total", "0")
        self.check("EditMode")

    def test_same_count_replaced_case(self):
        self.change_attribute("EditMode.xml", ".//test-case", "fullname", "Unrelated")
        self.check("EditMode")

    def test_trx_failed_leaf_under_green_summary(self):
        self.change_attribute("Dotnet.trx", ".//{*}UnitTestResult", "outcome", "Failed")
        self.check("Dotnet")

    def test_trx_inconsistent_count(self):
        self.change_attribute("Dotnet.trx", ".//{*}Counters", "executed", "1")
        self.check("Dotnet")

    def test_missing_file(self):
        (self.candidate / "Dotnet.trx").unlink()
        self.check("Dotnet")

    def test_truncated_file(self):
        (self.candidate / "EditMode.xml").write_bytes(b"<test-run")
        self.check("EditMode")


if __name__ == "__main__":
    unittest.main(verbosity=2)
