"""Blender 4.3 | original vintage domestic pendulum wall clock, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.564m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_PendulumClock');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'ClockAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'ClockSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs['Color'],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,name,tile,grain='x'):
    o.name=name;o.data.materials.clear();o.data.materials.append(mat);parts.append((o,tile,grain));return o
def mesh(name,verts,faces,tile,grain='x',smooth=False):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
    for p in m.polygons:p.use_smooth=smooth and len(p.vertices)==4
    return finish(o,name,tile,grain)
def box(name,loc,dimensions,tile,grain='x',bevel=.004,segments=2):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('cut and softened edges','BEVEL');mod.width=bevel;mod.segments=segments;mod.limit_method='ANGLE';mod.affect='EDGES'
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('weighted varnished panel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o,name,tile,grain)
def roundrect(w,h,r,steps=6):
    pts=[];r=min(r,w/2-.0001,h/2-.0001)
    for sx,sy,a0 in [(1,1,0),(-1,1,math.pi/2),(-1,-1,math.pi),(1,-1,3*math.pi/2)]:
        cx=sx*(w/2-r);cy=sy*(h/2-r)
        for i in range(steps+1):
            a=a0+(math.pi/2)*i/steps;pts.append((cx+r*math.cos(a),cy+r*math.sin(a)))
    return pts
def molding(name,center,profiles,tile,axis='z',grain='x',steps=5,arch=False):
    # profiles are (depth along axis, width, second extent, corner radius)
    # axis=z for tabletop and feet collars, axis=y for door & drawers, axis=x for side panels.
    verts=[];f=[]
    for dep,w,h,r in profiles:
        for u,v in roundrect(w,h,r,steps):
            # mild arch in the upper shoulder of the tall door panel; still entirely inside door.
            if arch and v>0: v -= .023*((u/(w/2))**2)*(v/(h/2))**3
            if axis=='z':pos=(u,v,dep)
            elif axis=='y':pos=(u,dep,v)
            else:pos=(dep,u,v)
            verts.append(tuple(center[i]+pos[i] for i in range(3)))
    ring=len(verts)//len(profiles)
    for j in range(len(profiles)-1):
        for i in range(ring):
            a=j*ring+i;b=j*ring+(i+1)%ring; f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple((len(profiles)-1)*ring+i for i in range(ring))])
    return mesh(name,verts,f,tile,grain,False)
# Carved walnut wall backboard preserving original wall gap; shaped top crown and lower skirt.
molding('mounting board',(0,.0005,.283),[(0,.216,.550,.022),(.006,.216,.550,.022),(.014,.211,.544,.019)],1,'y','z',steps=7)
# Real side panels and enclosed upper works, lower cavity open to glazing.
for sx in [-1,1]:
    molding('tapered case side',(sx*.094,.071,.280),[(-.013,.129,.505,.031),(.005,.129,.505,.031),(.014,.122,.492,.027)],1,'x','z')
    molding('carved front case stile',(sx*.096,.132,.276),[(-.017,.027,.483,.008),(.004,.027,.483,.008),(.015,.023,.470,.007)],0,'y','z')
box('lower dark cavity back',(0,.026,.153),(.173,.025,.253),1,'z',.004)
box('upper works back block',(0,.064,.402),(.184,.110,.258),1,'z',.008,3)
# Profiled case crown and lower base pedestal, softly stepped woodwork.
molding('carved upper pediment',(0,.073,0),[(.524,.204,.128,.016),(.534,.218,.137,.018),(.548,.232,.145,.022),(.555,.232,.143,.022),(.564,.220,.137,.020)],0)
molding('base skirting',(0,.073,0),[(.002,.196,.134,.015),(.010,.212,.140,.018),(.018,.226,.143,.020),(.030,.226,.145,.020),(.040,.213,.137,.017)],0)
# Front upper board supports actual circular dial; sculpted shoulder profile.
molding('carved upper face panel',(0,.126,.409),[(-.013,.185,.239,.027),(.006,.192,.239,.027),(.018,.188,.225,.025),(.023,.177,.212,.021)],0,'y','z')
molding('divider below clock face',(0,.130,.284),[(-.009,.187,.035,.007),(.007,.187,.035,.007),(.015,.180,.028,.006)],0,'y','x')
# Bezel and plate are circular lathed solids, face printed from unique procedural clock dial atlas.
def ring(name,x,z,rings,tile,segments=56):
    verts=[];f=[]
    for r,y in rings:
        for i in range(segments):
            a=math.tau*i/segments;verts.append((x+r*math.cos(a),y,z+r*math.sin(a)))
    for k in range(len(rings)):
        m=(k+1)%len(rings)
        for i in range(segments):
            j=(i+1)%segments;f.append((k*segments+i,k*segments+j,m*segments+j,m*segments+i))
    return mesh(name,verts,f,tile,'x',True)
def disk(name,x,z,rings,tile,segments=56):
    verts=[];f=[]
    for r,y in rings:
        for i in range(segments):
            a=math.tau*i/segments;verts.append((x+r*math.cos(a),y,z+r*math.sin(a)))
    for k in range(len(rings)-1):
        for i in range(segments):
            j=(i+1)%segments;f.append((k*segments+i,k*segments+j,(k+1)*segments+j,(k+1)*segments+i))
    f.extend([tuple(reversed(range(segments))),tuple((len(rings)-1)*segments+i for i in range(segments))])
    return mesh(name,verts,f,tile,'x',True)
zc=.404
ring('rounded brass dial bezel',0,zc,[(.095,.148),(.097,.154),(.097,.162),(.092,.169),(.087,.173),(.082,.171),(.081,.161),(.084,.153)],3)
disk('aged enamel printed dial',0,zc,[(.082,.159),(.084,.163),(.082,.166)],2)
# Hand shapes are real raised dark metal silhouettes on the face, preserving original stopped time.
def hand(name,angle,length,width,y):
    # Viewed from +Y, clock clockwise points toward negative X.
    t=math.radians(angle);u=Vector((-math.sin(t),0,math.cos(t)));v=Vector((math.cos(t),0,math.sin(t)))
    coords=[(-.008,-width*.30),(.010,-width*.55),(length*.52,-width*.70),(length,-.001),
        (length,.001),(length*.52,width*.70),(.010,width*.55),(-.008,width*.30)]
    verts=[];faces=[]
    for yy in [y,y+.002]:
        for a,b in coords:
            p=Vector((0,yy,zc))+u*a+v*b;verts.append(p)
    n=len(coords)
    for i in range(n):
        j=(i+1)%n;faces.append((i,j,n+j,n+i))
    faces.extend([tuple(reversed(range(n))),tuple(n+i for i in range(n))])
    return mesh(name,verts,faces,1,'x')
hand('dark blued minute hand',144,.065,.006,.170)
hand('dark blued hour hand',223,.046,.0065,.173)
disk('small brass center pin',0,zc,[(.0055,.171),(.006,.176),(.0048,.179)],3,32)
# Lower glazed pendulum window: actual open frame with rounded wood bead and dark cavity.
def frame(name,rings,tile,cx=0,cz=.157):
    verts=[];f=[]
    for y,w,h,r in rings:
        for x,z in roundrect(w,h,r,6):verts.append((x+cx,y,z+cz))
    n=len(verts)//len(rings)
    for k in range(len(rings)):
        m=(k+1)%len(rings)
        for i in range(n):
            j=(i+1)%n;f.append((k*n+i,k*n+j,m*n+j,m*n+i))
    return mesh(name,verts,f,tile,'z')
frame('lower pendulum wooden surround',[(.113,.174,.247,.014),(.135,.174,.247,.014),(.154,.173,.244,.014),(.169,.164,.237,.013),(.174,.150,.223,.012),(.170,.132,.205,.011),(.145,.132,.205,.011),(.120,.137,.211,.012)],0)
frame('inner dark glazing bead',[(.157,.143,.217,.012),(.168,.143,.217,.012),(.175,.138,.212,.011),(.177,.133,.206,.010),(.168,.129,.201,.010)],1)
# Small side hinges and one latch, physical brass hardware within the old envelope.
for z in [.075,.236]:
    molding('tiny brass hinge',( -.077,.168,z),[(-.003,.009,.021,.003),(.004,.009,.021,.003),(.006,.007,.018,.002)],3,'y','z',steps=3)
molding('small door latch',(.076,.166,.162),[(-.003,.013,.008,.003),(.005,.013,.008,.003),(.009,.011,.006,.002)],3,'y','x',steps=3)
# Static brass pendulum keeps old tilted rod and lower bob; no new script/animation.
def tube(name,coords,radius,tile,sides=12):
    verts=[];f=[]
    for i,p in enumerate(coords):
        p=Vector(p);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((0,1,0))).normalized();b=t.cross(n).normalized()
        for j in range(sides):
            a=math.tau*j/sides;verts.append(p+radius*(n*math.cos(a)+b*math.sin(a)))
    for k in range(len(coords)-1):
        for i in range(sides):
            a=k*sides+i;b=k*sides+(i+1)%sides;f.append((a,b,b+sides,a+sides))
    f.extend([tuple(reversed(range(sides))),tuple((len(coords)-1)*sides+i for i in range(sides))])
    return mesh(name,verts,f,tile,'x',True)
tube('slightly tilted brass pendulum rod',[(0,.142,.249),(-.018,.143,.092)],.0042,3)
disk('brass pendulum bob',-.018,.092,[(.031,.137),(.034,.144),(.035,.154),(.032,.163),(.021,.167),(.007,.168)],3,48)
# Single thin clear pane sits in front of actual mechanism. Explicit material remap.
glass=bpy.data.materials.new('FPR_PendulumClock_Glass');glass.use_nodes=True
p=glass.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(.24,.39,.33,1);p.inputs['Alpha'].default_value=.06;p.inputs['Roughness'].default_value=.25;p.inputs['Metallic'].default_value=0
# A planar pane flush with bead (no opaque backing). Finite UV assigned with all other pieces.
points=roundrect(.131,.203,.010,6)
o=mesh('thin clear pendulum glazing',[(x,.175,z+.157) for x,z in points],[tuple(reversed(range(len(points))))],0,'z')
o.data.materials.clear();o.data.materials.append(glass)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=(2 if grain=='z' and 2 in axes else (0 if 0 in axes else axes[0]));v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            if tile==2:uu=1-uu
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_PendulumClock'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_PendulumClock'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.116,.0005,.002];hi=[.116,.179,.564]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
