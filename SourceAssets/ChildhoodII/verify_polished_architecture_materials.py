"""Verify the second architecture finish pass against its source commit.
Run from repository root with numpy/Pillow. No Unity runtime is claimed here.
"""
from pathlib import Path
import json, re, subprocess, io
from collections import defaultdict
from PIL import Image
import numpy as np
from polish_architecture_materials import RECORDS

BASE='cf7d7e6dfe6450a35e58f9af8d1b1b915c4b1b28'
ROOT=Path('Assets/_Game/Floors/ChildhoodII')
def old(p):return subprocess.check_output(['git','show',BASE+':'+str(p)])
def guid(path):return re.search(r'(?m)^guid: (\w+)$',path.read_text())[1]
def slot(text,name):return re.search(r'- '+re.escape(name)+r':\n\s+m_Texture: \{fileID: \d+, guid: (\w+)',text)[1]

def boundary(a):
    a=a.astype(np.float32)
    seam=max(float(np.mean(abs(a[0]-a[-1]))),float(np.mean(abs(a[:,0]-a[:,-1]))))
    interior=max(float(np.mean(abs(np.diff(a,axis=0)),axis=(1,2)).max()),float(np.mean(abs(np.diff(a,axis=1)),axis=(0,2)).max()))
    assert seam<=interior+.5,(seam,interior)
    return round(seam,3)

report=[]; families={}; all_guids=set()
for folder,name,_,_ in RECORDS:
    mat=folder/(name+'.mat'); material=mat.read_text()
    assert mat.read_bytes()==old(mat),name
    assert mat.with_suffix('.mat.meta').read_bytes()==old(mat.with_suffix('.mat.meta'))
    refs=[]; metrics={}
    for suffix in ('',' Normal',' Smoothness'):
        p=folder/(name+suffix+'.png');meta=p.with_suffix('.png.meta');m=meta.read_text()
        assert meta.read_bytes()==old(meta),meta
        g=guid(meta);assert g not in all_guids;all_guids.add(g);refs.append(g)
        assert f'guid: {g}, type: 3' in material
        for requirement in ('enableMipMap: 1','filterMode: 2','aniso: 8','maxTextureSize: 1024','textureCompression: 1',f'sRGBTexture: {int(not suffix)}',f'textureType: {int(suffix==" Normal")}'):
            assert requirement in m,(p,requirement)
        a=np.array(Image.open(p));b=np.array(Image.open(io.BytesIO(old(p))))
        assert a.shape==b.shape==(1024,1024,4 if suffix==' Smoothness' else 3)
        assert not np.array_equal(a,b),p
        info={'old_bytes':len(old(p)),'new_bytes':p.stat().st_size,'seam_mean_delta':boundary(a)}
        if suffix==' Normal':
            v=a.astype(np.float32)/127.5-1
            assert np.max(abs(np.linalg.norm(v,axis=2)-1))<.015
            assert v[:,:,2].mean()>.94
            info['mean_normal_z']=round(float(v[:,:,2].mean()),4)
        elif suffix==' Smoothness':
            assert np.all(a[:,:,:3]==0) and np.ptp(a[:,:,3])>5
            info['smoothness_5_95']=np.round(np.percentile(a[:,:,3]/255,[5,95]),3).tolist()
        else:
            info['albedo_std_before']=np.round(b.std(axis=(0,1)),2).tolist()
            info['albedo_std_after']=np.round(a.std(axis=(0,1)),2).tolist()
        metrics[suffix or ' Albedo']=info
    families[tuple(refs)]=name
    report.append({'family':name,'maps':metrics})

aliases=defaultdict(list)
for mat in ROOT.rglob('*.mat'):
    txt=mat.read_text()
    try: refs=tuple(slot(txt,s) for s in ('_BaseMap','_BumpMap','_MetallicGlossMap'))
    except (TypeError,IndexError): continue
    if refs in families:
        assert mat.read_bytes()==old(mat),mat
        aliases[families[refs]].append(str(mat.relative_to(ROOT)))
assert sum(len(v) for v in aliases.values())>=18,aliases
# Within this floor, only the intended texture maps and source files changed.
# Other floors or shared lighting may have been published alongside this pass.
modified=subprocess.check_output(['git','diff','--name-only',BASE,'--',str(ROOT),'SourceAssets/ChildhoodII'],text=True).splitlines()
assert all(x.startswith('Assets/_Game/Floors/ChildhoodII/') and x.endswith('.png') or x.startswith('SourceAssets/ChildhoodII/') for x in modified),modified
print(json.dumps({'base':BASE,'native_unity_executed':False,'families':report,'shared_materials':aliases,
                  'unique_texture_guids':len(all_guids),'total_material_users':sum(map(len,aliases.values()))},indent=2))
