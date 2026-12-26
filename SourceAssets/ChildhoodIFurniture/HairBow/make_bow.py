"""Generate vintage sewn fabric hair bow in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 HairBow.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/HairBow'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_HairBow_Cloth',.77,0.),('FP_HairBow_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'BowShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'BowNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='HairBow Atlas')
 xyzmin=[min(v[i] for v in verts) for i in range(3)];xyzmax=[max(v[i] for v in verts) for i in range(3)]
 for p in data.polygons:
    p.use_smooth=smooth
    if uvaxes: axes=uvaxes
    else:
      dom=max(range(3),key=lambda i:abs(p.normal[i]));axes=((1,2),(0,2),(0,1))[dom]
    for li in p.loop_indices:
      co=data.vertices[data.loops[li].vertex_index].co
      f=(co[axes[0]]-xyzmin[axes[0]])/max(1e-7,xyzmax[axes[0]]-xyzmin[axes[0]])
      g=(co[axes[1]]-xyzmin[axes[1]])/max(1e-7,xyzmax[axes[1]]-xyzmin[axes[1]])
      uv.data[li].uv=((cell%4+.03+.94*f)/4,(cell//4+.03+.94*g)/2)
 return o
def uvcell(u,v,cell):return ((cell%4+.03+.94*u)/4,(cell//4+.03+.94*v)/2)
# Ribbon cloth here is a looped thickened sheet, not a solid block.
# Preserve the legacy sage-green bow body and contrasting burgundy cinch.
def catmull(points,t):
 n=len(points);q=t*n;i=int(q)%n;u=q-int(q)
 a,b,c,d=[Vector(points[(i+k)%n]) for k in [-1,0,1,2]]
 return .5*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u)
def tube(name,pts,r,cell,closed=False,sections=6,axis=(0,0,1)):
 p=[Vector(x) for x in pts];v=[];f=[];axis=Vector(axis)
 for i,c in enumerate(p):
  t=(p[(i+1)%len(p)]-p[(i-1)%len(p)]).normalized() if closed else (p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
  b=t.cross(axis)
  if b.length<.05:b=t.cross(Vector((0,1,0)))
  b.normalize();n=t.cross(b).normalized()
  for j in range(sections):
   a=2*pi*j/sections;v.append(tuple(c+r*(b*cos(a)+n*sin(a))))
 for i in range(len(p) if closed else len(p)-1):
  for j in range(sections):
   a=i*sections+j;b=i*sections+(j+1)%sections;c=((i+1)%len(p))*sections+(j+1)%sections;d=((i+1)%len(p))*sections+j
   f.append((a,b,c,d))
 if not closed:f.extend([tuple(reversed(range(sections))),tuple(range((len(p)-1)*sections,len(p)*sections))])
 return mesh(name,v,f,cell,0)
def ribbon(name,s,points,cell,thick=.0017,N=36,M=8):
 # points are x/y/z/half-height around the horizontal loop.
 # Front/back halves join at a physically curved outer fold; actual
 # opening between front and back is visible from elevated camera.
 def sample(t,u):
  p=catmull(points,t%1);c=Vector((s*p.x,p.y,p.z))
  pa=catmull(points,(t-.002)%1);pb=catmull(points,(t+.002)%1)
  tangent=Vector((s*(pb.x-pa.x),pb.y-pa.y,pb.z-pa.z)).normalized()
  lateral=Vector((0,0,1));normal=tangent.cross(lateral).normalized()
  # Local pleats near central stitch: broad natural fabric gathering
  # transitions outward into a softer folded wing, with tiny asymmetry.
  base=max(.006,p.w)
  z=c.z+base*u + .0021*sin(pi*u)*sin(t*5.2+s*.43)*(abs(p.x)/.1)
  fold=(1-min(1,abs(p.x)/.095))**1.4
  dr=.0026*sin(u*3.4*pi+s*.72)*fold + .0013*sin(t*2*pi+u*4.4)*(1-u*u)
  bend=.0011*sin(t*2*pi+s)*u*u
  c.z=z;c=c+normal*(dr+bend)
  return c,normal
 v=[];f=[]
 for side in [-1,1]:
  for i in range(N):
   t=i/N
   for j in range(M+1):
    u=-1+2*j/M;c,n=sample(t,u);v.append(tuple(c+side*n*thick/2))
 n=N*(M+1)
 for o in [0,n]:
  for i in range(N):
   for j in range(M):
    a=o+i*(M+1)+j;b=o+((i+1)%N)*(M+1)+j
    f.append((a,b,b+1,a+1))
 for i in range(N):
  for j in [0,M]:
   a=i*(M+1)+j;b=((i+1)%N)*(M+1)+j;f.append((a,b,b+n,a+n))
 ob=mesh(name,v,f,cell,0)
 # Periodic UV unwrap, respects cloth weave direction along ribbon path.
 uv=ob.data.uv_layers.active
 for p in ob.data.polygons:
  iseq=[(ob.data.loops[li].vertex_index%n)//(M+1) for li in p.loop_indices]
  seam=0 in iseq and N-1 in iseq
  for li in p.loop_indices:
   idx=ob.data.loops[li].vertex_index%n;i=idx//(M+1);j=idx%(M+1)
   uv.data[li].uv=uvcell(1 if seam and i==0 else i/N,j/M,cell)
 # Rolled narrow textile hems along both ribbon margins. These continue
 # around the back fold, so no wing looks like a cut-out flat plane.
 for edge in [-1,1]:
  pp=[sample(i/48,edge)[0] for i in range(48)]
  tube(name+' bound hem '+str(edge),pp,.00085,2,True,5,axis=(0,0,1))
  # short individual seam thread segments only near visible forward wing
  # margin, spaced irregularly instead of an oversized decorative stitch.
  for k in range(14):
   t=.020+k*.029
   a,n0=sample(t,edge*.94);b,n1=sample(t+.008,edge*.94)
   tube(name+' fine stitch '+str(edge)+' '+str(k),[a+n0*.0010,b+n1*.0010],.00037,2,False,5,axis=(0,0,1))
 return ob
# Two genuinely sewn loops, pleasantly asymmetrical. Right side smaller
# and slightly higher, left side lower, as in original trapezoidal wing.
left=[(.012,.012,.046,.014),(.044,.022,.048,.025),(.074,.019,.050,.031),(.096,.002,.048,.038),(.079,-.014,.050,.033),(.043,-.018,.048,.023),(.013,-.009,.046,.014),(.008,.002,.046,.011)]
right=[(.012,.012,.048,.014),(.043,.021,.049,.023),(.071,.018,.052,.029),(.091,.003,.051,.030),(.076,-.015,.051,.026),(.041,-.020,.050,.020),(.013,-.009,.048,.013),(.008,.002,.047,.011)]
ribbon('Left folded broad ribbon loop',-1,left,0)
ribbon('Right folded shorter ribbon loop',1,right,0)
# Wrapped burgundy fabric cinch: closed strap with an actual inner opening
# and diagonal pleats. It surrounds and gathers the green loop roots.
def knot():
 N=32;M=8;v=[];f=[]
 def sample(t,u):
  a=t*2*pi
  # softer slightly squashed rectangular cross-section like real cinched fabric
  y=.009+.0250*math.copysign(abs(cos(a))**.81,cos(a))
  z=.047+.0210*math.copysign(abs(sin(a))**.88,sin(a))
  x=.0167*u+.0035*sin(a+.7)*u + .0027*sin(a*2)
  # modest seam fold where the wrap crosses itself
  y+=.0017*sin(u*3*pi+.5)*max(0,cos(a))*(1-u*u)
  z+=.0019*sin(u*pi+a*.8)*cos(a)*(.6+.4*sin(a)**2)
  p=Vector((x,y,z));n=Vector((.10*u,cos(a),sin(a))).normalized()
  return p,n
 for side in [-1,1]:
  for i in range(N):
   t=i/N
   for j in range(M+1):
    u=-1+2*j/M;p,n=sample(t,u);v.append(tuple(p+n*side*.0011))
 n=N*(M+1)
 for off in [0,n]:
  for i in range(N):
   for j in range(M):
    a=off+i*(M+1)+j;b=off+((i+1)%N)*(M+1)+j;f.append((a,b,b+1,a+1))
 for i in range(N):
  for j in [0,M]:
   a=i*(M+1)+j;b=((i+1)%N)*(M+1)+j;f.append((a,b,b+n,a+n))
 ob=mesh('Folded burgundy center wrap',v,f,1,0)
 uv=ob.data.uv_layers.active
 for p in ob.data.polygons:
  iseq=[(ob.data.loops[li].vertex_index%n)//(M+1) for li in p.loop_indices];seam=0 in iseq and N-1 in iseq
  for li in p.loop_indices:
   idx=ob.data.loops[li].vertex_index%n;i=idx//(M+1);j=idx%(M+1)
   uv.data[li].uv=uvcell(j/M,1 if seam and i==0 else i/N,1)
 for s in [-1,1]:
  tube('Knot cloth-bound edge '+str(s),[sample(i/44,s)[0]for i in range(44)],.00085,3,True,5,axis=(1,0,0))
 # Tight little diagonal front fold line, sewn down through knot.
 for j in range(12):
  u=-.60+j*.11
  a,n0=sample(.02+.025*u,u);b,n1=sample(.022+.025*(u+.045),u+.045)
  tube('Fold securing knot stitch '+str(j),[a+n0*.0012,b+n1*.0012],.0004,3,False,5,axis=(0,0,1))
knot()
# Exact original thin geometry bounds, same old bottom support/pivot.
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_HairBow_Authored';o.data.name='FP_HairBow_Geometry'
mins=[-.0989999994635582,-.022499999031424522,.009999996051192284]
maxs=[.09399999678134918,.037500012665987015,.08900000154972076]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
