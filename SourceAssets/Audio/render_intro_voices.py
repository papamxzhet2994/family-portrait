"""Render temporary voice reads from Silero's MIT v5_cis_base weights.

Run in a separate Python environment with torch CPU and numpy, passing the
path to the upstream model file. Blender and Unity do not depend on these tools.
"""

import argparse
import json
from pathlib import Path
import wave

import numpy as np
import torch

from render_intro_sound import RATE, ROOT, delay, lowpass


TAKES = Path(__file__).with_name("intro_scratch_voices.json")


def fit(samples, maximum):
    """Shorten the read while retaining pitch and allowing space for the scene's echoes."""
    target = round(maximum * RATE)
    if len(samples) <= target:
        return samples

    grain = round(.056 * RATE)
    hop = grain // 2
    search = round(.016 * RATE)
    stretch = len(samples) / target
    result = np.zeros(target + grain)
    result[:grain] = samples[:grain]
    cross = np.linspace(0, 1, hop)
    for offset in range(hop, target, hop):
        suggested = min(len(samples) - grain, round(offset * stretch))
        low = max(0, suggested - search)
        high = min(len(samples) - grain, suggested + search)
        overlap = result[offset:offset + hop]
        candidates = np.lib.stride_tricks.sliding_window_view(samples[low:high + hop], hop)
        choices = candidates @ overlap
        energy = np.sqrt(np.einsum("ij,ij->i", candidates, candidates)) + 1e-8
        pick = low + int(np.argmax(choices / energy))
        block = samples[pick:pick + grain]
        result[offset:offset + hop] = overlap * (1 - cross) + block[:hop] * cross
        result[offset + hop:offset + grain] = block[hop:]
    return result[:target]


def render(model, speaker, text):
    samples = model.apply_tts(text=text, speaker=speaker, sample_rate=RATE).detach().numpy()
    usable = np.flatnonzero(np.abs(samples) > max(np.max(np.abs(samples)) * .016, .0006))
    if not len(usable):
        raise ValueError(f"No speech generated for {speaker} / {text}")
    head = max(0, usable[0] - round(.025 * RATE))
    tail = min(len(samples), usable[-1] + round(.105 * RATE))
    samples = samples[head:tail]
    target = min(.098 / np.sqrt(np.mean(samples ** 2)), .57 / np.max(np.abs(samples)))
    return (samples * target).astype(np.float64)


def treatment(samples, duration, mix):
    if mix == "dry":
        return fit(samples, duration - .06)
    if mix == "hesitation":
        samples = fit(samples, duration - .06)
        return lowpass(samples, 4100) * .68
    if mix == "order":
        samples = fit(samples, duration - .18)
        samples = np.pad(lowpass(samples, 3000), (0, round(.18 * RATE)))
        return np.tanh(1.38 * samples) + .21 * delay(samples, .052)
    if mix == "shout":
        samples = fit(samples, duration - .25)
        chest = samples - lowpass(samples, 90, order=2)
        samples = np.pad(np.tanh(2.15 * chest) * .91, (0, round(.25 * RATE)))
        return samples + .26 * delay(samples, .075) + .11 * delay(samples, .154)
    if mix == "child":
        raised = np.arange(0, len(samples) - 1, 1.15)
        samples = np.interp(raised, np.arange(len(samples)), samples)

    filters = {
        "hall": (1450, .56, ((.041, .22), (.112, .14))),
        "muffled": (870, .56, ((.168, .18), (.376, .09))),
        "echoes": (1360, .63, ((.22, .29), (.43, .14))),
        "crowded": (1710, .77, ((.18, .35), (.37, .22), (.57, .15))),
        "door": (1450, .76, ((.032, .21), (.076, .17), (.152, .10))),
        "child": (2070, .78, ((.062, .20), (.131, .13), (.23, .11))),
    }
    cutoff, level, taps = filters[mix]
    ending = taps[-1][0] + .04
    samples = fit(samples, duration - ending)
    samples -= lowpass(samples, 105, order=2)
    samples = np.pad(lowpass(samples, cutoff), (0, round(ending * RATE)))
    wet = sum(ratio * delay(samples, seconds) for seconds, ratio in taps)
    return level * (samples + wet)


def write(path, samples):
    count = min(round(.021 * RATE), len(samples) // 2)
    samples[:count] *= np.linspace(0, 1, count)
    samples[-count:] *= np.linspace(1, 0, count)
    with wave.open(str(path), "wb") as track:
        track.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        track.writeframes((np.clip(samples, -1, 1) * 32767).astype("<i2").tobytes())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("model", type=Path)
    parser.add_argument("--takes", type=Path, default=TAKES)
    parser.add_argument("--output", type=Path, default=ROOT / "Voice")
    args = parser.parse_args()
    torch.set_num_threads(3)
    takes = json.loads(args.takes.read_text(encoding="utf-8"))
    model = torch.package.PackageImporter(str(args.model)).load_pickle("tts_models", "model")
    model.to(torch.device("cpu"))

    directory = args.output
    directory.mkdir(parents=True, exist_ok=True)
    dry = {}
    with torch.inference_mode():
        for line in takes["lines"]:
            key = line["id"]
            if "take" in line:
                samples = dry[line["take"]].copy()
            else:
                samples = render(model, takes["speakers"][line["speaker"]], line["text"])
                dry[key] = samples.copy()
            rendered = treatment(samples, line["seconds"], line.get("mix", "dry"))
            write(directory / (key + ".wav"), rendered)
            print(f"{key}  {len(rendered) / RATE:.2f} s")


if __name__ == "__main__":
    main()
