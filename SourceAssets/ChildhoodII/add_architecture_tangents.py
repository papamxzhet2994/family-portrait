"""One-time exact native mesh tangent patch for Water path, using existing position/normal/UV.

The authored tableaus' other meshes remain untouched. Unity author applies the same
RecalculateTangents operation when rebuilding this one material group.
"""
from pathlib import Path
import re
import numpy as np
P=Path("Assets/_Game/Floors/ChildhoodII/Tableaux/Water path-Watermarked parquet.asset")
s=P.read_text()
n=int(re.search(r"m_VertexCount: (\d+)",s)[1])
raw=bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)",s)[1])
base=np.frombuffer(raw,'<f4').reshape(n,-1)
if base.shape[1]==12:
    print("Tangents already present");exit()
assert base.shape[1]==8
indices=np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)",s)[1]),'<u2').reshape(-1,3)
t=np.zeros((n,3));b=np.zeros_like(t)
for i,j,k in indices:
    e1=base[j,:3]-base[i,:3];e2=base[k,:3]-base[i,:3]
    d1=base[j,6:]-base[i,6:];d2=base[k,6:]-base[i,6:]
    det=d1[0]*d2[1]-d1[1]*d2[0]
    assert abs(det)>1e-8
    ti=(e1*d2[1]-e2*d1[1])/det;bi=(e2*d1[0]-e1*d2[0])/det
    for v in (i,j,k):t[v]+=ti;b[v]+=bi
normal=base[:,3:6].astype(float)
t-=normal*np.sum(t*normal,axis=1,keepdims=True)
t/=np.linalg.norm(t,axis=1,keepdims=True)
w=np.sign(np.sum(np.cross(normal,t)*b,axis=1))
assert np.isfinite(t).all() and (abs(w)==1).all()
out=np.column_stack([base[:,:6],t,w,base[:,6:]]).astype('<f4')
assert np.array_equal(out[:,:6],base[:,:6]) and np.array_equal(out[:,10:],base[:,6:])
assert np.max(abs(np.sum(normal*t,axis=1)))<1e-5
ch=re.search(r"(m_Channels:\n)((?:    - stream:.*\n      offset:.*\n      format:.*\n      dimension:.*\n)+)",s)
channels=re.findall(r"    - stream: .*\n      offset: .*\n      format: .*\n      dimension: .*\n",ch[2])
assert len(channels)>=5 and 'dimension: 0' in channels[2] and 'offset: 24' in channels[4]
channels[2]="    - stream: 0\n      offset: 24\n      format: 0\n      dimension: 4\n"
channels[4]=channels[4].replace("offset: 24","offset: 40")
s=s[:ch.start(2)]+''.join(channels)+s[ch.end(2):]
s=re.sub(r"(m_DataSize: )\d+",rf"\g<1>{out.nbytes}",s)
s=re.sub(r"(_typelessdata: )[0-9a-f]+",r"\g<1>"+out.tobytes().hex(),s)
P.write_text(s)
print("Added normalized orthogonal tangent stream; original geometry unchanged;",n,"vertices")
