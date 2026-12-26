"""Hand-built Blender source for the recurring Memory Exit.
 Blender axes: X right, Y toward screen, Z up. Only the prop meshes export.
"""
import bpy, math, sys, os, random
from mathutils import Vector, Matrix
from pathlib import Path
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]); out.mkdir(parents=True,exist_ok=True)
ref=Path(sys.argv[sys.argv.index('--')+2])
preview=Path(sys.argv[sys.argv.index('--')+3])
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
bpy.context.preferences.view.use_translate_new_dataname=False
parts=[]; reel_groups=[]
def mat(name, color, rough=.42, metal=0,emit=None):
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1)
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
 if emit:p.inputs['Emission Color'].default_value=(*emit[0],1);p.inputs['Emission Strength'].default_value=emit[1]
 return m
surface=mat('MemoryExitSurface',(.4,.36,.28))
n=surface.node_tree.nodes;l=surface.node_tree.links;p=n.get('Principled BSDF')
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'ProjectorAlbedo.png'));im.image.pack();l.new(im.outputs['Color'],p.inputs['Base Color'])
pack=n.new('ShaderNodeTexImage');pack.image=bpy.data.images.load(str(out/'ProjectorSurface.png'));pack.image.colorspace_settings.name='Non-Color';pack.image.pack()
sep=n.new('ShaderNodeSeparateColor');l.new(pack.outputs['Color'],sep.inputs['Color']);l.new(sep.outputs['Red'],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(pack.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
screenmat=mat('MemoryExitProjection',(.7,.57,.39),.72)
n=screenmat.node_tree.nodes;l=screenmat.node_tree.links;p=n.get('Principled BSDF');pr=n.new('ShaderNodeTexImage');pr.image=bpy.data.images.load(str(ref));pr.image.pack()
l.new(pr.outputs['Color'],p.inputs['Base Color']);l.new(pr.outputs['Color'],p.inputs['Emission Color']);p.inputs['Emission Strength'].default_value=.9
lensmat=mat('MemoryExitLens',(.04,.09,.08),.14,.36,((.82,.52,.2),.8))
# All opaque parts share a UV atlas; give each its own local projection.
def apply(o):
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.select_set(False)
def bevel(o,amount=.012,segments=2):
 if amount<=0:return
 m=o.modifiers.new('Worn rounded edge','BEVEL');m.width=amount;m.segments=segments;m.limit_method='ANGLE'
 bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=m.name)
 n=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');n.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=n.name)
def reg(o,k,grain=None):
 o.data.materials.clear();o.data.materials.append(surface);parts.append((o,k,grain));return o
def box(name,loc,dimensions,k,bev=.012,rot=None,grain=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=dimensions;apply(o)
 if rot:o.rotation_euler=rot
 bevel(o,bev);return reg(o,k,grain)
def cyl(name,a,b,r1,k,r2=None,verts=32,bev=.004):
 a,b=Vector(a),Vector(b);delta=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=min(verts,32),radius1=r1,radius2=r1 if r2 is None else r2,depth=delta.length,location=(a+b)*.5)
 o=bpy.context.object;o.name=name;o.rotation_euler=delta.to_track_quat('Z','Y').to_euler()
 bevel(o,bev,1)
 for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
 return reg(o,k,'z')
def ring(name,center,normal,radius,tube,k):
 bpy.ops.mesh.primitive_torus_add(major_segments=28,minor_segments=6,location=center,major_radius=radius,minor_radius=tube)
 o=bpy.context.object;o.name=name;o.rotation_euler=Vector(normal).to_track_quat('Z','Y').to_euler()
 for f in o.data.polygons:f.use_smooth=True
 return reg(o,k)
def mesh(name,v,f,k=None,matref=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 if k is not None:reg(o,k)
 else:o.data.materials.append(matref)
 return o
def roundrect(w,d,r,n=5):
 pts=[]
 for cx,cy,start in [(w/2-r,d/2-r,0),(-w/2+r,d/2-r,pi/2),(-w/2+r,-d/2+r,pi),(w/2-r,-d/2+r,3*pi/2)]:
  for j in range(n):a=start+j*pi/(2*(n-1));pts.append((cx+r*cos(a),cy+r*sin(a)))
 return pts
def profile(name,levels,k):
 v=[];seq=20
 for z,w,d,r,offset in levels:v.extend([(x,y+offset,z) for x,y in roundrect(w,d,r)])
 f=[tuple(reversed(range(seq)))]
 for j in range(len(levels)-1):
  for i in range(seq):f.append((j*seq+i,j*seq+(i+1)%seq,(j+1)*seq+(i+1)%seq,(j+1)*seq+i))
 f.append(tuple(range((len(levels)-1)*seq,len(levels)*seq)))
 o=mesh(name,v,f,k)
 for face in o.data.polygons: face.use_smooth=len(face.vertices)==4
 bevel(o,.003,2)
 return o
# Screen rail, tension fabric and tripod. Feet spread behind the picture, where Adam does not need to walk.
Y=.64
centre=1.48
def plane(z):return Y+.29*(z-centre)
cyl('Telescopic steel screen column',(0,Y+.22,.10),(0,Y+.32,2.25),.035,2,verts=24)
cyl('Lower enamel sleeve',(0,Y+.18,.04),(0,Y+.18,.73),.052,1,verts=28)
for a in [0,2*pi/3,4*pi/3]:
 tip=(.54*cos(a),Y+.18+.28*sin(a),.045)
 cyl('Folding tripod leg',(0,Y+.18,.46),tip,.027,1,.022,24)
 cyl('Rubber tripod foot',(tip[0],tip[1],.012),(tip[0],tip[1],.065),.052,6,.044,24)
box('Screen height locking knob',(.041,Y+.18,.84),(.084,.045,.045),6,.01)
for z in [.70,2.26]:
 y=plane(z)
 cyl('Screen roller casing',(-1.11,y,z),(1.11,y,z),.052,1,verts=32)
 cyl('Roller clamp',(0,y,z),(0,Y+.32,z),.041,2,verts=16)
 for sign in [-1,1]:
  cyl('Roller plated cap',(sign*1.10,y,z),(sign*1.16,y,z),.062,2,verts=20)
  cyl('Worn binding',(sign*.94,y,z),(sign*1.01,y,z),.056,5,verts=20)
# Slightly bowed actual cloth mesh, folded hem behind the projection.
def cloth_grid(name,w,h,zc,y,k,proj=None):
 nx,nz=20,16;v=[];faces=[]
 for j in range(nz+1):
  zz=(j/nz-.5)*h
  for i in range(nx+1):
   xx=(i/nx-.5)*w
   wave=(.016*cos(xx*3)+.008*sin(xx*22+zz*3)+.008*sin(xx*37-zz))*sin(pi*j/nz)
   v.append((xx,y+wave+.29*zz,zc+zz-.024*(1-xx*xx)*sin(pi*j/nz)))
 for j in range(nz):
  for i in range(nx):
   q=j*(nx+1)+i;faces.append((q,q+1,q+nx+2,q+nx+1))
 o=mesh(name,v,faces,k,proj)
 if proj:
  uv=o.data.uv_layers.new(name='ScreenUV')
  for poly in o.data.polygons:
   for li in poly.loop_indices:
    idx=o.data.loops[li].vertex_index
    uv.data[li].uv=((idx%(nx+1))/nx,(idx//(nx+1))/nz)
 else:
  mod=o.modifiers.new('Canvas thickness','SOLIDIFY');mod.thickness=.006
  bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
cloth=cloth_grid('Cotton cloth with soft tension folds',2.16,1.56,centre,Y,4)
for sign in [-1,1]:
 box('Stitched dark edge',(sign*1.072,Y-.004,centre),(.025,.024,1.61),1,.003,(-math.atan(.29),0,0))
for x,z,skew in [(-1.01,2.16,.65),(1.02,.82,.78),(-1.02,2.09,.65)]:
 box('Frayed corner repair',(x,plane(z)-.024,z),(.183,.009,.047),3,.002,(-math.atan(.29),skew,0))
picture=cloth_grid('MemoryScreen',2.02,1.39,centre,Y-.018,None,screenmat)
# Low portable folding projector stand, shaped plywood platform and three braces.
px,py=-.61,-.77
stand_top=.56
table=profile('Worn shaped plywood table',[(.52,.68,.49,.065,0),(.535,.72,.52,.072,0),(.58,.72,.52,.072,0),(.59,.68,.49,.065,0)],3)
table.location=(px,py,0)
for sx,sy in [(-1,-1),(1,-1),(-1,1),(1,1)]:
 top=(px+sx*.25,py+sy*.17,.53);foot=(px+sx*.34,py+sy*.23,.045)
 cyl('Splayed folding stand tube',top,foot,.022,1,.018,24)
 cyl('Pressed rubber cap',(foot[0],foot[1],.015),(foot[0],foot[1],.052),.033,6,.028,20)
 cyl('Stand rivet', (top[0]-.028,top[1],top[2]-.05),(top[0]+.028,top[1],top[2]-.05),.021,2,verts=20)
for sy in [-1,1]:
 cyl('Crossed stand brace',(px-.29,py+sy*.19,.16),(px+.29,py+sy*.19,.46),.012,2,verts=20)
# Projector authored locally, pointing toward +Y; a curved cast shell with shoulder,
# separate lens rings, actual vent fins, glass and film transport.
part_start=len(parts)
profile('Cast projector shell',[(.0,.48,.34,.052,0),(.025,.50,.36,.06,0),(.16,.51,.36,.065,0),(.26,.46,.32,.052,-.015),(.30,.39,.29,.043,-.021)],0)
profile('Bakelite lower chassis', [(-.015,.49,.35,.052,0),(.014,.51,.37,.056,0),(.041,.50,.36,.052,0)],1)
box('Front black faceplate',(0,.176,.145),(.405,.027,.206),1,.025)
# Carry handle: two forged brackets and sculpted curved grip.
for sign in [-1,1]:
 box('Handle bracket',(sign*.135,-.045,.305),(.064,.062,.032),2,.008)
 cyl('Handle pivot',(sign*.155,-.045,.32),(sign*.115,-.045,.32),.025,2,verts=24)
def curve_tube(name,pts,radius,k):
 cu=bpy.data.curves.new(name,'CURVE');cu.dimensions='3D';cu.resolution_u=12;cu.bevel_depth=radius;cu.bevel_resolution=2
 sp=cu.splines.new('BEZIER');sp.bezier_points.add(len(pts)-1)
 for b,co in zip(sp.bezier_points,pts):b.co=co;b.handle_left_type=b.handle_right_type='AUTO'
 o=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');return reg(o,k)
curve_tube('Curved insulated carry grip',[(-.135,-.045,.32),(-.12,-.045,.405),(0,-.045,.425),(.12,-.045,.405),(.135,-.045,.32)],.019,1)
# Front glass: profiled mechanical focus barrel.
barrel_start=len(parts)
cyl('Lens seat',(.018,.19,.152),(.018,.24,.152),.098,2,.099,48)
cyl('Focus barrel',(.018,.239,.152),(.018,.325,.152),.079,1,.087,48)
for y in (.243,.269,.318):
 ring('Machined lens rib',(.018,y,.152),(0,1,0),.087,.006,2)
for i in range(18):
 a=i*2*pi/18
 box('Focus ring fluting',(.018+.086*cos(a),.291,.152+.086*sin(a)),(.011,.026,.008),1,0,rot=(0,-a,0))
cyl('Front retaining collar',(.018,.318,.152),(.018,.337,.152),.083,2,.080,48)
bpy.ops.mesh.primitive_uv_sphere_add(segments=28,ring_count=12,radius=1,location=(.018,.333,.152))
glass=bpy.context.object;glass.name='ProjectorLens';glass.scale=(.069,.013,.069);apply(glass);glass.data.materials.append(lensmat)
for face in glass.data.polygons:face.use_smooth=True
barrel=[o for o,_,_ in parts[barrel_start:]]+[glass]
# Side cooling aperture as dark inset with many separate louvres.
for sign in [-1,1]:
 box('Pressed cooling recess',(sign*.254,-.014,.14),(.012,.22,.115),1,.009)
 for j in range(9):
  y=-.11+j*.023
  box('Recessed raised cooling vane',(sign*.262,y,.142),(.014,.009,.094),2,.004)
 for y in [-.123,.103]:
  cyl('Case fastener',(sign*.252,y,.082),(sign*.263,y,.082),.012,2,verts=20)
# Rear power rocker, wire and front data plate.
box('Rear power panel',(0,-.183,.118),(.27,.015,.09),1,.007)
box('Red rocker',(-.071,-.194,.118),(.054,.025,.048),5,.008)
cyl('Cable strain collar',(.083,-.18,.075),(.083,-.207,.075),.027,6,verts=20)
curve_tube('Hanging power cable',[(.083,-.205,.075),(.15,-.31,.04),(.19,-.32,-.24),(.22,-.27,-.474),(.41,-.26,-.49),(.56,-.11,-.49),(.51,-.04,-.49),(.38,-.16,-.49),(.15,.43,-.49),(.56,.91,-.49),(.21,1.32,-.49),(0,1.405,-.48)],.012,6)
for x in [-.17,-.135,.135,.17]:
 box('Rear vent',(x,-.168,.218),(.02,.012,.063),1,.002)
box('Ivory rocker',(.002,-.194,.118),(.048,.025,.048),4,.005)
box('Model plate',(-.15,.198,.071),(.12,.008,.036),2,.004)
for x in [-.198,-.104]:
 cyl('Plate screw',(x,.199,.071),(x,.207,.071),.005,1,verts=12,bev=.001)
# Two large pitched reels. Model both in XY, with local Z through the axle.
scale=1.19
tilt=Matrix.Rotation(math.radians(65),4,'X')
for x,r in [(-.205,.18),(.197,.155)]:
 pivot=Vector((x,-.026,.523))
 cyl('Pressed support arm',(x*.48,.062,.28),pivot+tilt@Vector((0,0,-.055)),.028,1,.022,16)
 cyl('Reel spindle',pivot+tilt@Vector((0,0,-.07)),pivot,.022,2,verts=16)
 reel_start=len(parts)
 cyl('Film wound on reel',(0,0,-.022),(0,0,.022),r*(.73 if x<0 else .49),6,verts=32)
 for z in [-.025,.025]:
  ring('Spool rim',(0,0,z),(0,0,1),r,.012,2)
  for a in range(5):
   t=a*2*pi/5
   box('Stamped spoke',(.56*r*cos(t),.56*r*sin(t),z),(.88*r,.036,.012),4,.003,rot=(0,0,t))
 cyl('Bakelite hub',(0,0,-.032),(0,0,.038),.047,1,verts=24)
 cyl('Keyed brass nut',(0,0,.036),(0,0,.051),.029,2,verts=6)
 box('Red threading mark',(r*.78,0,.032),(.047,.036,.005),5,0)
 reel_groups.append((pivot,[o for o,_,_ in parts[reel_start:]]))
for sign in [-1,1]:
 cyl('Film guide',(sign*.068,-.14,.28),(sign*.068,-.14,.34),.023,2,verts=16)
 curve_tube('Film loop',[(sign*.18,-.08,.423),(sign*.09,-.13,.37),(sign*.068,-.152,.322),(0,-.131,.315)],.009,5)
# Point the whole lamp barrel at the centre of the inclined canvas.
yaw=-math.atan2(-px,Y-py)
R=Matrix.Rotation(yaw,4,'Z')
location=Vector((px,py,stand_top+.04))
base=Matrix.Translation(location)@R@Matrix.Scale(scale,4)
seat=Vector((.018,.19,.152))
target=base.inverted()@Vector((0,Y-.018,centre))
aim=Matrix.Translation(seat)@(target-seat).to_track_quat('Y','Z').to_matrix().to_4x4()@Matrix.Translation(-seat)
bpy.context.view_layer.update()
for o in [o for o,_,_ in parts[part_start:]]+[glass]:
 o.matrix_world=base@(aim if o in barrel else Matrix.Identity(4))@o.matrix_world
lens_point=base@aim@Vector((.018,.35,.152))
bpy.context.view_layer.update()
# Apply UVs on each mesh projected in its own local coordinates, avoid repeated material seams.
for o,k,grain in parts:
 m=o.data
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='AtlasUV')
 coords=[v.co.copy() for v in m.vertices]
 low=[min(v[j] for v in coords) for j in range(3)];high=[max(v[j] for v in coords) for j in range(3)]
 ox=(k%4)*.25;oy=(1-k//4)*.5
 for poly in m.polygons:
  axis=max(range(3),key=lambda j:abs(poly.normal[j]));axes=[j for j in range(3) if j!=axis]
  u=2 if grain=='z' and 2 in axes else axes[0];v=next(j for j in axes if j!=u)
  for li in poly.loop_indices:
   co=coords[m.loops[li].vertex_index];U=(co[u]-low[u])/max(1e-8,high[u]-low[u]);V=(co[v]-low[v])/max(1e-8,high[v]-low[v]);uv.data[li].uv=(ox+.005+.24*U,oy+.009+.482*V)
# Keep both reels articulated around their own physical hubs. Everything
# else becomes one opaque renderer; screen, lens and beam remain separable.
reels=[]
for hub,group in reel_groups:
 bpy.ops.object.select_all(action='DESELECT')
 for o in group:o.select_set(True)
 bpy.context.view_layer.objects.active=group[-1];bpy.ops.object.join();reel=bpy.context.object
 reel.data.transform(Matrix.Scale(scale,4)@base.inverted()@reel.matrix_world)
 reel.matrix_world=Matrix.Translation(base@hub)@R@tilt
 reel.name='FilmReelLeft' if hub.x<0 else 'FilmReelRight'
 reels.append(reel)
opaque=[o for o in bpy.context.scene.objects if o.type=='MESH' and o not in [picture,glass,*reels]]
bpy.ops.object.select_all(action='DESELECT')
for o in opaque:o.select_set(True)
bpy.context.view_layer.objects.active=opaque[-1];bpy.ops.object.join();shell=bpy.context.object;shell.name='MemoryProjectorAssembly';bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for o in (picture,glass):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for o in (shell,picture,glass,*reels):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 mod=o.modifiers.new('Triangulated game mesh','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.calc_loop_triangles()
 # Tiny bevel intersections sometimes triangulate to a collinear face.
 # Strip strictly zero-area faces only; do not dissolve visible detail or UV seams.
 if any(t.area <= 1e-12 for t in o.data.loop_triangles):
  import bmesh
  bm=bmesh.new();bm.from_mesh(o.data)
  bad=[f for f in bm.faces if f.calc_area() <= 1e-12]
  if bad:bmesh.ops.delete(bm,geom=bad,context='FACES_ONLY')
  loose=[v for v in bm.verts if not v.link_faces]
  if loose:bmesh.ops.delete(bm,geom=loose,context='VERTS')
  bm.to_mesh(o.data);bm.free();o.data.update();o.data.calc_loop_triangles()
  print('Removed zero-area faces',o.name,len(bad))
 assert min(t.area for t in o.data.loop_triangles)>1e-12
 print('MESH',o.name,len(o.data.vertices),len(o.data.loop_triangles))
# A volume frustum in the exported asset extends from the real lens to the four screen corners.
# Runtime uses a shared lightweight transparent shader; preview uses a real volume material.
beam_surface=mat('MemoryExitBeam',(.8,.52,.24))
l0=lens_point;far=[(x,plane(z)-.045,z) for x,z in [(-1,.79),(1,.79),(1,2.17),(-1,2.17)]]
near=[tuple(l0+Vector((sx*.018,0,sz*.014))) for sx,sz in [(-1,-1),(1,-1),(1,1),(-1,1)]]
vertices=near+far
faces=[(4,5,1,0),(5,6,2,1),(6,7,3,2),(7,4,0,3),(0,1,2,3),(7,6,5,4)]
# UV bands select the frustum, glass halo, canvas spill and individual dust motes.
# Keep them in the same transparent draw and inside the prop's authored bounds.
def card(c,w,h,slope=.72,rise=.69):
 i=len(vertices)
 vertices.extend([Vector(c)+Vector((x*w,z*h*slope,z*h*rise)) for x,z in [(-1,-1),(1,-1),(1,1),(-1,1)]])
 faces.append((i,i+1,i+2,i+3))
card(l0+Vector((0,-.018,.115)),.47,.45)
card((0,Y-.11,centre),1.58,1.36,.29,1)
rng=random.Random(652)
for i in range(38):
 t=rng.uniform(.15,.96)
 target=Vector((rng.uniform(-.91,.91),Y-.06,centre+rng.uniform(-.55,.55)))
 r=rng.uniform(.008,.023)
 card(l0.lerp(target,t),r,r)
# Separate UV band for soft contact shadows beneath the feet.
shadow_start=len(faces)
card((px,py,.012),.76,.49,1,0)
card((0,Y+.18,.012),.88,.45,1,0)
for sx in [-1,1]:
 for sy in [-1,1]:card((px+sx*.34,py+sy*.23,.013),.116,.085,1,0)
for a in [0,2*pi/3,4*pi/3]:card((.54*cos(a),Y+.18+.28*sin(a),.013),.14,.095,1,0)
beam=mesh('ProjectorBeam',vertices,faces,None,beam_surface)
uv=beam.data.uv_layers.new(name='BeamUV')
for poly in beam.data.polygons:
 band=64 if poly.index>=shadow_start else max(0,poly.index-5)
 for j,li in enumerate(poly.loop_indices):
  u,v=[(0,0),(1,0),(1,1),(0,1)][j%4]
  uv.data[li].uv=(u+2*band,v)
# Export only original prop; environment, lights and camera are render-only.
bpy.ops.object.select_all(action='DESELECT')
for o in (shell,picture,glass,beam,*reels):o.select_set(True)
bpy.context.view_layer.objects.active=shell
bpy.ops.export_scene.fbx(filepath=str(out/'ProjectorAssembly.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
bpy.ops.wm.save_as_mainfile(filepath=str(preview/'MemoryExit.blend'))
if '--no-preview' in sys.argv: sys.exit(0)
# Preview: a camera at the same elevated angle, moody apartment colour, plus a detail view.
beam.data.clear_geometry()
beam.data.from_pydata(near+far,[],faces[:6])
beam.data.update()
beam_surface.node_tree.nodes.clear()
n=beam_surface.node_tree.nodes;l=beam_surface.node_tree.links
vol=n.new('ShaderNodeVolumeScatter');vol.inputs['Color'].default_value=(.78,.53,.26,1);vol.inputs['Density'].default_value=.26;vol.inputs['Anisotropy'].default_value=.35
outnode=n.new('ShaderNodeOutputMaterial');l.new(vol.outputs[0],outnode.inputs['Volume'])
floor=mat('Preview aged floor',(.085,.052,.026),.68)
for ix in range(-8,9):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(ix*.46,0,-.047));o=bpy.context.object;o.dimensions=(.454,7,.084);o.data.materials.append(floor)
 # varied floor tones via per-wood material
 if ix%3==0:o.data.materials.clear();o.data.materials.append(mat('Wood preview '+str(ix),(.10+ix%2*.01,.063,.036),.7))
wall=mat('Preview faded wallpaper',(.13,.15,.11),.82)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,2.35,1.25));bpy.context.object.dimensions=(8,.1,2.5);bpy.context.object.data.materials.append(wall)
def light(name,kind,loc,power,col,size,direction=None):
 d=bpy.data.lights.new(name,kind);d.energy=power;d.color=col
 if kind=='AREA':d.shape='DISK';d.size=size
 if kind=='POINT':d.shadow_soft_size=size
 if kind=='SPOT':d.spot_size=size;d.spot_blend=.5
 o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc
 if direction:o.rotation_euler=(Vector(direction)-o.location).to_track_quat('-Z','Y').to_euler()
 return o
light('Soft amber desk light','AREA',(-3,-3,4),360,(1,.73,.44),3,(0,0,1))
light('Cool window rim','AREA',(2,1.6,3),290,(.44,.63,.79),2.5,(0,0,1))
light('Projector bulb','SPOT',lens_point,120,(1,.75,.48),1.0,(0,Y,centre))
light('Screen spill','AREA',(0,-.15,1.3),35,(1,.73,.48),1.15,(px,-.4,.4))
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.world.color=(.08,.08,.08)
scene.view_settings.view_transform='AgX'
scene.render.resolution_x=1100;scene.render.resolution_y=900;scene.render.resolution_percentage=100
bpy.ops.object.camera_add(location=(-.88,-4.95,6.65));cam=bpy.context.object;cam.rotation_euler=(Vector((0,.05,1.08))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=4.2;scene.camera=cam
scene.render.filepath=str(preview/'preview.png');bpy.ops.render.render(write_still=True)
cam.location=(2.0,-3.3,2.1);cam.rotation_euler=(Vector((px,py,.90))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=1.94
scene.render.resolution_x=1000;scene.render.resolution_y=900;scene.render.filepath=str(preview/'detail.png');bpy.ops.render.render(write_still=True)
