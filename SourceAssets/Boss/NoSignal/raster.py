"""Generate the original No Signal scan-pass cue. Python 3 standard library only."""
import math
import random
import struct
import wave
from pathlib import Path

OUT = Path("Assets/_Game/Audio/Boss/NoSignal/Resources/FP_NoSignalRaster.wav")
RATE = 24000
LENGTH = .89
TAU = 2 * math.pi
random_noise = random.Random(57319)
low, phase, sweep, last = 0., 0., 0., 0.
pcm = bytearray()

for i in range(round(RATE * LENGTH)):
    t = i / RATE
    u = t / LENGTH
    phase += (105 - 38 * u) / RATE
    sweep += (312 + 241 * u * u) / RATE
    if i % 4 == 0:
        last = random_noise.uniform(-1, 1)
    low += .24 * (last - low)
    noise = (.36 * low + .15 * (last - low)) * (.56 + .44 * math.sin(TAU * (24 * t + 5 * t * t)) ** 2)
    transformer = .28 * math.sin(TAU * phase + .58 * math.sin(TAU * phase * 7))
    raster = (.12 * math.sin(TAU * sweep) + .065 * math.sin(TAU * sweep * 3)) * math.sin(math.pi * u)
    edge = .22 * math.sin(TAU * 850 * t) * math.exp(-t * 44)
    knock = .19 * math.sin(TAU * (62 * t - 18 * t * t)) * math.exp(-t * 17)
    env = min(1., t / .018) * (1 - u) ** 1.65
    signal = math.tanh((noise + transformer + raster + edge + knock) * 1.32) * env * .79
    pcm.extend(struct.pack("<h", round(32767 * signal)))

with wave.open(str(OUT), "wb") as file:
    file.setnchannels(1)
    file.setsampwidth(2)
    file.setframerate(RATE)
    file.writeframes(pcm)
