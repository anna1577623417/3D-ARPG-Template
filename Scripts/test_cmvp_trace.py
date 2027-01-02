"""Synthetic arithmetic controls for the CSV checker only. Never emit Unity evidence."""
from contextlib import redirect_stdout
from io import StringIO
import unittest

from check_cmvp_fit import check_trace


def fixture():
    rows = []
    for index, (name, duration) in enumerate((("Punch", .8333334), ("QuickJab", .35))):
        for step in range(1, 65):
            p = step / 64
            source = p if index == 0 else .1 + .55 * (2 * p + p * p) / 3
            rows.append(dict(action=name, step=step, duration_s=duration, elapsed_s=p * duration,
                             old_source_s=source, new_source_s=source, arm_motion_deg=step,
                             max_angle_deg=0, max_position_m=0))
    return rows


class TraceGateTests(unittest.TestCase):
    def test_synthetic_arithmetic(self):
        with redirect_stdout(StringIO()):
            check_trace(fixture())

    def test_peak_is_local_to_action_and_reports_first_tie(self):
        rows = fixture()
        rows[3]["max_angle_deg"] = rows[6]["max_angle_deg"] = .04
        rows[67]["max_position_m"] = .00005
        rows[70]["new_source_s"] += 5e-8
        summary = check_trace(rows)
        self.assertEqual(summary["Punch"]["max_angle_deg"]["step"], 4)
        self.assertEqual(summary["QuickJab"]["max_position_m"]["step"], 4)
        self.assertEqual(summary["QuickJab"]["source_error_s"]["step"], 7)
        self.assertEqual(summary["QuickJab"]["source_error_s"]["elapsed_s"], .35 * 7 / 64)
        self.assertEqual(summary["Punch"]["max_position_m"]["value"], 0)

    def test_reject_corrupt_numeric_fields(self):
        for field, value in (("elapsed_s", "nan"), ("old_source_s", .9), ("new_source_s", .3),
                             ("max_angle_deg", .1), ("max_position_m", .0001), ("step", 42)):
            with self.subTest(field=field):
                rows = fixture()
                rows[0][field] = value
                with self.assertRaises(ValueError):
                    check_trace(rows)

    def test_both_clocks_wrong(self):
        rows = fixture()
        rows[0].update(old_source_s=.02, new_source_s=.02)
        with self.assertRaisesRegex(ValueError, "wrong reference trajectory"):
            check_trace(rows)

    def test_static_pose(self):
        rows = fixture()
        for row in rows:
            row["arm_motion_deg"] = 0
        with self.assertRaisesRegex(ValueError, "static reference"):
            check_trace(rows)


if __name__ == "__main__":
    unittest.main()
