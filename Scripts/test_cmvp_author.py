"""In-memory CSV checker controls only. Does not run Unity or write trace evidence."""
import unittest

from check_cmvp_author import check_samples


def rows():
    return [row.split() for row in (
        "A shared 1 2 .5 .375 .75", "B shared 1 2 1.5 .625 1.25",
        "B edited 2 1 .5 .375 .75", "A retained 1 2 1 .5 1",
        "B rejected 2 1 .75 .53125 1.0625",
        "A restarted 2 1 0 .5 1", "A tail 2 1 .5 .625 1.25")]


class AuthorControls(unittest.TestCase):
    def test_local_ids_may_overlap(self):
        check_samples(rows())

    def test_exclude_missing_or_reordered_samples(self):
        with self.assertRaises(ValueError):
            check_samples(rows()[:-1])
        with self.assertRaises(ValueError):
            check_samples(rows()[::-1])

    def test_reject_drift(self):
        for i, j, bad in [(0, 0, "B"), (1, 6, "0"), (2, 2, "1"), (3, 3, "1"), (3, 5, ".375"),
                          (4, 2, "3"), (4, 6, "nan"), (5, 4, ".25"), (6, 5, ".75")]:
            with self.subTest(step=i, field=j):
                trial = rows()
                trial[i][j] = bad
                with self.assertRaises(ValueError):
                    check_samples(trial)


if __name__ == "__main__":
    unittest.main()
