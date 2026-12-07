"""Render the original short toy-piano cassette cue; no external samples."""
from array import array
from math import exp, pi, sin
from pathlib import Path
from random import Random
import sys
import wave

RATE = 44100
DURATION = 4.8
SCORE = ((.24, 57, .38), (.24, 45, .19), (.71, 60, .40), (1.14, 64, .37),
         (1.60, 63, .28), (2.12, 57, .33), (2.12, 48, .17), (2.77, 52, .26),
         (3.11, 55, .28), (3.48, 57, .35))


def render():
    signal = [0.] * round(DURATION * RATE)
    for start, note, volume in SCORE:
        begin = round(start * RATE)
        freq = 440 * 2 ** ((note - 69) / 12)
        for i in range(min(round(2.4 * RATE), len(signal) - begin)):
            t = i / RATE
            # A slightly unstable tape transport and the inharmonic ring of toy-piano tines.
            wall_time = start + t
            flutter = .00105 * sin(2 * pi * 1.37 * wall_time) + .00008 * sin(2 * pi * 9.1 * wall_time)
            phase = 2 * pi * freq * (t + flutter)
            note_body = (.78 * sin(phase) * exp(-2.9 * t)
                         + .20 * sin(phase * 2.013) * exp(-5.4 * t)
                         + .12 * sin(phase * 3.14) * exp(-10.2 * t)
                         + .08 * sin(phase * 4.73) * exp(-40 * t))
            signal[begin + i] += volume * min(1., t / .006) * note_body

    rng = Random(54071)
    noise = recorder = 0.
    pcm = array('h')
    echo = round(.097 * RATE)
    for i, held in enumerate(signal):
        t = i / RATE
        noise += (rng.uniform(-1, 1) - noise) * .38
        click = .11 * noise * exp(-18 * t) + .065 * noise * exp(-24 * abs(t - 4.51))
        mixed = held + (.11 * signal[i - echo] if i >= echo else 0.) + .009 * noise + click
        recorder += (mixed - recorder) * .21
        envelope = min(1., t / .026, max(0., (DURATION - t) / .16))
        pcm.append(round(32767 * max(-1., min(1., recorder * envelope))))
    if sys.byteorder != 'little':
        pcm.byteswap()
    return pcm.tobytes()


if __name__ == '__main__':
    output = Path(__file__).resolve().parents[3] / 'Assets/_Game/Resources/ChildhoodSharedMusic.wav'
    with wave.open(str(output), 'wb') as wav:
        wav.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        wav.writeframes(render())
