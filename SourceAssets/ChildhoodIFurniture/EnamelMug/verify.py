"""Reimport legacy and generated FBX: exact bounds, support, actual hollow cavity and handle opening."""
import bpy,bmesh,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='EnamelMug'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Household/EnamelMug.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/EnamelMug/Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6,(b,ob)
assert len(m.materials)==1 and m.materials[0].name=='FPR_EnamelMug'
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
assert len(parts)==2,len(parts)
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold; parts',len(parts))
bv=BVHTree.FromBMesh(bm);base=[]
for x,y in [(-.03,0),(.03,0),(0,-.03),(0,.03),(0,0)]:
 q,*_=bv.ray_cast(Vector((x,y,-.02)),Vector((0,0,1)),.15);assert q and abs(q.z)<2e-6,(x,y,q);base.append(q.z)
print('support ray hits',base)
# Mouth truly open: five downward rays meet cavity floor, not top cap/handle.
for x,y in [(-.03,0),(.03,0),(0,-.03),(0,.03),(0,0)]:
 q,*_=bv.ray_cast(Vector((x,y,.15)),Vector((0,0,-1)),.2);assert q and .006<q.z<.009,(x,y,q)
print('5 real unobstructed cavity-floor rays')
q,n,*_=bv.ray_cast(Vector((0,0,.09)),Vector((0,0,-1)),.12);assert q and n.z>.98
for z in [.02,.04,.06,.08]:
 q,n,*_=bv.ray_cast(Vector((0,0,z)),Vector((1,0,0)),.07);assert q and .046<q.x<.051 and n.x<-.96,(z,q,n)
print('Cavity floor normal up and four inner wall normals point into cavity')
# Sample material at actual inward-facing wall ray hits rather than inspecting atlas alone.
tree=BVHTree.FromPolygons(v,[tuple(t.vertices)for t in m.loop_triangles],all_triangles=True)
img=bpy.data.images.load(str(root/'Assets/_Game/Resources/ChildhoodIFurniture/EnamelMug/EnamelColor.png'));w,h=img.size
brightness=[]
for z in [.02,.04,.06,.08]:
 p,n,k,_=tree.ray_cast(Vector((0,0,z)),Vector((1,0,0)),.07)
 tri=m.loop_triangles[k];a,b,c=[v[j]for j in tri.vertices];u0,u1,u2=[uv[i].uv for i in tri.loops]
 e0=b-a;e1=c-a;e2=p-a;d00=e0.dot(e0);d01=e0.dot(e1);d11=e1.dot(e1);d20=e2.dot(e0);d21=e2.dot(e1);den=d00*d11-d01*d01;wb=(d11*d20-d01*d21)/den;wc=(d00*d21-d01*d20)/den;U=u0*(1-wb-wc)+u1*wb+u2*wc
 assert U.x>.5 and U.y<.5,(z,U)
 px,py=round(U.x*(w-1)),round(U.y*(h-1));r,g,b0,_=img.pixels[(py*w+px)*4:(py*w+px)*4+4];brightness.append((r+g+b0)/3)
assert brightness[0]<brightness[-1]-.12,brightness
print('Actual FBX inner wall UV ray sampled luminance lower -> upper',brightness)
# Real open handle aperture; five side rays pass through, surrounded by actual strap.
for x,z in [(-.073,.055),(-.082,.055),(-.065,.055),(-.073,.045),(-.073,.065)]:
 q,*_=bv.ray_cast(Vector((x,.03,z)),Vector((0,-1,0)),.06);assert q is None,(x,z,q)
print('5 real unobstructed handle-hole rays')
for x,z in [(-.097,.055),(-.073,.085),(-.073,.025)]:
 q,*_=bv.ray_cast(Vector((x,.03,z)),Vector((0,-1,0)),.06);assert q,(x,z)
print('3 actual handle strap boundary rays; PASS')
