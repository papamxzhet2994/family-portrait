"""Blender 4.3 | original vintage domestic CRT monitor, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.596m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_DesktopMonitor');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'MonitorAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'MonitorSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Molded ABS tilt/swivel base; flat old footprint for stable desk contact.
molding('swivel platform',(0,-.03,0),[(0,.396,.326,.043),(.009,.407,.337,.046),(.0196,.420,.350,.048),(.025,.420,.349,.049),(.048,.402,.337,.050),(.069,.356,.298,.058),(.085,.292,.250,.060),(.098,.260,.223,.060)],0)
molding('stand swivel cup',(0,-.025,0),[(.073,.176,.181,.050),(.089,.187,.190,.055),(.105,.207,.232,.053),(.128,.210,.240,.052),(.146,.194,.232,.048),(.169,.173,.206,.043),(.188,.169,.178,.043)],1)
# Larger upper case actually tapers at rear, no cube proportions. Ring rows follow molded shell.
# Main rear portion is a proper volume; vent slots are physically bored into its crown.
case=molding('tapered rear housing',(0,0,.374),[(-.285,.348,.337,.049),(-.274,.390,.360,.046),(-.252,.418,.374,.046),(-.198,.455,.392,.052),(-.105,.489,.409,.050),(-.033,.507,.425,.049),(.049,.520,.444,.045),(.132,.520,.444,.044),(.177,.517,.438,.043),(.198,.511,.430,.041)],0,'y','z',steps=10)
# Detailed ventilation grille following the back crown; shallow physical channels, dark bottom.
# Use cuts deep enough to be unambiguous from an elevated gameplay camera. One dark inner lining.
for i,y in enumerate([-.218,-.197,-.176,-.155,-.134,-.113,-.092,-.071,-.050]):
    # top surface rises as housing broadens toward the front.
    z=.570+(y+.13)*.105
    bpy.ops.mesh.primitive_cube_add(size=1,location=(0,y,z))
    c=bpy.context.object;c.dimensions=(.278+(.016 if i in (0,8) else 0),.0075,.058)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bpy.context.view_layer.objects.active=c
    b=c.modifiers.new('rounded slit tool','BEVEL');b.width=.0026;b.segments=2
    bpy.ops.object.modifier_apply(modifier=b.name)
    bpy.context.view_layer.objects.active=case
    b=case.modifiers.new('real ventilation groove','BOOLEAN');b.operation='DIFFERENCE';b.object=c;b.solver='EXACT'
    bpy.ops.object.modifier_apply(modifier=b.name);bpy.data.objects.remove(c,do_unlink=True)
    profile=[(-.285,.337),(-.274,.360),(-.252,.374),(-.198,.392),(-.105,.409),(-.033,.425),(.049,.444),(.132,.444),(.177,.438),(.198,.430)]
    h=next(h0+(h1-h0)*(y-y0)/(y1-y0) for (y0,h0),(y1,h1) in zip(profile,profile[1:]) if y0<=y<=y1)
    # Lining visibly below the top opening by 3.5 mm; no raised black strip.
    box('recessed dark air grille lining',(0,y,.374+h/2-.0035),(.268,.0055,.002),2,'x',.0006)
# Broad tapered transition ring concealed in case/border seam, distinct from front cover.
def ring(name,rings,tile,centerz=.374):
    verts=[];f=[]
    for dep,w,h,r in rings:
        verts.extend([(x,dep,z+centerz) for x,z in roundrect(w,h,r,10)])
    n=len(verts)//len(rings)
    for k in range(len(rings)):
        a=k*n;b=((k+1)%len(rings))*n
        for i in range(n):
            j=(i+1)%n;f.append((a+i,a+j,b+j,b+i))
    return mesh(name,verts,f,tile,'z')
# Thin circumferential seam and integral profile around the entire bezel.
ring('rear shell front join',[ (.188,.511,.430,.041),(.197,.512,.432,.042),(.201,.510,.430,.041),(.203,.504,.424,.04),(.197,.494,.415,.038)],1)
ring('molded face bezel',[ (.197,.509,.429,.041),(.211,.513,.433,.041),(.228,.510,.429,.041),(.244,.499,.418,.040),(.252,.480,.397,.039),(.254,.420,.338,.036),(.244,.378,.299,.030),(.231,.359,.282,.028),(.198,.359,.282,.028)],0,.374)
# Glass screen rebate inside front shell. The opening is real, around a separate glass tube face.
ring('inner screen surround',[ (.226,.382,.300,.030),(.248,.382,.300,.030),(.255,.375,.294,.028),(.260,.361,.280,.026),(.245,.353,.273,.025),(.222,.353,.273,.025)],1,.390)
# Dark phosphor tube glass: crowned surface via concentric rounded profiles,
# authentic curvature slightly convex toward the viewer, no emissive texture.
verts=[];f=[]
for q in range(10):
    t=q/9
    # ring width/height decreases toward center, curvature approaches old max Y at center
    w=.3605*(1-t)+.003*t;h=.279*(1-t)+.0023*t;r=.031*(1-t)+.0007*t
    y=.254+.0335*(1-(1-t)**2)
    for x,z in roundrect(w,h,r,10):verts.append((x,y,.390+z))
n=len(verts)//10
for k in range(9):
    for i in range(n):
        a=k*n+i;b=k*n+(i+1)%n;f.append((a,b,b+n,a+n))
f.extend([tuple(reversed(range(n))),tuple(9*n+i for i in range(n))])
mesh('convex phosphor CRT glass',verts,f,3,'x',True)
# Rear projection and power/service area, all retained inside old rear protrusion envelope.
molding('rear panel projection',(0,0,.370),[(-.299,.348,.323,.037),(-.289,.369,.340,.041),(-.278,.380,.360,.042),(-.257,.370,.350,.041)],0,'y','z')
molding('rear connector recess',(0,-.296,.250),[(-.002,.137,.037,.006),(.003,.137,.037,.006),(.005,.129,.031,.005)],2,'y','x')
# Front lower plastic panel and tactile charcoal controls in old button row.
# Control panel uses mild raised lip, not a screen overlay or extra arbitrary illumination.
molding('control strip',(0,.248,.189),[(-.017,.431,.046,.006),(.005,.431,.046,.006),(.010,.413,.041,.005),(.012,.403,.034,.005)],1,'y','x')
for i,x in enumerate([-.032,.015,.062,.109]):
    molding('small rounded tactile control',(x,.261,.192),[(-.005,.028,.018,.006),(.004,.028,.018,.006),(.007,.025,.016,.005),(.009,.022,.013,.004)],2,'y','x',steps=4)
molding('dark power key',(.175,.261,.192),[(-.005,.028,.022,.006),(.003,.028,.022,.006),(.007,.025,.019,.005)],2,'y',steps=4)
molding('tiny nonemissive power indicator',(.147,.261,.193),[(0,.007,.006,.002),(.006,.007,.006,.002),(.007,.005,.004,.0015)],3,'y',steps=3)
# A tiny embossed trim plate on lower left: period-appropriate but fictional no brand.
molding('inset maker marking',(-.142,.261,.192),[(-.004,.074,.009,.003),(.003,.074,.009,.003),(.004,.067,.007,.002)],2,'y',steps=3)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_DesktopMonitor'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_DesktopMonitor'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.260,-.299,0.0];hi=[.260,.28750008,.596]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
