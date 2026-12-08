"""Compare two captures from the same route, graphics settings, and device."""
import argparse
import csv
import math
from pathlib import Path
from statistics import median


def load(path, skip, scene, seed):
    with path.open(encoding="utf-8-sig", newline="") as file:
        header = []
        line = file.readline()
        while line.startswith("#"):
            header.append(line.rstrip())
            line = file.readline()
        fields = line.rstrip().split(",")
        if not {"elapsed_s", "frame_ms", "scene", "seed"}.issubset(fields):
            raise ValueError(f"{path}: missing performance CSV header")
        rows = [row for row in csv.DictReader(file, fieldnames=fields)
                if float(row["elapsed_s"]) >= skip and (scene is None or int(row["scene"]) == scene)
                and (seed is None or int(row["seed"]) == seed)]
        if not rows:
            raise ValueError(f"{path}: no frames match filters")
        return header, rows


def numbers(rows, key, nonzero=False):
    parsed = (float(row[key]) for row in rows if row.get(key))
    return [value for value in parsed if math.isfinite(value) and (value > 0 if nonzero else value >= 0)]


def percentile(values, p):
    return values[max(0, math.ceil(len(values) * p / 100) - 1)]


def summary(rows):
    for key in ("frame_ms", "main_ms", "render_ms", "gpu_ms", "draw_calls", "setpass_calls",
                "batches", "gc_bytes", "managed_bytes", "used_bytes"):
        values = sorted(numbers(rows, key, key.endswith("_ms")))
        if values:
            yield key, "/".join(f"{percentile(values, p):.2f}" for p in (50, 95, 99)) + f" (n={len(values)})"
        else:
            yield key, "unavailable"
    frames = numbers(rows, "frame_ms", True)
    if frames:
        missed = sum(value > 1000 / 60 for value in frames)
        yield "frames > 16.67 ms", f"{missed}/{len(frames)} ({100 * missed / len(frames):.1f}%)"
    if len(rows) >= 600:
        for key in ("managed_bytes", "used_bytes"):
            first, last = numbers(rows[:300], key), numbers(rows[-300:], key)
            if first and last:
                yield f"{key} end-start", f"{median(last) - median(first):+.0f} B (300-frame medians)"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("baseline", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--skip", type=float, default=5.0, help="first seconds to exclude")
    parser.add_argument("--scene", type=int, help="scene build index (e.g. 2 for Childhood)")
    parser.add_argument("--seed", type=int)
    args = parser.parse_args()
    try:
        for label, path in (("BASELINE", args.baseline), ("CANDIDATE", args.candidate)):
            header, rows = load(path, args.skip, args.scene, args.seed)
            print(f"\n{label}: {path} (p50/p95/p99, nearest rank)")
            for line in header:
                print(line)
            for key, value in summary(rows):
                print(f"{key:26s} {value}")
    except (OSError, ValueError, KeyError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    main()
