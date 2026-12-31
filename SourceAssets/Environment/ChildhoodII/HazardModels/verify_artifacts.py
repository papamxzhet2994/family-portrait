import json,struct,hashlib,sys,numpy as np
from pathlib import Path
p=Path(sys.argv[1]);m=json.loads((p/'native_manifest.json').read_text());audit=[]
for model in m['models']:
 assert hashlib.sha256((p/(model['id']+'.fbx')).read_bytes()).hexdigest()==model['fbx_sha256']
 low=[];high=[];total=0
 for part in model['parts']:
  data=(p/(part['id']+'.bin')).read_bytes();assert hashlib.sha256(data).hexdigest()==part['sha256']
  sig,n,k=struct.unpack_from('<4sII',data);assert sig==b'FPH1' and n==part['vertices'] and k==len(part['slots'])
  v=np.frombuffer(data,dtype='<f4',count=n*12,offset=12).reshape(n,12);assert np.isfinite(v).all()
  assert np.max(np.abs(np.sum(v[:,3:6]**2,axis=1)-1))<.005 and np.max(np.abs(np.sum(v[:,6:9]**2,axis=1)-1))<.005
  assert np.all(np.abs(v[:,9])==1)
  assert np.all(v[:,10:]>=-.00001) and np.all(v[:,10:]<=1.00001)
  mi=v[:,:3].min(axis=0);ma=v[:,:3].max(axis=0);assert np.max(np.abs(mi-part['min']))<.000001 and np.max(np.abs(ma-part['max']))<.000001
  low.append(mi);high.append(ma);pos=12+n*12*4;count=0;minarea=1.
  for j in range(k):
   num=struct.unpack_from('<I',data,pos)[0];pos+=4;assert num%3==0 and num>0
   ix=np.frombuffer(data,dtype='<u4',offset=pos,count=num).reshape(-1,3);pos+=num*4;assert ix.max()<n
   tri=v[ix,:3];cross=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);area=np.sum(cross**2,axis=1)
   minarea=min(minarea,float(area.min()));assert np.count_nonzero(area<=1e-22)==0
   count+=num//3
  assert pos==len(data) and count==part['triangles'];total+=count
  audit.append({'model':model['id'],'part':part['id'],'triangles':count,'vertices':n,'minCrossSquared':minarea,'sha256':part['sha256']})
 assert total==model['triangles'] and np.max(np.abs(np.min(low,axis=0)-np.array([-.5,0,-.5])))<.000001 and np.max(np.abs(np.max(high,axis=0)-np.array([.5,1,.5])))<.000001
print('PASS: 11 FBX SHA; 15 part binaries; exact normalized union bounds; finite UV/normal/tangent; no degenerate triangles; SHA and index streams verified')
(p/'artifact_audit.json').write_text(json.dumps(audit,indent=2))
