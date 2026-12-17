"""Render the two mono album foley cues using only Python's standard library."""
from math import sin, exp, pi
from pathlib import Path
from random import Random
from struct import pack
import wave

out = Path(__file__).resolve().parents[3] / "Assets/_Game/Resources/Ink"
rate = 44100
for name, duration in (("Graphite", .098), ("Page", .276)):
    rng = Random(name)
    signal = []
    slow = fast = 0
    for i in range(round(duration * rate)):
        t = i / rate
        x = t / duration
        sample = rng.uniform(-1, 1)
        slow += .036 * (sample - slow)
        fast += (.21 if name == "Page" else .62) * (sample - fast)
        if name == "Page":
            flutter = .7 + .13 * sin(198*t) + .17 * sin(420*t)
            value = (fast - slow) * flutter * (.3 + sin(pi*x)**2)
            value += .35 * sin(2*pi*(182*t - 204*t*t)) * exp(-((x-.65)/.14)**2)
            value += slow * .9 * exp(-((x-.83)/.085)**2)
        else:
            pressure = .72 + .28 * sin(162*t)
            value = (.52 * (fast - slow) + .09 * sin(2*pi*(1570*t+3800*t*t))) * pressure
        signal.append(value * sin(pi*x)**.6)
    with wave.open(str(out / (name+".wav")), "wb") as file:
        file.setparams((1,2,rate,0,"NONE","not compressed"))
        file.writeframes(b"".join(pack("<h", int(v * 24000)) for v in signal))
