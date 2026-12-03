"""Render the FAMILY PORTRAIT intro's original music, atmosphere and Foley.

Run with Python and NumPy, including the Python bundled with Blender.
The Unity Timeline positions and mixes these separate WAV masters.
"""

from pathlib import Path
import wave

import numpy as np


RATE = 24_000
ROOT = Path(__file__).resolve().parents[2] / "Assets/_Game/Audio/Intro"
RNG = np.random.default_rng(6251)


def time(seconds):
    return np.arange(round(seconds * RATE), dtype=np.float64) / RATE


def sine(t, frequency):
    return np.sin(2 * np.pi * frequency * t)


def gain(t, points):
    return np.interp(t, [point[0] for point in points], [point[1] for point in points])


def band(t, low, high):
    """Noise with rolloffs shaped in the frequency domain."""
    spectrum = np.fft.rfft(RNG.standard_normal(len(t)))
    hz = np.fft.rfftfreq(len(t), 1 / RATE)
    window = (1 - np.exp(-(hz / low) ** 2)) * np.exp(-(hz / high) ** 2)
    samples = np.fft.irfft(spectrum * window, len(t))
    return samples / max(samples.std(), 1e-8)


def lowpass(samples, cutoff, order=4):
    hz = np.fft.rfftfreq(len(samples), 1 / RATE)
    response = 1 / np.sqrt(1 + (hz / cutoff) ** (2 * order))
    return np.fft.irfft(np.fft.rfft(samples) * response, len(samples))


def place(destination, samples, seconds, level=1):
    start = round(seconds * RATE)
    count = min(len(destination) - start, len(samples))
    if count > 0:
        destination[start:start + count] += samples[:count] * level


def delay(samples, seconds):
    shifted = np.zeros_like(samples)
    place(shifted, samples, seconds)
    return shifted


def stereo(dry, side):
    return np.column_stack((dry + side, dry - side))


def write(name, samples):
    ROOT.mkdir(parents=True, exist_ok=True)
    channels = samples.shape[1] if samples.ndim == 2 else 1
    scale = np.minimum(np.arange(len(samples)), np.arange(len(samples))[::-1])
    fade = np.minimum(1, scale / (0.008 * RATE))
    if channels == 2:
        fade = fade[:, np.newaxis]
    with wave.open(str(ROOT / (name + ".wav")), "wb") as track:
        track.setparams((channels, 2, RATE, 0, "NONE", "not compressed"))
        track.writeframes((np.clip(samples * fade, -1, 1) * 32767).astype("<i2").tobytes())


def room_tone():
    t = time(90)
    refrigerator = 0.023 * (sine(t, 49.8) + 0.19 * sine(t, 99.6))
    refrigerator *= 0.8 + 0.2 * sine(t, 0.143)
    air = 0.012 * band(t, 37, 220) + 0.003 * band(t, 320, 1600)
    dry = gain(t, [(0, 0.6), (8, 1), (64, 0.83), (78, 0.50), (86, 0.22), (90, 0)])
    write("Apartment electrical room tone", stereo((refrigerator + air) * dry, air * dry * 0.24))


def murmur():
    t = time(89)
    voices = np.zeros_like(t)
    side = np.zeros_like(t)
    for pitch, pan in ((122, -0.57), (154, 0.32), (199, 0.57), (236, -0.24)):
        person = np.zeros_like(t)
        place_at = float(RNG.uniform(0, 1))
        while place_at < t[-1]:
            phrase = time(float(RNG.uniform(0.65, 2.8)))
            syllables = (0.5 + 0.5 * sine(phrase, float(RNG.uniform(3.2, 4.7)))) ** 2.3
            envelope = np.minimum(1, 14 * phrase) * np.minimum(1, 9 * (phrase[-1] - phrase))
            pitch_drift = 0.62 * np.sin(2 * np.pi * 2.8 * phrase)
            phase = 2 * np.pi * pitch * phrase + pitch_drift
            voiced = np.sin(phase) * 0.52 + np.sin(2 * phase) * 0.22 + np.sin(6 * phase) * 0.12
            unvoiced = 0.17 * band(phrase, 590, 1400)
            place(person, envelope * syllables * (voiced + unvoiced), place_at, RNG.uniform(0.025, 0.087))
            place_at += float(RNG.uniform(2.2, 6.4))
        voices += person
        side += person * pan
    baseline = gain(t, [(0, .8), (12, 1), (25, .48), (56, .28), (69, .36), (77, .12), (88.99, 0)])
    write("Table talk beyond the lines", stereo((voices + 0.24 * delay(voices, 0.057)) * baseline, side * baseline))


def struck(t, frequencies, decay):
    return sum(sine(t, hz) * np.exp(-t * decay * (1 + index * 0.40)) / (index + 1)
               for index, hz in enumerate(frequencies))


def contacts():
    t = time(77)
    foley = np.zeros_like(t)
    side = foley.copy()
    for at, sound, strength, pan in (
        (0.62, "tick", 0.60, -.33), (1.62, "tock", .51, -.33),
        (2.62, "tick", .59, -.33), (3.62, "tock", .52, -.33),
        (4.62, "tick", .39, -.33), (7.5, "glass", .67, .30),
        (12.14, "plate", .59, .25), (16.9, "plate", .61, -.32),
        (21.5, "plate", .42, -.14), (37.9, "plate", .62, .31),
        (41.45, "glass", .63, -.32), (44.0, "pour", .68, -.27),
        (46.65, "cloth", .75, .36), (50.2, "cloth", .46, .40),
        (63.8, "chair", .75, -.25), (67.1, "chair", .53, .34),
        (72.5, "cloth", .65, .18), (75.4, "cloth", .41, -.27),
    ):
        if sound in ("tick", "tock"):
            note = time(.15)
            hz = 1011 if sound == "tick" else 880
            sample = 0.15 * struck(note, (hz, 2361, 3700), 52)
            sample += 0.063 * band(note, 1900, 3800) * np.exp(-note * 95)
        elif sound in ("plate", "glass"):
            note = time(0.48)
            hz = 1770 if sound == "glass" else 1420
            decay = 13 if sound == "glass" else 27
            sample = 0.29 * struck(note, (hz, hz * 1.33, hz * 2.64, hz * 4.12), decay)
            sample += 0.07 * band(note, 2700, 6200) * np.exp(-note * 55)
            sample += 0.21 * delay(sample, 0.075)
        elif sound == "pour":
            note = time(1.38)
            envelope = np.maximum(0, np.sin(np.pi * note / note[-1])) ** 1.4
            sample = 0.056 * envelope * band(note, 770, 3600)
            sample += 0.03 * struck(note, (375, 1310), 3) * envelope * sine(note, 24)
        elif sound == "chair":
            note = time(.78)
            envelope = np.maximum(0, np.sin(np.pi * note / note[-1])) ** 1.8
            squeak = np.sin(2 * np.pi * (147 * note - 17 * note ** 2))
            sample = envelope * (0.061 * band(note, 70, 800) + 0.09 * squeak)
        else:
            note = time(.54)
            envelope = np.sin(np.pi * note / note[-1]) ** 2
            sample = 0.045 * envelope * band(note, 700, 2800)
        place(foley, sample, at, strength)
        place(side, sample, at, strength * pan)
    write("Clock ceramics and fabric", stereo(foley + 0.08 * delay(foley, .026), side))


def photograph():
    t = time(11)
    foley = np.zeros_like(t)
    for at, level, pitch in ((1.0, 1.0, 2450), (4.5, 0.8, 1790), (8.5, 0.59, 1260)):
        note = time(.67)
        shutter = np.exp(-note * 98) * (0.15 * band(note, 880, 4250) + 0.21 * sine(note, 146))
        shutter += 0.18 * delay(shutter, .046)
        ring = struck(note, (pitch, pitch * 1.2, 54), 11) * 0.085 * gain(note, [(0, 0), (.04, 1), (.67, 0)])
        place(foley, shutter + ring, at, level)
    write("Shutter and capacitor", foley)


def bedroom_foley():
    t = time(22)
    foley = np.zeros_like(t)
    side = np.zeros_like(t)
    for index, at in enumerate((.34, 1.1, 1.8, 2.54, 3.32, 4.05, 4.87, 5.59,
                                6.48, 7.24, 8.00, 8.81, 9.7, 10.48, 11.90, 12.62)):
        note = time(.35)
        step = 0.11 * np.sin(2 * np.pi * (92 * note - 60 * note ** 2)) * np.exp(-14 * note)
        step += (0.04 * band(note, 560, 2500) + 0.045 * band(note, 160, 670)) * np.exp(-16 * note)
        strength = float(RNG.uniform(.50, 1))
        place(foley, step, at, strength)
        place(side, step, at, (.28 if index % 2 else -.28) * strength)
    note = time(.63)
    latch = 0.11 * struck(note, (67, 145, 355), 18) + 0.06 * band(note, 220, 1800) * np.exp(-30 * note)
    place(foley, latch, 14.4)
    place(side, latch, 14.4, -.21)
    note = time(.45)
    fabric = 0.079 * band(note, 380, 4200) * np.sin(np.pi * note / note[-1]) ** 3
    place(foley, fabric, 18.1)
    write("Corridor footsteps and headphone cable", stereo(foley + 0.22 * delay(foley, .082), side))


def breath():
    t = time(44)
    samples = np.zeros_like(t)
    for at, length, volume in ((.1, 1.2, .050), (4.3, 1.85, .044), (8.35, 2.6, .059),
                               (13.55, 1.2, .055), (33.4, 1.9, .050), (41.2, 2.4, .037)):
        note = time(length)
        air = band(note, 580, 1860) * .79 + band(note, 90, 270) * .21
        envelope = gain(note, [(0, 0), (.16, .46), (.65, 1), (length * .87, .4), (length, 0)])
        place(samples, air * envelope, at, volume)
    write("Held breath and lost words", samples)


def electric_note(midi, seconds, detune, pick):
    t = time(seconds)
    root = 440 * 2 ** ((midi - 69) / 12) * detune
    vibrato = 0.13 * (1 - np.exp(-2 * t)) * sine(t, 4.8)
    phase = 2 * np.pi * root * t + vibrato
    string = np.zeros_like(t)
    for partial in range(1, 18):
        waves = np.sin(partial * phase + 0.0025 * partial ** 2 * t)
        pickup = np.sin(np.pi * partial * pick)
        string += waves * pickup * np.exp(-t * (.83 + partial ** 1.47 * .10)) / partial ** .88
    pick_noise = band(t, 1800, 5000) * (.022 * np.exp(-t * 95))
    envelope = np.minimum(1, t * 215) * gain(t, [(0, 1), (seconds - .05, 1), (seconds, 0)])
    current = np.tanh((string + pick_noise) * 1.9) * envelope
    return lowpass(current, 4350)


def radio():
    t = time(34)
    samples = np.zeros_like(t)
    for bar, chord in enumerate(((48, 55, 64), (45, 52, 60), (53, 60, 67), (43, 50, 62),
                                 (48, 55, 64), (45, 52, 60), (53, 60, 67), (43, 50, 62))):
        for beat, note in enumerate((chord[0], chord[1], chord[2], chord[1], chord[2])):
            place(samples, electric_note(note, 1.81, 1.0, .21), bar * 4 + beat * .73, .045)
    body = lowpass(samples + 0.21 * delay(samples, .16), 1100)
    body -= lowpass(body, 290)
    envelope = gain(t, [(0, .33), (6.2, 1), (11, .65), (26, .49), (34, 0)])
    write("Distant radio tune", (body + band(t, 420, 935) * .004) * envelope)


def pressure():
    t = time(63)
    building = gain(t, [(0, 0), (14, .25), (34, .68), (48, 1), (60, .4), (63, 0)])
    low = .049 * sine(t, 42.6) + .029 * sine(t, 43.03) + .018 * sine(t, 85.87)
    second = .022 * sine(t, 127.9) + .014 * sine(t, 136.08) + .015 * band(t, 51, 185)
    side = .008 * sine(t, 129.37) + .008 * band(t, 124, 324)
    write("Pressure behind the table", stereo((low + second) * building, side * building))


def guitars():
    t = time(32)
    left = np.zeros_like(t)
    right = np.zeros_like(t)
    bass = np.zeros_like(t)
    beats = ((0, 40, 2.7), (.67, 47, 2.35), (1.26, 52, 1.9), (2.51, 55, 1.48),
             (3.83, 54, 1.83), (5.0, 47, 2.77), (6.08, 46, 1.73))
    for part in range(4):
        start = part * 7.75
        for at, midi, duration in beats:
            detune = 1 - max(0, part - 1) * 0.003
            place(left, electric_note(midi, duration, detune, .135), start + at, .23)
            place(right, electric_note(midi, duration, detune * 1.0021, .162), start + at + .022, .21)
        for beat in (0, 3.84, 5.0):
            place(bass, electric_note(28 if beat < 3 else 34, 2.09, 1., .157), start + beat, .12)
    left = 0.82 * left + 0.16 * delay(right, .095) + 0.22 * delay(left, .232)
    right = 0.85 * right + 0.14 * delay(left, .14) + 0.21 * delay(right, .246)
    warp = gain(t, [(0, 0), (9.0, 0), (14.2, .28), (20, .87), (28, 1.), (31.99, .75)])
    broken = np.arange(len(t)) + RATE * warp * (0.029 * sine(t, 0.64) + 0.004 * sine(t, 3.8))
    source = np.arange(len(t))
    left = np.interp(broken, source, left)
    right = np.interp(broken, source, right)
    noise = (.015 * band(t, 135, 480) + .01 * sine(t, 58.2)) * warp
    left = np.tanh(left + bass * .7 + noise)
    right = np.tanh(right + bass * .7 - noise)
    fade = gain(t, [(0, 1), (24, .93), (27, .73), (30.4, .38), (31.99, 0)])
    write("Headphones - four passes of the same memory", np.column_stack((left * fade, right * fade)))


def wrong_room():
    t = time(31)
    pressure = gain(t, [(0, 0), (8, .36), (18, 1), (24.2, .97), (27.7, .14), (31, 0)])
    buzz = .051 * sine(t, 54.41) + .036 * sine(t, 56.15) + .018 * sine(t, 163.8)
    grit = .014 * band(t, 45, 240) + .013 * band(t, 340, 1410) * (0.7 + .30 * sine(t, 1.1))
    write("Room seams and CRT shift", stereo((buzz + grit) * pressure, 0.21 * grit * pressure))


def final_detail():
    t = time(16)
    samples = np.zeros_like(t)
    for at, level in ((.37, .82), (.66, .64)):
        note = time(1.02)
        wood = struck(note, (89, 205, 378), 11)
        knock = (.18 * wood + .043 * band(note, 200, 1250) * np.exp(-23 * note)) * np.exp(-6 * note)
        place(samples, knock + delay(knock, .092) * .22, at, level)
    drone = (.035 * sine(t, 51.72) + .008 * sine(t, 107.75)) * gain(t, [(0, 0), (7.7, .30), (13, 1), (16, .89)])
    write("Door knocks and childhood room tone", samples + drone)


def main():
    room_tone()
    murmur()
    contacts()
    photograph()
    bedroom_foley()
    breath()
    radio()
    pressure()
    guitars()
    wrong_room()
    final_detail()


if __name__ == "__main__":
    main()
