#!/usr/bin/env python3
"""Original short, damped speaker-cone impact with papery rasp and no voice."""
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile

OUT = Path(__file__).resolve().parents[3] / "Assets/_Game/Audio/Stage02/Broken Speaker Burst.wav"
RATE = 32000
t = np.arange(round(.192 * RATE)) / RATE
noise = np.random.default_rng(4038).normal(size=len(t))
rasp = signal.sosfilt(signal.butter(2, (220,1850), fs=RATE, btype="bandpass", output="sos"), noise)
paper = rasp * np.exp(-t * 44) * (.63 + .37 * np.cos(t * 2 * np.pi * 85))
cone = np.sin(2 * np.pi * (123*t + .52 * (1-np.exp(-26*t)))) * np.exp(-t * 28)
rattle = (np.sin(2*np.pi*334*t) + .57*np.sin(2*np.pi*584*t + .17)) * np.exp(-t*48)
edge = np.clip(np.minimum(t/.006, (t[-1]-t)/.036), 0, 1)
y = np.tanh(.51*cone + .43*paper + .29*rattle) * (.5-.5*np.cos(np.pi*edge))
y *= 10**(-12/20) / max(abs(y))
wavfile.write(OUT,RATE,np.rint(y*32767).astype("<i2"))
