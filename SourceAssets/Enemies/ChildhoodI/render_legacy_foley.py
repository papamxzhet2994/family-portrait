"""Recorded Foley for the six legacy Childhood I combatants.

Run from the Unity checkout root. See Foley/Legacy.md for sources.
"""
import re
import struct
import sys
import uuid
import wave
from math import sqrt, tanh
from pathlib import Path

sys.dont_write_bytecode = True
import render_minor_foley as shared

OUT = Path("Assets/_Game/Floors/ChildhoodI/Resources/ChildhoodILegacyFoley")
RECORDED = shared.ROOT / "Intro/Recorded Foley"
L = shared.layer
# Cloth is pitched and band-shaped to suggest a breath; no speech is used.
BREATH = shared.CLOTH
CHAIR = RECORDED / "Chair on floor.wav"
LATCH = RECORDED / "Key seats.wav"
HEEL = shared.ROOT / "Stage02/Step2.wav"
CLOTH, PAGE, KEY, WOOD, SHUTTER = shared.CLOTH, shared.PAGE, shared.KEY, shared.WOOD, shared.SHUTTER


def g(take, at, duration, gain=1., speed=1., low=120, high=4200, start=0., snap=True, tail=.047):
    return L(take, at, duration, gain, start, speed, low, high, .004, tail, snap)


SCORES = {
    # Air and fabric. Two restrained breaths read as inhales rather than dialogue.
    "Whisper": {
        "Spawn": (.37,.37,[g(CLOTH,0,.32,1,.76,190,2990),g(BREATH,.043,.31,.52,.70,288,3600)]),
        "Movement": (.20,.25,[g(CLOTH,0,.19,1,1.08,171,2900,start=.18),g(HEEL,.014,.15,.41,.83,90,1760)]),
        "MovementAlternate": (.23,.23,[g(CLOTH,0,.22,1,.82,160,2620,start=.30),g(HEEL,.021,.12,.33,.79,90,1530)]),
        "Tell": (.61,.64,[g(BREATH,0,.55,1,.68,217,3750,tail=.13),g(PAGE,.33,.25,.35,.93,450,4090)]),
        "Attack": (.40,.64,[g(BREATH,0,.32,1,1.51,210,4480),g(CLOTH,.015,.37,.75,1.51,175,3090),g(HEEL,.115,.18,.55,.69,77,2150)]),
        "Hurt": (.24,.48,[g(BREATH,0,.23,1,1.37,220,3750),g(PAGE,.015,.19,.51,1.29,215,3200)]),
        "HurtAlternate": (.26,.46,[g(CLOTH,0,.23,1,1.31,175,2870),g(BREATH,.025,.21,.56,.99,180,3680)]),
        "Death": (.48,.57,[g(CLOTH,0,.42,1,.69,150,3100,tail=.15),g(HEEL,.135,.19,.61,.65,61,1870),g(BREATH,.06,.37,.44,.84,210,3330,tail=.16)]),
    },
    # Tight iris clicks, two-part aperture lock and a short wet release.
    "Watcher": {
        "Spawn": (.34,.37,[g(SHUTTER,0,.15,1,.79,223,3700),g("oatmeal1",.027,.28,.44,.88,140,1880,start=.35,snap=False)]),
        "Movement": (.18,.23,[g(KEY,0,.14,1,.73,320,2520),g(PAGE,.045,.12,.40,1.3,188,2700)]),
        "Tell": (.73,.62,[g(SHUTTER,0,.19,.81,.76,255,3250),g("ratchet2",.047,.62,.56,.66,330,3740,start=.16,snap=False),g(KEY,.44,.22,.71,1.15,400,3560)]),
        "Attack": (.34,.67,[g(SHUTTER,0,.14,1,1.19,240,4900),g("oatmeal2",.006,.25,.65,1.62,145,3920,start=.57,snap=False),g(PAGE,.07,.22,.35,1.4,330,3320)]),
        "Hurt": (.23,.47,[g(KEY,0,.22,1,1.23,210,3600),g("oatmeal1",.017,.19,.47,1.1,120,1990,start=.39,snap=False)]),
        "Death": (.48,.56,[g(SHUTTER,0,.19,.73,.60,140,3090),g("oatmeal2",.045,.39,1,.73,104,2240,start=.65,snap=False,tail=.13),g(KEY,.17,.26,.38,.68,230,3100)]),
    },
    # Large pull-toy: coarse wheel, spring ratchet, heavy wood strike.
    "Toy": {
        "Spawn": (.39,.40,[g(CHAIR,0,.33,1,.76,75,2800),g("clockwork1",.05,.30,.68,.67,160,3220,start=.22,snap=False)]),
        "Movement": (.25,.29,[g(HEEL,0,.19,1,.67,65,1940),g("clockwork1",.023,.21,.63,.63,152,2490,start=.22,snap=False)]),
        "MovementAlternate": (.25,.26,[g(WOOD,0,.20,1,.63,65,2360),g(CHAIR,.021,.21,.55,.79,110,2110)]),
        "Tell": (.84,.65,[g("ratchet1",0,.66,1,.61,150,2940,start=.10,snap=False),g(CHAIR,.11,.61,.54,.67,87,2420),g(LATCH,.57,.24,.63,.71,130,3320)]),
        "Attack": (.49,.69,[g(CHAIR,0,.35,.78,1.52,110,3190),g(LATCH,.015,.22,.73,.82,105,3850),g(WOOD,.16,.29,1,.52,52,2160)]),
        "Hurt": (.29,.51,[g(WOOD,0,.24,1,.76,85,2990),g(KEY,.035,.23,.70,.74,230,3300)]),
        "Death": (.54,.66,[g(CHAIR,0,.42,.71,.64,94,2910),g(WOOD,.078,.28,1,.55,55,2600),g("twigs3",.159,.34,.68,.66,175,3910)]),
    },
    # Non-metallic, low floor drag; a staggered pair of scratches announces the lunge.
    "Crawler": {
        "Spawn": (.34,.36,[g(PAGE,0,.29,1,.73,220,3540),g(CHAIR,.046,.26,.31,.64,100,1680)]),
        "Movement": (.20,.25,[g("twigs4",0,.13,1,1.21,290,3200),g(CHAIR,.038,.15,.31,1.47,179,2530)]),
        "MovementAlternate": (.21,.25,[g("twigs2",0,.13,1,1.32,230,3480),g(CLOTH,.026,.18,.56,1.14,150,2330)]),
        "Tell": (.46,.58,[g("twigs3",0,.22,1,.90,260,4000),g("twigs1",.19,.25,.87,1.25,242,4000),g(CHAIR,.018,.42,.36,.91,152,2940)]),
        "Strike": (.32,.62,[g(CHAIR,0,.29,.80,1.57,140,3200),g("twigs2",0,.17,1,.91,130,4000),g(WOOD,.12,.19,.47,.77,83,2140)]),
        "Hurt": (.22,.48,[g("twigs1",0,.19,1,.86,140,3320),g(CLOTH,.011,.19,.51,.71,130,2250)]),
        "Death": (.48,.58,[g("twigs3",0,.31,1,.72,155,3950),g(CHAIR,.076,.36,.69,.74,112,2520),g(PAGE,.17,.25,.48,.72,240,3060)]),
    },
    # Rattle like a cracked painted mask, swelling breath and a crisp fan release.
    "Mockery": {
        "Spawn": (.38,.38,[g(KEY,0,.30,.71,.82,315,4700),g(BREATH,.04,.32,1,.68,195,2760)]),
        "Movement": (.19,.23,[g(PAGE,0,.17,1,1.32,220,2720),g(KEY,.03,.13,.43,1.19,340,2700)]),
        "Tell": (.81,.64,[g(BREATH,0,.74,1,.57,200,4010,tail=.12),g(KEY,.045,.31,.66,.82,260,4240),g(SHUTTER,.38,.24,.65,.71,280,4290),g(KEY,.57,.21,.52,1.32,380,4900)]),
        "Strike": (.44,.68,[g(SHUTTER,0,.17,1,1.2,260,4990),g(SHUTTER,.068,.14,.67,1.09,240,4740),g(KEY,.132,.23,.64,1.29,285,4300),g(BREATH,.018,.37,.72,1.28,218,3600)]),
        "Hurt": (.22,.49,[g(KEY,0,.18,1,1.37,250,4160),g("twigs1",.018,.16,.56,1.22,210,3820)]),
        "Death": (.51,.62,[g("twigs3",0,.31,1,.86,155,4590),g(KEY,.092,.29,.75,1.16,270,4400),g(BREATH,.084,.39,.45,.62,135,3340,tail=.15)]),
    },
    # Soft nursery object and blunt uneven footfalls instead of sharp clockwork.
    "Tantrum": {
        "Spawn": (.40,.39,[g(CLOTH,0,.34,1,.72,100,2700),g(HEEL,.061,.24,.65,.60,62,1650)]),
        "Movement": (.25,.28,[g(HEEL,0,.22,1,.51,59,1570),g("oatmeal1",.024,.19,.34,.80,130,1970,start=.43,snap=False)]),
        "Tell": (.60,.61,[g(HEEL,0,.22,.75,.53,69,1780),g(CLOTH,.018,.50,.61,.64,140,3220),g(HEEL,.29,.25,1,.66,67,2110)]),
        "Strike": (.38,.67,[g(HEEL,0,.28,1,.52,54,2110),g(CLOTH,.002,.31,.72,1.09,122,3260),g(WOOD,.052,.25,.64,.59,60,1820)]),
        "Frenzy": (.72,.65,[g(HEEL,0,.20,.63,.62,70,2120),g(HEEL,.171,.20,.78,.70,69,2450),g(WOOD,.296,.24,1,.71,73,2460),g(HEEL,.42,.28,.93,.58,64,2050),g(CLOTH,.018,.66,.61,.83,160,3050,tail=.14)]),
        "Hurt": (.24,.50,[g(CLOTH,0,.23,1,1.30,148,3480),g("oatmeal1",.015,.20,.50,1.17,126,2070,start=.46,snap=False)]),
        "Death": (.51,.60,[g(HEEL,0,.29,1,.51,54,1920),g(CLOTH,.019,.46,.74,.57,100,2970,tail=.14),g(WOOD,.192,.25,.55,.58,53,1910)]),
    },
}


def render(target, duration, ceiling, parts):
    rate = shared.RATE
    mix = [0.] * round(duration * rate)
    for spec in parts:
        at, track = shared.grain(spec)
        for i, x in enumerate(track[:len(mix)-at], at):
            mix[i] += x
    mix = [tanh(x * 1.15) * min(1., i/64, (len(mix)-1-i)/192) for i,x in enumerate(mix)]
    peak = max(map(abs, mix))
    pcm = [round(x / peak * ceiling * 32767) for x in mix]
    assert pcm[0] == pcm[-1] == 0
    rms = sqrt(sum((x/32767)**2 for x in pcm) / len(pcm))
    onset = next(i/rate for i,x in enumerate(pcm) if abs(x) > ceiling * .06 * 32767)
    assert onset < .075 and .008 < rms < .34, (target.name, onset, rms)
    with wave.open(str(target), "wb") as w:
        w.setparams((1,2,rate,len(pcm),"NONE","not compressed"))
        w.writeframes(struct.pack(f"<{len(pcm)}h", *pcm))
    print(f"{target.stem}: {duration:.3f}s | start {onset*1000:4.1f} ms | peak {ceiling:.2f} | rms {rms:.2f}")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    source = (shared.ROOT / "Stage02/WhisperTell.wav.meta").read_text()
    folder_guid = uuid.uuid5(uuid.NAMESPACE_URL, "family-portrait/childhood-i/legacy/foley").hex
    OUT.with_suffix(".meta").write_bytes(
        f"fileFormatVersion: 2\nguid: {folder_guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n".encode())
    for creature, score in SCORES.items():
        for cue, (duration, peak, layers) in score.items():
            cue = "Strike" if cue == "Attack" else cue
            target = OUT / f"{creature}-{cue}.wav"
            new = uuid.uuid5(uuid.NAMESPACE_URL, f"family-portrait/childhood-i/legacy/{target.name}").hex
            meta = re.sub(r"^guid: [a-f0-9]+", f"guid: {new}", source, flags=re.M)
            meta = re.sub(r"^  userData: .*", "  userData: Recorded Childhood I Legacy Foley", meta, flags=re.M)
            target.with_suffix(".wav.meta").write_bytes(meta.encode())
            render(target, duration, peak, layers)


if __name__ == "__main__":
    main()
