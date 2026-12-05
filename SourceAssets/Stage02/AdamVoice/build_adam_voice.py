#!/usr/bin/env python3
"""Build seven nonverbal vocal strikes, from the project's actor and licensed real breaths."""
import argparse
import hashlib
from pathlib import Path
import subprocess

import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 32000
ROOT = Path(__file__).resolve().parents[3]
VOICE = ROOT / "Assets/_Game/Audio/Intro/VoiceV4/door.scream.wav"
OUTPUT = ROOT / "Assets/_Game/Audio/Stage02"
BAGGO_SHA = "5de2cc59ee06f1be607c96ecd8958bfc399fb42a09aba38adbe17887d77587fa"
VOICE_SHA = "2c3b6e47b8c4b8dcb675bdd2e6626a0bd471a6c83f1633d2cd7016af7e0611f1"

# Clip fragments contain vowels, not the surrounding consonants or a word.
# Mix-in from 718967 is automated separately, largely unvoiced and quieter.
# (name, actor-in, actor-out, Baggo-in, Baggo-out, speed-start, speed-end,
#  voice shift, breath shift, breath strength, total length)
TAKES = (
    ("Scream1", .179,.296, 11.073,11.233, 1.05,.94, .012,.002, .32,.215),
    ("Scream2", .174,.302,  6.637, 6.829, .99,.87, .006,.000, .35,.228),
    ("Scream3", .651,.795, 20.842,21.054, .90,.99, .010,.001, .36,.226),
    ("Scream4", .188,.300, 19.677,19.847, 1.03,.86, .005,.002, .34,.213),
    ("Overload1", .174,.307, 13.384,13.650, .89,.74, .005,.001, .42,.272),
    ("Overload2", .626,.795, 23.290,23.530, .88,.83, .007,.003, .42,.292),
    ("Overload3", .179,.307,  4.671, 4.967, .91,.68, .005,.002, .43,.282),
)


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def decode(path):
    pcm = subprocess.check_output(
        ["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(RATE),
         "-f", "s16le", "-"])
    return np.frombuffer(pcm, dtype="<i2").astype(np.float64) / 32768.


def cuts(y, a, b):
    return y[round(a*RATE):round(b*RATE)].copy()


def band(x, lo, hi):
    return signal.sosfiltfilt(signal.butter(2, (lo, hi), btype="bandpass", fs=RATE, output="sos"), x)


def slow_phrase(cut, first, last):
    avg = .5*(first+last)
    n = round(len(cut)/avg)
    u = np.linspace(0, 1, n)
    index = (first*u+.5*(last-first)*u*u)/avg * (len(cut)-1)
    return np.interp(index, np.arange(len(cut)), cut)


def shaped(y, attack, release):
    m = y.copy()
    a, r = (max(2, min(len(y), round(s*RATE))) for s in (attack, release))
    m[:a] *= .5-.5*np.cos(np.linspace(0,np.pi,a))
    m[-r:] *= .5+.5*np.cos(np.linspace(0,np.pi,r))
    return m


def normalize(y):
    # The recording has irregular voiced peaks. RMS matching keeps the quiet breath texture distinct.
    return y / max(1e-8, np.sqrt(np.mean(y*y)))


def place(dst, y, start, gain):
    n = round(start*RATE)
    y = y[:max(0,len(dst)-n)]
    dst[n:n+len(y)] += gain*y


def take(actor, breath, row):
    name, a,b, c,d, start, end, va, ea, mix, span = row
    hot = name.startswith("Overload")
    # Keep warm chest/body, reduce the high hiss of portions of the source recording.
    voice = band(slow_phrase(cuts(actor,a,b),start,end), 103 if hot else 119, 4200 if hot else 4770)
    voice = shaped(normalize(voice), .016 if hot else .012, .048 if hot else .039)
    air = band(cuts(breath,c,d), 370 if hot else 560, 5530 if hot else 6100)
    air = shaped(normalize(air), .011, .062 if hot else .046)
    if hot:
        # Distort Adam's throat dynamically, rather than adding an instrument/shot layer.
        # The short low-mid slap is filtered Adam samples only.
        pressure = np.sin(np.linspace(.19,np.pi*.95,len(voice)))**1.25
        voice = np.tanh((.79+1.02*pressure)*voice)*.89 + .27*voice
    else:
        voice = np.tanh(voice*.62)*1.17
    x = np.zeros(round(RATE*span))
    place(x, voice, va, 1.0)
    place(x, air, ea, mix)
    if hot:
        place(x, band(voice,170,2300), va+.026, .14)
    x = shaped(band(x,85,5650), .006, .047 if hot else .032)
    peak = 10**((-6.8 if hot else -8.8)/20)
    x *= peak/max(1e-8,np.max(np.abs(x)))
    return np.rint(x * 32767).astype("<i2")


def metrics(y):
    x=y.astype(float)/32768.
    assert y[-1] == 0 and y[0] == 0
    peak=max(abs(x))
    rms=np.sqrt(np.mean(x*x))
    onset=np.flatnonzero(abs(x)>.012)[0]/RATE
    last=np.flatnonzero(abs(x)>.012)[-1]/RATE
    # The final 16 ms must fall away, not leave a rectangular click.
    t=np.sqrt(np.mean(x[-512:]**2))
    assert onset < .038 and t < rms*.29 and last < len(y)/RATE-.003
    return (len(y)/RATE,20*np.log10(peak),20*np.log10(rms),onset,last)


def verify(output):
    hashes=set()
    for name,*_ in TAKES:
        f=output/(name+".wav")
        rate,y=wavfile.read(f)
        assert rate==RATE and y.dtype==np.dtype("int16") and y.ndim==1
        length,peak,rms,onset,last=metrics(y)
        hot=name.startswith("Overload")
        assert (.260 < length < .300 if hot else .2 < length < .24)
        assert abs(peak-(-6.8 if hot else -8.8)) < .01
        assert -32 < rms < -12
        h=digest(f); assert h not in hashes
        hashes.add(h)
        print(f"{name}: {length*1000:.0f} ms; {peak:.1f} dBFS peak; {rms:.1f} dBFS RMS; "
              f"voice begins {onset*1000:.1f} ms, threshold end {last*1000:.0f} ms")


if __name__ == "__main__":
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("breaths", type=Path, nargs="?", help="CC0 BaggoNotes Freesound 718967 public HQ mp3")
    ap.add_argument("--out", type=Path, default=OUTPUT)
    ap.add_argument("--check-only", action="store_true")
    args=ap.parse_args()
    if not args.check_only:
        if args.breaths is None:
            ap.error("pass the BaggoNotes HQ mp3 or use --check-only")
        assert digest(args.breaths)==BAGGO_SHA, "Unexpected Freesound asset"
        assert digest(VOICE)==VOICE_SHA, "Unexpected original Adam take"
        actor=decode(VOICE); breaths=decode(args.breaths)
        args.out.mkdir(parents=True,exist_ok=True)
        for row in TAKES:
            wavfile.write(args.out/(row[0]+".wav"),RATE,take(actor,breaths,row))
    verify(args.out)
