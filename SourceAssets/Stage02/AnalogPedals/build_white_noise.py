"""Small analog-radio click and filtered hiss; entirely synthesized."""
from math import exp, pi, sin
from pathlib import Path
from random import Random
import struct
import wave

ROOT = Path(__file__).resolve().parents[3]
RATE = 24000
DESTINATION = ROOT / "Assets/_Game/Resources/ChildhoodWhiteNoiseBurst.wav"

rng = Random(188)
previous = band = 0.0
frames = bytearray()
for i in range(round(RATE * .232)):
    t = i / RATE
    noise = rng.uniform(-1, 1)
    band = .70 * band + .30 * (noise - .78 * previous)
    previous = noise
    attack = min(1., t * 170.)
    tail = min(1., (.232-t)*18.)
    clicks = .13 * sin(2*pi*(630*t+210*t*t))*exp(-58*t)
    value = attack * tail * (.56 * band * exp(-15*t) + clicks)
    frames.extend(struct.pack("<h", round(value * 32767)))
with wave.open(str(DESTINATION), "wb") as file:
    file.setparams((1,2,RATE,0,"NONE","not compressed"))
    file.writeframes(frames)
