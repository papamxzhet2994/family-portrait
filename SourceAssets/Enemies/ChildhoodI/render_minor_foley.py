"""Build the 24 short creature cues from recorded Foley, no synth oscillator or network.
Run from the Unity checkout root. Source excerpts and credits are in Foley/.
"""
from functools import lru_cache
from math import expm1, pi, tanh, sqrt
from pathlib import Path
import struct
import wave

RATE = 32000
ROOT = Path("Assets/_Game/Audio")
TAKES = Path(__file__).parent / "Foley"
DEST = Path("Assets/_Game/Floors/ChildhoodI/MinorEnemies/Sound")
CLOTH = ROOT / "Intro/Recorded Foley/Cotton sleeve.wav"
PAGE = ROOT / "Intro/Recorded Foley/Album leaf.wav"
WOOD = ROOT / "Intro/Recorded Foley/Knock on wood.wav"
KEY = ROOT / "Intro/Recorded Foley/Key turns in lock.wav"
SHUTTER = ROOT / "Intro/Recorded Foley/Camera shutter.wav"


@lru_cache(maxsize=None)
def read(path):
    with wave.open(str(path), "rb") as w:
        assert w.getsampwidth() == 2, path
        rate, channels, count = w.getframerate(), w.getnchannels(), w.getnframes()
        data = struct.unpack(f"<{count * channels}h", w.readframes(count))
    return max((data[c::channels] for c in range(channels)), key=lambda a: sum(x*x for x in a)), rate


def layer(key, at, length, gain, start=0., speed=1., lo=150., hi=3500., rise=.007, tail=.030, snap=False, glide=0.):
    return key, at, length, gain, start, speed, lo, hi, rise, tail, snap, glide


def grain(spec):
    key, at, length, gain, start, speed, lo, hi, rise, tail, snap, glide = spec
    source, rate = read(TAKES / (key + ".wav") if isinstance(key, str) else key)
    begin = start * rate
    if snap:
        # Keep a few milliseconds of acoustic lead instead of chopping at the transient.
        stop = min(len(source), int(begin + .22 * rate))
        peak = max(range(int(begin), stop), key=lambda i: abs(source[i]))
        begin = max(0, peak - rate * .008)
    ratio = rate / RATE
    high_alpha, low_alpha = (-expm1(-2*pi*f/RATE) for f in (lo, hi))
    base = filtered = 0.
    n = round(length * RATE)
    data = []
    pos = begin
    for i in range(n):
        pos += (speed + glide * i / n) * ratio
        ix = int(pos)
        raw = 0.
        if ix + 1 < len(source):
            frac = pos - ix
            raw = source[ix] + (source[ix+1] - source[ix]) * frac
        base += high_alpha * (raw - base)
        filtered += low_alpha * ((raw - base) - filtered)
        envelope = min(1., i / max(1, rise * RATE), (n-1-i) / max(1, tail * RATE))
        data.append(filtered * envelope)
    peak = max(map(abs, data))
    if peak < 0.1:
        raise ValueError(f"No recorded sound in {spec}")
    return round(at * RATE), [gain * x / peak for x in data]


L = layer
# Distinct gestures, not one sound sped up six times.
SCORES = {
 "Mite": {
  "Spawn": (.28, .34, [L(PAGE,.0,.27,.39,.032,1.43,490,4700), L("twigs1",.055,.15,1.,0,1.12,450,4600,snap=True)]),
  "Move": (.17, .27, [L("twigs4",.0,.085,1.,0,1.42,470,3800,snap=True),L("twigs2",.052,.085,.55,0,1.66,580,4200,snap=True)]),
  "Tell": (.215, .61, [L("twigs2",0,.080,.78,0,1.39,390,4200,snap=True),L("twigs4",.088,.095,1,0,1.23,320,4600,snap=True),L(PAGE,.009,.19,.28,.05,1.3,630,3950)]),
  "Attack": (.20, .66, [L("twigs1",0,.14,1,0,.92,210,4200,snap=True),L(WOOD,.011,.13,.43,0,1.46,180,2700,snap=True)]),
  "Hurt": (.19, .49, [L("twigs2",0,.14,1,0,.84,210,3100,snap=True),L(CLOTH,.008,.15,.28,.21,1.45,390,2700)]),
  "Death": (.42, .62, [L("twigs3",0,.31,1,0,.91,160,4800,snap=True),L("twigs1",.071,.20,.64,0,.76,160,3400,snap=True),L(PAGE,.105,.28,.27,.09,.83,350,3800)])},
 "Fly": {
  "Spawn": (.31, .31, [L("fly1",0,.31,1,.28,1.08,180,3150,.021,.10,glide=-.13)]),
  "Move": (.22, .29, [L("fly1",0,.22,1,.46,1.12,210,2850,.036,.082,glide=-.12)]),
  "Tell": (.28, .56, [L("fly1",0,.27,1,.17,.89,240,3850,.014,.032,glide=.29),L(PAGE,.03,.20,.24,.055,1.25,560,3550)]),
  "Attack": (.32, .62, [L("fly1",0,.30,1,.20,1.25,140,3650,.009,.105,glide=-.4),L(CLOTH,.005,.14,.29,.275,1.75,290,3000)]),
  "Hurt": (.21, .46, [L("fly1",0,.18,.77,.48,.94,170,2900,.004,.09,glide=-.32),L("twigs4",.011,.11,.44,0,1.29,280,3000,snap=True)]),
  "Death": (.40, .56, [L("fly1",0,.34,1,.27,.93,145,2500,.009,.155,glide=-.47),L("twigs2",.127,.14,.39,0,1.01,250,3050,snap=True),L(CLOTH,.135,.25,.23,.54,1.,370,2700)])},
 "Dustling": {
  "Spawn": (.38, .32, [L(CLOTH,0,.32,1,.08,.82,200,2600,.025,.11),L(PAGE,.055,.25,.37,.036,.83,420,2900)]),
  "Move": (.26, .19, [L(CLOTH,0,.26,1,.28,.81,230,2600,.03,.095),L(PAGE,.018,.20,.27,.045,.97,420,3100)]),
  "Tell": (.20, .55, [L(PAGE,0,.20,1,.073,1.44,320,2950,.014,.036),L(CLOTH,.064,.125,.53,.285,.87,210,2400,.013,.044)]),
  "Attack": (.26, .49, [L(WOOD,0,.15,.82,0,.75,92,1150,snap=True),L(CLOTH,.002,.25,.92,.16,1.26,190,2900,.013,.083)]),
  "Hurt": (.24, .45, [L(PAGE,0,.22,1,.096,1.17,260,2950),L(WOOD,.016,.11,.41,0,.72,90,1200,snap=True)]),
  "Death": (.52, .48, [L(CLOTH,0,.51,1,.21,.76,150,2750,.014,.23),L(PAGE,.014,.35,.42,.041,.72,320,3000,.02,.15),L(WOOD,.095,.16,.51,0,.69,70,1020,snap=True)])},
 "WindUp": {
  "Spawn": (.33, .39, [L(KEY,0,.23,1,.02,.91,190,3200),L(WOOD,.091,.18,.49,0,1.1,100,1700,snap=True)]),
  "Move": (.19, .29, [L("clockwork1",0,.19,1,.62,.86,250,2600,.012,.055),L(WOOD,.014,.10,.24,0,1.43,130,2200,snap=True)]),
  "Tell": (.49, .62, [L("ratchet2",0,.41,1,.11,1.2,170,4050,.008,.069,glide=.14),L(KEY,.001,.12,.43,0,1.08,220,2750,.004,.039,snap=True),L(KEY,.259,.195,.43,.01,.98,220,2600,.006,.040),L(SHUTTER,.398,.086,.40,0,.7,280,3150,snap=True)]),
  "Attack": (.42, .64, [L("clockwork1",0,.39,1,.22,1.27,165,3050,.008,.138,glide=-.12),L(SHUTTER,0,.13,.54,0,.91,190,2550,snap=True),L(WOOD,.132,.16,.31,0,1.19,110,2100,snap=True)]),
  "Hurt": (.24, .49, [L(KEY,0,.22,.85,.015,1.04,160,3250),L(WOOD,0,.15,1,0,.91,95,2150,snap=True)]),
  "Death": (.51, .64, [L("ratchet1",0,.32,.7,.14,.83,200,3250,.007,.13,glide=-.24),L(WOOD,0,.22,1,0,.69,89,2190,snap=True),L(KEY,.192,.28,.53,.02,.72,170,2550,.009,.095)])},
}


def main():
    for creature, scores in SCORES.items():
        for cue, (length, ceiling, parts) in scores.items():
            mix = [0.] * round(length * RATE)
            for spec in parts:
                at, data = grain(spec)
                for i, x in enumerate(data[:len(mix)-at], at):
                    mix[i] += x
            mix = [tanh(x * 1.24) * min(1., i/64, (len(mix)-1-i)/192) for i, x in enumerate(mix)]
            peak = max(map(abs, mix))
            pcm = [round(x / peak * ceiling * 32767) for x in mix]
            assert min(pcm) >= -32767 and max(pcm) <= 32767 and pcm[0] == pcm[-1] == 0
            onset = next(i/RATE for i, x in enumerate(pcm) if abs(x) > ceiling * .06 * 32767)
            rms = sqrt(sum((x / 32767)**2 for x in pcm) / len(pcm))
            assert onset < .075 and .008 < rms < .34, (creature, cue, onset, rms)
            with wave.open(str(DEST / f"{creature}-{cue}.wav"), "wb") as target:
                target.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
                target.writeframes(struct.pack(f"<{len(pcm)}h", *pcm))
            print(f"{creature:8} {cue:6}: {length:.3f}s | start {onset*1000:4.1f} ms | peak {ceiling:.2f} | rms {rms:.2f}")


if __name__ == "__main__":
    main()
