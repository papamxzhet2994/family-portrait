#!/usr/bin/env python3
"""Original provisional FAMILY PORTRAIT active-item Foley and feedback.

Render at 22,050 Hz mono PCM with Python 3, NumPy and SciPy. No samples,
recordings, external material or generated runtime audio are required.
Only encoded WAVs are replaced; keep their corresponding Unity .meta GUIDs.
"""
import math
from pathlib import Path
import wave

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 22_050
OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Resources/ActiveItems/Audio"


def render(duration, seed, layers):
    t = np.arange(round(duration * RATE)) / RATE
    rng = np.random.default_rng(seed)
    y = np.zeros_like(t)

    def shape(start, length, attack, decay):
        age = t - start
        r = np.clip(age / attack, 0, 1)
        if decay:
            r *= np.exp(-np.maximum(age - attack, 0) / decay)
        r *= np.clip((length - age) / 0.022, 0, 1)
        return np.maximum(age, 0), r

    def sound(start, length, attack, decay, gain, f0, f1=None, partials=(1.,)):
        age, env = shape(start, length, attack, decay)
        end = f0 if f1 is None else f1
        slope = (end - f0) / length
        phase = 2 * math.pi * (f0 * age + 0.5 * slope * age ** 2)
        out = sum(a * np.sin(phase * (h + 1 + .012 * h ** 2)) for h, a in enumerate(partials))
        y[:] += gain * env * out

    def noise(start, length, attack, decay, gain, low, high, buzz=0.):
        age, env = shape(start, length, attack, decay)
        x = sosfilt(butter(2, (low, high), btype="bandpass", fs=RATE, output="sos"), rng.normal(size=t.size))
        if buzz:
            x *= .52 + .48 * np.cos(2 * math.pi * buzz * age)
        y[:] += gain * env * x

    layers(sound, noise)
    # Remove sub-audible rumble and taper exact endpoints; preserve relative levels.
    y = sosfilt(butter(2, 36., btype="highpass", fs=RATE, output="sos"), y)
    y *= np.clip(t / .004, 0, 1) * np.clip((t[-1] - t) / .014, 0, 1)
    peak = np.max(np.abs(y))
    if peak > .69:
        y *= .69 / peak
    return np.round(y * 32767).astype("<i2")


def panic(s, n):
    # Plastic switch, a pressure drop, then a short concrete-room resonance.
    n(0., .055, .004, .017, .46, 690, 3520)
    s(.02, .38, .014, .118, .61, 152, 64, (1., .42, .17))
    n(.034, .33, .033, .115, .29, 122, 1140)
    s(.084, .30, .024, .077, .105, 311, 277, (1., .33))


def megaphone(s, n):
    # Dented tin gives way to a swelling, clipped, horn-like two-note rasp.
    n(0., .12, .005, .029, .23, 370, 2210)
    s(.015, .27, .019, .13, .20, 198, 246, (1., .76, .28, .23, .09))
    s(.162, .34, .035, .084, .37, 251, 221, (1., .57, .33, .16))
    n(.108, .37, .042, .12, .29, 470, 1810, 21.)


def cassette(s, n):
    # Twin transport clicks around a backwards tape spool and roller chatter.
    n(0., .07, .006, .013, .29, 550, 3160)
    n(.045, .43, .14, .21, .29, 580, 3680, 39.)
    s(.035, .4, .18, .16, .15, 97, 640, (1., .23, .12))
    s(.085, .34, .16, .13, .09, 127, 789, (1., .28))
    s(.441, .10, .006, .032, .20, 191, 126, (1., .35))
    n(.433, .08, .004, .017, .39, 525, 2330)


def silence(s, n):
    # The room sounds drawn inward, leaving a low sealed hum; not a mute cue.
    n(.015, .51, .13, .18, .46, 114, 1250)
    s(.02, .44, .093, .115, .34, 171, 53, (1., .36, .12))
    s(.14, .32, .043, .088, .105, 233, 155)
    n(.39, .14, .013, .04, .084, 1400, 2860)


def blanket(s, n):
    # Soft fabric unfolding in two passes over a muted heartbeat.
    n(0., .28, .044, .111, .36, 155, 1140)
    n(.142, .35, .074, .1, .30, 230, 1780)
    s(.058, .23, .017, .057, .32, 96, 65, (1., .12))
    s(.233, .23, .022, .072, .18, 83, 61, (1., .10))


def battery(s, n):
    # Contact bounces into a rising, gritty dry electric stutter.
    for i, f in enumerate((302, 388, 506)):
        at = .016 + i * .091
        s(at, .129, .007, .041, .23, f, f * 1.16, (1., .63, .18, .14))
        n(at, .091, .009, .021, .37, 510, 3860, 42.)
    s(.24, .24, .024, .054, .16, 170, 142, (1., .34))
    n(.25, .16, .035, .031, .22, 370, 850)


def photograph(s, n):
    # Paper dragged across a surface, then two quiet detuned felt notes.
    n(0., .148, .023, .044, .48, 466, 3080)
    s(.072, .48, .013, .154, .23, 260.5, 259.9, (1., .3, .11))
    s(.163, .46, .017, .165, .23, 350.3, 349.4, (1., .24, .07))
    s(.212, .35, .04, .14, .073, 523.8, 519.7)
    n(.21, .26, .07, .076, .075, 200, 765)


def speaker(s, n):
    # Speaker case placed first; the cone coughs then latches onto a low signal.
    s(.008, .22, .008, .049, .48, 116, 59, (1., .28))
    n(0., .12, .005, .027, .33, 330, 1750)
    s(.114, .22, .009, .055, .24, 166, 113, (1., .74, .44, .24))
    n(.115, .21, .012, .075, .35, 229, 2480, 43.)
    s(.23, .31, .035, .102, .16, 139, 140, (1., .44, .23, .16))
    n(.253, .28, .025, .097, .12, 340, 1490, 31.)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for i, (name, duration, layers) in enumerate((
        ("panic-button", .47, panic), ("broken-megaphone", .56, megaphone),
        ("cassette-rewind", .56, cassette), ("dead-silence", .56, silence),
        ("comfort-blanket", .51, blanket), ("emergency-battery", .52, battery),
        ("old-photograph", .66, photograph), ("faulty-speaker", .57, speaker),
    )):
        samples = render(duration, 8700 + i, layers)
        with wave.open(str(OUT / (name + ".wav")), "wb") as clip:
            clip.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
            clip.writeframes(samples.tobytes())


if __name__ == "__main__":
    main()
