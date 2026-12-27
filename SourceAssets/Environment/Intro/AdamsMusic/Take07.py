"""Build Adam's private mono mix from two sounds already in the Family Portrait project."""
import array
import math
from pathlib import Path
import wave

game = Path(__file__).resolve().parents[4] / "Assets/_Game"
intro = game / "Audio/Intro"
out = game / "Resources/FamilyAlbumCut/Music"
rate = 24000
length = int(3.78 * rate)
out.mkdir(parents=True, exist_ok=True)


def read(path, channels, hz):
    with wave.open(str(intro / path)) as stream:
        assert (stream.getnchannels(), stream.getframerate(), stream.getsampwidth()) == (channels, hz, 2)
        return array.array('h', stream.readframes(length))


def write(name, samples):
    with wave.open(str(out / name), "wb") as stream:
        stream.setparams((1, 2, rate, 0, 'NONE', ''))
        stream.writeframes(array.array('h', (round(max(-32767, min(x, 32767))) for x in samples)).tobytes())


guitar = read("Headphones - four passes of the same memory.wav", 2, rate)
wood = read("Recorded Foley/Knock on wood.wav", 1, 32000)
# Guitar part starts at E2. Keep the two replies recognizable by pitch and room decay.
mix = [0.0] * length
for at, pitch, strength in ((.04, .98, .74), (.71, 1.07, .59), (1.30, .79, .76)):
    for i in range(length - int(at * rate)):
        p = i * (32000 / rate) * pitch
        index = int(p)
        if index + 1 >= len(wood):
            break
        sample = wood[index] + (p - index) * (wood[index+1] - wood[index])
        mix[int(at * rate) + i] += sample * strength
for i in range(length):
    fade = min(1.0, (length - 1 - i) / (.21 * rate))
    mix[i] = (mix[i] + .42 * (guitar[2*i] + guitar[2*i+1])) * (.5 - .5 * math.cos(fade * math.pi))
scale = min(1.2, 25200 / max(abs(s) for s in mix))
write('Take07.wav', [s * scale for s in mix])
