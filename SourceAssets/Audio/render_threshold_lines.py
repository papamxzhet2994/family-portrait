"""Render the opening's working boy voice and the two project reads at the door.

Requires the local Silero v5_cis_base.pt and FFmpeg with Rubber Band.
The shipped clips play without these tools. Run with --boy-only to preserve
the existing adult reads.
"""
import argparse
import json
from pathlib import Path
import subprocess

import numpy as np
import torch

GAME = Path(__file__).resolve().parents[2] / "Assets/_Game"
ALBUM = GAME / "Resources/FamilyAlbumCut"
RATE = 48000


def convert(filters, *, samples=None, source=None):
    command = [args.ffmpeg, "-loglevel", "error", "-y"]
    if samples is not None:
        command += ["-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-"]
    else:
        command += ["-i", str(GAME / "Audio/Intro/VoiceRestage" / source)]
    data = subprocess.check_output(
        command + ["-af", filters, "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
        input=samples.astype("<f4").tobytes() if samples is not None else None,
    )
    return np.frombuffer(data, dtype="<f4").copy()


def write_take(index, pcm, rms, send, boy=True):
    event = cues[index]
    name = f"threshold.{index}"
    assert event["take"] == name
    # Leave space for MP3 padding within the subtitle window.
    if len(pcm) / RATE + .025 > event["duration"]:
        raise ValueError(f"{name} no longer fits into {event['duration']} seconds")
    if boy:
        pcm *= rms / (np.mean(pcm**2)**.5 + 1e-5)
        if index == 20:
            # A brief inhalation in the gap between the two requests.
            start = round(1.605 * RATE)
            air = inhale()
            pcm[start:start+len(air)] += air
        dry = pcm.copy()
        reflections = ((.013, .071), (.024, .051), (.037, .045), (.052, -.026),
                       (.067, .017), (.089, -.012), (.108, .009))
        for seconds, gain in reflections:
            offset = round(seconds * RATE)
            pcm[offset:] += dry[:-offset] * gain * send
    else:
        # Keep the original adult treatment and levels.
        for seconds, gain in ((.021, .067), (.038, .046), (.062, .029), (.082, .011)):
            offset = int(seconds * RATE)
            pcm[offset:] += pcm[:-offset] * (gain * send)
        pcm *= rms / (np.mean(pcm**2)**.5 + 1e-5)
    pcm = .91 * np.tanh(pcm / .91)
    pcm[:240] *= np.linspace(0, 1, 240)
    pcm[-1080:] *= np.linspace(1, 0, 1080)
    subprocess.run(
        [args.ffmpeg, "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(RATE),
         "-ac", "1", "-i", "-", "-ar", "44100", "-b:a", "160k", str(args.out / (name + ".mp3"))],
        input=pcm.astype("<f4").tobytes(), check=True,
    )
    print(f"{name}: {len(pcm) / RATE:.3f}s")


def inhale():
    n = round(.32 * RATE)
    f = np.fft.rfftfreq(n, 1 / RATE)
    noise = np.random.default_rng(23).normal(size=n)
    spectrum = np.zeros_like(f)
    for center, width, gain in ((540, 145, .65), (900, 190, .82), (1550, 180, .62),
                                (2180, 310, .7), (3470, 470, .31), (5110, 570, .15)):
        spectrum += gain * np.exp(-.5 * ((f - center) / width)**2)
    air = np.fft.irfft(np.fft.rfft(noise) * spectrum, n)
    envelope = np.interp(np.arange(n) / RATE,
                         [0, .09, .122, .162, .178, .233, .25, .292, .32],
                         [0, .38, .55, .95, .81, .94, .67, .23, 0])
    return .0045 * air / air.std() * envelope**1.3


def read(words):
    # All six performances start from the same speaker, including the calls.
    with torch.inference_mode():
        pcm = model.apply_tts(text=words, speaker="ru_sibday", sample_rate=RATE,
                              put_accent=False).detach().numpy()
    nz = np.flatnonzero(abs(pcm) > abs(pcm).max() * .014)
    return pcm[max(0, nz[0] - 1400):nz[-1] + 3000]


def splice(samples, *regions):
    parts = []
    for a, b in regions:
        segment = samples[round(RATE * a):round(RATE * b)].copy()
        segment[:360] *= np.linspace(0, 1, 360)
        segment[-600:] *= np.linspace(1, 0, 600)
        parts.append(segment)
    return np.concatenate(parts)


def inflect(samples, tempo, curve):
    # Shape the vowels first, then set the overall pace and vocal-tract scale.
    # Curve points give seconds into the raw line and a local pitch ratio.
    pos = np.arange(len(samples))
    ratios = np.interp(pos / RATE, *zip(*curve))
    time = np.cumsum(1 / ratios)
    warped = np.interp(np.arange(round(time[-1])), time, samples)
    scale = 1.219 / ratios.mean()
    stretch = len(warped) / round(len(samples) / tempo)
    return convert(
        f"asetrate={int(scale * RATE)},aresample={RATE},"
        f"rubberband=tempo={stretch / scale}:pitch={1 / scale}:formant=preserved:"
        "transients=crisp:pitchq=quality,highpass=f=102,lowpass=f=11700",
        samples=warped,
    )


def call(index, words, tempo, curve, rms, send):
    line = inflect(read(words), tempo, curve)
    # Let the final consonant carry after the vowel, especially through the door.
    line *= np.interp(np.linspace(0, 1, len(line)), [0, .25, .47, .66, .72, .9, 1],
                      [1, .93, 1, 1.4, 1.7, 1, .2])
    write_take(index, line, rms, send)


def boy():
    request = read("Мам? Я б+ольше не б+уду… Откр+ой, пож+алуйста.")
    plea = inflect(splice(request, (0, .6), (.87, 2.29)), 1.169,
                   [(0, 1.28), (.18, 1.53), (.34, 1.48), (.5, 1.28), (.7, 1.43),
                    (1.04, 1.32), (1.42, 1.39), (1.66, 1.48), (1.86, 1.46)])
    please = inflect(splice(request, (2.54, 4.069)), 1.077,
                     [(0, 1.37), (.28, 1.43), (.43, 1.35), (.58, 1.43),
                      (.87, 1.41), (1.06, 1.59), (1.30, 1.38)])
    write_take(20, np.concatenate([plea, np.zeros(6700), please * 1.14]), .097, 1.)
    call(21, "П+ааап!", 1.42,
         [(0, 1.12), (.068, 1.33), (.128, 1.57), (.21, 1.68), (.37, 1.54),
          (.445, 1.52), (.532, 1.47), (.64, 1.26), (.77, 1.21)], .13, 1.68)

    question = splice(read("Ты... уйд+ёшь?"), (.01, .35), (.39, 1.19))
    write_take(64, inflect(question, 1.265,
                          [(0, 1.25), (.14, 1.36), (.33, 1.32), (.48, 1.38), (.69, 1.28),
                           (.81, 1.50), (.93, 1.33), (1.09, 1.31)]), .086, .89)
    write_take(66, inflect(read("Обещ+аешь?"), 1.037,
                          [(0, 1.28), (.2, 1.35), (.33, 1.39), (.44, 1.25), (.54, 1.26),
                           (.65, 1.39), (.69, 1.33), (.85, 1.35)]), .089, .84)

    call(90, "П+аап?", 1.086,
         [(0, 1.23), (.062, 1.43), (.107, 1.55), (.21, 1.59), (.32, 1.42),
          (.40, 1.21), (.60, 1.26)], .13, 1.77)
    # A softer upward turn for the last question, with a shorter vowel.
    call(99, "Пап!", .71,
         [(0, 1.14), (.04, 1.16), (.07, 1.19), (.103, 1.23), (.175, 1.42),
          (.215, 1.46), (.27, 1.43), (.32, 1.29)], .085, 1.59)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("model")
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--out", type=Path, default=ALBUM / "Voice")
    parser.add_argument("--boy-only", action="store_true")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    cues = {c["index"]: c for c in json.loads((ALBUM / "Cut.json").read_text(encoding="utf-8-sig"))["cues"]}
    torch.set_num_threads(4)
    torch.manual_seed(72)
    model = torch.package.PackageImporter(str(args.model)).load_pickle("tts_models", "model")
    boy()
    if not args.boy_only:
        write_take(84, convert("highpass=f=74", source="door.i_asked.wav"), .109, .56, False)
        final = convert(
            "atrim=start=0.619:end=1.613,asetpts=PTS-STARTPTS,"
            "rubberband=tempo=1.045:pitch=1.14:formant=preserved,equalizer=f=1880:width_type=o:w=1.5:g=3",
            source="door.leave.wav",
        )
        write_take(98, final, .217, 1.42, False)
