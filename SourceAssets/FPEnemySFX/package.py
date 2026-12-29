from pathlib import Path
import json, hashlib, wave, zipfile, shutil
import numpy as np
from scipy.io import wavfile
R=32000; ROOT=Path(__file__).parent
strikes=ROOT/'original_strikes'
paths={};sources=json.loads((ROOT/'sources.json').read_text()); edits=json.loads((ROOT/'edits.json').read_text()); gen=json.loads((strikes/'manifest.json').read_text()); mappings=[]
classic='Assets/_Game/Floors/ChildhoodI/Resources/ChildhoodILegacyFoley/'
boss='Assets/_Game/Audio/Boss/'
legacy=['Whisper','Watcher','Toy','Crawler','Mockery','Tantrum']
for src in (ROOT/'out').glob('*.wav'):
 n=src.name
 relative=classic+n if any(n.startswith(e+'-') for e in legacy) else boss+n if n=='BigMouthKnell.wav' else boss+'NoSignal/'+('Resources/' if n=='FP_NoSignalRaster.wav' else '')+n
 paths[relative]=src;mappings.append({'asset':relative,'origin':'new CC0 recorded Foley design','render':edits[n]})
for src in (strikes/'wav').glob('*.wav'):
 n=src.name
 relative=boss+'NoSignal/Broadcast.wav' if n=='NoSignal-Broadcast.wav' else classic+n
 paths[relative]=src;mappings.append({'asset':relative,'origin':'original ElevenLabs Sound Effects v2','generation':next(x for x in gen if x['asset']==n)})
assert len(paths)==48
manifest={'count':len(paths),'format':'32 kHz mono PCM signed 16-bit WAV','assets':mappings,'sources':sources}
for rel,p in paths.items():
 rate,x=wavfile.read(p);assert rate==R and x.ndim==1 and x.dtype==np.int16 and np.max(np.abs(x.astype(int)))<32767
 assert x[0]==x[-1]==0
print('Verified all 48 clips')
(ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False))
# Preview captures actual new asset waveform, no previous game sounds; consistent order, no effects added.
for group,entries in [('ChildhoodI_Enemy_SFX',[(e,[(c,classic+e+'-'+c+'.wav') for c in ('Spawn','Movement','Tell','Strike','Hurt','Death','MovementAlternate','HurtAlternate','Frenzy') if classic+e+'-'+c+'.wav' in paths]) for e in legacy]),('ChildhoodI_Boss_SFX',[('No Signal',[(n,boss+'NoSignal/'+n+'.wav') for n in ('ChannelTurn','StaticCharge','Broadcast','CableStrike','PowerDown')]+[('Raster',boss+'NoSignal/Resources/FP_NoSignalRaster.wav')]),('Big Mouth',[('Knell',boss+'BigMouthKnell.wav')])])]:
 pcm=[];pos=0;chapter=[]
 for name,items in entries:
  chapter.append({'enemy':name,'start':pos/R,'order':[k for k,_ in items]})
  for key,path in items:
   x=wavfile.read(paths[path])[1]; pcm.extend([x,np.zeros(round(.30*R),np.int16)]); pos+=len(x)+round(.30*R)
  pcm.append(np.zeros(round(.80*R),np.int16));pos+=round(.80*R)
 wavfile.write(ROOT/(group+'.wav'),R,np.concatenate(pcm));print(group,pos/R,chapter)
 (ROOT/(group+'.json')).write_text(json.dumps(chapter,indent=2))
readme='''FAMILY PORTRAIT — Childhood I enemy sound refresh, draft for approval\n48 exact-path replacement WAV files; do not overwrite .meta files. 41 custom recorded-foley designs sourced from 22 verified CC0 Freesound pages; 7 original ElevenLabs v2 attack sounds. No previous game audio, no synthesizer, no music. Source author/license/URL and detailed edit logs are in manifest.json. The package does not change Unity scripts or game behavior. The first-floor-only legacy cue binding fix must still be applied/tested separately, including tutorial/challenge and old async fallback. Native Unity validation is pending laptop availability.\n\nReproduction: SourceAssets/FPEnemySFX/download.py fetches CC0 HQ public previews; render.py designs the 41 WAV files from converted inputs. The ZIP includes source MP3 recordings and the original generation manifest. Viewer previews use actual output waveforms at their asset volumes.\n'''
(ROOT/'README.txt').write_text(readme)
with zipfile.ZipFile(ROOT/'FP_ChildhoodI_Enemy_SFX_48.zip','w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
 for rel,p in paths.items():z.write(p,rel)
 for n in ('manifest.json','sources.json','edits.json','download.py','render.py','package.py','README.txt','verify.txt','ChildhoodI_Enemy_SFX.json','ChildhoodI_Boss_SFX.json'):z.write(ROOT/n,'SourceAssets/FPEnemySFX/'+n)
 for p in (ROOT/'raw').glob('*.mp3'):z.write(p,'SourceAssets/FPEnemySFX/raw/'+p.name)
 for p in (strikes/'raw').glob('*'):z.write(p,'SourceAssets/FPEnemySFX/original_strikes/raw/'+p.name)
 for n in ('manifest.json','prepare.py'):z.write(strikes/n,'SourceAssets/FPEnemySFX/original_strikes/'+n)
print('Archive verified', (ROOT/'FP_ChildhoodI_Enemy_SFX_48.zip').stat().st_size)
