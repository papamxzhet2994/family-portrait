"""Reproducible scene-only Foley. No music, speech synthesis, or downloaded inputs."""

from pathlib import Path
import math
import uuid
import wave

import numpy as np
from scipy import signal

from render_intro_sound import band, delay, gain, place, sine, struck, time

RATE = 24_000
AUDIO = Path(__file__).resolve().parents[2] / "Assets/_Game/Audio"
ROOT = AUDIO / "Intro/Cinematic Foley"


def read_mono(path):
    with wave.open(str(AUDIO / path), "rb") as wav:
        rate, channel = wav.getframerate(), wav.getnchannels()
        if wav.getsampwidth() != 2:
            raise ValueError(f"{path}: expected PCM16")
        samples = np.frombuffer(wav.readframes(wav.getnframes()), "<i2").reshape(-1, channel)
    g = math.gcd(RATE, rate)
    return signal.resample_poly(samples.astype(np.float64).mean(axis=1)/32768, RATE//g, rate//g)


def filtering(samples, low, high):
    sos = signal.butter(2, [low, high], btype="bandpass", fs=RATE, output="sos")
    return signal.sosfilt(sos, samples)


def pan_room(samples, balance=0., reflection=.14, room_size=1.):
    """Fixed stereo perspective with unequal, damped reflections, no fake surround."""
    left, right = np.sqrt((1 + np.array([-balance, balance])) / 2)
    dark = filtering(samples, 90, 2600)
    far = reflection * delay(dark, .042 * room_size)
    return np.column_stack((left*samples + reflection*delay(dark, .022*room_size) + .58*far,
                            right*samples + reflection*delay(dark, .027*room_size) + .63*far))


def crop(samples, start, duration):
    a, n = round(start * RATE), round(duration * RATE)
    return np.pad(samples[a:a+n], (0, max(0, a+n-len(samples))))


def fade(samples, attack=.006, release=.035):
    t = np.arange(len(samples)) / RATE
    env = np.minimum(1, t / attack) * np.minimum(1, t[::-1] / release)
    return samples * (env if samples.ndim == 1 else env[:, None])


def normalize(samples, peak):
    return samples * peak / max(np.abs(samples).max(), 1.e-8)


def write(name, samples, peak=None):
    if peak is not None:
        samples = normalize(samples, peak)
    samples = fade(samples)
    path = ROOT / (name + ".wav")
    with wave.open(str(path), "wb") as file:
        file.setparams((1 if samples.ndim == 1 else samples.shape[1], 2, RATE, 0, "NONE", "not compressed"))
        if np.abs(samples).max() >= 1:
            raise ValueError(f"{name}: clipped; correct the gain upstream")
        file.writeframes(np.rint(samples * 32767).astype("<i2").tobytes())
    guid = uuid.uuid5(uuid.NAMESPACE_URL, f"family-portrait/intro-cinematic-foley/{name}").hex
    meta = (AUDIO / "Intro/Bedroom knock.wav.meta").read_text()
    meta = meta.replace("0f9a6586b12b4841bbebf7c225018517", guid)
    meta = meta.replace("original synthesized V4 Foley", "Cinematic Foley; see SourceAssets/Audio/README.md")
    meta = "\n".join(line.rstrip() for line in meta.splitlines()) + "\n"
    if len(samples) >= RATE * 8:
        meta = meta.replace("loadType: 0", "loadType: 1").replace("compressionFormat: 0", "compressionFormat: 1")
    path.with_suffix(".wav.meta").write_text(meta, encoding="utf-8")


def fabric(seconds, strength=1.):
    t = time(seconds)
    ripple = .56 + .25*np.square(sine(t, 6.8)) + .15*np.square(sine(t, 16))
    env = gain(t, [(0, 0), (.17*seconds, .66), (.34*seconds, 1),
                   (.47*seconds, .36), (.65*seconds, .67), (seconds, 0)])
    return strength * ripple * env * (.65*band(t, 290, 1550)+.35*band(t, 480, 4150))


def bed():
    t = time(.98)
    creak = .34 * struck(t, (92, 161, 297), 17) * gain(t, [(0,0),(.025,1),(.1,.48),(.98,0)])
    fold = .16 * fabric(.98)
    body = creak + fold
    place(body, .27*struck(time(.31), (82, 214, 434), 26), .24)
    return pan_room(body, -.13, .14, .7)


def chair(source):
    t = time(.82)
    # Weight falls onto two feet at different rates; keep a dry floor sound between.
    two = np.zeros_like(t)
    place(two, crop(source, .03, .44), .028, .87)
    place(two, filtering(crop(source, .09, .27), 160, 1150), .285, .48)
    place(two, .048 * struck(time(.24), (108, 169, 369), 30), .45)
    return pan_room(two, -.2, .18, 1.15)


def breath():
    t = time(1.43)
    air = .49*band(t, 285, 1430)+.36*band(t, 590, 2400)+.15*band(t, 110, 715)
    air = (air+.17*np.tanh(air*3.1)) * gain(t, [(0,0),(.12,.21),(.31,.52),(.47,.88),(.58,.68),
                                               (.66,.31),(.77,.11),(.89,.15),(1.2,.23),(1.43,0)])
    return pan_room(air, -.06, .048, .41)


def grip():
    t = time(.49)
    seam = .36*fabric(.49)
    for at, f, power in ((.09, 1230, .53), (.22, 940, .28), (.26, 1350, .19)):
        c = time(.13)
        place(seam, power * (struck(c, (f, f*1.41, f*1.82), 72)+.28*band(c, 410, 2450)*np.exp(-115*c)), at)
    return pan_room(seam, .16, .075, .58)


def latch(hinge, slam):
    t = time(.76)
    sound = normalize(crop(hinge, .02, .44), .53) * gain(time(.44), [(0,0),(.11,.22),(.44,.8)])
    merged = np.zeros_like(t)
    place(merged, sound, 0, .48)
    place(merged, normalize(filtering(crop(slam, 0, .32), 54, 1580), .53), .32, .78)
    snap = time(.18)
    place(merged, normalize(struck(snap, (155, 695, 1775), 46) + .35*band(snap, 600, 3280)*np.exp(-72*snap), .5), .32, .44)
    return pan_room(merged, .25, .19, 1.05)


def clock():
    t = time(24.4)
    track = np.zeros_like(t)
    for n in range(24):
        sample = time(.13)
        pitch = 1070 if n%2 else 780
        dry = .68*struck(sample, (pitch, 1370, 2630), 52)+.32*band(sample, 750, 3550)*np.exp(-103*sample)
        place(track, dry, n+.34 if n%2 else n+.35, .9 if n%2 else 1)
    return pan_room(track, -.44, .23, 1.2)


def alternated_steps():
    for index in range(1,5):
        original = read_mono(f"Stage02/Step{index}.wav")
        candidates = np.flatnonzero(np.abs(original) >= np.abs(original).max() * .11)
        # Keep a heel onset 5ms into the media, so cut timestamps are actual contacts.
        hit = max(0, int(candidates[0]) - round(.005 * RATE))
        shoe = crop(original, hit/RATE, .19)
        shoe = filtering(shoe, 68+index*2, 3600-index*140)
        sole = .14*fabric(.19)
        yield pan_room(normalize(shoe, .62)+sole, -.14 if index%2 else .12, .13, 1.3)


def hallway():
    t = time(8.7)
    rumble = .30*band(t, 45, 154) + .08*band(t, 110, 480)
    tv = read_mono("Ambience/Distant television.wav")
    distant = np.zeros_like(t)
    for index, at in enumerate((.0, 1.43, 3.11, 4.95, 6.65)):
        tv_chunk = filtering(crop(tv, (.4*index)%(len(tv)/RATE), 1.8), 90, 430-index*34)
        place(distant, fade(normalize(tv_chunk, .65), attack=.42, release=.48), at, .65**index)
    hall_depth = gain(t, [(0,.72),(.55,1),(3.8,.59),(5.5,.36),(7.7,.15),(8.7,0)])
    a = pan_room(distant * hall_depth, -.63, .22, 1.5)
    b = pan_room(rumble * hall_depth, .13, .13, 1.5)
    return a*.69+b


def bedroom_air():
    t = time(30.1)
    air = .28*band(t, 55, 190)+.061*band(t, 198, 1120)+.016*band(t, 650, 1910)
    window = 0.54+0.46*gain(t, [(0,.2),(1.1,.61),(8.3,.77),(14.6,.59),(20.5,1),(30.1,.27)])
    sealed = gain(t, [(0,0),(.44,.28),(.87,.86),(2.1,1),(5.52,.40),(6.48,.24),(11.3,.39),
                     (13.5,.69),(19.6,.48),(21.7,.27),(22.7,.71),(26.5,.47),(29.2,.27),(30.1,0)])
    return pan_room(air * window * sealed, .47, .12, .6)


def render():
    ROOT.mkdir(parents=True, exist_ok=True)
    chair_source = read_mono("SFX/Chair dragged back.wav")
    hinge = read_mono("SFX/Dry door hinge.wav")
    slam = read_mono("Stage02/DoorClose.wav")
    old_ceramics = read_mono("Intro/Clock ceramics and fabric.wav")
    # These are editable single events adapted from the original kitchen stem.
    write("Cup on saucer", pan_room(crop(old_ceramics, 12.134, .50), .21, .17, 1.12), .22)
    write("Cutlery ceased", pan_room(crop(old_ceramics, 21.49, .50), -.36, .12, .91), .17)
    write("Dinner chair", chair(chair_source), .31)
    write("Dining sleeve", pan_room(fabric(.58), -.26, .12, 1.15), .12)
    write("Held breath", breath(), .13)
    write("Mattress and fabric", bed(), .22)
    write("Headphones grip", grip(), .24)
    write("Dry latch and close", latch(hinge, slam), .29)
    write("Table clock", clock(), .085)
    write("Dining behind the wall", hallway(), .098)
    write("Closed bedroom air", bedroom_air(), .062)
    for index, sample in enumerate(alternated_steps(), 1):
        write(f"Wood heel {index}", sample, .26)

    guid = uuid.uuid5(uuid.NAMESPACE_URL, "family-portrait/intro-cinematic-foley").hex
    ROOT.with_suffix(".meta").write_text(f"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\n"
                                        "DefaultImporter:\n  externalObjects: {}\n  userData:\n"
                                        "  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8")


if __name__ == "__main__":
    render()
