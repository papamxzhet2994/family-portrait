"""Prepare two recorded CC0 ambience clips. Usage: python import_album_ambience.py INPUT OUTPUT.
Read SourceAssets/Audio/README.md for the two public previews. Requires PyAV.
"""
import array
import math
import sys
import wave
from pathlib import Path

import av

RATE = 32000


def decode(path, channels, start, duration):
    a = array.array("h")
    with av.open(str(path)) as clip:
        resampler = av.AudioResampler(format="s16", layout="stereo" if channels == 2 else "mono", rate=RATE)
        stop = round((start + duration) * RATE) * channels
        for frame in clip.decode(audio=0):
            for out in resampler.resample(frame):
                a.frombytes(bytes(out.planes[0])[:out.samples * channels * 2])
            if len(a) >= stop:
                break
        else:
            for out in resampler.resample(None):
                a.frombytes(bytes(out.planes[0])[:out.samples * channels * 2])
    if len(a) < stop:
        raise ValueError(f"{path.name}: incomplete source window")
    return a[round(start * RATE) * channels:stop]


def filtered(data, high, low):
    a = -math.expm1(-2 * math.pi * high / RATE)
    b = -math.expm1(-2 * math.pi * low / RATE)
    base = smooth = 0.
    result = []
    for value in data:
        base += a * (value - base)
        smooth += b * (value - base - smooth)
        result.append(smooth)
    return result


def loop(samples, blend):
    # The splice sits in the middle; playback wraps across adjacent raw samples.
    n = round(blend * RATE)
    mix = []
    for i, (tail, head) in enumerate(zip(samples[-n:], samples[:n])):
        p = .5 - .5 * math.cos(math.pi * i / (n - 1))
        mix.append(tail * (1 - p) + head * p)
    return samples[n:-n] + mix


def write(path, channels, target_rms, peak_limit):
    peak = max(abs(v) for c in channels for v in c)
    frames = len(channels[0])
    rms = math.sqrt(sum(v*v for c in channels for v in c) / (len(channels) * frames))
    gain = 32767 * min(target_rms / rms, peak_limit / peak)
    pcm = array.array("h", (round(value * gain) for frame in zip(*channels) for value in frame))
    with wave.open(str(path), "wb") as out:
        out.setparams((len(channels), 2, RATE, frames, "NONE", "not compressed"))
        out.writeframes(pcm.tobytes())
    print(path.name, frames/RATE, "seconds", round(20*math.log10(rms*gain/32767), 1), "dBFS RMS")


def main():
    source, out = map(Path, sys.argv[1:3])
    out.mkdir(parents=True, exist_ok=True)
    raw = decode(source / "room-cc0.mp3", 2, 5, 38)
    room = [loop(filtered(raw[i::2], 115, 1450), 2.) for i in range(2)]
    write(out / "Apartment air.wav", room, .050, .34)

    raw = decode(source / "street-cc0.mp3", 1, .10, 6.40)
    street = filtered(raw, 78, 880)
    street = [sample * min(1., i / (.52 * RATE), (len(street)-1-i) / (.88 * RATE))
              for i, sample in enumerate(street)]
    write(out / "Passing car behind glass.wav", [street], .055, .27)


if __name__ == "__main__":
    main()
