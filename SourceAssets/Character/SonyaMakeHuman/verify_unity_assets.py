import sys,re,json,hashlib
from pathlib import Path
v=Path(sys.argv[1]);st=v/'Integration';allfiles=list(p for p in st.rglob('*') if p.is_file());guids={};refs={};fbx=st/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx.meta';meta=fbx.read_text();assert 'guid: c71db20501b049bfbf8a7fae6a1c8d60' in meta
for p in allfiles:
 if p.suffix=='.meta':
  g=re.search(r'^guid: ([0-9a-f]{32})',p.read_text(),re.M).group(1);assert g not in guids,(p,guids[g]);guids[g]=str(p.relative_to(st))
for m in (st/'Assets/_Game/Art/Materials/SonyaMakeHuman').glob('*.mat'):
 s=m.read_text();tex=re.findall(r'm_Texture: \{fileID: 2800000, guid: ([0-9a-f]{32}), type: 3\}',s);assert all(g in guids for g in tex);refs[m.stem]=tex
remap=re.findall(r'    second: \{fileID: 2100000, guid: ([0-9a-f]{32}), type: 2\}',meta);assert len(remap)==11 and all(g in guids for g in remap);assert len(refs)==11
for png in (st/'Assets/_Game/Art/Materials/SonyaMakeHuman/Textures').glob('*.png'):assert png.read_bytes()[:8]==b'\x89PNG\r\n\x1a\n';assert png.with_name(png.name+'.meta').is_file()
manifest=[{'path':p.relative_to(st).as_posix(),'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for p in sorted(allfiles)];(v/'Source'/'integration_files.json').write_text(json.dumps(manifest,indent=2));print('PASS',len(allfiles),'files',sum(f['bytes'] for f in manifest),'bytes',len(guids),'unique meta IDs',len(remap),'material remaps')
