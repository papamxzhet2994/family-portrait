"""Rebuild temporary non-verbal boss Foley from repository sound sources.

Run with Python and NumPy, e.g. the Python bundled with Blender 5.2.
Input masters and voice/score assets stay untouched.
"""

import hashlib
import re
import wave
from pathlib import Path

import numpy as np


ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "Assets/_Game/Audio"
DEST = AUDIO / "Boss"
RATE = 32_000
RNG = np.random.default_rng(41326)


def seconds(duration):
    return np.arange(round(duration * RATE)) / RATE


def env(t, *knots):
    return np.interp(t, [point[0] for point in knots], [point[1] for point in knots])


def eq(samples, low, high):
    spectrum = np.fft.rfft(samples)
    freq = np.fft.rfftfreq(len(samples), 1 / RATE)
    curve = (1 - np.exp(-(freq / low)**3)) * np.exp(-(freq / high)**4)
    return np.fft.irfft(spectrum * curve, len(samples))


def level(samples, volume=1.):
    return volume * samples / max(1e-8, max(abs(samples)))


def sound(path):
    with wave.open(str(AUDIO / path), "rb") as stream:
        assert stream.getsampwidth() == 2, path
        samples = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2")
        return stream.getframerate(), samples.astype(float).reshape(-1, stream.getnchannels()).mean(axis=1) / 32768


def take(source, start, duration, ratio=1., reverse=False):
    rate, samples = source
    in_times = seconds(duration) * ratio
    if reverse:
        in_times = in_times[::-1]
    return np.interp((in_times + start) * rate, np.arange(len(samples)), samples, left=0, right=0)


def mix_at(dest, samples, offset, volume=1.):
    start = round(offset * RATE)
    end = min(start + len(samples), len(dest))
    dest[start:end] += volume * samples[:end - start]


def noise(t, low, high):
    return level(eq(RNG.standard_normal(len(t)), low, high))


def throat(t, start_pitch, end_pitch, rasp=.65):
    shape = np.sin(np.pi * np.minimum(1, t / max(t[-1], 1e-6)))
    rate = np.linspace(start_pitch, end_pitch, len(t)) * (1 + .071 * np.sin(2 * np.pi * 24 * t))
    pulse = np.cumsum(rate) / RATE
    glottis = np.tanh((np.sin(2 * np.pi * pulse) + .24) * (1.2 + 3.8 * shape))
    glottis += rasp * noise(t, 84, 1770)
    return level(.67 * eq(glottis, 57, 310) + .46 * eq(glottis, 420, 1050) + .20 * eq(glottis, 960, 2290))


def shadow(samples, taps):
    output = samples.copy()
    for delay, gain, band in taps:
        mix_at(output, eq(samples, 72, band), delay, gain)
    return np.tanh(1.15 * output)


def metadata(path, importer):
    target = Path(str(path) + ".meta")
    old = re.search(r"^guid: (\w+)$", target.read_text(), re.M) if target.exists() else None
    asset_id = old[1] if old else hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
    target.write_text(f"fileFormatVersion: 2\nguid: {asset_id}\n{importer}")


def write(name, samples, target):
    t = np.arange(len(samples)) / RATE
    fades = np.minimum(np.minimum(t / .009, (t[-1] - t) / .025), 1)
    samples = level(samples * fades, target)
    rms = np.sqrt(np.mean(samples**2))
    samples *= min(1., .255 / max(rms, 1e-8))
    output = DEST / f"BigMouth{name}.wav"
    with wave.open(str(output), "wb") as stream:
        stream.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(np.rint(samples * 32767).astype("<i2").tobytes())
    assert abs(samples[0]) < 1e-7 and abs(samples[-1]) < 1e-7
    assert np.sqrt(np.mean(samples**2)) < .29
    template = (AUDIO / "Stage02/WhisperTell.wav.meta").read_text().split("AudioImporter:", 1)[1]
    template = re.sub(r"^  userData: .*", "  userData: Temporary original Foley, SourceAssets/Boss", template, flags=re.M)
    metadata(output, "AudioImporter:" + template)
    return max(abs(samples))


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    metadata(DEST, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n")
    murmurs = sound("Voice/Indistinct family murmurs.wav")
    breaths = sound("Intro/Held breath and lost words.wav")
    ceramics = sound("Intro/Clock ceramics and fabric.wav")
    glass = sound("Intro/Mirror crack and door impact.wav")
    knock = sound("Intro/Bedroom knock.wav")
    cues = {}

    t = seconds(1.12)
    air = level(eq(take(breaths, 8.63, 1.12, .68), 79, 701))
    voice = throat(t, 52, 36)
    cues["Breath"] = ((.78 * air + .22 * voice) * env(t, (0, 0), (.17, .50), (.39, 1),
                                                     (.62, .32), (.83, .20), (1.12, 0)), .38)
    t = seconds(.48)
    tooth = np.zeros_like(t)
    for at, ratio, amount in ((.01, .81, .63), (.095, 1.12, .76), (.231, .54, .52), (.302, .91, .21)):
        mix_at(tooth, level(eq(take(glass, .012, .15, ratio), 760, 5270)), at, amount)
    tooth *= env(t, (0, 0), (.054, 1), (.223, .76), (.35, .50), (.48, 0))
    cues["Grind"] = (tooth, .51)

    t = seconds(.99)
    laugh = np.zeros_like(t)
    for i, (start, width, gain) in enumerate(((.06, .20, .84), (.255, .18, 1.),
                                              (.425, .18, .77), (.603, .22, .61))):
        x = seconds(width)
        grunt = throat(x, 100 - i * 7, 57 - i * 4, .94)
        shade = level(eq(take(murmurs, .87 + i * .30, width, .72 + .023 * i, i % 2 == 0), 160, 1220))
        y = (.71 * grunt + .29 * shade) * env(x, (0, 0), (.026, 1),
                                               (width * .53, .78), (width, 0))
        mix_at(laugh, y, start, gain)
    cues["Laugh"] = (shadow(laugh, ((.041, .23, 1360), (.090, .14, 631))), .68)

    t = seconds(.83)
    air = level(eq(take(breaths, 8.7, .83, 1.41, True), 180, 2360))
    deepen = level(eq(take(murmurs, 3.1, .83, .57, True), 69, 618)) * .39
    cues["Inhale"] = ((.81 * air + deepen) * env(t, (0, 0), (.16, .43),
                                                (.60, .75), (.76, 1.), (.83, 0)), .59)

    t = seconds(.83)
    root = .65 * throat(t, 92, 48, 1.12)
    layers = .29 * throat(t, 125, 62, .49) + .24 * throat(t, 58, 68, 1.43)
    vocal = level(eq(take(murmurs, 6.14, .83, .51), 139, 1510), .20)
    shout = (root + layers + vocal) * env(t, (0, 0), (.046, 1), (.21, .94), (.37, .73),
                                            (.59, .31), (.83, 0))
    cues["Shout"] = (shadow(shout, ((.028, .33, 1800), (.081, .15, 860))), .80)

    t = seconds(.37)
    hinge = level(eq(take(glass, .088, .37, .74), 78, 3250))
    crack = noise(t, 671, 3240) * np.exp(-t * 26)
    cues["Bite"] = ((.94 * hinge + .33 * crack) * env(t, (0, 0), (.024, 1), (.12, .41), (.37, 0)), .71)

    t = seconds(.36)
    wet = noise(t, 133, 1400) * (.55 + .45 * np.sin(2 * np.pi * (36 * t - 20 * t*t)))
    lip = level(eq(take(breaths, .46, .36, 1.8), 626, 4070))
    cues["Spit"] = ((.72 * wet + .35 * lip + .25 * throat(t, 86, 47)) *
                    env(t, (0, 0), (.029, 1), (.095, .80), (.20, .17), (.36, 0)), .65)

    t = seconds(.63)
    hit = .66 * level(eq(take(glass, .095, .63, .67), 42, 1540))
    hit += .30 * level(eq(take(knock, 0, .63, .65), 72, 1790))
    hit += .48 * np.sin(2 * np.pi * (62 * t - 32 * t*t)) * np.exp(-t * 13)
    hit *= env(t, (0, 0), (.019, 1), (.146, .91), (.39, .23), (.63, 0))
    cues["Slam"] = (shadow(hit, ((.055, .27, 1310), (.132, .19, 540))), .77)

    t = seconds(.36)
    grunt = throat(t, 74, 39, .91)
    echo = level(eq(take(murmurs, 5.27, .36, .86, True), 191, 974))
    cues["Hurt"] = ((.81 * grunt + .19 * echo) * env(t, (0, 0), (.037, .9), (.081, 1),
                                                     (.21, .33), (.36, 0)), .54)

    t = seconds(1.15)
    fracture = np.zeros_like(t)
    mix_at(fracture, level(eq(take(glass, .04, .52, .97), 315, 3300)), .54, .29)
    mix_at(fracture, level(eq(take(ceramics, 3.24, .60, .74), 270, 2910)), .09, .28)
    strain = throat(t, 47, 86, 1.35) + .28 * throat(t, 132, 89)
    strain *= env(t, (0, 0), (.25, .48), (.46, .75), (.56, .35), (.72, 1.), (1.15, 0))
    cues["Phase"] = (shadow(strain + fracture, ((.073, .19, 940),)), .72)

    t = seconds(1.84)
    air = level(eq(take(breaths, 8.71, 1.84, .89, True), 90, 1320))
    gate = env(t, (0, 0), (.25, .94), (.39, .59), (.46, .16), (.56, .37),
               (.69, .10), (.99, .28), (1.15, .12), (1.84, 0))
    falling = (.31 * throat(t, 73, 32, 1.31) + .34 * air) * gate
    mix_at(falling, level(eq(take(glass, .10, .53, .68), 52, 1700)), 1.19, .45)
    mix_at(falling, level(eq(take(knock, 0, .36, .88), 110, 2690)), 1.32, .20)
    cues["Death"] = (shadow(falling, ((.09, .15, 838),)), .69)

    for name, (samples, peak) in cues.items():
        actual = write(name, samples, peak)
        print(f"{name:<8s} {len(samples) / RATE:5.2f}s {20 * np.log10(actual):6.1f} dBFS")


if __name__ == "__main__":
    main()
