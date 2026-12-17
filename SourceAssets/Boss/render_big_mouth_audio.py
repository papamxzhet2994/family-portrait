"""Render the Big Mouth sound bank from album Foley, vowel fragments and procedural sources.

Run with Python and NumPy (Blender 5.2 bundled Python is sufficient).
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
    template = re.sub(r"^  userData: .*", "  userData: Album Foley and synthesis, SourceAssets/Boss", template, flags=re.M)
    metadata(output, "AudioImporter:" + template)
    return max(abs(samples))


def vowel_grains(t, pitch):
    # Isolated vowel tails. No phrases, pitch extraction or cloned speech.
    rate, voice = sound("Intro/VoiceV4/table.plans.wav")
    result = np.zeros_like(t)
    span = seconds(.175)
    for k, start in enumerate(range(0, len(t), len(span)//2)):
        pos = (.611, 3.602, .185, .67, 1.37)[k % 5]
        ratio = np.clip(pitch[start]/108, .43, .96)
        offsets = (pos + span * ratio) * rate
        if k % 2:
            offsets = offsets[::-1]
        grain = level(np.interp(offsets, np.arange(len(voice)), voice))
        mix_at(result, grain * np.hanning(len(span)), start/RATE)
    return level(eq(result, 87, 3900))


def throat(duration, contour, open_mouth=1.):
    """Irregular glottal pulses through a throat and two moving oral resonances."""
    t = seconds(duration)
    x = t / duration
    pitch = np.interp(x, np.linspace(0, 1, len(contour)), contour)
    pitch *= 1 + .29 * noise(t, 3, 42) + .042 * np.sin(33*t)
    phase = np.cumsum(pitch) / RATE
    opening = (.5 - .5*np.cos(2*np.pi*phase))**5
    turbulent = noise(t, 76, 5500)
    source = opening * (.87 + .36*np.sin(np.pi*phase) + .65*turbulent)
    source += .12 * turbulent + .28 * noise(t, 38, 390)
    freq = np.fft.rfftfreq(len(t), 1/RATE)
    def vowel(f1, f2, f3):
        curve = sum(g / (1 + ((freq - f)/w)**2) for f,w,g in (
            (105, 61, .8), (f1, 84, 1), (f2, 119, .72), (f3, 245, .39), (2980, 500, .13)))
        return np.fft.irfft(np.fft.rfft(source) * curve, len(t))
    gape = np.sin(np.pi*x**.62)**.7 * open_mouth
    body = vowel(248, 526, 1540)*(1-gape) + vowel(564, 993, 1950)*gape
    rough = level(eq(body, 65, 3900))
    air = noise(t, 114, 2840) * (.44 + .65 * opening)
    return level(np.tanh(1.87*(.38*rough + .84*vowel_grains(t, pitch) + .46*air)))


def impact(t, base, decay):
    phase = 2*np.pi*base*(t + .043*(1-np.exp(-84*t)))
    return (np.sin(phase)+.41*noise(t, 56, 410))*np.exp(-decay*t)


def spray(t, count, weight=1.):
    """Liquid pops with rising resonances, interspersed with brittle cracks."""
    out = np.zeros_like(t)
    for i in range(count):
        at = RNG.uniform(0, 1)**1.55 * t[-1]
        f = RNG.uniform(210, 1460) * weight
        u = seconds(RNG.uniform(.015, .068))
        tone = np.sin(2*np.pi*f*u*(1+u*RNG.uniform(4, 17)))
        texture = noise(u, f*.74, f*4)
        pulse = (.63*tone + .85*texture) * (1-np.exp(-1700*u)) * np.exp(-5*u/u[-1])
        mix_at(out, pulse, at, RNG.uniform(.23, 1) * (1 - at/t[-1])**.63)
    return level(out)


def snap(t, count):
    out = np.zeros_like(t)
    for i in range(count):
        u = seconds(.105)
        f = RNG.uniform(520, 1580)
        ring = sum(np.sin(2*np.pi*f*k*u) for k in (1, 1.67, 2.71))
        tooth = (noise(u, 1100, 8600) + .16*ring) * np.exp(-u*RNG.uniform(46, 135))
        mix_at(out, tooth, .009 + RNG.random()**1.7 * (t[-1]-.02), RNG.uniform(.36, 1.))
    return level(out)


def room(samples):
    wet = samples.copy()
    for delay, gain, band in ((.021,.18,3450),(.047,.14,2200),(.081,.10,1850),(.128,.065,1300)):
        mix_at(wet, eq(samples, 92, band), delay, gain)
    return np.tanh(wet*1.65)


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    sources = {}
    def foley(name, duration, ratio=1., at=0., low=60, high=5600, reverse=False):
        if name not in sources:
            sources[name] = sound(f"Intro/Album/{name}.wav")
        return level(eq(take(sources[name], at, duration, ratio, reverse), low, high))

    def cue(name, samples, peak):
        actual = write(name, room(samples), peak)
        print(f"{name:<12s} {len(samples) / RATE:5.2f}s {20 * np.log10(actual):6.1f} dBFS")

    t = seconds(1.34)
    air = foley("Catch of breath", 1.34, .68)
    cue("Breath", (.63*air + .32*throat(1.34,[46,57,51,38],.32) + .18*spray(t,22,.55))
        * env(t,(0,0),(.17,.92),(.49,.54),(.61,.14),(.76,.75),(1.34,0)), .55)

    t = seconds(.71)
    scrape = foley("Wood and springs", .71, .76, .12, 340)
    cue("Grind", (.51*scrape + .53*snap(t,39) + .24*throat(.71,[42,64,76],.2))
        * env(t,(0,.24),(.08,1),(.26,.26),(.42,1),(.67,0)), .65)

    voice = sound("Intro/VoiceV4/table.plans.wav")
    cry = sound("Intro/VoiceV4/door.scream.wav")
    t = seconds(1.05)
    laugh = np.zeros_like(t)
    for i,(at,d,p) in enumerate(((.01,.31,112),(.28,.22,104),(.482,.17,82),(.64,.36,73))):
        u = seconds(d)
        syllable = .38*throat(d, [p*.72,p,p*.67,p*.49]) + .47*foley("Catch of breath",d,.95,.1)
        syllable += level(take(voice, .598 + .019*i, d, 1.06 - i*.092))
        mix_at(laugh, syllable * env(u,(0,0),(.024,1),(d*.42,.77),(d,0)), at, 1-.105*i)
    cue("Laugh",laugh,.77)

    t = seconds(.85)
    air = foley("Catch of breath",.85,.73,.02,126,4400,True)
    cue("Inhale", (air + .24*throat(.85,[44,47,83,102],.55)+.35*noise(t,525,2300))
        * env(t,(0,0),(.22,.37),(.73,1),(.84,0)),.72)
    t = seconds(.84)
    yell = .39*throat(.84,[81,124,111,85,91,54,39]) + .36*throat(.84,[47,72,59,48,36])
    yell += level(take(cry,.449,.84,.42)) + .61*level(take(cry,.446,.84,.302))
    cue("Shout", (yell+.23*noise(t,940,4700))*env(t,(0,.1),(.032,1),(.23,.89),(.54,.42),(.84,0)), .86)

    t = seconds(.42)
    cue("Bite", .54*impact(t,83,21)+.59*snap(t,14)+.54*spray(t,26,.76)
        + .61*foley("Palm on veneer",.42,.64)*np.exp(-t*9),.80)
    t = seconds(.34)
    cue("MilkTeeth", .42*impact(t,146,34)+.75*snap(t,13)
        + .55*foley("Crystal lip",.34,.66)*np.exp(-t*18),.83)

    t = seconds(.38)
    cue("Spit", (.62*spray(t,55,.73) + .44*foley("Water into glass",.38,1.31,.48)
        + .43*noise(t,220,2100))*env(t,(0,.2),(.034,1),(.12,.67),(.38,0))
        + .36*impact(t,135,18), .78)

    t = seconds(.68)
    cue("Slam", .75*impact(t,55,10) + .54*foley("Shelf debris",.68,.64,.12)
        + .42*foley("Parquet 2",.68,.58) + .22*snap(t,34), .86)

    t = seconds(1.36)
    bell = sum(np.sin(2*np.pi*f*t)*np.exp(-t*decay)*gain for f,decay,gain in (
        (169,3,.27),(349,4,.21),(486,3,.16),(723,5,.13),(1046,7,.16),(1507,8,.11)))
    crest = .36*snap(t,75)+.26*foley("Shelf debris",1.36,.71,.12)
    cue("Knell",bell+.6*impact(t,64,9)+crest+.35*throat(1.36,[91,54,41])*np.exp(-3*t),.86)

    for name,p in (("Hurt",88),("HurtLow",62),("HurtHigh",116)):
        t = seconds(.31)
        cue(name, (throat(.31,[p*.75,p,p*.66,37],.65)+.39*spray(t,16,.75))
            * env(t,(0,.15),(.028,1),(.09,.6),(.30,0)),.60)

    t = seconds(1.22)
    strain = throat(1.22,[43,68,92,55,112,59,36])*env(t,(0,.1),(.23,.7),(.48,.21),(.64,1),(1.22,0))
    mix_at(strain,snap(seconds(.46),21),.48,.61)
    mix_at(strain,impact(seconds(.61),57,10),.49,.71)
    cue("Phase",strain,.82)

    # The cry chokes off just before the separate, frame-triggered rupture.
    t = seconds(.87)
    choke = .49*throat(.87,[74,103,87,53,92,136,157]) + .46*spray(t,65,.56)
    choke += level(take(cry,.446,.87,.413,True))
    cue("Death",choke*env(t,(0,.14),(.063,.94),(.31,.44),(.42,.12),(.72,1),(.84,0)),.77)

    t = seconds(1.51)
    blast = 1.12*impact(t,48,8) + .73*noise(t,55,670)*np.exp(-t*6.8)
    blast += 1.02*spray(t,310,.53)+.36*snap(t,40)*np.exp(-t*4)
    blast += .5*foley("Water into glass",1.51,.64,.57)*np.exp(-t*2.7)
    for at in (.39,.55,.72,.81,.97,1.22):
        u = seconds(.25)
        mix_at(blast,.68*spray(u,37,.78)+.35*impact(u,RNG.uniform(77,139),22)+.22*snap(u,4),
               at,.62*(1.55-at))
    cue("Burst",blast,.92)


if __name__ == "__main__":
    main()
