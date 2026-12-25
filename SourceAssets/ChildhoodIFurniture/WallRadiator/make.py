"""Wall-mounted cast-iron sectional radiator. 12 hollow castings plus
manifold collars, shutoff valve and wall-return pipe, explicit geometry and
texture atlas; exact old root origin and AABB, +Y front Z up."""
import bpy,math,sys,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_WallRadiator');m.use_nodes=True
nodes=m.node_tree.nodes;l=m.node_tree.links;bs=nodes.get('Principled BSDF')
img=nodes.new('ShaderNodeTexImage');img.image=bpy.data.images.load(str(out/'EnamelAlbedo.png'));l.new(img.outputs['Color'],bs.inputs['Base Color'])
bs.inputs['Roughness'].default_value=.60
objects=[]
def mesh(name,v,f,tile=0,ftiles=None):
 d=bpy.data.meshes.new(name);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);d.materials.append(m)
 for p in d.polygons:p.use_smooth=len(p.vertices)==4
 objects.append((o,tile,ftiles));return o
# Cast ring contour. Thick lobed exterior at the collectors, with a large
# actual arched passage visible through each section; no face across opening.
N=32
def section(cx,i):
    v=[];f=[];ft=[]
    # contour axes local Y/Z, slightly flattened elliptical crowns
    # ring profiles bevel gently from outer edge across thickness into cavity
    ringprofiles=[(1,0),(.97,.69),(.90,1),(.72,1),(.16,1),(0,.67),(0,0),(0,-.67),(.16,-1),(.72,-1),(.90,-1),(.97,-.69)]
    # outside contour, inside is narrow true oblong casting aperture.
    for a,sx in ringprofiles:
      for j in range(N):
        t=math.tau*j/N
        c,si=math.cos(t),math.sin(t)
        # superellipse 2.85, smooth ellipsoidal cross section with soft belling at ends
        yout=.095+math.copysign(abs(c)**.72,c)*(.075+.005*abs(si))
        zout=.26+math.copysign(abs(si)**.82,si)*.245
        yin=.095+math.copysign(abs(c)**.77,c)*.029
        zin=.26+math.copysign(abs(si)**.82,si)*.168
        y=yin+(yout-yin)*a;z=zin+(zout-zin)*a
        width=.0285+.0060*min(1,(abs(z-.26)/.22)**2)
        # bulbous sides, each section subtly imperfect but same envelope.
        x=cx+sx*width
        v.append((x,y,z))
    for k in range(len(ringprofiles)):
      kk=(k+1)%len(ringprofiles)
      for j in range(N):
        jj=(j+1)%N
        f.append((k*N+j,k*N+jj,kk*N+jj,kk*N+j))
        ft.append(1 if k in (3,4,5,6,7,8) else 0)
    return mesh('FP_CastSection_%02d'%i,v,f,0,ft)
for i in range(12):section(-.4565+.083*i,i)
# Round shaped connector along straight axis; end caps hidden at intersections.
def lathe(name,centers,radii,tile=0,n=16,profile_tiles=None):
 v=[];f=[];ft=[]
 centers=[Vector(q) for q in centers]
 for i,(p,r) in enumerate(zip(centers,radii)):
   a=(centers[min(i+1,len(centers)-1)]-centers[max(0,i-1)]).normalized()
   ref=Vector((0,0,1)) if abs(a.z)<.9 else Vector((0,1,0))
   u=a.cross(ref).normalized();w=a.cross(u).normalized()
   for j in range(n):
    t=j*math.tau/n; v.append(tuple(p+r*(math.cos(t)*u+math.sin(t)*w)))
 for i in range(len(centers)-1):
  for j in range(n):
   jj=(j+1)%n;f.append((i*n+j,i*n+jj,(i+1)*n+jj,(i+1)*n+j))
   ft.append(profile_tiles[i] if profile_tiles else tile)
 f.extend((tuple(reversed(range(n))),tuple((len(centers)-1)*n+j for j in range(n))))
 ft.extend((tile,tile))
 return mesh(name,v,f,tile,ft)
# Manifolds hidden inside collector lobes but visible at the inter-section seams.
for z in [.085,.435]:
 lathe('FP_FlowCollector', [(-.501,.095,z),(-.49,.095,z),(.49,.095,z),(.515,.095,z),(.53,.095,z)], [.021,.031,.031,.026,.020],1)
 for i in range(11):
  cx=-.415+.083*i
  lathe('FP_Collar_%02d'%i,[(cx-.010,.095,z),(cx-.006,.095,z),(cx+.006,.095,z),(cx+.010,.095,z)],[.034,.038,.038,.034],1,n=14)
# Return elbow to wall, continuous swept profile. Valve on top inlet and
# plugged service cap on opposite side. All hardware remains within old mount.
for z in [.085,.435]:
 lathe('FP_InletNipple',[(-.53,.095,z),(-.507,.095,z),(-.481,.095,z)],[.023,.022,.021],3)
 lathe('FP_UnionHex',[(-.562,.095,z),(-.555,.095,z),(-.534,.095,z),(-.53,.095,z)],[.030,.035,.035,.028],2,n=6)
 lathe('FP_WallElbow',[(-.618,-.022,z),(-.618,.018,z),(-.612,.050,z),(-.595,.074,z),(-.575,.090,z),(-.554,.095,z)],[.019,.019,.019,.019,.019,.019],1,n=16)
# Top valve body and bonnet spindle are integral, not separate gameplay parts.
lathe('FP_ValveBody',[(-.594,.095,.435),(-.586,.095,.435),(-.575,.095,.435),(-.555,.095,.435)],[.022,.031,.031,.025],2,n=14)
lathe('FP_ValveSpindle',[(-.582,.095,.448),(-.582,.095,.465),(-.582,.095,.475),(-.582,.095,.491)],[.023,.018,.010,.008],2,n=12)
# Six-lobed old shutoff wheel, actual ring with spokes suggested through shape.
def wheel():
 n=36;v=[];f=[];cx=-.582;cy=.095
 for zz,r in [(.481,1),(.489,1),(.494,.88),(.494,.50),(.489,.46),(.481,.46)]:
  for j in range(n):
   t=math.tau*j/n;rad=.033*r*(1+.095*math.cos(6*t) if r>.7 else 1); v.append((cx+rad*math.cos(t),cy+rad*math.sin(t),zz))
 for i in range(6):
  for j in range(n):f.append((i*n+j,i*n+(j+1)%n,((i+1)%6)*n+(j+1)%n,((i+1)%6)*n+j))
 mesh('FP_ValveWheel',v,f,3)
 for t in (0,math.tau/3,math.tau*2/3):
  lathe('FP_ValveSpoke',[(cx+.009*math.cos(t),cy+.009*math.sin(t),.488),(cx+.028*math.cos(t),cy+.028*math.sin(t),.488)],[.0055,.005],3,n=8)
wheel()
# UV: preserve per radiator part, each panel has distinct patina generated by
# shifting its texture sample across the same atlas quadrant.
for o,tile,ft in objects:
 d=o.data;uv=d.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in d.vertices]
 mn=[min(v[k] for v in world) for k in range(3)];mx=[max(v[k] for v in world) for k in range(3)]
 for p in d.polygons:
  tex=ft[p.index] if ft else tile
  ax=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=ax]
  u=axes[0];vv=axes[1]
  for li in p.loop_indices:
   co=world[d.loops[li].vertex_index]
   a=(co[u]-mn[u])/max(mx[u]-mn[u],1e-8);b=(co[vv]-mn[vv])/max(mx[vv]-mn[vv],1e-8)
   ox=(tex%2)*.5;oy=(1-tex//2)*.5
   uv.data[li].uv=(ox+.009+.482*a,oy+.009+.482*b)
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0][0];bpy.ops.object.join();o=bpy.context.object
o.name='FP_WallRadiator';o.data.name='FP_WallRadiator'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
d=o.data
# Match imported geometry to legacy AABB entirely in legacy coordinates.
# A minute affine correction preserves wall depth and contact bounds.
lo=[min(v.co[k] for v in d.vertices) for k in range(3)]
hi=[max(v.co[k] for v in d.vertices) for k in range(3)]
targetlo=[-.638607382774353,-.02199995145201683,.01499997265636921]
targethi=[.5299999713897705,.17500007152557373,.5049999952316284]
for v in d.vertices:
 for k in range(3):v.co[k]=targetlo[k]+(v.co[k]-lo[k])/(hi[k]-lo[k])*(targethi[k]-targetlo[k])
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
t=o.modifiers.new('Triangulate for Unity','TRIANGULATE');t.ngon_method='BEAUTY';t.quad_method='BEAUTY';bpy.ops.object.modifier_apply(modifier=t.name);d=o.data;d.calc_loop_triangles()
assert min(t.area for t in d.loop_triangles)>1e-12
print('triangles',len(d.loop_triangles),'minArea',min(t.area for t in d.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
