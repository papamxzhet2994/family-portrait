"""Blender 4.3: matching closed/open toy chest, real hinged lid and original support heights."""
import bpy, math, sys, bmesh
from pathlib import Path
from mathutils import Vector,Matrix
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_ToyTrunk');mat.use_nodes=True
nodes=mat.node_tree.nodes;im=nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'TrunkAlbedo.png'))
mat.node_tree.links.new(im.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
parts=[]; group='body'
def finish(o,name,tile,grain='x'):
 o.name=name;bpy.context.view_layer.objects.active=o
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.data.materials.clear();o.data.materials.append(mat)
 parts.append((o,tile,grain,group));return o
def rounded(o,width,seg):
 if width:
  mod=o.modifiers.new('hand-shaped edge','BEVEL');mod.width=width;mod.segments=seg;mod.limit_method='ANGLE';mod.affect='EDGES';bpy.ops.object.modifier_apply(modifier=mod.name)
  mod=o.modifiers.new('planar worn faces','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
def box(name,loc,dimensions,tile,grain='x',bevel=.004,seg=3,rot=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 rounded(o,bevel,seg);o.rotation_euler.z=rot
 return finish(o,name,tile,grain)
def lathe(name,center,profile,tile,axis='z',sides=16):
 v=[];f=[]
 for h,r in profile:
  for i in range(sides):
   a=math.tau*i/sides; a1=r*math.cos(a);a2=r*math.sin(a)
   x,y,z=center
   v.append((x+a1,y+a2,z+h) if axis=='z' else ((x+a1,y+h,z-a2) if axis=='y' else (x+h,y+a1,z+a2)))
 for j in range(len(profile)-1):
  for i in range(sides):q=j*sides+i;r=j*sides+(i+1)%sides;f.append((q,r,r+sides,q+sides))
 f.extend([tuple(reversed(range(sides))),tuple((len(profile)-1)*sides+i for i in range(sides))])
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,name,tile,'z')
def tube(name,coords,radius,tile,sides=10):
 verts=[];faces=[]
 for i,p in enumerate(coords):
  p=Vector(p);t=Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)]);t.normalize();n=t.cross(Vector((0,0,1)))
  if n.length<.05:n=t.cross(Vector((1,0,0)))
  n.normalize();b=t.cross(n).normalized()
  for j in range(sides):
   a=math.tau*j/sides;verts.append(p+radius*(math.cos(a)*n+math.sin(a)*b))
 for i in range(len(coords)-1):
  for j in range(sides):
   q=i*sides+j;w=i*sides+(j+1)%sides;faces.append((q,w,w+sides,q+sides))
 faces.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))]);m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,name,tile)
def plate(name,outline,ys,tile,bevel=.0025):
 # Extrude arbitrary x/z outline into y-depth, preserving sculpted apron and hardware shape.
 v=[(x,y,z) for y in ys for x,z in outline];n=len(outline);f=[tuple(reversed(range(n))),tuple(n+i for i in range(n))]
 for i in range(n):j=(i+1)%n;f.append((i,j,n+j,n+i))
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True);rounded(o,bevel,2)
 return finish(o,name,tile)
# Hollow real joinery, no solid box masking the opened cavity. Bottom deck and four thick walls.
box('interior bottom deck',(0,0,.089),(.795,.452,.054),4,bevel=.006)
box('left green side board',(-.407,0,.252),(.041,.475,.341),6,'z',.005)
box('right green side board',(.407,0,.252),(.041,.475,.341),6,'z',.005)
box('front green wide board',(0,.224,.252),(.784,.038,.341),6,'x',.004)
box('rear green board',(0,-.224,.252),(.784,.038,.341),6,'x',.004)
# Rounded dark wood skirting and shaped deep bracket feet, modeled into the old silhouette.
box('raised bottom lip',(0,0,.061),(.853,.493,.045),1,bevel=.008)
box('upper base rebate',(0,0,.090),(.841,.481,.019),0,bevel=.005)
# gently bowed apron; teeth and feet have a true cutaway instead of painted shadow
for ysign in [-1,1]:
 y0=.214*ysign;y1=.246*ysign
 outline=[(-.421,.006),(-.346,.006),(-.333,.023),(-.300,.029),(-.261,.035),(-.201,.039),(0,.045),(.20,.039),(.261,.035),(.301,.029),(.333,.023),(.346,.006),(.421,.006),(.421,.078),(-.421,.078)]
 plate('scalloped dark base apron',outline,sorted([y0,y1]),1,.003)
for x in [-.373,.373]:
 for y in [-.188,.188]:
  lathe('short turned block foot',(x,y,0),[(.005,.023),(.010,.027),(.023,.026),(.034,.022),(.047,.031),(.068,.032)],1,sides=14)
# Frame around inset green field, with tongue-and-groove board seams and real overlap.
for s in [-1,1]:
 x=s*.418
 for yy in [-.205,.205]:box('corner stile with rubbed edge',(x,yy,.252),(.027,.063,.335),1,'z',.007)
 for z in [.13,.397]:box('side profile rail',(x,0,z),(.028,.372,.045),0,'x',.005)
 # slight gap between broad side field panels
 for yy in [-.070,.077]:box('side field board seam',(s*.430,yy,.264),(.002,.003,.218),1,'z',.001,1)
for s in [-1,1]:
 y=s*.246
 for x in [-.389,.389]:box('face stile',(x,y,.258),(.056,.026,.338),1,'z',.007)
 for z in [.129,.402]:box('face upper/lower rail',(0,y,z),(.755,.025,.040),0,'x',.006)
 # arched central panel: softly sculpted upper corners and dark rim
 box('recessed central field green',(0,y+s*.0005,.262),(.681,.022,.222),6,'x',.011)
 for zz in [.204,.304]:box('wide field seam',(0,y+s*.011,.262+zz-.255),(.60,.002,.003),1,'x',.001,1)
# Four real rounded rim rails at mouth of box, top at z=.436, no obstacle to toys.
for y in [-.229,.229]:box('hollow mouth cross rail',(0,y,.425),(.804,.047,.025),1,bevel=.004)
for x in [-.413,.413]:box('hollow mouth side rail',(x,0,.425),(.045,.425,.025),1,bevel=.004)
# Two old reinforced front and rear straps: brass-toned beaten metal, rounded ends, paired rivets.
for x in [-.300,.300]:
 for s in [-1,1]:
  y=.265*s
  outline=[(x-.028,.068),(x-.035,.095),(x-.035,.386),(x-.023,.427),(x+.023,.427),(x+.035,.386),(x+.035,.095),(x+.028,.068)]
  plate('hand-riveted brass strap',outline,sorted([y-.008,y+.008]),3,.004)
  for z in [.100,.190,.340,.397]:
   h0=y+s*.007;h1=y+s*.012
   lathe('dark aged round rivet',(x,0,z),[(min(h0,h1),.0062),(max(h0,h1),.0053)],2,'y',10)
# Centre handle: hammered mounts, downward curved metal bail, sturdy hand-friendly silhouette.
for x in [-.064,.064]:
 lathe('oval handle rosette',(x,0,.381),[(.258,.014),(.263,.017),(.270,.016),(.274,.009)],3,'y',16)
 lathe('handle pivot pin',(x,0,.381),[(.274,.007),(.285,.0065)],2,'y',12)
coords=[]
for j in range(19):
 t=j/18;coords.append((-.064+.128*t,.286+.00950*math.sin(math.pi*t),.381-.032*math.sin(math.pi*t)))
tube('curved forged drop handle',coords,.0067812,3,12)
# Hinges, fixed rear plates/barrels at the rear edge common to both states.
for x in [-.281,.281]:
 box('rear hinge fixed plate',(x,-.250,.391),(.083,.012,.048),2,'z',.004)
 for xx in [x-.024,x+.024]:lathe('hinge screw',(xx,0,.391),[(-.261,.0046),(-.254,.0065)],3,'y',12)
 lathe('solid rear hinge knuckle',(0,-.247,.432),[(x-.042,.0105),(x+.042,.0105)],2,'x',14)
# Lid: layered rounded walnut frame, single level veneer tabletop supports the existing toys.
group='lid'
box('underside wooden inset lid',(0,0,.439),(.804,.454,.042),4,bevel=.008)
box('profiled lower lid molding',(0,0,.457),(.874,.505,.031),1,bevel=.010)
box('rounded thick tabletop edge',(0,0,.47725),(.89,.52,.0305),0,bevel=.008)
# Real hinged lid inner frame: all relief remains below flat upper support.
for x in [-.366,.366]:box('interior lid upright',(x,0,.418),(.034,.415,.013),1,'z',.004)
for y in [-.186,.186]:box('interior lid cross edge',(0,y,.418),(.717,.032,.013),1,bevel=.004)
# Lid front edge and low brass latch tab. Lies below top plateau; no protruding hinge hardware.
box('front latch backplate',(0,.256,.458),(.091,.018,.042),3,bevel=.006)
box('front small raised lock tongue',(0,.273,.451),(.062,.026,.027),2,bevel=.005)
for x in [-.028,.028]:lathe('latch screw',(x,0,.462),[(.263,.0042),(.27,.0036)],2,'y',10)
for x in [-.281,.281]:box('hinge moving leaf',(x,-.238,.442),(.083,.014,.036),2,bevel=.004)
# Open interior retains visible toy blocks (same low composition as authored original).
group='inside'
box('old unfinished wooden block',(-.126,-.094,.143),(.104,.095,.075),7,bevel=.008,rot=.18)
box('faded red wooden block',(.190,.044,.138),(.125,.111,.063),5,bevel=.009,rot=-.13)
# short, hand-painted muted-green round stacking piece; separate curved silhouette
lathe('small faded green spool block',(-.204,.063,0),[(.116,.028),(.123,.038),(.134,.039),(.141,.029),(.176,.028),(.187,.035),(.199,.035)],6,sides=18)
box('small unfinished construction block',(-.015,.009,.143),(.102,.105,.068),7,bevel=.009,rot=.27)
# Stable UV map by dominant face axes, painted grain follows local U. Avoid vertical-hardware stretching by tile choice.
for o,tile,grain,g in parts:
 m=o.data
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
 mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)];ox=(tile%4)*.25;oy=(1-tile//4)*.5
 for p in m.polygons:
  axis=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=axis]
  u=2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]);v=next(k for k in axes if k!=u)
  for li in p.loop_indices:
   co=world[m.loops[li].vertex_index];uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v]);uv.data[li].uv=(ox+.004+.242*uu,oy+.008+.484*vv)
# Join selected components into a single renderer per state. Normalize only the shared closed footprint.
# Open body remains identical to closed body and lid pivots geometry at the rear hinge.
closed=[o for o,t,k,g in parts if g!='inside'];allpts=[o.matrix_world@v.co for o in closed for v in o.data.vertices]
lo=Vector((-.445,-.26,.005));hi=Vector((.445,.3022812,.4925));mn=Vector([min(v[k] for v in allpts) for k in range(3)]);mx=Vector([max(v[k] for v in allpts) for k in range(3)])
# y min may be set by hinge hardware, but do not alter the historic depth/height/center.
print('PREFIT',tuple(mn),tuple(mx));A=Vector([(hi[k]-lo[k])/(mx[k]-mn[k]) for k in range(3)])
for o,t,k,g in parts:
 world=o.matrix_world.copy()
 for v in o.data.vertices:
  p=world@v.co;v.co=Vector([lo[i]+(p[i]-mn[i])*A[i] for i in range(3)])
 o.matrix_world=Matrix.Identity(4)
def export_state(opened):
 bpy.ops.object.select_all(action='DESELECT');chosen=[];lid=[]
 for o,t,k,g in parts:
  if g=='inside' and not opened:continue
  q=o.copy();q.data=o.data.copy();bpy.context.collection.objects.link(q);chosen.append(q);q.select_set(True)
  if g=='lid':lid.append(q)
 if opened:
  pivot=Vector((0,-.239,.435));R=Matrix.Rotation(math.radians(62.0),3,'X')
  for q in lid:
   for v in q.data.vertices:v.co=pivot+R@(v.co-pivot)
  # Match measured open legacy envelope. Normalize lid only; closed/open body is exactly shared.
  pts=[v.co.copy() for q in lid for v in q.data.vertices];low=[min(v[i] for v in pts) for i in range(3)];high=[max(v[i] for v in pts) for i in range(3)]
  for q in lid:
   for v in q.data.vertices:
    v.co.y=-.26672217+(v.co.y-low[1])*(.02091+.26672217)/(high[1]-low[1])
    v.co.z=.42851+(v.co.z-low[2])*(.92829955-.42851)/(high[2]-low[2]);
 bpy.context.view_layer.objects.active=chosen[-1];bpy.ops.object.join();o=bpy.context.object;o.name='FP_ToyTrunk_Open' if opened else 'FP_ToyTrunk_Closed';o.data.name=o.name
 # Recompute winding for custom closed extrusions and then triangulate explicitly.
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-8);bmesh.ops.dissolve_degenerate(bm,edges=bm.edges[:],dist=1e-8);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
 mod=o.modifiers.new('triangulated game mesh','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 m=o.data;bm=bmesh.new();bm.from_mesh(m);bmesh.ops.dissolve_degenerate(bm,edges=bm.edges[:],dist=1e-8);bmesh.ops.triangulate(bm,faces=bm.faces[:]);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(m);bm.free();m.calc_loop_triangles();area=min(t.area for t in m.loop_triangles);print(o.name,len(m.loop_triangles),'minArea',area, 'zero',sum(t.area<=1e-12 for t in m.loop_triangles));assert area>1e-12
 bpy.ops.export_scene.fbx(filepath=str(out/('Open.fbx' if opened else 'Model.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
 bpy.data.objects.remove(o,do_unlink=True)
export_state(False);export_state(True)
