#!/usr/bin/env python3
"""Build two short item accents from the shipped resonance loops, not new takes."""
import argparse
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile

OUT = Path(__file__).resolve().parents[3] / "Assets/_Game/Audio/Stage02"
RATE = 32000


def render(name, start, duration, ratio, lo, hi, fade_in, fade_out, peak):
    rate, pcm = wavfile.read(OUT / (name + ".wav"))
    assert rate == RATE and pcm.dtype == np.int16 and pcm.ndim == 1
    t = np.arange(round(duration * RATE)) / RATE
    x = np.interp((start + t * ratio) * RATE, np.arange(len(pcm)), pcm / 32768.)
    x = signal.sosfiltfilt(signal.butter(2, (lo, hi), btype="bandpass", fs=RATE, output="sos"), x)
    envelope = np.minimum(1, t / fade_in) * np.minimum(1, (t[-1] - t) / fade_out)
    x *= .5 - .5 * np.cos(np.pi * envelope)
    x = np.rint(x * 32767 * 10**(peak / 20) / max(abs(x))).astype("<i2")
    assert not x[0] and not x[-1] and np.mean(x.astype(float)**2) > 4000
    return x


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check-only", action="store_true")
    args = parser.parse_args()
    clips = {
        "Scream Delay Tap": render("Scream Resonance", .112, .155, .87, 255, 1430, .020, .095, -16),
        "Scream Charge Accent": render("Overdrive Resonance", .081, .173, .76, 110, 2290, .012, .120, -11.5),
    }
    for name, pcm in clips.items():
        path = OUT / (name + ".wav")
        if not args.check_only:
            wavfile.write(path, RATE, pcm)
        rate, actual = wavfile.read(path)
        assert rate == RATE and np.array_equal(actual, pcm), path
        print(f"{name}: {len(pcm)*1000/RATE:.0f} ms; {20*np.log10(max(abs(pcm))/32768.):.1f} dBFS peak")


if __name__ == "__main__":
    main()
