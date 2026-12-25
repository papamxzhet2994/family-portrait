"""Reimport authored and legacy FBX; verify actual fit, physical supports, checker coordinates and pawn positions."""
import bpy,bmesh,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='BoardGame'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Toys/BoardGame.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/BoardGame/Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6
assert len(m.materials)==1 and m.materials[0].name=='FPR_BoardGame'
assert min(t.area for t in m.loop_triangles)>1e-12
assert len(m.uv_layers)==1 and all(math.isfinite(x)and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
uv=m.uv_layers[0].data;areas=[]
for t in m.loop_triangles:
 a,b0,c=[uv[i].uv for i in t.loops];areas.append(abs((b0.x-a.x)*(c.y-a.y)-(b0.y-a.y)*(c.x-a.x))/2)
assert min(areas)>1e-12,min(areas)
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
assert all(e.is_manifold for e in bm.edges),sum(not e.is_manifold for e in bm.edges)
seen=set();parts=[]
for q in bm.verts:
 if q in seen:continue
 st=[q];ss=set([q])
 while st:
  q0=st.pop()
  for e in q0.link_edges:
   k=e.other_vert(q0)
   if k not in ss:ss.add(k);st.append(k)
 seen|=ss;parts.append(ss)
assert len(parts)==6,len(parts)
def box(s):return [(min(v.co[k]for v in s),max(v.co[k]for v in s))for k in range(3)]
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold; parts',len(parts))
for s in parts:print('Part',len(s),box(s))
bv=BVHTree.FromBMesh(bm);base=[]
for x,y in [(-.15,-.11),(-.15,.11),(.15,-.11),(.15,.11),(0,0)]:
 q,*_=bv.ray_cast(Vector((x,y,-.02)),Vector((0,0,1)),.15);assert q and abs(q.z-.0005)<2e-6,(x,y,q);base.append(q.z)
print('support ray hits',base)
for x,y in [(.126,-.08),(.036,.08),(-.11,.056)]:
 assert any(max(abs(a-b)for (a,c),b in zip(box(s),(x-.015,y-.015,.036)))<2e-6 and max(abs(c-b)for (a,c),b in zip(box(s),(x+.015,y+.015,.089)))<2e-6 for s in parts)
 q,*_=bv.ray_cast(Vector((x,y,.15)),Vector((0,0,-1)),.2);assert q and abs(q.z-.089)<2e-6
print('Three pawn centers, footprints, base and top heights exact')
# Use actual triangles/UVs of the flat inlaid play face, not texture-only assertions.
tris=[];verts=[]
for t in m.loop_triangles:
 xyz=[v[j]for j in t.vertices];uvs=[uv[j].uv.copy()for j in t.loops]
 if all(abs(q.z-.036)<1e-6 for q in xyz) and all(tu.x<.5 for tu in uvs):
  offset=len(verts);verts.extend(xyz);tris.append((tuple(range(offset,offset+3)),uvs,xyz))
assert tris
tree=BVHTree.FromPolygons(verts,[t[0]for t in tris],all_triangles=True)
img=bpy.data.images.load(str(root/'Assets/_Game/Resources/ChildhoodIFurniture/BoardGame/BoardVeneer.png'));w,h=img.size
count=[0,0]
def bary(p,a,b,c):
 v0=b-a;v1=c-a;v2=p-a;d00=v0.dot(v0);d01=v0.dot(v1);d11=v1.dot(v1);d20=v2.dot(v0);d21=v2.dot(v1);f=d00*d11-d01*d01;v=(d11*d20-d01*d21)/f;w=(d00*d21-d01*d20)/f;return 1-v-w,v,w
for i in range(8):
 for j in range(8):
  x=-.154+.044*i;y=-.1225+.035*j;p,_,k,_=tree.ray_cast(Vector((x,y,.1)),Vector((0,0,-1)),.2);assert p and abs(p.z-.036)<2e-6,(i,j,p)
  _,uvs,xyz=tris[k];wa,wb,wc=bary(p,*xyz);U=uvs[0]*wa+uvs[1]*wb+uvs[2]*wc
  px,py=round(U.x*(w-1)),round(U.y*(h-1));r,g,_,_=img.pixels[(py*w+px)*4:(py*w+px)*4+4];dark=g/r<.66;assert dark==((i+j)%2==0),(i,j,r,g,U);count[dark]+=1
print('All 64 actual top checker rays: dark/light',count,'PASS')
