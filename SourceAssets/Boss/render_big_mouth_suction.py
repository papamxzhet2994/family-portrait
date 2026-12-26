"""Render the original non-musical Big Mouth suction sound.

Uses the project's existing album Foley (Catch of breath, Turning paper,
Knit friction and Shelf debris) plus band-limited turbulence. No melody,
voice phrases or external recording. NumPy only; deterministic clip and metadata.
Default sources are project assets; --source-dir supports an isolated worktree.
"""

import argparse
import hashlib
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
RATE = 32_000
DURATION = 3.05
DEST = ROOT / "Assets/_Game/Audio/Boss/Resources"


def load(path):
    with wave.open(str(path), "rb") as stream:
        assert stream.getsampwidth() == 2, path
        rate = stream.getframerate()
        samples = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2")
        samples = samples.astype(float).reshape(-1, stream.getnchannels()).mean(axis=1) / 32768
    return rate, samples


def eq(samples, low, high):
    f = np.fft.rfftfreq(len(samples), 1 / RATE)
    curve = (1 - np.exp(-(f / low)**3)) * np.exp(-(f / high)**4)
    return np.fft.irfft(np.fft.rfft(samples) * curve, len(samples))


def rms(samples):
    return np.sqrt(np.mean(samples**2))


def unit(samples):
    # RMS scaling preserves the original Foley's transient-to-bed relationship.
    return samples / max(rms(samples), 1e-8)


def env(t, points):
    return np.interp(t, [p[0] for p in points], [p[1] for p in points])


def slice_foley(source, start, duration, ratio, reverse=False):
    rate, samples = source
    positions = np.arange(round(duration * RATE)) * ratio / RATE
    if reverse:
        positions = positions[::-1]
    return np.interp(rate * (start + positions), np.arange(len(samples)), samples, left=0, right=0)


def add(dest, source, at, level=1):
    i = round(at * RATE)
    length = max(0, min(len(source), len(dest) - i))
    dest[i:i + length] += source[:length] * level


def render(sources):
    rng = np.random.default_rng(116732)
    t = np.arange(round(RATE * DURATION)) / RATE
    breath = np.zeros_like(t)
    # Irregular overlapping inhaled grains. Real texture rather than a pitched note.
    for i, at in enumerate((0.05, .37, .82, 1.10, 1.47, 1.83, 2.19, 2.47, 2.68)):
        dur = float(rng.uniform(.47, .77))
        grain = slice_foley(sources["Catch of breath"], float(rng.uniform(.03, .36)),
                           dur, float(rng.uniform(.53, .88)), reverse=i % 3 == 1)
        grain = unit(eq(grain, 125, 3900)) * np.hanning(len(grain))
        add(breath, grain, at, rng.uniform(.72, 1.0))
    breath = unit(breath)

    # A low-mouth resonance and rough air, both broadband and slowly varying.
    turbulence = rng.standard_normal(len(t))
    low = unit(eq(turbulence, 89, 310))
    mid = unit(eq(turbulence, 270, 1250))
    upper = unit(eq(turbulence, 940, 3800))
    flow = unit(.33 * low + .36 * mid + .13 * upper)
    intensity = env(t, [(0, 0), (.19, .13), (.61, .26), (.95, .53), (1.20, .84),
                        (1.56, 1.00), (2.14, 1.0), (2.41, .83), (2.73, .45), (3.05, 0)])
    mod = np.clip(1 + .15 * unit(eq(rng.standard_normal(len(t)), 1.7, 18)), .63, 1.32)
    aperture = env(t, [(0, .28), (.8, .70), (1.25, 1), (2.35, .9), (2.88, .3), (3.05, 0)])
    air = intensity * mod * (.090 * breath + .047 * flow + .018 * upper * aperture)

    # Detached notebook pages: crackles initially from the floor, then an irregular
    # crowd of soft fluttering edges near the mouth. The real paper transient is kept.
    paper = np.zeros_like(t)
    for at in (.19, .43, .76, .96, 1.10, 1.24, 1.36, 1.54, 1.70, 1.87,
               1.96, 2.06, 2.25, 2.38, 2.51, 2.63, 2.73):
        d = float(rng.uniform(.115, .29))
        start = float(rng.uniform(.06, .83))
        gain = float(rng.uniform(.66, 1.0))
        grain = slice_foley(sources["Turning paper"], start, d, float(rng.uniform(.73, 1.16)), reverse=at % .3 > .13)
        # Short swells, not a row of identical percussive ticks.
        grain = unit(eq(grain, 380, 6700)) * np.hanning(len(grain))**.82
        add(paper, grain, at, gain)
    paper = unit(paper) * env(t, [(0, 0), (.30, .30), (.95, .74), (1.4, .82),
                               (2.15, 1), (2.56, .65), (2.91, .02), (3.05, 0)])
    scrape = unit(eq(slice_foley(sources["Shelf debris"], .12, 1.24, .81), 185, 1430))
    texture = np.zeros_like(t)
    add(texture, scrape * np.hanning(len(scrape)), .8, .017)
    strain = unit(eq(slice_foley(sources["Knit friction"], .08, .74, .82), 160, 2800))
    add(texture, strain * np.hanning(len(strain)), 2.22, .023)

    # Choking off air rather than a second large impact or a musical sting.
    choke = unit(eq(slice_foley(sources["Catch of breath"], .19, .38, .72, True), 110, 1850))
    add(texture, choke * np.hanning(len(choke)), 2.64, .053)
    dry = air + .040 * paper + texture
    wet = dry.copy()
    for delay, gain, band in ((.023, .10, 2600), (.051, .067, 1700), (.086, .045, 1200)):
        add(wet, eq(dry, 105, band), delay, gain)
    wet = np.tanh(wet * 2.0) * .5
    fades = np.minimum(np.minimum(t / .018, (t[-1] - t) / .064), 1)
    wet *= fades
    wet *= min(.72 / np.max(np.abs(wet)), .158 / max(rms(wet), 1e-8))
    return wet


def write_meta(path, folder=False):
    guid = hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
    if folder:
        body = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
    else:
        body = """AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 32000
    compressionFormat: 0
    quality: 0.88
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: Original Big Mouth suction from project Album Foley and sound design; SourceAssets/Boss/render_big_mouth_suction.py
  assetBundleName: ''
  assetBundleVariant: ''
"""
    target = Path(str(path) + ".meta")
    if target.exists():
        # Preserve a previously committed Unity GUID on a deterministic re-export.
        for line in target.read_text().splitlines():
            if line.startswith("guid: "):
                guid = line[6:]
                break
    target.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{body}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-dir", type=Path, default=ROOT / "Assets/_Game/Audio/Intro/Album")
    args = parser.parse_args()
    names = ("Catch of breath", "Turning paper", "Knit friction", "Shelf debris")
    samples = render({name: load(args.source_dir / (name + ".wav")) for name in names})
    assert len(samples) == RATE * DURATION and np.isfinite(samples).all()
    assert abs(samples[0]) < 1e-10 and abs(samples[-1]) < 1e-10
    assert max(abs(samples)) <= .721 and rms(samples) <= .159
    DEST.mkdir(parents=True, exist_ok=True)
    path = DEST / "FP_BigMouthSuction.wav"
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(np.rint(samples * 32767).astype("<i2").tobytes())
    write_meta(DEST, True)
    write_meta(path)
    print(f"{path.name}: {DURATION:.2f}s mono PCM16 {RATE} Hz; peak {20*np.log10(max(abs(samples))):.2f} dBFS, RMS {20*np.log10(rms(samples)):.2f} dBFS; SHA256 {hashlib.sha256(path.read_bytes()).hexdigest()}")


if __name__ == "__main__":
    main()
