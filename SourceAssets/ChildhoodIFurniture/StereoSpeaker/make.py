"""Blender 4.3 | original vintage domestic hi-fi speaker, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.526m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_StereoSpeaker');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'SpeakerAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'SpeakerSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Solid wood-veneered cabinet shell with no grille covering its faithful 2-way drivers.
# Cabinet depth excludes driver protrusion. All pieces preserve flat bottom and actual box envelope.
box('rear cabinet panel',(0,-.1155,.263),(.272,.018,.492),1,'z',.005,3)
for sx in [-1,1]:
    box('veneered side wall',(sx*.1363,-.002,.263),(.019,.228,.494),0,'z',.003,3)
box('cabinet bottom',(0,0,.009),(.293,.25,.018),1,'x',.003)
box('cabinet top',(0,0,.517),(.293,.25,.018),0,'x',.004,3)
# Wide slim front wooden edge rails framing the dark removable baffle.
for sx in [-1,1]:
    molding('wood edge rail',(sx*.136,.110,.263),[(-.010,.018,.505,.005),(.008,.018,.505,.005),(.013,.014,.500,.005)],1,'y','z',steps=4)
for z in [.014,.512]:
    molding('wood end rail',(0,.110,z),[(-.008,.268,.024,.004),(.008,.268,.024,.005),(.012,.260,.016,.004)],1,'y','x',steps=4)
# Genuine board cutouts -- bore through the baffle for the speaker diaphragms.
baffle=box('blackened front baffle',(0,.110,.263),(.263,.022,.482),2,'z',.006,3)
for z,r in [(.172,.103),(.383,.056)]:
    bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=r,depth=.090,location=(0,.110,z),rotation=(math.pi/2,0,0))
    c=bpy.context.object;bpy.context.view_layer.objects.active=baffle
    mod=baffle.modifiers.new('bored driver aperture','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=c
    bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(c,do_unlink=True)
bpy.context.view_layer.objects.active=baffle
mod=baffle.modifiers.new('machined bore lips','BEVEL');mod.width=.0018;mod.segments=2;mod.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=mod.name)
# Lathe circular profiles onto the local +Y facing front for stamped metal baskets, soft rubber
# surround, fibrous conical diaphragm and gently domed textile dust cap. Closed annular pieces
# have a real hollow center; closed dust caps have a capped inner pole.
def ring(name,z,profile,tile,segments=40):
    verts=[];f=[]
    for r,y in profile:
        for i in range(segments):
            a=math.tau*i/segments
            verts.append((r*math.cos(a),y,z+r*math.sin(a)))
    for j in range(len(profile)):
        k=(j+1)%len(profile)
        for i in range(segments):
            a=j*segments+i;b=j*segments+(i+1)%segments;c=k*segments+(i+1)%segments;d=k*segments+i;f.append((a,b,c,d))
    return mesh(name,verts,f,tile,'z',True)
def cap(name,z,profile,tile,segments=32):
    # All rings positive radius; central tiny terminal face avoids degenerate poles.
    verts=[];f=[]
    for r,y in profile:
        for i in range(segments):
            a=math.tau*i/segments;verts.append((r*math.cos(a),y,z+r*math.sin(a)))
    for j in range(len(profile)-1):
        for i in range(segments):
            a=j*segments+i;b=j*segments+(i+1)%segments;f.append((a,b,b+segments,a+segments))
    f.extend([tuple(reversed(range(segments))),tuple((len(profile)-1)*segments+i for i in range(segments))])
    return mesh(name,verts,f,tile,'z',True)
for z,R in [(.172,.116),(.383,.064)]:
    # Old largest driver radius and centers retained exactly.
    ring('cast driver rim',z,[(R,.124),(R,.134),(R*.992,.139),(R*.955,.143),(R*.875,.143),(R*.858,.128),(R*.865,.119)],3)
    ring('recessed basket lip',z,[(R*.875,.13),(R*.897,.135),(R*.887,.149),(R*.841,.151),(R*.83,.132)],2)
    ring('compliant rubber surround',z,[(R*.86,.141),(R*.857,.150),(R*.837,.158),(R*.80,.165),(R*.758,.163),(R*.719,.153),(R*.692,.144),(R*.703,.138),(R*.748,.144),(R*.797,.150)],2)
    ring('formed paper cone',z,[(R*.714,.146),(R*.704,.153),(R*.65,.148),(R*.58,.141),(R*.48,.128),(R*.37,.120),(R*.30,.124),(R*.30,.118),(R*.40,.116),(R*.59,.137),(R*.71,.143)],2)
    # Fine concentric stiffening beads painted / molded into cone, not noisy extra clutter
    for frac,y in [(.58,.142),(.47,.129)]:
        rr=R*frac
        ring('cone fine stiffening ring',z,[(rr+.0009,y-.0006),(rr+.0005,y+.0008),(rr-.0007,y+.0010),(rr-.0008,y-.0008)],2,24)
    cap('textile rounded dust cap',z,[(R*.312,.128),(R*.317,.132),(R*.306,.150),(R*.268,.165),(R*.200,.178),(R*.108,.1845),(R*.005,.186119)],2)
    # four visible steel screw heads on the cast rim for the woofer; two on small tweeter.
    for i in range(4 if R>.1 else 2):
        a=(i+.5)*math.tau/(4 if R>.1 else 2)
        xx=R*.943*math.cos(a);zz=z+R*.943*math.sin(a)
        rr=.008 if R>.1 else .006
        molding('blackened steel driver screw',(xx,.140,zz),[(-.002,rr,rr,.0025),(.002,rr,rr,.0025),(.004,rr*.84,rr*.84,.002)],3,'y',steps=3)
# Rectangular brass speaker emblem and physically embossed narrow horizontal stripe.
molding('brushed dark maker badge',(0,.122,.465),[(-.001,.083,.012,.003),(.002,.083,.012,.003),(.004,.079,.010,.002)],3,'y',steps=3)
# Back connection plate recessed and terminals -- compact and within original wall footprint.
molding('terminal mount',(0,-.121,.072),[(-.004,.088,.048,.009),(.002,.088,.048,.009),(.003,.084,.044,.008)],2,'y',steps=4)
for x in [-.025,.025]:
    molding('rear terminal',(x,-.122,.072),[(-.003,.014,.024,.006),(.001,.014,.024,.006)],3,'y',steps=4)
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
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_StereoSpeaker'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_StereoSpeaker'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.1465,-.125,0.0];hi=[.1465,.18611908,.526]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
