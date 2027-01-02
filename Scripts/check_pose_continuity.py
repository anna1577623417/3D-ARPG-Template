"""Audit the fixed Starter Run/Punch HUD fixture with ffprobe and ffmpeg.

Only the bright silhouette in the upper viewport is measured. This detects
the known periodic capture hitch, stalls and inconsistent replay. It cannot
certify skeletal motion, gameplay timing or visual quality on other routes.
Requires Python 3.10+. Reads a local clip, emits JSON, never writes media.
"""
import argparse
import json
from fractions import Fraction
from pathlib import Path
from statistics import median
import subprocess

NORMAL_FRAMES = 219
TOTAL_FRAMES = NORMAL_FRAMES * 3  # 1x pass, then 0.5x at the same output FPS
PIXELS = 192 * 138
BRIGHT = bytes(int(i > 145) for i in range(256))  # skip dark floor and grid


def check_stream(stream, pts):
    if (stream["width"], stream["height"]) != (864, 1536):
        raise ValueError("Expected the 864x1536 Starter HUD layout")
    if len(pts) != TOTAL_FRAMES:
        raise ValueError(f"Expected {TOTAL_FRAMES} timestamps, got {len(pts)}")
    tick = Fraction(stream["time_base"])
    if any((value - pts[0]) * tick != Fraction(i, 30) for i, value in enumerate(pts)):
        raise ValueError("Expected consecutive 30 fps presentation timestamps")


def read_masks(path):
    probe = json.loads(subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries",
        "stream=width,height,time_base:frame=best_effort_timestamp", "-of", "json", path,
    ]))
    check_stream(probe["streams"][0], [f["best_effort_timestamp"] for f in probe["frames"]])
    cmd = ["ffmpeg", "-v", "error", "-xerror", "-nostdin", "-threads", "2",
           "-i", path, "-map", "0:v:0", "-vf", "crop=768:550:48:230,scale=192:138",
           "-fps_mode", "passthrough", "-pix_fmt", "rgb24", "-f", "rawvideo", "-"]
    masks = []
    with subprocess.Popen(cmd, stdout=subprocess.PIPE) as proc:
        while rgb := proc.stdout.read(PIXELS * 3):
            if len(rgb) != PIXELS * 3:
                raise ValueError("Truncated raw frame")
            channels = rgb.translate(BRIGHT)
            # A single set bit in each bright pixel's byte allows XOR + bit_count.
            r, g, b = (int.from_bytes(channels[i::3], "little") for i in range(3))
            masks.append(r | g | b)
        if proc.wait():
            raise ValueError("ffmpeg decode failed")
    return masks


def analyze(masks):
    if len(masks) != TOTAL_FRAMES:
        raise ValueError(f"Expected {TOTAL_FRAMES} decoded frames, got {len(masks)}")
    normal, slow = masks[:NORMAL_FRAMES], masks[NORMAL_FRAMES:]
    # Route-specific guards, in downscaled pixels. Known captures occupy
    # ~1,400–2,000 pixels. Same-pose encoding noise is below 30 pixels.
    areas = [m.bit_count() for m in masks]
    alignment = max((a ^ b).bit_count() for a, b in zip(normal, slow[::2]))
    failures = []
    if min(areas) <= 400 or max(areas) > 5000:
        failures.append("Empty or contaminated viewport")
    if alignment > 80:
        failures.append("Normal and slow passes disagree on a shared pose")
    report = dict(frames=len(masks), min_area=min(areas), max_area=max(areas),
                  max_alignment_error=alignment)
    # Ignore the splice. The original capture yielded after source indices
    # 30,60,...,420. Check the transition *out* of each of those 14 poses.
    for name, frames, period in (("normal", normal, 15), ("slow", slow, 30)):
        changes = [(a ^ b).bit_count() for a, b in zip(frames, frames[1:])]
        boundaries = changes[period::period]
        typical = median(changes)
        ratio = median(boundaries) / typical if typical else None
        report[name] = dict(frames=len(frames), min_delta=min(changes), max_delta=max(changes),
                            median_delta=typical, boundary_deltas=boundaries, boundary_ratio=ratio)
        if min(changes) <= 32:  # only encoding noise on this constantly moving route
            failures.append(f"{name}: repeated or nearly static silhouette")
        if ratio is None or ratio >= 2:
            failures.append(f"{name}: periodic hitch or no baseline motion")
    return dict(report, status="FAIL" if failures else "PASS", failures=failures)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("video", type=Path)
    args = parser.parse_args()
    try:
        result = analyze(read_masks(args.video.resolve(strict=True)))
    except (OSError, ValueError, LookupError, TypeError, ZeroDivisionError, subprocess.SubprocessError) as exc:
        result = dict(status="FAIL", failures=[str(exc)])
    print(json.dumps(result, indent=2))
    return 0 if result["status"] == "PASS" else 1


if __name__ == "__main__":
    raise SystemExit(main())
