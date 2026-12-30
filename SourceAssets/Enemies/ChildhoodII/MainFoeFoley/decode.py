from pathlib import Path
import aud, numpy as np, zipfile, json, wave, os
p=Path(os.environ['FP_FOLEY_WORK'])
zip_path=Path(os.environ['FP_APPROVED_CC0_ZIP'])
with zipfile.ZipFile(zip_path) as z:
 for n in z.namelist():
  if n.startswith('SourceAssets/FPEnemySFX/raw/') or n in ('SourceAssets/FPEnemySFX/sources.json','SourceAssets/FPEnemySFX/edits.json'):
   q=p/'source'/Path(n).name
   q.parent.mkdir(exist_ok=True,parents=True);q.write_bytes(z.read(n))
for f in (p/'source').glob('*.mp3'):
 a=aud.Sound.file(str(f)).resample(32000).rechannel(aud.CHANNELS_MONO).data().reshape(-1).astype(np.float32)
 print(f.stem,round(len(a)/32000,2),round(20*np.log10(np.max(np.abs(a))+1e-8),2),end=' : ')
 np.save(p/'source'/f.with_suffix('.npy').name,a)
 # top disjoint .25-sec windows
 m=6400;win=[(float(np.sqrt(np.mean(a[i:i+m]**2))),i/32000) for i in range(0,len(a)-m,m)]
 print(sorted(win,reverse=True)[:6])