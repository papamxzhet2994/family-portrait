"""Produce the pickup detail cues from Tuerer's CC0 coin preview and the
checked-in cotton Foley (khenshom, CC0). Usage: python import_pickup_details.py
COIN_PREVIEW COTTON_WAV OUTPUT_DIRECTORY. Requires PyAV.
"""
import sys
import wave
from pathlib import Path
from import_gameplay_foley import RATE, cut, read


def main():
    coin, cotton, destination = map(Path, sys.argv[1:4])
    destination.mkdir(parents=True, exist_ok=True)
    for name, source, spec in [
        ("Coin on wood", coin, (.008, .257, .33, 155, 3400, .10)),
        ("Bandage fabric", cotton, (.495, .855, .33, 200, 3580, .10)),
    ]:
        pcm = cut(read(source), *spec)
        with wave.open(str(destination / (name + ".wav")), "wb") as target:
            target.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
            target.writeframes(pcm.tobytes())


if __name__ == "__main__":
    main()
