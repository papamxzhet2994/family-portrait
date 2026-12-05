#!/usr/bin/env python3
"""Mix short action cues from the prepared V2 pack and the original Stage02 cues.

python mix_actions.py /path/to/pack/V2 /path/to/original/Stage02 /path/to/worktree
Keep the original Stage02 filenames + Unity meta GUIDs when overwriting waves.
"""
import argparse
from pathlib import Path
import uuid

import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 32000
ACTION_NAMESPACE = "https://family-portrait.local/stage02/action-audio/v1/"
NEW_CUES = ("Adam Hurt", "Room Clear", "UI Confirm")
NEW_META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 32000
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: {spatial}
  userData: Family Portrait Action Audio
  assetBundleName: ''
  assetBundleVariant: ''
"""


def wav(folder, stem):
    rate, pcm = wavfile.read(folder / (stem + ".wav"))
    assert pcm.dtype == np.int16 and rate == RATE, (stem, pcm.dtype, rate)
    y = pcm.astype(np.float64)/32768.
    return y if y.ndim == 1 else y.mean(axis=1)


def db(dbfs):
    return 10**(dbfs/20)


def eq(y, low, high):
    filt = signal.butter(2, (low, high), btype="bandpass", fs=RATE, output="sos")
    return signal.sosfilt(filt, y)


def scaled(y, peak=1.):
    return y * peak/max(np.max(np.abs(y)), 1.e-9)


def crop(y, seconds, fade=.04):
    samples = int(seconds*RATE)
    z = np.zeros(samples)
    size = min(samples,len(y))
    z[:size] = y[:size]
    tail = min(round(fade*RATE), samples)
    z[-tail:] *= np.linspace(1.,0.,tail)
    z[:round(.002*RATE)] *= np.linspace(0.,1.,round(.002*RATE))
    return z


def onset(y, keep=.009):
    i = np.flatnonzero(np.abs(y) > np.max(np.abs(y))*.042)
    return y[max(0, i[0]-round(keep*RATE)):] if len(i) else y


def write(folder, stem, y, target, fade=.023):
    y = crop(y,len(y)/RATE,fade)
    pcm = np.int16(np.rint(scaled(y,db(target))*32767))
    wavfile.write(folder/(stem+".wav"), RATE, pcm)


def mix(v2, old, target):
    base = v2 / "02_Stage02_Replacement"; extra = v2 / "03_Extra_Cues"
    stage = target / "Assets/_Game/Audio/Stage02"
    ui = target / "Assets/_Game/Audio/SFX"
    for over,n in [(False,4),(True,3)]:
        for i in range(1,n+1):
            name=("Overload" if over else "Scream")+str(i)
            span=.227 if over else .187
            # Keep the actual breath/formant texture larger than the guitar layer,
            # with a rougher string edge reserved for the broken mic.
            mixed = scaled(crop(eq(wav(base,name),90,3600),span))*(.67 if over else .46)
            mixed += scaled(crop(eq(wav(old,name),110,3800),span))*(.65 if over else .81)
            mixed = np.tanh(mixed*(1.36 if over else 1.12))
            write(stage,name,mixed,-6.8 if over else -8.8)

    for i in range(1,5):
        name=f"Step{i}"; y=onset(eq(wav(base,name),74,4380),.006)
        write(stage,name,crop(y,.237,.071),-9.4-.45*(i%3),.038)

    # Target impact is fast and dry, while Adam takes a short chestier thud.
    hit = crop(onset(eq(wav(base,"Hit"),95,5300)),.183,.055)
    write(stage,"Hit",hit,-9.6)
    hurt = .56*scaled(crop(eq(wav(base,"Hit"),62,730),.24))
    hurt += .43*scaled(crop(eq(wav(old,"Hit"),105,3900),.24))
    write(stage,"Adam Hurt",np.tanh(hurt*1.35),-6.7)

    for name,length,peak,lo,hi in (
        ("DoorOpen",.43,-8.4,78,6200),("DoorClose",.57,-7.2,68,5800),
        ("Break",.39,-8.4,105,6200),("EnemyDeath",.37,-8.6,81,4340),
        ("WhisperAttack",.22,-9.6,120,5280),("WatcherAttack",.22,-9.7,140,5720),
        ("ToyAttack",.31,-8.8,88,6200),("WhisperTell",.37,-10.7,140,5300),
        ("WatcherTell",.41,-11.6,200,6100),("ToyTell",.40,-11.8,135,6400),
        ("Pickup",.82,-8.7,100,5900),("Death",1.24,-8.9,82,5600),
    ):
        y = onset(eq(wav(base,name),lo,hi))
        if name in ("WatcherTell","ToyTell"):
            # Preserve the old warning identity under a subdued piano detail.
            z = crop(onset(eq(wav(old,name),lo,hi)),length)
            y = .59*scaled(crop(y,length)) + .44*scaled(z)
        write(stage,name,crop(y,length,.065),peak)

    write(ui,"Menu contact",crop(onset(eq(wav(extra,"UI_Focus"),185,5900),.005),.142,.054),-12.5)
    write(stage,"UI Confirm",crop(onset(eq(wav(extra,"UI_Confirm"),175,5300)),.265,.08),-11.8)
    write(stage,"Room Clear",crop(onset(eq(wav(extra,"Room_Clear"),120,5540)),.74,.12),-11.4)

    for stem in NEW_CUES:
        p = stage/(stem+".wav.meta")
        if not p.exists():
            p.write_text(NEW_META_TEMPLATE.format(guid=uuid.uuid5(uuid.NAMESPACE_URL,ACTION_NAMESPACE+stem).hex,
                                                   spatial=int(stem=="Adam Hurt")))


if __name__ == "__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("v2", type=Path)
    parser.add_argument("original_stage02", type=Path)
    parser.add_argument("target", type=Path)
    args=parser.parse_args()
    mix(args.v2,args.original_stage02,args.target)
