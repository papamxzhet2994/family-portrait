"""Blender 4.3 | original household shoe bench, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.4775m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_ShoeBench');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'WalnutAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'WalnutSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Shoe bench: mortised lower rack, shaped apron, and a broad, level solid seat.
# Original four shelf slats stay explicit and open underneath. No cushion or added clutter.
# Rounded square profiles throughout; taper and rake are cut into timber rather than cylindrical legs.
def leg(sx,sy):
    cx=sx*.432; cy=sy*.135
    verts=[];f=[]
    for z,w,d,r,shift in [
        (0,.060,.060,.008,.016),(.008,.066,.066,.009,.016),(.024,.068,.068,.009,.016),
        (.046,.063,.065,.008,.014),(.112,.064,.067,.006,.009),(.143,.073,.074,.006,.006),
        (.184,.071,.071,.006,.004),(.257,.060,.063,.007,.002),(.335,.068,.070,.009,0),
        (.378,.081,.082,.009,0),(.392,.090,.090,.010,0),(.408,.086,.084,.008,0),(.430,.080,.080,.007,0)]:
        for u,v in roundrect(w,d,r,4):verts.append((cx+sx*shift+u,cy+sy*shift*.65+v,z))
    ring=20
    for j in range(len(verts)//ring-1):
        for i in range(ring):
            a=j*ring+i;b=j*ring+(i+1)%ring; f.append((a,b,b+ring,a+ring))
    f.extend([tuple(reversed(range(ring))),tuple(len(verts)-ring+i for i in range(ring))])
    return mesh('mortised solid tapered leg',verts,f,1,'z',False)
for sx in [-1,1]:
    for sy in [-1,1]:leg(sx,sy)
# Traditional curved apron: broad, slightly hollowed underside at centre, leaving strong shoulders
# at each leg; real rounded edges follow contour, and seating plank remains entirely flat.
def apron(name,span,offset,axis):
    n=48;pts=[]
    for i in range(n+1):
        u=(i/n*2-1)*span/2
        q=abs(u/(span/2))
        z=.333+.043*(1-q*q)**2
        pts.append((u,z))
    pts.extend([(span/2,.435),(-span/2,.435)])
    f=[];v=[]
    for depth in [-.017,.017]:
        for u,z in pts:
            v.append((u,offset+depth,z) if axis=='x' else (offset+depth,u,z))
    ring=len(pts)
    for i in range(ring):
        j=(i+1)%ring;f.append((i,j,j+ring,i+ring))
    f.extend([tuple(reversed(range(ring))),tuple(ring+i for i in range(ring))])
    o=mesh(name,v,f,0,'x' if axis=='x' else 'y',False)
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    mod=o.modifiers.new('hand softened apron edges','BEVEL');mod.width=.005;mod.segments=3;mod.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
for sy in [-1,1]:apron('curved front or rear seat rail',.870,sy*.135,'x')
for sx in [-1,1]:apron('curved side seat rail',.272,sx*.432,'y')
# Subtle narrow edge molding follows long apron; older repairs show peg ends at the mortises.
for sy in [-1,1]:
    molding('seat rail top bead',(0,sy*.152,.417),[(-.010,.874,.021,.006),(.003,.878,.023,.007),(.006,.868,.019,.005)],1,'y','x',steps=4)
# Cross beams hold four shelf planks and leave clearance below the shoe rack.
for sx in [-1,1]:
    molding('mortised lower rack end brace',(sx*.432,0,.120),[(-.030,.333,.060,.009),(-.019,.337,.063,.009),(.019,.337,.063,.009),(.030,.333,.060,.009)],1,'x','y',steps=4)
for iy,yy in enumerate([-.150,-.050,.050,.150]):
    molding('rounded shoe rack board '+str(iy),(0,yy,0),[(.125,.890,.069,.009),(.132,.904,.078,.013),(.152,.904,.078,.013),(.1595,.892,.070,.009)],2 if iy%2 else 0,'z','x',steps=5)
# Wooden dowel plugs, only at actual joints. Their darker cross-grain reads as joinery.
for sx in [-1,1]:
    for sy in [-1,1]:
        for zz in [.400,.143]:
            molding('end grain tenon peg',(sx*.432,sy*.176,zz),[(-.003,.018,.018,.008),(.002,.018,.018,.008),(.004,.016,.016,.007)],3,'y','z',steps=4)
# Broad, richly rounded seating slab. A full single level contact face keeps shoes/other props aligned.
molding('underside shoulder',(0,0,0),[(.418,.942,.352,.032),(.425,.970,.374,.035),(.434,.998,.400,.041)],1,steps=6)
molding('rolled solid seat edge',(0,0,0),[(.430,.991,.393,.038),(.439,1.012,.412,.044),(.446,1.020,.420,.046),(.457,1.020,.420,.046),(.466,1.015,.415,.043)],0,steps=6)
molding('flat hand worn seat',(0,0,0),[(.460,1.020,.420,.046),(.468,1.014,.414,.043),(.474,1.002,.403,.040),(.4775,.986,.388,.036)],2,steps=6)
# UVs: one texture atlas with plank orientation assigned independently for each piece.
for o,tile,grain in parts:
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');world=[o.matrix_world@v.co for v in m.vertices]
    mins=[min(v[k] for v in world) for k in range(3)];maxs=[max(v[k] for v in world) for k in range(3)]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for p in m.polygons:
        a=max(range(3),key=lambda k:abs(p.normal[k]));axes=[k for k in range(3) if k!=a]
        u=({'x':0,'y':1,'z':2}[grain] if {'x':0,'y':1,'z':2}[grain] in axes else axes[0]);v=next(k for k in axes if k!=u)
        for li in p.loop_indices:
            co=world[m.loops[li].vertex_index]
            uu=(co[u]-mins[u])/max(1e-8,maxs[u]-mins[u]);vv=(co[v]-mins[v])/max(1e-8,maxs[v]-mins[v])
            # atlas gutter and different offsets for all visible strip widths
            uv.data[li].uv=(ox+.008+.484*uu,oy+.008+.484*vv)
# Combine to one renderer and fix final min/max to original old fit.
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_ShoeBench'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_ShoeBench'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.5099999905,-.209999919,-2.792e-8];hi=[.5099999905,.210000068,.4775000215]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
