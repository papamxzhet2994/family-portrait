"""Small original diegetic cues for the Childhood II memories. No voices or music."""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 16000
OUT = (Path(__file__).resolve().parents[2] /
       "Assets/_Game/Floors/ChildhoodII/Resources/Story/ChildhoodII/Foley")
# id, beat, duration, independent taps (delay, level, resonant Hz, decay, noise)
CUES = (
    ("behind-the-door", 1, .40, ((0, .35, 83, .067, .28), (.10, .09, 61, .060, .11))),
    ("behind-the-door", 4, .26, ((0, .33, 176, .042, .37), (.10, .15, 123, .040, .30))),
    ("her-empty-room", 2, .54, ((0, .13, 135, .12, .75), (.18, .07, 182, .09, .66))),
    ("the-comparison", 1, .45, ((0, .36, 410, .026, .40), (.14, .14, 1045, .097, .84))),
    ("dont-tell-dad", 1, .53, ((0, .21, 760, .128, .95), (.12, .15, 1030, .103, .96))),
    ("the-first-headphones", 1, .26, ((0, .31, 1230, .024, .79), (.07, .23, 695, .017, .72))),
    ("nobody-asked-me", 3, .50, ((0, .18, 380, .12, .94), (.085, .22, 160, .08, .68))),
    ("another-birthday", 2, .33, ((0, .24, 710, .041, .66), (.052, .30, 310, .026, .87))),
    ("stay-a-little-longer", 2, .55, ((0, .20, 362, .049, .48), (.08, .14, 245, .045, .72), (.24, .26, 108, .060, .31))),
    ("childhood-ii-threshold", 1, .57, ((0, .18, 118, .14, .48), (.19, .23, 83, .088, .21))),
    ("after-childhood-ii", 3, .51, ((0, .23, 92, .081, .10), (.10, .068, 67, .10, .16))),
)

def render():
    OUT.mkdir(parents=True, exist_ok=True)
    for i, (name, beat, duration, taps) in enumerate(CUES):
        rng = random.Random(26107 + i)
        filt = 0.0
        data = bytearray()
        for frame in range(int(RATE * duration)):
            t = frame / RATE
            filt += .29 * (rng.uniform(-1, 1) - filt)
            total = 0.0
            for offset, level, pitch, decay, mix in taps:
                age = t - offset
                if age < 0:
                    continue
                env = min(1.0, age / .008) * math.exp(-age / decay)
                reson = .76 * math.sin(math.tau * pitch * age) + .24 * math.sin(math.tau * 1.49 * pitch * age)
                total += level * env * ((1.0 - mix) * reson + mix * filt)
            total *= min(1.0, max(0.0, (duration - t - 1 / RATE) / .046))
            data += struct.pack("<h", round(32767 * max(-1, min(1, total))))
        with wave.open(str(OUT / f"{name}-{beat}.wav"), "wb") as file:
            file.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
            file.writeframes(data)

if __name__ == "__main__":
    render()
