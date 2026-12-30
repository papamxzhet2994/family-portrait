"""Render CHILDHOOD II toy enemy Foley from existing credited CC0 recordings."""
from pathlib import Path
import sys
import uuid

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "ChildhoodI"))
import render_minor_foley as shared

L = shared.layer
C, P, W, K, S = shared.CLOTH, shared.PAGE, shared.WOOD, shared.KEY, shared.SHUTTER
# The length and internal rhythm follow each creature's actual gesture.
shared.SCORES = {
    "ButtonEye": {
        "spawn": (.29,.28,[L(P,0,.26,.54,.12,1.3,210,3100),L(K,.027,.11,.44,.03,1.49,350,3800,snap=True)]),
        "tell": (.36,.41,[L("twigs2",0,.125,.79,0,1.18,190,2900,snap=True),L(K,.135,.17,.55,.18,.88,246,3200)]),
        "attack": (.27,.55,[L("twigs4",0,.15,.86,0,1.14,155,3700,snap=True),L(W,.085,.14,.49,0,1.08,113,1930,snap=True)]),
        "hurt": (.21,.45,[L(K,0,.15,.81,.024,1.2,170,2900,snap=True),L(P,.027,.16,.41,.13,1.65,310,3990)]),
        "death": (.45,.51,[L("twigs3",0,.34,.86,0,.72,151,3720,snap=True),L(K,.114,.21,.51,.08,1.42,185,3340,snap=True),L(C,.21,.23,.43,.04,1.34,163,2060)]),
    },
    "JackSpring": {
        "spawn": (.27,.28,[L("clockwork1",0,.24,.68,.34,1.23,186,2250),L(W,.058,.13,.43,0,.79,86,1270,snap=True)]),
        "tell": (.48,.44,[L("ratchet2",0,.32,.67,.15,.67,150,2900,.004,.085,glide=.42),L("twigs4",.281,.14,.72,0,.69,103,2380,snap=True)]),
        "attack": (.39,.60,[L("clockwork1",0,.29,.69,.78,1.34,140,3130,.002,.095,glide=-.62),L("twigs1",0,.16,.67,0,1.11,150,3300,snap=True),L(W,.235,.13,.70,0,.62,69,1660,snap=True)]),
        "hurt": (.24,.45,[L(W,0,.17,.81,0,.89,82,1500,snap=True),L("ratchet1",.019,.15,.48,.23,1.2,290,2900)]),
        "death": (.54,.53,[L("clockwork1",0,.48,.81,.76,.59,115,2560,.003,.13,glide=-.13),L("twigs4",.048,.18,.55,0,.65,140,2800,snap=True),L(W,.285,.18,.57,0,.66,76,1430,snap=True)]),
    },
    "TinSkate": {
        "spawn": (.31,.28,[L(K,0,.22,.46,.085,.94,197,2600),L("ratchet1",.02,.29,.74,.18,.71,135,2380)]),
        "tell": (.44,.43,[L("ratchet1",0,.40,.91,.26,.62,137,2820,.005,.052,glide=.45),L("twigs2",.284,.13,.44,0,1.04,160,2620,snap=True)]),
        "attack": (.35,.57,[L("ratchet2",0,.31,.89,.34,1.3,200,3900,.003,.087,glide=-.34),L(W,.051,.23,.56,0,.68,70,1330,snap=True),L(K,.224,.11,.36,.19,.95,182,2420)]),
        "hurt": (.26,.45,[L(K,0,.21,.69,.09,.69,195,2530,snap=True),L(W,0,.12,.58,0,.83,90,1350,snap=True)]),
        "death": (.53,.53,[L("ratchet1",0,.47,.86,.08,.91,125,2870,.003,.124,glide=-.36),L(W,.026,.24,.71,0,.69,72,1600,snap=True),L(K,.26,.20,.49,.09,.62,171,2420)]),
    },
    "Viewfinder": {
        "spawn": (.23,.26,[L(S,0,.18,.76,.01,.79,167,2900,snap=True),L(P,.035,.16,.44,.04,1.24,200,3200)]),
        "tell": (.42,.42,[L(P,0,.28,.59,.19,.72,174,2250),L(S,.058,.14,.66,.05,.79,175,2700,snap=True),L(K,.255,.135,.52,.09,1.22,244,3130)]),
        "attack": (.28,.55,[L(S,0,.215,1,0,1.03,165,3100,snap=True),L("twigs4",.035,.16,.56,0,1.31,208,3550,snap=True),L(W,.132,.11,.29,0,.93,90,1200,snap=True)]),
        "hurt": (.17,.43,[L(S,0,.129,.73,.01,1.44,254,3800,snap=True),L(P,.018,.137,.45,.04,1.4,265,2800)]),
        "death": (.46,.50,[L(S,0,.19,.79,.02,.71,136,2600,snap=True),L("twigs3",.078,.26,.59,.02,.92,155,4100,snap=True),L(P,.22,.23,.43,.20,.85,185,2650)]),
    },
    "SeamDoll": {
        "spawn": (.32,.26,[L(C,0,.29,.83,.03,.77,166,2690),L(P,.019,.24,.43,.23,.93,220,2930)]),
        "tell": (.41,.41,[L(C,0,.37,.79,.12,.98,175,2650,.007,.063,glide=.2),L(P,.102,.22,.46,.23,.81,201,3310)]),
        "attack": (.31,.53,[L(C,0,.28,.92,.19,1.31,149,2810,snap=True),L(W,.047,.18,.54,0,.62,83,1530,snap=True)]),
        "hurt": (.23,.43,[L(P,0,.18,.63,.1,1.42,220,3800),L(C,.009,.21,.82,.08,.84,145,2520,snap=True)]),
        "death": (.56,.57,[L(P,0,.34,.73,.04,.94,206,4260),L("twigs4",.029,.22,.65,0,.61,160,3120,snap=True),L(C,.12,.41,.81,.17,.86,135,2670),L(W,.209,.12,.37,0,.73,92,1550,snap=True),L(W,.353,.16,.40,0,.84,96,1640,snap=True)]),
    },
    "PullCord": {
        "spawn": (.30,.26,[L(C,0,.28,.57,.17,.92,180,2400),L("ratchet2",.026,.24,.62,.05,.62,243,3020)]),
        "tell": (.49,.45,[L("ratchet2",0,.43,.82,.26,.63,223,3520,.004,.085,glide=.36),L(C,.073,.29,.46,.08,1.24,182,2660)]),
        "attack": (.32,.55,[L("ratchet1",0,.28,1,.43,1.35,209,4080,.002,.07,glide=-.34),L(C,.012,.22,.56,.11,1.71,183,2900,snap=True),L("twigs2",.165,.12,.48,0,1.35,190,3630,snap=True)]),
        "hurt": (.21,.43,[L("twigs2",0,.14,.67,0,1.09,213,3060,snap=True),L("ratchet1",.017,.18,.73,.53,1.26,220,2890)]),
        "death": (.50,.52,[L("ratchet2",0,.37,.78,.28,.89,170,2810,.003,.095,glide=-.35),L(C,.023,.32,.58,.10,.95,147,2230),L(W,.284,.15,.58,0,.70,75,1420,snap=True)]),
    },
}

if __name__ == "__main__":
    shared.DEST = Path("Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Foley")
    shared.DEST.mkdir(parents=True, exist_ok=True)
    shared.main()
    template = Path("Assets/_Game/Floors/ChildhoodI/MinorEnemies/Sound/Mite-Attack.wav.meta")
    importer = "\n".join(line.rstrip() for line in template.read_text().splitlines()[2:]) + "\n"
    namespace = uuid.UUID("775fc517-bedd-46d8-a650-e79071ae46b7")
    for creature, scores in shared.SCORES.items():
        for cue in scores:
            wav = shared.DEST / f"{creature}-{cue}.wav"
            guid = uuid.uuid5(namespace, wav.as_posix()).hex
            wav.with_suffix(".wav.meta").write_text(f"fileFormatVersion: 2\nguid: {guid}\n{importer}")
    meta = shared.DEST.with_suffix(".meta")
    meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid5(namespace, shared.DEST.as_posix()).hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")
