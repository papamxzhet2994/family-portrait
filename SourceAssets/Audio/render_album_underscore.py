"""Render the two original Family Album underscore cues. Requires PyAV.
Usage: python render_album_underscore.py OUTPUT_DIRECTORY
The notes, virtual soft piano, reflections and mix below are original; no samples.
"""
import array
from functools import lru_cache
import math
from pathlib import Path
import random
import sys

import av

RATE = 32000
TAU = math.tau


@lru_cache(maxsize=60)
def piano(midi):
    """Three soft, slightly out-of-tune strings with decaying upper partials."""
    hz = 440 * 2 ** ((midi - 69) / 12)
    length = max(3.4, 5.3 - (midi - 45) * .042)
    body = math.exp(-1 / (RATE * (2 if midi < 56 else 1.65)))
    third = math.exp(-1 / (RATE * .62))
    upper = math.exp(-1 / (RATE * .27))
    amp = a = b = 1.
    angular = TAU * hz / RATE
    rng = random.Random(705 + midi)
    noise = 0.
    note = array.array("f")
    for j in range(round(length * RATE)):
        ph = j * angular
        noise += .076 * (rng.uniform(-1, 1) - noise)
        strike = .06 * noise * math.exp(-j / (RATE * .041))
        tone = amp * (.62 * math.sin(ph) + .23 * math.sin(ph * 1.00124)
                      + .15 * math.sin(ph * .99888))
        tone += a * (.25 * math.sin(ph * 2.0008) + .12 * math.sin(ph * 3.004))
        tone += b * (.095 * math.sin(ph * 4.009) + .055 * math.sin(ph * 5.021))
        fade = min(1., j / (RATE * .018), (length * RATE - j) / (RATE * .44))
        note.append((tone + strike) * fade)
        amp *= body
        a *= third
        b *= upper
    return note


# Each entry is (roomy bass, inner piano voicing). One cell is 6 seconds.
CHORDS = (
    (38, (53, 57, 64)), (34, (53, 57, 60)), (43, (50, 58, 62)),
    (33, (55, 62, 64)), (38, (52, 57, 65)), (41, (53, 57, 62)),
    (34, (53, 58, 64)), (36, (55, 60, 64)),
)
# The photograph motif is F–E–A. Space is part of the arrangement.
PHRASES = (
    ((1.85, 65, .23), (3.15, 64, .19)),
    ((.70, 57, .20), (3.55, 60, .12)),
    ((2.65, 62, .18),),
    ((.95, 64, .17), (3.85, 57, .15)),
    ((1.25, 65, .23), (4.75, 64, .16)),
    ((2.25, 69, .16),),
    ((.91, 67, .15), (3.51, 65, .13)),
    ((1.63, 64, .17),),
)


def render(out, name, seconds, notes):
    frames = round(seconds * RATE)
    left = array.array("f", [0.]) * frames
    right = array.array("f", [0.]) * frames
    for at, pitch, velocity, pan in notes:
        note = piano(pitch)
        # Close sound plus quiet short reflections, without audible repeating echoes.
        for bus, direct, taps in ((left, velocity * (.78-pan*.35), ((.041,.16),(.087,.10),(.148,.065))),
                                   (right,velocity * (.78+pan*.35), ((.056,.15),(.103,.10),(.186,.062)))):
            for delay, gain in ((0., 1.), *taps):
                start = round((at + delay) * RATE)
                amount = direct * gain
                for j in range(min(len(note), frames-start)):
                    bus[start+j] += note[j] * amount

    peak = max(max(map(abs, left)), max(map(abs, right)))
    gain = min(.60 / peak, 1.8)
    with av.open(str(out / (name + ".mp3")), "w") as file:
        stream = file.add_stream("libmp3lame", rate=RATE)
        stream.layout = "stereo"
        stream.bit_rate = 112000
        resampler = av.AudioResampler(format="s16p", layout="stereo", rate=RATE)
        for start in range(0, frames, 1152):
            end = min(start + 1152, frames)
            values = array.array("h")
            for j in range(start, end):
                g = gain * 32767 * min(1., j / (RATE * .4), (frames-1-j) / (RATE * 1.5))
                values.extend((round(left[j]*g), round(right[j]*g)))
            frame = av.AudioFrame(format="s16", layout="stereo", samples=end-start)
            frame.sample_rate = RATE
            frame.planes[0].update(values.tobytes())
            for f in resampler.resample(frame):
                for packet in stream.encode(f):
                    file.mux(packet)
        for packet in stream.encode():
            file.mux(packet)
    rms = math.sqrt(sum(x*x+y*y for x,y in zip(left,right))/(2*frames)) * gain
    print(name, seconds, "seconds", round(20*math.log10(rms),1), "dBFS RMS")


def dinner():
    rng = random.Random(1612)
    order = [0,1,2,3,4,5,6,3, 4,1,7,3,0,2,6,3, 0,1,2,5,6,7,2,3,
             4,1,2,3,0,5,6,3, 4,1,2,0]
    for i, index in enumerate(order):
        at = .14 + 5.90 * i
        bass, chord = CHORDS[index]
        quiet = .72 if 7 <= i <= 16 else .90 if i >= 27 else 1.
        yield at, bass, .255*quiet, -.14
        for j, pitch in enumerate(chord):
            yield at + .24 + .13*j + rng.uniform(-.045,.045), pitch, (.17-j*.022)*quiet, .07*j-.10
        if i not in (7,11,15,20,24,29,33,35):
            for delay, pitch, gain in PHRASES[index]:
                yield at+delay+rng.uniform(-.06,.06), pitch, gain*quiet, .13


def corridor():
    return (
        (.13,38,.22,-.16),(.36,53,.13,-.09),(.60,57,.16,.03),(.79,64,.10,.05),
        (2.03,65,.19,.15),(3.48,64,.16,.14),(4.92,57,.19,.03),
        (6.14,34,.18,-.12),(6.62,53,.12,-.07),(6.93,57,.12,.02),(7.20,60,.13,.06),
        (9.30,64,.14,.12),(10.61,65,.16,.14),
        (11.43,43,.18,-.15),(11.91,58,.12,-.05),(12.41,62,.13,.07),
        (14.84,64,.16,.12),(16.21,57,.17,.08),(16.82,38,.18,-.16),(17.20,52,.12,-.10),
        (17.40,57,.14,.01),(17.72,64,.15,.08),
    )


if __name__ == "__main__":
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    render(out, "Light over the table", 214., dinner())
    render(out, "After the mirror", 21., corridor())
