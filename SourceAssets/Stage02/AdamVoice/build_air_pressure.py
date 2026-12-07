"""Render two non-syllabic pressure accents from the existing vocal resonance and filtered air."""
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile

ROOT = Path(__file__).resolve().parents[3]
INPUT = ROOT / 'Assets/_Game/Audio/Stage02/Scream Resonance.wav'
OUT = ROOT / 'Assets/_Game/Resources'
NAMES = ('ChildhoodScreamPressure', 'ChildhoodScreamPressureRough')


def render(source, rate, variant):
    t = np.arange(round(rate * .104)) / rate
    rng = np.random.default_rng(8190 + variant)
    # Two broad noise bands, not an impulse, click, new breath, or pitch scoop.
    def band(y, lo, hi):
        return signal.sosfilt(signal.butter(2, [lo, hi], btype='bandpass', fs=rate, output='sos'), y)

    def peak(y):
        return y / max(1e-8, max(abs(y)))

    fleck = rng.normal(size=t.size)
    air = peak(band(fleck, 410 + 105 * variant, 2130 + 300 * variant))
    lower = peak(band(fleck, 148, 630))
    start = round(rate * (.131 + .073 * variant))
    voice = peak(band(source[start:start + t.size], 136, 1550))
    y = np.tanh(.53 * air + .38 * lower + .57 * voice)
    envelope = np.sin(np.pi * np.minimum(1, t / .026) / 2)**2 * np.exp(-t / .047)
    envelope *= np.minimum(1, (t[-1] - t) / .025)**2
    return np.int16(np.rint(32767 * .48 * peak(y * envelope)))


if __name__ == '__main__':
    rate, source = wavfile.read(INPUT)
    assert source.ndim == 1 and len(source) > rate * .31
    for i, name in enumerate(NAMES):
        pcm = render(source.astype(float), rate, i)
        assert pcm[0] == pcm[-1] == 0
        wavfile.write(OUT / (name + '.wav'), rate, pcm)
