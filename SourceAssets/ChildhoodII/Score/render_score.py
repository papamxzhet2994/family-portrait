#!/usr/bin/env python3
"""Render the two original CHILDHOOD II loops: NumPy and FFmpeg/libvorbis."""
from pathlib import Path
import math
import subprocess
import tempfile
import wave

import numpy as np

RATE = 44100
BPM = 84
BARS = 12
BEAT = 60 / BPM
N = round(RATE * BEAT * 4 * BARS)
DURATION = N / RATE
DEST = Path(__file__).resolve().parents[3] / "Assets/_Game/Floors/ChildhoodII/Score/Resources/ChildhoodIIScore"
RNG = np.random.default_rng(20261208)
phase = np.arange(N, dtype=np.float64) / N
TAU = 2 * math.pi

def hz(note):
    return 440 * 2 ** ((note - 69) / 12)

def periodic(freq, offset=0):
    return TAU * (round(freq * DURATION) * phase + offset)

def stereo_unit(x, panning):
    pan = (panning + 1) * (math.pi / 4)
    return x[:, None] * np.array([math.cos(pan), math.sin(pan)])

def add_hit(dest, time, hit, gain=1):
    index = (round(time * RATE) + np.arange(len(hit))) % N
    dest[index] += hit * gain

def bell(note, seconds, hardness):
    time = np.arange(round(seconds * RATE)) / RATE
    pitch = hz(note)
    envelope = (1 - np.exp(-110 * time)) * (0.5 + 0.5 * np.cos(math.pi * time / seconds)) ** 2
    partials = zip(
        (1.0, 1.997, 3.013, 4.586, 6.319),
        (1, .32, .15, .12 * hardness, .09 * hardness),
        (2.1, 3.3, 5.2, 7.1, 8.3),
    )
    return sum(weight * np.sin(TAU * pitch * ratio * time + .19 * ratio)
               * np.exp(-decay * time) for ratio, weight, decay in partials) * envelope

def comb_room(x, amount):
    # Circular repeats retain the tails of notes that straddle the loop seam.
    for delay, gain, swap in ((.079, .85, True), (.143, .66, False), (.307, .48, True),
                              (.527, .35, False), (.911, .21, True)):
        x = x + amount * gain * np.roll(x[:, ::-1] if swap else x, round(delay * RATE), axis=0)
    return x

def cold_floor():
    out = np.zeros((N, 2))
    changes = ((38, 45), (34, 41), (42, 48), (35, 42))
    for chord, shift in zip(changes, (0.5, 3.5, 6.5, 9.5)):
        position = (phase * BARS - shift + BARS / 2) % BARS - BARS / 2
        weight = np.exp(-(position / 2.4) ** 4)
        for i, note in enumerate(chord):
            pan = ((i - .5) * .64)
            for cents, scale, drift in ((-7, 1., 1), (6, .68, 3)):
                freq = hz(note - 12) * 2 ** (cents / 1200)
                bow = periodic(freq, RNG.uniform()) + .17 * np.sin(TAU * (drift * phase + shift))
                organ = np.sin(bow) * .52 + np.sin(2 * bow + .18) * .25 + np.sin(3 * bow - .2) * .07
                tremolo = .84 + .16 * np.sin(TAU * ((3 + i) * phase + .2 * shift))
                out += stereo_unit(organ * weight * tremolo, pan + .002 * cents) * .086 * scale
    # Uneven repeated motif: a piano in the apartment below, with the final reply missing.
    phrase = ((0, 1.0, 62), (0, 2.5, 65), (1, 0.5, 61), (2, 3.5, 57),
              (3, 2, 58), (4, .75, 65), (5, 3, 60), (6, 1.5, 66),
              (6, 3, 62), (7, 2.25, 60), (8, .5, 59), (9, 2.5, 62), (11, 2, 58))
    motifs = np.zeros_like(out)
    for i, (bar, beat, key) in enumerate(phrase):
        struck = bell(key, 2.9, .42)
        add_hit(motifs, (bar * 4 + beat) * BEAT, stereo_unit(struck, .18 * (-1 if i % 2 else 1)), .07)
    out += comb_room(motifs, .36)
    # Continuous lamp hum, low in mix, no samples from external sources.
    shimmer = sum(np.sin(periodic(f, RNG.uniform())) * (0.7 + .30 * np.sin(TAU * ((i % 5 + 1) * phase + .2)))
                  for i, f in enumerate((188.42, 219.7, 244.91, 329.8, 413.72))) / 5
    out += stereo_unit(shimmer, -.2) * .014
    return out

def low_thud(seconds, pitch):
    time = np.arange(round(seconds * RATE)) / RATE
    env = (1 - np.exp(-185 * time)) * np.exp(-7 * time) * np.sin(math.pi * time / seconds) ** .25
    sweep = TAU * (pitch * time + 8.5 * (1 - np.exp(-time * 9)))
    return np.sin(sweep) * env

def pressure():
    out = np.zeros((N, 2))
    for bar in range(BARS):
        key = (38, 34, 42, 35)[bar // 3]
        groove = (0, 1.75, 3.375) if bar % 3 != 2 else (0, 1.25, 2.5, 3.5)
        for i, beat in enumerate(groove):
            add_hit(out, (bar * 4 + beat) * BEAT, stereo_unit(low_thud(.46, hz(key - 12)), 0),
                    .21 if i == 0 else .13)
        for j, beat in enumerate((.75, 2.25, 3.75)):
            scrape = bell(45 + bar % 3 + j * 7, .54, .9)
            add_hit(out, (bar * 4 + beat) * BEAT,
                    stereo_unit(scrape, .48 * (-1 if j == 1 else 1)), .07 + j * .011)
    detune = np.array([0, .011, -.013, .020, -.023])
    for i, bend in enumerate(detune):
        layer = np.sin(periodic(hz((38, 45, 50, 54, 57)[i]) * (1 + bend), RNG.uniform()))
        trem = (.5 + .5 * np.sin(TAU * (24 * phase + i * .128))) ** 2
        out += stereo_unit(layer * trem, bend * 16) * .024
    return np.tanh(comb_room(out, .18) * 1.3)

def write_clip(name, x, amplitude, scratch):
    x = x - x.mean(axis=0)
    x *= amplitude / np.max(np.abs(x))
    pcm = np.round(x * 32767).astype("<i2")
    path = scratch / f"{name}.wav"
    with wave.open(str(path), "wb") as w:
        w.setparams((2, 2, RATE, N, "NONE", "not compressed"))
        w.writeframes(pcm.tobytes())
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(path), "-map_metadata", "-1",
                    "-c:a", "libvorbis", "-q:a", "5", str(DEST / f"{name}.ogg")], check=True)

if __name__ == "__main__":
    DEST.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as d:
        scratch = Path(d)
        write_clip("ColdApartment", cold_floor(), .49, scratch)
        write_clip("Pressure", pressure(), .43, scratch)
    print(f"{N} frames, {DURATION:.6f}s stereo at {RATE} Hz, {BPM} bpm")
