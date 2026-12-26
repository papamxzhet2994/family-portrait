"""Blender 4.3 | original vintage domestic empty picture frame, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.517m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_EmptyPictureFrame');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'FrameAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'FrameSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Four actual mitered solid timber rails. The center remains physically open, no backing,
# photo or glass. Molding cross-section is stepped and rounded from hand-planed outer roll
# toward the recessed interior rabbet, plus narrow polished inner bead.
# u=0 outer edge, u=1 exact original clear aperture. z .051-.465, x +/- .183.
def corners(u):
    x=.239-.056*u;zb=-.001+.052*u;zt=.517-.052*u
    return [(-x,zb),(x,zb),(x,zt),(-x,zt)]
def rail(name,i,profile,tile,grain,n=7):
    verts=[];f=[]
    for k in range(n):
        t=.00065+(1-.0013)*k/(n-1)
        for u,y in profile:
            c=corners(u);a=Vector(c[i]);b=Vector(c[(i+1)%4]);v=a+(b-a)*t
            # subtle wear in front surface, edge height itself preserved at crest.
            dy=.00055*math.sin(math.pi*t)*math.sin(t*math.tau*2+i)*math.sin(u*math.pi) if .025<y<.063 else 0
            verts.append((v.x,y+dy,v.y))
    count=len(profile)
    for k in range(n-1):
        for j in range(count):
            a=k*count+j;b=k*count+(j+1)%count;f.append((a,b,b+count,a+count))
    f.extend([tuple(reversed(range(count))),tuple((n-1)*count+i for i in range(count))])
    return mesh(name,verts,f,tile,grain)
for i in range(4):
    ymin=-.0015 if i%2 else 0.0
    profile=[
        (0,ymin+.009),(0,.037),(.015,.047),(.045,.054),(.095,.061),(.14,.066),(.205,.068),
        (.265,.066),(.33,.061),(.40,.052),(.49,.042),(.58,.038),(.66,.039),(.74,.045),
        (.81,.048),(.86,.045),(.91,.037),(1,.024),(1,.012),(.85,.010),(.83,ymin),(.13,ymin),(.045,ymin+.003)]
    rail('carved walnut miter rail '+str(i),i,profile,0,'z' if i%2 else 'x')
    # Fine inner bead occupies only the original rail with real relief, not another frame.
    bead=[(.80,.044),(.82,.049),(.85,.053),(.90,.054),(.95,.051),(.975,.045),(.98,.039),(.91,.036),(.83,.038)]
    rail('worn polished inner lip '+str(i),i,bead,1,'z' if i%2 else 'x')
# Two old folded hanging tabs are confined to the rear top rail (nothing covers the empty opening).
# The picture would once have been held by small rear tabs; only the mounting hardware survives.
for x in [-.105,.105]:
    molding('small tarnished mounting tab',(x,.004,.491),[(-.0035,.026,.018,.004),(0,.026,.018,.004),(.002,.021,.015,.003)],3,'y','x',steps=3)
    molding('tiny recessed brass screw',(x,.001,.493),[(0,.008,.008,.002),(.002,.008,.008,.002),(.003,.006,.006,.002)],3,'y','x',steps=3)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_EmptyPictureFrame'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_EmptyPictureFrame'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.239,-.0015,-.001];hi=[.239,.068,.517]
for v in m.vertices:
    for k in range(3):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
