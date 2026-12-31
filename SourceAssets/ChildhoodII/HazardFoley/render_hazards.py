"""FAMILY PORTRAIT hazard Foley, rendered only from the user's existing CC0 recordings.

Run the Blender Python 3 executable with NumPy, e.g.
  python render_hazards.py --project <checkout> --recordings <approved decoded source folder> --out <review or project>
The source folder is the previously decoded FP_ChildhoodI_Enemy_SFX_48 archive.
No network, no music, no voice, no oscillators. Output: sixteen mono PCM and import metas.
"""
from pathlib import Path
import argparse, hashlib, json, math, wave, uuid
import numpy as np
p=argparse.ArgumentParser()
p.add_argument('--project',required=True,type=Path)
p.add_argument('--recordings',required=True,type=Path)
p.add_argument('--out',required=True,type=Path)
p.add_argument('--review',type=Path)
args=p.parse_args()
PROJECT=args.project.resolve()
RAW=args.recordings.resolve()
OUT=args.out.resolve()
DEST=OUT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIHazardFoley'
DEST.mkdir(parents=True,exist_ok=True)
RATE=32000
META=PROJECT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIBossFoley/OtherMe-Breakup.wav.meta'
CREDITS=json.loads((RAW/'sources.json').read_text(encoding='utf-8-sig'))
S={}
PROVENANCE={}
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def pcm(f):
    with wave.open(str(f),'rb') as w:
        assert w.getsampwidth()==2 and w.getframerate()==RATE and w.getnchannels()==1,f
        return np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(np.float32)/32768
for n in ('brokentv','static','crton','crtoff','hiss','wood','smash','glass','scratch','ratchet','plate','ceramic'):
    f=RAW/(n+'.npy')
    S[n]=np.load(f).astype(np.float32).reshape(-1)
    PROVENANCE[n]={**CREDITS[n],'decoded_sha256':digest(f),'source_mp3_sha256':digest(RAW/(n+'.mp3'))}
root=PROJECT/'SourceAssets/Enemies/ChildhoodI/Foley'
for n in ('clockwork1','ratchet1','ratchet2','twigs1','twigs2','twigs3','twigs4'):
    f=root/(n+'.wav')
    S[n]=pcm(f)
    PROVENANCE[n]={'project_asset':str(f.relative_to(PROJECT).as_posix()),'sha256':digest(f),
                   'license':'CC0 1.0','credits':'SourceAssets/Enemies/ChildhoodI/Foley/README.md'}
root=PROJECT/'Assets/_Game/Audio/Intro/Recorded Foley'
for n in ('Chair on floor','Knock on wood','Mirror and chips','Key seats','Key turns in lock','Phone muted touch'):
    f=root/(n+'.wav')
    S[n]=pcm(f)
    PROVENANCE[n]={'project_asset':str(f.relative_to(PROJECT).as_posix()),'sha256':digest(f),
                   'license':'CC0 1.0','credits':'SourceAssets/Audio/README.md: Recorded Foley'}
# Layers: recorded source, cut start/duration, rate, level, high/low-pass,
# relative start, fade-in/out seconds. Preserve all old cue lengths and exact cue trigger sites.
def L(n,s,d,v,g,h,l,t,i=.006,o=.028): return [n,s,d,v,g,h,l,t,i,o]
C={
'Wire-Warning':(.42,[L('hiss',1.72,.34,1.08,.87,550,8500,0,.022,.055),L('brokentv',3.08,.22,1.19,.47,340,7700,.18,.007,.055),L('Key seats',.13,.14,1.37,.28,400,7000,.235)]),
'Wire-Release':(.36,[L('hiss',2.48,.21,1.38,.9,430,10500,0,.002,.025),L('brokentv',5.04,.34,1.18,.78,230,7400,0,.002,.075),L('static',34.22,.16,1.3,.35,460,9800,.14)]),
'Television-Warning':(.42,[L('crton',5.65,.43,1.05,.82,140,5900,0,.02,.07),L('static',50.6,.33,1.02,.58,210,6800,.073,.018,.05)]),
'Television-Release':(.36,[L('brokentv',8.9,.38,.99,.85,125,7600,0,.002,.065),L('crtoff',1.94,.27,.87,.57,95,5400,.02,.003,.065),L('static',34.51,.22,1.04,.4,250,6500,.085)]),
'Furniture-Warning':(.42,[L('wood',.03,.46,.91,.94,90,4900,0,.018,.062),L('twigs2',.09,.20,.96,.53,160,5900,.218),L('Chair on floor',.08,.24,.89,.26,70,4100,.083,.012,.055)]),
'Furniture-Release':(.49,[L('smash',.035,.52,.9,.99,58,5500,0,.002,.052),L('twigs3',.054,.36,1.12,.52,230,6800,.027),L('Knock on wood',0,.151,.78,.66,65,4100,.215,.002,.035),L('wood',.46,.25,.83,.3,80,4400,.26)]),
'Mirror-Warning':(.42,[L('scratch',1.54,.34,1.11,.75,300,7800,0,.017,.05),L('glass',.11,.11,.86,.39,450,8500,.205,.01,.025),L('Mirror and chips',.29,.17,1.06,.40,410,8100,.27,.009,.042)]),
'Mirror-Release':(.46,[L('glass',.001,.23,.96,1.0,170,9200,0,.002,.034),L('Mirror and chips',.014,.49,1.16,.85,210,8500,.031,.003,.065),L('plate',.027,.15,.87,.25,280,6800,.195)]),
'Floor-Warning':(.42,[L('wood',.23,.43,.77,1.0,65,4200,0,.017,.06),L('twigs1',.04,.22,.93,.58,105,6200,.126,.005,.04),L('Knock on wood',.002,.145,.83,.37,50,2900,.272)]),
'Floor-Release':(.36,[L('twigs3',.05,.31,1.01,.92,130,6700,0,.002,.04),L('smash',.16,.35,1.11,.78,62,4900,.009,.003,.06),L('scratch',3.26,.24,.89,.44,200,6200,.095,.007,.05)]),
'Toy-Warning':(.42,[L('ratchet2',.11,.39,.79,.92,180,6200,0,.007,.052),L('clockwork1',.58,.29,1.12,.53,110,6100,.092,.008,.047),L('twigs4',.024,.11,1.21,.37,180,5400,.262,.003,.025)]),
'Toy-Release':(.36,[L('ratchet1',.39,.31,1.4,.83,170,7000,0,.003,.051),L('clockwork1',1.23,.37,1.37,.69,140,6500,.016,.005,.05),L('Knock on wood',.004,.145,1.1,.48,110,5000,.19)]),
'MovingObstacle-Warning':(.42,[L('Chair on floor',.21,.39,.95,.93,80,5000,0,.021,.065),L('wood',.41,.27,1.06,.46,110,5000,.13),L('Knock on wood',.004,.159,.88,.25,65,4200,.245)]),
'MovingObstacle-Release':(.51,[L('Chair on floor',.016,.53,1.06,1.0,75,5100,0,.007,.06),L('wood',.192,.38,1.13,.42,85,4300,.04,.012,.05),L('Phone muted touch',.002,.126,.82,.39,65,3900,.31,.004,.03),L('Knock on wood',.002,.142,.91,.49,65,4100,.36)]),
'Explosive-Warning':(.42,[L('brokentv',4.68,.37,1.08,.83,170,6300,0,.026,.067),L('hiss',3.21,.28,1.31,.67,590,9500,.078,.02,.045),L('ratchet',2.52,.23,1.16,.28,160,5200,.205,.006,.035)]),
'Explosive-Release':(.53,[L('smash',.006,.57,.83,.92,55,5200,0,.002,.06),L('ceramic',4.74,.29,1.09,.68,160,7200,.014,.003,.035),L('hiss',1.94,.31,1.18,.55,350,7700,.014,.004,.06),L('brokentv',9.01,.31,.89,.42,140,6200,.105,.006,.06),L('twigs4',.017,.19,.92,.35,130,5900,.31)]),
}
def db(x):return float(20*np.log10(abs(x)+1e-12))
def rms(a):return float(np.sqrt(np.mean(a*a)))
def band(x,hi,lo):
    n=len(x);pad=min(2048,n-1)
    y=np.pad(x,(pad,pad),mode='reflect')
    f=np.fft.rfftfreq(len(y),1/RATE)
    gain=(1-np.exp(-(f/max(hi,1))**2))*np.exp(-.5*(f/max(lo,1))**6)
    return np.fft.irfft(np.fft.rfft(y)*gain,n=len(y))[pad:pad+n]
def layer(x,duration):
    n,s,d,v,g,hi,lo,t,fi,fo=x
    raw=S[n];start=int(round(s*RATE));end=min(len(raw),start+int(round(d*RATE)))
    assert end-start>100,(n,s,d,len(raw)/RATE)
    raw=raw[start:end]
    a=np.interp(np.arange(0,len(raw)-1,v),np.arange(len(raw)),raw)
    a=band(a,hi,lo)
    a*=min(.15/(rms(a)+1e-10),.75/(max(abs(a))+1e-10))*g
    a=a[:max(0,int(round((duration-t)*RATE)))]
    assert len(a)>0,x
    for secs,reverse in [(fi,False),(fo,True)]:
        m=min(len(a),max(2,round(secs*RATE)))
        win=np.linspace(0,1,m)**1.35
        if reverse:a[-m:]*=win[::-1]
        else:a[:m]*=win
    return a,int(round(t*RATE))
def write(path,a):
    path.parent.mkdir(parents=True,exist_ok=True)
    i=np.round(np.clip(a,-.999,.999)*32767).astype('<i2')
    with wave.open(str(path),'wb') as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(RATE);w.writeframes(i.tobytes())
    assert np.array_equal(pcm(path),i.astype(np.float32)/32768)
def silence(d):return np.zeros(round(d*RATE))
namespace=uuid.UUID('93c51226-3a91-484f-b198-c46870f0281a')
def guid(key):return uuid.uuid5(namespace,key).hex
importer=('\n'.join(META.read_text(encoding='utf-8-sig').splitlines()[2:])+'\n').replace('Childhood II approved recorded Foley / render_boss.py','Childhood II hazard recorded CC0 Foley / render_hazards.py')
edits={}
rendered={}
for n,(d,layers) in C.items():
    a=silence(d)
    for recipe in layers:
        b,at=layer(recipe,d);a[at:at+len(b)]+=b
    # Match old relative peaks and keep recorded transients within headroom.
    # No limiting or synthesized content. Normalize conservatively for room SFX.
    impact=n.endswith('-Release')
    target=-19.5 if impact else -22.0
    peak_limit=.72 if impact else .60
    a*=min(10**(target/20)/(rms(a)+1e-10),peak_limit/(max(abs(a))+1e-10))
    a[:max(2,round(RATE*.0025))]*=np.linspace(0,1,max(2,round(RATE*.0025)))
    tail=max(2,round(RATE*.024));a[-tail:]*=np.linspace(1,0,tail)
    f=DEST/(n+'.wav')
    write(f,a)
    meta=f.with_suffix('.wav.meta')
    # Preserve GUID across reproducible re-renders of this new resource.
    key='ChildhoodIIHazardFoley/'+f.name
    original=meta.read_text(encoding='utf-8-sig').splitlines()[1].split(': ')[1] if meta.exists() else guid(key)
    meta.write_text(f'fileFormatVersion: 2\nguid: {original}\n'+importer,encoding='utf8')
    peak=float(np.max(abs(a)))
    assert peak<=peak_limit+.0001 and abs(a[0])<1e-10 and abs(a[-1])<1e-10
    assert rms(a)>.007,n
    edits[n]={'seconds':d,'frames':len(a),'sample_rate':RATE,'channels':1,'bits':16,'rms_dbfs':round(db(rms(a)),3),'peak_dbfs':round(db(peak),3),'guid':original,'sha256':digest(f),'layers':layers}
    rendered[n]=a
    print(n,edits[n]['rms_dbfs'],edits[n]['peak_dbfs'],d)
folderMeta=DEST.with_suffix('.meta')
if not folderMeta.exists():
    folderMeta.write_text(f'fileFormatVersion: 2\nguid: {guid("ChildhoodIIHazardFoley/folder")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf8')
doc=OUT/'SourceAssets/ChildhoodII/HazardFoley'
doc.mkdir(parents=True,exist_ok=True)
(doc/'edits.json').write_text(json.dumps(edits,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
(doc/'sources.json').write_text(json.dumps(PROVENANCE,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
if args.review:
    target=args.review.resolve();target.mkdir(parents=True,exist_ok=True);summary=[]
    for kind in ('Wire','Television','Furniture','Mirror','Floor','Toy','MovingObstacle','Explosive'):
        pair=np.concatenate([silence(.10),rendered[kind+'-Warning'],silence(.48),rendered[kind+'-Release'],silence(.19)])
        write(target/(kind+'-Foley-review.wav'),pair)
        summary.append(pair);summary.append(silence(.53))
    write(target/'ChildhoodII-EightHazards-Foley-review.wav',np.concatenate(summary))
print('Rendered',len(edits),'recorded cues at original authored lengths.')
