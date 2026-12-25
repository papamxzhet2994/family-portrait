"""Authored two-step birch / worn painted plywood stool, +Y front Z up."""
import bpy,sys,math
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
from pathlib import Path
out=Path(sys.argv[-1]); bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_StepStool'); parts=[]
def finalize(o,zone,bevel=.004):
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    if bevel:
        mod=o.modifiers.new('worn routed edges','BEVEL');mod.width=bevel;mod.segments=3;mod.limit_method='ANGLE';mod.angle_limit=.25
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in o.data.polygons:p.use_smooth=True
    mod=o.modifiers.new('face weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    o.select_set(False);o.data.materials.append(mat)
    parts.append((o,zone));return o
def extrusion(name,poly,low,high,axis,zone,bevel=.003):
    def point(a,b,c):
        if axis==0:return(c,a,b)
        if axis==1:return(a,c,b)
        return(a,b,c)
    n=len(poly);verts=[point(*p,z) for z in (low,high) for p in poly]
    faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
    # mesh orientation is independent of axis sign
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(mesh);bm.free()
    return finalize(o,zone,bevel)
def tread(name,cy,hy,zlo,zhi,zone):
    # broad, genuinely molded corners, narrower back, subtly bowed front
    hx=.209
    poly=[]
    corners=[(hx-.021,cy+hy-.022,0),( -hx+.021,cy+hy-.022,90),(-hx+.021,cy-hy+.022,180),(hx-.021,cy-hy+.022,270)]
    # counterclockwise rounded corners
    for cx,c_y,start in corners:
        for i in range(7):
            a=math.radians(start+90*i/6);poly.append((cx+.021*math.cos(a),c_y+.022*math.sin(a)))
    return extrusion(name,poly,zlo,zhi,2,zone,.009)
# The deep sides taper into carefully shaped feet and have actual arch openings.
# Old side was a full vertical rectangle: this sculpt deliberately preserves external envelope
# while cutting a graceful, stable child-sized stair profile.
side=[(-.166,0),(-.113,0),(-.108,.023),(-.093,.049),(-.069,.070),(-.042,.079),
      (-.006,.082),(.032,.077),(.065,.060),(.089,.035),(.098,0),(.166,0),
      (.166,.194),(.151,.228),(.076,.263),(.041,.289),(.019,.334),(.013,.418),
      (-.028,.45),(-.122,.45),(-.151,.424),(-.161,.322)]
for s in (-1,1):
    extrusion('profiled birch cheek '+str(s),side,min(s*.1675,s*.2125),max(s*.1675,s*.2125),0,1,.008)
tread('upper molded timber seat',-.065,.145,.4125,.4775,0)
tread('lower molded stair tread',.14,.12,.1825,.2475,0)
# Rear brace, cut shallow bowed top/bottom edge, visible through arches
extrusion('shaped rear stretcher',[(-.18,.203),(-.141,.208),(-.08,.214),(0,.215),(.08,.213),(.141,.206),(.18,.201),(.18,.278),(.14,.274),(0,.266),(-.14,.274),(-.18,.278)],-.16,-.084,1,1,.004)
# Recessed visible wooden dowel plugs in broad cheeks, dark ring and light end grain
for sx in (-1,1):
    for y,z in [(-.107,.427),(-.04,.427),(.105,.218),(-.121,.238)]:
        for r,depth,zone,x in [(.008,.002,2,sx*.2109),(.0057,.0018,3,sx*.2120)]:
            bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r,depth=depth,rotation=(0,math.pi/2,0),location=(x,y,z))
            finalize(bpy.context.object,zone,0)
# Fit legacy evaluated envelope, including full footprint and both contact heights.
targetlo=Vector((-.2125,-.21,0));targethi=Vector((.2125,.26,.4775))
allvs=[o.matrix_world@v.co for o,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone in parts:
    M=o.matrix_world.copy()
    for v in o.data.vertices:
        p=M@v.co
        v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
    o.matrix_world.identity();o.data.update()
    # Four UV atlas regions, all with generous extrusion-safe insets.
    uv=o.data.uv_layers.new(name='Atlas')
    l=[min(v.co[j] for v in o.data.vertices) for j in range(3)]
    h=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
    for p in o.data.polygons:
        n=p.normal;ax=max(range(3),key=lambda j:abs(n[j]))
        axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
        if zone==1 and ax==0: axes=[2,1] # grain runs vertically on painted plywood faces
        for li in p.loop_indices:
            v=o.data.vertices[o.data.loops[li].vertex_index].co
            u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
            uv.data[li].uv=((zone%2+.035+.93*u)/2,(zone//2+.035+.93*t)/2)
    o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_StepStool_Authored';o.data.name='FPR_StepStoolMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
