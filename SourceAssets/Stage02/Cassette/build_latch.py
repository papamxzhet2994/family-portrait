"""Original 365 ms cassette play switch + motor pickup cue, no samples."""
from math import exp, pi, sin
from pathlib import Path
from random import Random
import struct
import wave

ROOT = Path(__file__).resolve().parents[3]
RATE = 24000
rng = Random(1979)
frames = bytearray()
previous = 0.0
for i in range(round(RATE * .365)):
    t = i / RATE
    noise = rng.uniform(-1, 1)
    rasp = noise - previous
    previous = noise
    value = 0.0
    for start, gain, pitch in ((.016, .39, 610), (.056, .20, 1285), (.114, .14, 310)):
        age = t - start
        if age >= 0:
            value += gain * (sin(2 * pi * pitch * age) + .22 * rasp) * min(1, age * 1200) * exp(-87 * age)
    spin = t - .109
    if spin >= 0:
        motor = sin(2 * pi * (85 * spin + 98 * spin * spin))
        env = min(1, spin * 32, (.365 - t) * 15) * exp(-5 * spin)
        value += (.19 * motor + .018 * rasp) * env
    frames.extend(struct.pack("<h", round(value * 32767)))
with wave.open(str(ROOT / "Assets/_Game/Resources/ChildhoodCassetteLatch.wav"), "wb") as target:
    target.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
    target.writeframes(frames)
