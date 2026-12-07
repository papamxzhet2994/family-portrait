"""Make the telephone memory from the author-supplied V4 Sonya line. Requires FFmpeg."""
from array import array
from math import exp, pi, sin
from pathlib import Path
from random import Random
import subprocess
import sys
import wave

ROOT = Path(__file__).resolve().parents[3]
RATE = 24000
SOURCE = ROOT / "Assets/_Game/Audio/Intro/VoiceV4/table.walk.wav"
OUTPUT = ROOT / "Assets/_Game/Resources/ChildhoodTelephone.wav"


def build():
    speech = array("h")
    speech.frombytes(subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", str(SOURCE),
        "-af", "highpass=f=340:p=2,lowpass=f=2630:p=2,equalizer=f=1430:t=q:w=1.2:g=2.2",
        "-ac", "1", "-ar", str(RATE), "-f", "s16le", "-"
    ]))
    if sys.byteorder != "little":
        speech.byteswap()

    onset = int(.24 * RATE)
    end = (onset + len(speech)) / RATE
    scale = .69 * 32767 / max(1, max(abs(value) for value in speech))
    random = Random(628)
    samples = array("h")
    previous = 0.0
    for index in range(int((end + .27) * RATE)):
        time = index / RATE
        noise = random.uniform(-1, 1)
        crackle = noise - previous
        previous = noise
        gate = max(0.0, min((time - .035) * 23, 1, (end + .18 - time) * 22))
        sample = gate * (.0060 * crackle + .006 * sin(2 * pi * 100 * time))
        for click, gain, pitch in ((.034, .21, 790), (.086, .11, 1330), (end + .11, .13, 420)):
            age = time - click
            if 0 <= age < .075:
                sample += gain * (sin(2 * pi * pitch * age) + crackle * .10) * exp(-112 * age) * min(1, age * 950)
        sample *= 32767
        word = index - onset
        if 0 <= word < len(speech):
            fade = min(1, word / 96, (len(speech) - 1 - word) / 180)
            sample += fade * speech[word] * scale
        samples.append(round(max(-32768, min(32767, sample))))

    if sys.byteorder != "little":
        samples.byteswap()
    with wave.open(str(OUTPUT), "wb") as target:
        target.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        target.writeframes(samples.tobytes())


if __name__ == "__main__":
    build()
