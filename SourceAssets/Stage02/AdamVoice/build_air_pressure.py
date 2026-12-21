"""Rebuild Adam's two pressure transients from the existing vocal loops (PCM16)."""
import argparse
from pathlib import Path
import wave

import numpy as np

ROOT = Path(__file__).resolve().parents[3] / "Assets/_Game"
OUT = ROOT / "Resources"
LAYERS = (("Scream", "ChildhoodScreamPressure"), ("Overdrive", "ChildhoodScreamPressureRough"))


def render(rate, source, rough):
    t = np.arange(round(rate * (.161 if rough else .139))) / rate
    rng = np.random.default_rng(8190 + rough)
    bins = np.fft.rfftfreq(len(t), 1 / rate)

    def band(samples, lo, hi):
        # Smooth shoulders on the filter keep the air burst free of ringing.
        curve = (1 - np.exp(-(bins / lo)**4)) * np.exp(-(bins / hi)**4)
        y = np.fft.irfft(np.fft.rfft(samples) * curve, len(t))
        return y / np.max(abs(y))

    def swell(attack, decay):
        return (1 - np.exp(-t / attack))**2 * np.exp(-t / decay)

    # Pitch falls as the pressure front opens. Follow the same contour in
    # the vocal grains so the low transient stays attached to the voice.
    f = 88 if rough else 113
    contour = f * t + 3.2 * (1 - np.exp(-t / .017))
    phase = contour * (2 * np.pi)
    grain = np.interp(rate * (.122 + contour / 208), np.arange(len(source)), source)
    air = rng.standard_normal(len(t))
    chest = np.sin(phase) + .27 * np.sin(2 * phase + .34)
    push = chest * swell(.003, .032) * .70
    throat = band(grain, 135, 1740) * swell(.006, .055) * (1.45 if rough else 1.22)
    rasp = band(air, 1200, 4200 if rough else 3410) * swell(.002, .018)
    breath = band(air, 380, 1480) * swell(.013, .054)
    y = np.tanh((push + throat + .78 * rasp + .82 * breath) * (1.72 if rough else 1.39))
    y *= np.sin(np.minimum(1, (t[-1] - t) / .037) * np.pi / 2)**2
    y -= y.mean() * np.hanning(len(t)) * 2
    return np.rint(y * (32767 * .47 / np.max(abs(y)))).astype("<i2")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check-only", action="store_true")
    args = parser.parse_args()
    for rough, (voice, name) in enumerate(LAYERS):
        with wave.open(str(ROOT / "Audio/Stage02" / (voice + " Resonance.wav")), "rb") as src:
            rate = src.getframerate()
            assert (src.getnchannels(), src.getsampwidth(), rate) == (1, 2, 32000)
            source = np.frombuffer(src.readframes(src.getnframes()), "<i2").astype(float)
        pcm = render(rate, source, rough)
        assert pcm[0] == pcm[-1] == 0 and abs(pcm.mean()) < 2
        path = str(OUT / (name + ".wav"))
        if not args.check_only:
            with wave.open(path, "wb") as out:
                out.setparams((1, 2, rate, 0, "NONE", "not compressed"))
                out.writeframes(pcm.tobytes())
        with wave.open(path, "rb") as clip:
            assert (clip.getnchannels(), clip.getsampwidth(), clip.getframerate()) == (1, 2, rate)
            assert clip.readframes(clip.getnframes()) == pcm.tobytes()
            print(name, len(pcm), "samples verified")
