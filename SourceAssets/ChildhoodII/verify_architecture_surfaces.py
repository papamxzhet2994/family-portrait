"""Offline material/texture/mesh integrity checks for this architecture pass."""
import json,re,subprocess
from pathlib import Path
import numpy as np
from PIL import Image
from refine_architecture_surfaces import RECORDS

BASE="e42c3d5"
def old(p):return subprocess.check_output(["git","show",BASE+":"+str(p)]).decode()
def guid(text):return re.search(r"(?m)^guid: (\w+)$",text)[1]
def texslot(text,slot):
    return re.search(r"- "+re.escape(slot)+r":\n(?:        .*\n){3}",text)[0]
report=[]
new_guids=set()
for folder,name,_,_ in RECORDS:
    material=folder/(name+".mat");original=old(material);changed=material.read_text()
    assert guid(old(material.with_suffix(".mat.meta")))==guid(material.with_suffix(".mat.meta").read_text())
    assert "_NORMALMAP" in changed and "_METALLICSPECGLOSSMAP" in changed
    assert texslot(original,"_BaseMap")==texslot(changed,"_BaseMap")
    assert texslot(original,"_MainTex")==texslot(changed,"_MainTex")
    assert re.search(r"_BaseColor: .*",original)[0]==re.search(r"_BaseColor: .*",changed)[0]
    maps={}
    for suffix in (""," Normal"," Smoothness"):
        p=folder/(name+suffix+".png");meta=p.with_suffix(".png.meta")
        raw=meta.read_text();g=guid(raw)
        assert g not in new_guids;new_guids.add(g)
        if suffix=="":assert g==guid(old(meta))
        else:
            assert f"guid: {g}, type: 3" in changed
        assert "enableMipMap: 1" in raw and "filterMode: 2" in raw and "aniso: 8" in raw
        assert "maxTextureSize: 1024" in raw and "textureCompression: 1" in raw
        assert f"sRGBTexture: {int(not suffix)}" in raw
        assert f"textureType: {int(suffix==' Normal')}" in raw
        im=np.asarray(Image.open(p),np.float64)
        assert im.shape==(1024,1024,4 if suffix==" Smoothness" else 3)
        if suffix==" Normal":
            norm=im/127.5-1
            assert np.max(abs(np.linalg.norm(norm,axis=2)-1))<.015
            assert np.mean(norm[:,:,2])>.94
        if suffix==" Smoothness":
            assert (im[:,:,:3]==0).all() and np.ptp(im[:,:,3])>5
        seam=max(float(np.mean(abs(im[0]-im[-1]))),float(np.mean(abs(im[:,0]-im[:,-1]))))
        interior=max(float(np.mean(abs(np.diff(im,axis=0)),axis=(1,2)).max()),float(np.mean(abs(np.diff(im,axis=1)),axis=(0,2)).max()))
        # A grout groove can cross the wrap edge; its opposite-facing normals
        # must not produce a greater discontinuity than interior grooves.
        assert seam<=interior+.5,(name,suffix,seam,interior)
        maps[suffix or " BaseMap"]={"bytes":p.stat().st_size,"boundary_mean_absolute_delta":round(seam,3)}
    report.append({"material":name,"maps":maps})
# Exact native mesh positions, normals, UVs and index buffer survived tangent patch.
f=Path("Assets/_Game/Floors/ChildhoodII/Tableaux/Water path-Watermarked parquet.asset")
a=old(f);b=f.read_text()
def vertices(s,size):return np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)",s)[1]),'<f4').reshape(-1,size)
v=vertices(a,8);v2=vertices(b,12)
assert np.array_equal(v[:,:6],v2[:,:6]) and np.array_equal(v[:,6:],v2[:,10:])
assert np.allclose(np.linalg.norm(v2[:,6:9],axis=1),1) and np.all(abs(v2[:,9])==1)
assert np.max(abs(np.sum(v2[:,3:6]*v2[:,6:9],axis=1)))<1e-5
assert re.search(r"m_IndexBuffer: .*",a)[0]==re.search(r"m_IndexBuffer: .*",b)[0]
assert re.findall(r"m_(?:Center|Extent): .*",a)==re.findall(r"m_(?:Center|Extent): .*",b)
assert re.search(r"m_DataSize: (\d+)",b)[1]==str(v2.nbytes)
print(json.dumps({"materials":report,"normal_map_vertices":len(v2),"native_index_count":24},indent=2))
