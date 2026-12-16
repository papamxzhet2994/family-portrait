from pathlib import Path
import yaml,struct,json
import sys
a=Path(sys.argv[1])/'Assets'
def doc(p):return yaml.safe_load(p.read_text().split('\n',3)[3])['MonoBehaviour']
cfg=doc(a/'_Game/Settings/Childhood I Floor.asset')
refs={}
for p in a.rglob('*.asset.meta'):
 for l in p.read_text().splitlines()[:3]:
  if l.startswith('guid:'):refs[l.split()[1]]=Path(str(p)[:-5])
for k in ['templates','sonyaReplacementTemplates']:
 if k in cfg:cfg[k]=[doc(refs[v['guid']]) for v in cfg[k]]
def arr(o,k):
 # YAML may parse packed all-digit identifiers as integers; preserve via raw extraction in input.
 v=o[k]; b=bytes.fromhex(v);o[k]=list(struct.unpack('<'+'i'*(len(b)//4),b))
p=a/'_Game/Settings/Childhood I Floor.asset'
for k in ['costs','sizeWeights','balancedEarlySizes','balancedNormalSizes','balancedHardSizes']:
 o=cfg['encounters' if k=='costs' else 'proceduralEncounters']
 o[k]=next(l.split(':',1)[1].strip() for l in p.read_text().splitlines() if l.strip().startswith(k+':'))
 arr(o,k)
Path('assets.json').write_text(json.dumps({'cfg':cfg,'Normal':doc(a/'_Game/Resources/Difficulties/Normal.asset'),'Hard':doc(a/'_Game/Resources/Difficulties/Hard.asset')}))
