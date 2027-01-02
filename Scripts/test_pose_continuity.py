"""In-memory controls for the fixed Starter HUD continuity audit. No media outputs."""
import unittest

from check_pose_continuity import analyze, check_stream


class ContinuityTests(unittest.TestCase):
    def setUp(self):
        # A moving 1,500-pixel silhouette. The two passes share even source frames.
        shape = (1 << 1500) - 1
        slow = [shape << (100 * (i % 200)) for i in range(438)]
        self.frames = slow[::2] + slow

    def test_regular_motion(self):
        report = analyze(self.frames)
        self.assertEqual(report["status"], "PASS")
        self.assertEqual(report["normal"]["boundary_ratio"], 1)
        self.assertEqual(report["slow"]["boundary_ratio"], 1)

    def test_periodic_hitch_with_aligned_replay(self):
        slow = self.frames[219:]
        for i in range(31, 438, 30):
            slow[i:i+2] = [mask << 1000 for mask in slow[i:i+2]]
        report = analyze(slow[::2] + slow)
        self.assertEqual(report["status"], "FAIL")
        self.assertEqual(report["max_alignment_error"], 0)
        self.assertGreater(report["slow"]["boundary_ratio"], 2)
        self.assertGreater(report["normal"]["boundary_ratio"], 2)

    def test_static_copy_even_with_both_segments_identical(self):
        self.assertEqual(analyze([self.frames[0]] * 657)["status"], "FAIL")

    def test_dropped_pose_in_slow_pass(self):
        self.frames[220] = self.frames[219]
        self.assertEqual(analyze(self.frames)["status"], "FAIL")

    def test_shifted_replay(self):
        report = analyze(self.frames[:219] + self.frames[220:] + self.frames[219:220])
        self.assertEqual(report["status"], "FAIL")
        self.assertGreater(report["max_alignment_error"], 0)

    def test_empty_or_saturated_region(self):
        for mask in (0, (1 << (192 * 138)) - 1):
            self.frames[5] = mask
            self.assertEqual(analyze(self.frames)["status"], "FAIL")

    def test_incomplete_or_extra_frames(self):
        for masks in (self.frames[:-1], self.frames + self.frames[:1]):
            with self.assertRaises(ValueError):
                analyze(masks)

    def test_wrong_timing_or_dimensions(self):
        stream = dict(width=864, height=1536, time_base="1/15360")
        pts = [i * 512 for i in range(657)]
        check_stream(stream, pts)
        with self.assertRaises(ValueError):
            check_stream(dict(stream, width=1080), pts)
        pts[230] += 512
        with self.assertRaises(ValueError):
            check_stream(stream, pts)


if __name__ == "__main__":
    unittest.main()
