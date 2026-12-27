"""Run with `blender -b --python SourceAssets/SchoolI/VerifyBlenderDoorPass.py`.
Compare raw original/replacement FBX unit conventions, axis, origin and bounds.
"""
import bpy,pathlib,re,math
from io_scene_fbx import parse_fbx
R=pathlib.Path(__file__).resolve().parents[2];orig=R/'Assets/_Game/Art/Environment/Childhood/Models';new=R/'Assets/_Game/Floors/SchoolI/Resources/SchoolI/Doors';pairs={'Door':'SchoolDoorLeaf','DoorCut':'SchoolDoorLeafCut','DoorFrame':'SchoolDoorFrame','DoorFrameCut':'SchoolDoorFrameCut','WallPlinth':'SchoolWallInfillPlinth','WallStraight':'SchoolWallInfillUpper'}
def data(path):
 f,_=parse_fbx.parse(str(path));axes={};rot=[];raw=[]
 for elem in f.elems:
  if elem.id==b'GlobalSettings':
   for e in elem.elems:
    for p in e.elems:
     if p.props[0] in (b'UpAxis',b'UpAxisSign',b'FrontAxis',b'FrontAxisSign',b'CoordAxis',b'CoordAxisSign',b'UnitScaleFactor'):axes[p.props[0]]=p.props[-1]
  if elem.id==b'Objects':
   for o in elem.elems:
    if o.id==b'Model':
     for child in o.elems:
      for p in child.elems:
       if p.id==b'P' and p.props[0]==b'Lcl Rotation':rot.append(p.props[-3:])
    if o.id==b'Geometry':
     for child in o.elems:
      if child.id==b'Vertices':raw.extend(child.props[0])
 assert len(rot)==1 and len(raw)%3==0,(path,rot,len(raw))
 points=list(zip(raw[::3],raw[1::3],raw[2::3]));bounds=([min(v[i] for v in points) for i in range(3)],[max(v[i] for v in points) for i in range(3)])
 return axes,rot,bounds
for n,m in pairs.items():
 a,b=data(orig/(n+'.fbx')),data(new/(m+'.fbx'))
 assert a[0]==b[0],(n,a[0],b[0]);assert max(abs(i-j)for i,j in zip(a[1][0],b[1][0]))<.001,(n,a[1],b[1]);
 error=max(abs(i-j)for A,B in zip(a[2],b[2]) for i,j in zip(A,B));assert error<.000005,(n,a[2],b[2],error)
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);[bpy.data.materials.remove(m) for m in list(bpy.data.materials)];bpy.ops.import_scene.fbx(filepath=str(new/(m+'.fbx')))
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(meshes)==1,(n,meshes);obj=meshes[0];meta=(new/(m+'.fbx.meta')).read_text();materials=[mat.name for mat in obj.data.materials];remaps=re.findall(r'      name: ([^\n]+)\n    second:',meta);assert materials==remaps,(m,materials,remaps)
 for mn in remaps:
  source=R/'Assets/_Game/Floors/SchoolI/Materials'/f'{mn}.mat.meta';g=re.search(r'^guid: (\w+)',source.read_text(),re.M)[1];assert g in meta
 tri=sum(len(p.vertices)-2 for p in obj.data.polygons);assert tri<6000
 print(n,m,'raw FBX AABB max error',round(error,8),'triangles',tri,'materials',remaps)
