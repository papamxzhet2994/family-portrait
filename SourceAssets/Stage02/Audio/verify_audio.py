"""Offline audit of the Childhood I source clips and Unity asset IDs."""
from pathlib import Path
import re, hashlib, subprocess, sys, tempfile, wave, collections
import numpy as np
root=Path(__file__).resolve().parents[3]
assets=root/'Assets/_Game/Audio/Stage02'
loops={'Safe Guitar':640000,'Combat Strings':640000,'Combat Machinery':640000,'Bedroom Air':320000}
ids=set(); outcomes=[]
for wav in sorted(assets.glob('*.wav')):
    with wave.open(str(wav),'rb') as f:
        rate=f.getframerate()
        frames=f.getnframes()
        channels=f.getnchannels()
        samples=np.frombuffer(f.readframes(frames),dtype='<i2').astype(float).reshape(-1,channels)/32767.
    isloop=wav.stem in loops
    assert rate==32000 and channels==(2 if isloop else 1),wav
    if isloop:
        assert frames==loops[wav.stem],wav
        seam=np.abs(samples[0]-samples[-1]).max()
        limit=max(.002, np.quantile(np.abs(np.diff(samples,axis=0)), .999))
        assert seam<=limit,(wav,seam,limit)
    else:
        assert .05 < frames/rate <= 1 and np.all(samples[-1]==0),wav
    peak=np.max(np.abs(samples)); rms=np.sqrt(np.mean(samples**2))
    assert .35<=peak<=.71 and rms>.018,(wav,peak,rms)
    meta=wav.with_suffix('.wav.meta').read_text()
    guid=re.search(r'^guid: ([a-f0-9]{32})$',meta,re.M)[1];assert guid not in ids
    ids.add(guid)
    outcomes.append((wav.stem,round(frames/rate,3),round(20*np.log10(peak),1),round(20*np.log10(rms),1)))
prefab=(assets/'Stage02Audio.prefab').read_text()
menu_contact=(assets.parent/'SFX/Menu contact.wav.meta').read_text()
ui_guid=re.search(r'^guid: ([a-f0-9]{32})$',menu_contact,re.M)[1]
assert re.search(r'^  uiContact: .*guid: '+ui_guid,prefab,re.M)
gameplay_cues=re.sub(r'^  uiContact: .*$', '', prefab, flags=re.M)
audio=collections.Counter(re.findall(r'fileID: 8300000, guid: ([a-f0-9]{32})',gameplay_cues))
assert set(audio)==ids and all(n==1 for n in audio.values())
mixer=(assets.parent/'Mixers/Apartment.mixer').read_text()
for i in re.findall(r'fileID: (-?[0-9]+), guid: a8ea84508ee3bbe49abae169396d2856',prefab):
    assert f'!u!243 &{i}\n' in mixer
with tempfile.TemporaryDirectory() as d:
    subprocess.run([sys.executable,str(Path(__file__).with_name('render_audio.py')),d],check=True)
    for p in Path(d).glob('*.wav'):assert hashlib.sha256(p.read_bytes()).digest()==hashlib.sha256((assets/p.name).read_bytes()).digest(),p
for row in outcomes:print(*row,sep=' | ')
print('PASS: duration/channel/peak/tails/loop seams/prefab references/mixer references and deterministic PCM')
