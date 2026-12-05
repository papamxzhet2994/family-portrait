"""Render three private-use game loops. Requires FFmpeg/FFprobe and NumPy."""
import argparse
import re
import subprocess
from pathlib import Path

import numpy as np

RATE = 48000
# In seconds, after decoding the creator's downloads at source sample rate.
# Matching harmony, beat grid and surrounding transients, not the file boundaries.
CUTS = (
    ("Menu Loop.mp3", "MenuLoop.ogg", 26.865, 76.905, -21.0),
    ("The Four-Note Motif.mp3", "ChildhoodCalm.ogg", 19.925, 62.605, -19.0),
    ("The Subterranean Chant.mp3", "ChildhoodCombat.ogg", 138.805, 198.855, -17.5),
)


def run(*args, pcm=None):
    return subprocess.run(
        ["ffmpeg", "-hide_banner", "-nostdin", *map(str, args)],
        input=pcm, capture_output=True, check=True,
    )


def decode(path):
    out = run("-loglevel", "error", "-i", path, "-map", "0:a:0",
              "-ac", 2, "-ar", RATE, "-f", "f32le", "-").stdout
    return np.frombuffer(out, dtype="<f4").reshape(-1, 2)


def flatten(x):
    return x.astype("<f4", copy=False).tobytes()


def sample(seconds):
    return round(seconds * RATE)


def make_splice(x, first, last):
    # Overlap around the loop point, using real time before and after the cuts.
    # This leaves the loop duration intact instead of shortening its beat grid.
    w = sample(.040)
    tail = x[last-w:last+w]
    lead = x[first-w:first+w]
    t = np.linspace(0, 1, 2*w, dtype=np.float32)[:, None]
    fade = .5 - .5*np.cos(np.pi*t)
    cross = tail*(1-fade) + lead*fade
    y = x[first:last].copy()
    y[-w:] = cross[:w]
    y[:w] = cross[w:]
    return y


def measured(x):
    out = run("-f", "f32le", "-ac", 2, "-ar", RATE, "-i", "-",
              "-af", "ebur128=peak=true", "-f", "null", "-", pcm=flatten(x)).stderr.decode()
    stats = out.split("Summary:")[-1]
    return (float(re.search(r"I:\s+(-?[\d.]+) LUFS", stats)[1]),
            float(re.search(r"Peak:\s+(-?[\d.]+) dBFS", stats)[1]))


def render(source, dest, first, last, target):
    raw = decode(source)
    l, r = sample(first), sample(last)
    if l < sample(.040) or r + sample(.040) > len(raw):
        raise ValueError(f"{source.name}: not the expected complete source")
    loop = make_splice(raw, l, r)
    lufs, peak = measured(loop)
    gain = min(target-lufs, -2.0-peak)
    loop *= 10**(gain/20)
    run("-y", "-loglevel", "error", "-f", "f32le", "-ac", 2, "-ar", RATE, "-i", "-",
        "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", 5, dest, pcm=flatten(loop))
    check = decode(dest)
    length = r-l
    # Vorbis must preserve the loop duration and the splice must be quiet
    # relative to neighboring natural adjacent-sample movement.
    assert abs(len(check)-length) <= 1, (dest.name, len(check), length)
    neighborhood = np.concatenate((check[-2400:], check[:2400]))
    delta = np.abs(np.diff(neighborhood, axis=0)).max(axis=1)
    jump = float(delta[2399])
    p99 = float(np.quantile(delta, .99))
    assert jump < max(.008, p99*1.35), (dest.name, jump, p99)
    final_lufs, final_peak = measured(check)
    assert final_peak < -1.0, (dest.name, final_peak)
    print(f"{dest.name}: {len(check)} frames, {len(check)/RATE:.3f}s, "
          f"{final_lufs:.1f} LUFS, {final_peak:.1f} dBTP, seam Δ {jump:.5f}/p99 {p99:.5f}")


BOSS_CUT = ("Detained Childhood.mp3", "ChildhoodBoss.ogg", 18.125, 103.375, -17.5)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("source_dir", type=Path)
    p.add_argument("destination_dir", type=Path)
    p.add_argument("--boss-only", action="store_true", help="Render only the optional boss loop.")
    args = p.parse_args()
    args.destination_dir.mkdir(parents=True, exist_ok=True)
    loops = (BOSS_CUT,) if args.boss_only else CUTS + ((BOSS_CUT,) if (args.source_dir/BOSS_CUT[0]).exists() else ())
    for name, out, first, last, lufs in loops:
        render(args.source_dir/name, args.destination_dir/out, first, last, lufs)


if __name__ == "__main__":
    main()
