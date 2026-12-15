"""Cut recorded CC0 gameplay Foley. INPUTS contains the public *-cc0.mp3 previews.
Usage: python import_gameplay_foley.py INPUTS STAGING_DIRECTORY
Requires PyAV; see README.md for source pages. Review the WAVs before installing.
"""
import argparse
import array
import math
import wave
from pathlib import Path

import av

RATE = 32000
# Source, in/out seconds, peak, high/low-pass Hz, release seconds.
CUTS = {
    "Step1": ("steps", 7.087, 7.31, .30, 95, 2700, .060),
    "Step2": ("steps", 8.608, 8.83, .29, 100, 2600, .060),
    "Step3": ("steps", 11.662, 11.89, .30, 95, 2700, .060),
    "Step4": ("steps", 12.353, 12.57, .29, 100, 2600, .065),
    "DoorOpen": ("door", .064, .465, .46, 100, 4400, .075),
    "DoorClose": ("door", 2.682, 3.105, .50, 80, 4900, .095),
    "Hit": ("hit", .372, .555, .43, 110, 3400, .055),
    "Adam Hurt": ("hurt", .277, .555, .50, 62, 2600, .085),
    "Room Clear": ("latch", .675, .95, .29, 120, 3300, .080),
    "Pickup": ("pickup", .018, .450, .40, 165, 3100, .095),
    "Break": ("break", 59.387, 59.70, .50, 105, 5800, .090),
    "UI Confirm": ("ui", .365, .56, .26, 160, 2900, .040),
}


def read(source):
    raw = array.array("h")
    with av.open(str(source)) as clip:
        resampler = av.AudioResampler(format="s16", layout="stereo", rate=RATE)
        for frame in clip.decode(audio=0):
            for out in resampler.resample(frame):
                raw.frombytes(bytes(out.planes[0])[:out.samples * 4])
        for out in resampler.resample(None):
            raw.frombytes(bytes(out.planes[0])[:out.samples * 4])
    return raw


def cut(raw, start, end, peak, high, low, release):
    if not 0 <= start < end <= len(raw) / (2 * RATE):
        raise ValueError(f"Invalid source range {start}–{end}")
    segment = raw[2 * round(start * RATE):2 * round(end * RATE)]
    # Select the closer channel per cut; this avoids cancelling short transients.
    near = max((segment[::2], segment[1::2]), key=lambda v: sum(x*x for x in v))
    high_alpha = -math.expm1(-2 * math.pi * high / RATE)
    low_alpha = -math.expm1(-2 * math.pi * low / RATE)
    base = filtered = 0.0
    data = []
    for value in near:
        base += high_alpha * (value - base)
        filtered += low_alpha * (value - base - filtered)
        data.append(filtered)
    edge = [value * min(1., index / (RATE * .003), (len(data) - 1 - index) / (RATE * release))
            for index, value in enumerate(data)]
    gain = peak * 32767 / max(map(abs, edge))
    pcm = array.array("h", (round(gain * value) for value in edge))
    onset = next(index / RATE for index, value in enumerate(pcm) if abs(value) > 492)
    if onset >= .055:
        raise ValueError(f"Foley onset at {onset:.3f}s: tighten the cut")
    return pcm


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("inputs", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    sources = {}
    for name, (key, *spec) in CUTS.items():
        if key not in sources:
            sources[key] = read(args.inputs / f"{key}-cc0.mp3")
        pcm = cut(sources[key], *spec)
        with wave.open(str(args.output / (name + ".wav")), "wb") as target:
            target.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
            target.writeframes(pcm.tobytes())
        print(f"{name}: {len(pcm) / RATE:.3f}s, {max(map(abs, pcm)) / 32768:.3f} peak")


if __name__ == "__main__":
    main()
