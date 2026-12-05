#!/usr/bin/env python3
"""Check cue formats, duration, headroom and the existing audio graph (offline)."""
from pathlib import Path
import re
import wave

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "Assets/_Game"
AUDIO = ASSETS / "Audio"
STAGE = AUDIO / "Stage02"
FIELDS = {
    "playerHurt": "Adam Hurt", "roomClear": "Room Clear", "uiContact": "UI Confirm",
    "hit": "Hit", "death": "Death", "pickup": "Pickup", "doorOpen": "DoorOpen",
    "doorClose": "DoorClose", "breakable": "Break", "enemyDeath": "EnemyDeath",
    "screamAttack": "Scream Attack", "screamResonance": "Scream Resonance",
    "overdriveAttack": "Overdrive Attack", "overdriveResonance": "Overdrive Resonance",
}
LOOPS = {"Bedroom Air", "Combat Machinery", "Combat Strings", "Safe Guitar"}

prefab = (STAGE / "Stage02Audio.prefab").read_text()
mixer = (AUDIO / "Mixers/Apartment.mixer").read_text()
for field, group in (("effectsOutput","SFX"), ("uiOutput","UI"), ("musicOutput","Music"),
                     ("ambienceOutput","Ambience")):
    bound = re.search(fr"^  {field}: {{fileID: (-?[0-9]+), guid: ([a-f0-9]{{32}}), type: 2}}",
                      prefab, re.MULTILINE)
    assert bound is not None,field
    routed = re.search(fr"--- !u!243 &{bound[1]}\n.*?m_Name: ([^\n]+)", mixer, re.DOTALL)
    assert routed[1] == group,(field, bound[1], routed[1])
    assert bound[2] == re.search(r"guid: ([a-f0-9]{32})",
                                 (AUDIO/"Mixers/Apartment.mixer.meta").read_text())[1]
for field,name in FIELDS.items():
    expected = re.search(r"^guid: ([a-f0-9]{32})$", (STAGE/(name+".wav.meta")).read_text(), re.M)[1]
    assert f"  {field}: {{fileID: 8300000, guid: {expected}, type: 3}}" in prefab, (field,name)

fps = [p for p in STAGE.glob("*.wav") if p.stem not in LOOPS]
fps.append(AUDIO / "SFX/Menu contact.wav")
assert len(fps) == 32
seen = set()
for p in sorted(fps):
    with wave.open(str(p),"rb") as w:
        assert (w.getframerate(), w.getsampwidth(), w.getnchannels()) == (32000,2,1),p
        samples = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(float) / 32768.
    resonance = p.stem.endswith(" Resonance")
    elapsed = len(samples)/32000
    peak = np.max(np.abs(samples))
    assert .08 <= elapsed < 1.3 and (.15 if resonance else .19) <= peak <= .51, (p,elapsed,peak)
    if resonance:
        onset = None
        neighborhood = np.concatenate((samples[-1024:], samples[:1024]))
        delta = np.abs(np.diff(neighborhood))
        assert delta[1023] < max(.009, np.quantile(delta, .99)*1.3), p
    else:
        assert samples[-1] == 0, p
        onset = np.flatnonzero(np.abs(samples) > .015)[0]/32000
        assert onset < .05,(p,onset)
    guid = re.search(r"^guid: ([a-f0-9]{32})$", p.with_suffix(".wav.meta").read_text(), re.M)[1]
    assert guid not in seen,p
    seen.add(guid)
    assert guid in prefab or p.name == "Menu contact.wav",p
    start = "loop seam verified" if onset is None else f"onset {onset*1000:4.1f} ms"
    print(f"{p.stem:20} {elapsed*1000:4.0f} ms  {20*np.log10(peak):5.1f} dBFS  {start}")
print("PASS: 32 audio cues, mixer and Inspector references, formats, headroom and boundaries")
