"""Numeric checker controls only. These rows never become Editor evidence."""
import unittest
from check_cmvp_edit import compare


def samples():
    return [[n, n / 64, .25 + .5 * (n / 64)**2, .5 + (n / 64)**2] for n in range(65)]


class EditChecks(unittest.TestCase):
    def test_first_peak(self):
        a = samples()
        a[1][3] += .0005
        self.assertEqual(compare(a, samples())["firstPeakStep"], 1)

    def test_shared_wrong_map_or_pose(self):
        for index, bad in [(0, 15), (1, .6), (2, .5), (3, 1), (2, float("nan")), (3, float("inf"))]:
            with self.subTest(field=index, bad=bad):
                a = samples()
                a[32][index] = bad
                with self.assertRaises(ValueError):
                    compare(a, a)

    def test_different_pose_inside_individual_limits(self):
        a, b = samples(), samples()
        a[16][3] += .0007
        b[16][3] -= .0007
        with self.assertRaisesRegex(ValueError, "disagree"):
            compare(a, b)

    def test_missing_end(self):
        with self.assertRaises(ValueError):
            compare(samples(), samples()[:-1])


if __name__ == "__main__":
    unittest.main()
