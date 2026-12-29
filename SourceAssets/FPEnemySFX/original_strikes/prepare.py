import json, pathlib, subprocess, wave, hashlib
import numpy as np
ROOT=pathlib.Path(__file__).resolve().parent
RATE=32000
DUR={'Whisper_Strike':.40,'Watcher_Strike':.34,'Toy_Strike':.49,'Crawler_Strike':.32,'Mockery_Strike':.44,'Tantrum_Strike':.38,'NoSignal_Broadcast':.65}
IDS={'Whisper_Strike':'GyqZ8BPl1MMNM4D2lc90','Watcher_Strike':'V35b1LwfurMiV447SgXK','Toy_Strike':'yz5ih5fp9tsFik7c9eUk','Crawler_Strike':'x3uqDsptinmeEGjAhFkJ','Mockery_Strike':'MXgc3PrbvFhIu2bOTYOm','Tantrum_Strike':'qp8aWIIDqlf8mNpZPGJD','NoSignal_Broadcast':'h9jSK45IzkWy3sNQDGO7'}
PEAK={'Whisper_Strike':.64,'Watcher_Strike':.67,'Toy_Strike':.69,'Crawler_Strike':.62,'Mockery_Strike':.68,'Tantrum_Strike':.67,'NoSignal_Broadcast':.78}
OUT=ROOT/'wav'; OUT.mkdir(exist_ok=True)
manifest=[]; demo=[]
for name,dur in DUR.items():
 p=ROOT/'raw'/f'{name}.mp3'; y=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',str(p),'-f','f32le','-ac','1','-ar',str(RATE),'-']),dtype=np.float32).copy().astype(float)
 count=round(dur*RATE); n=len(y); energy=np.r_[0,np.cumsum(y*y)]; windows=energy[count:]-energy[:-count]
 # Select the strongest compact action, preferring early material where plausible.
 peakpos=int(np.argmax(np.abs(y))); candidates=np.arange(len(windows)); score=windows/(1+.17*candidates/RATE); start=int(np.argmax(score));
 # A few milliseconds of pre-attack preserves the transient and an intentional short tail.
 start=max(0,start-round(.009*RATE)); xx=y[start:start+count].copy(); xx=np.pad(xx,(0,max(0,count-len(xx))))[:count]; xx-=np.mean(xx)
 edge_in=min(round(.006*RATE),count//6); edge_out=min(round(.032*RATE),count//5)
 xx[:edge_in]*=np.sin(np.linspace(0,np.pi/2,edge_in))**2; xx[-edge_out:]*=np.cos(np.linspace(0,np.pi/2,edge_out))**2
 xx=xx/max(np.max(np.abs(xx)),1e-8)*PEAK[name]
 target_db=-16.6 if name in ('Tantrum_Strike','NoSignal_Broadcast') else -18.0
 rms_db=20*np.log10(max(np.sqrt(np.mean(xx*xx)),1e-8))
 if rms_db>target_db: xx*=10**((target_db-rms_db)/20)
 elif rms_db<target_db-4:
  # Raise the body of sparse recordings without hard clipping sharp transients.
  gain=min(2.2,10**((target_db-2-rms_db)/20)); xx=PEAK[name]*np.tanh(xx*gain/PEAK[name])
 pcm=(xx*32767).round().astype('<i2'); pcm[0]=pcm[-1]=0
 dst=OUT/f'{name.replace("_","-",1)}.wav'
 with wave.open(str(dst),'wb') as w: w.setparams((1,2,RATE,count,'NONE','not compressed')); w.writeframes(pcm.tobytes())
 manifest.append({'asset':dst.name,'provider':'ElevenLabs Sound Effects v2','generation_id':IDS[name],'source_sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'duration':dur,'crop_start':round(start/RATE,4),'rate':RATE,'peak':float(np.max(np.abs(xx))),'rms_db':round(20*np.log10(np.sqrt(np.mean(xx*xx))),1),'notes':'original generated sound, mono conversion, compact action selected; peak ceiling, short RMS balancing and 6/32ms edge fades; no prior game audio reused'})
 demo.append(pcm); demo.append(np.zeros(round(.45*RATE),dtype='<i2'))
 print(dst.name, round(start/RATE,3), manifest[-1]['rms_db'])
with wave.open(str(ROOT/'Attacks_Preview.wav'),'wb') as w: w.setparams((1,2,RATE,0,'NONE','not compressed'));w.writeframes(np.concatenate(demo).tobytes())
(ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
