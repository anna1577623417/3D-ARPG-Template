"""In-memory negative controls only. No Editor output is generated here."""
import unittest
from check_cmvp_timing import compare


def fixture():
    seq = [[n, n / 32, .375 + n*n / 16384, .75 + n*n / 8192] for n in range(65)]
    indices = [(32 + 37*n) % 65 for n in range(65)] + [64, 0, 32]
    return [seq[n].copy() for n in indices], seq


class TimingControls(unittest.TestCase):
    def test_reference(self):
        self.assertEqual(compare(*fixture())["quarterSourceSeconds"], .390625)

    def test_reject_missing_or_sorted_scrubs(self):
        scrub, seq = fixture()
        for wrong in (scrub[:-1], sorted(scrub)):
            with self.assertRaises(ValueError):
                compare(wrong, seq)

    def test_reject_common_errors(self):
        for column, invalid in [(1, .5), (2, .5), (3, .75), (2, float("nan")), (3, float("inf"))]:
            scrub, seq = fixture()
            scrub[0][column] = scrub[-1][column] = seq[32][column] = invalid
            with self.assertRaises(ValueError):
                compare(scrub, seq)

    def test_reject_history_dependent_scrub(self):
        scrub, seq = fixture()
        scrub[0][3] -= .0008
        scrub[-1][3] += .0008
        with self.assertRaisesRegex(ValueError, "path-dependent"):
            compare(scrub, seq)


if __name__ == "__main__":
    unittest.main()
