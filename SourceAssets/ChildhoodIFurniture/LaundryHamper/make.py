"""Blender 4.3 | original old woven laundry hamper, legacy bounds preserved.
+Y is the cabinet front; top is level at z=.468m. All relief is modeled, not baked."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_LaundryHamper');mat.use_nodes=True
n=mat.node_tree.nodes; l=mat.node_tree.links
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'HamperAlbedo.png'))
p=n.get('Principled BSDF');l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'HamperSurface.png'));surf.image.colorspace_settings.name='Non-Color'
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
# Handwoven basket: physically raised uprights and alternating over-under rows around a dark
# inner wicker lining. Keep old round tapered silhouette and four binding strips.
def circ_shell(name,profile,tile,segments=40,closed=True):
    verts=[];f=[]
    for r,z in profile:
        for i in range(segments):
            a=math.tau*i/segments
            verts.append((r*math.cos(a),r*math.sin(a),z))
    nn=len(profile)
    for k in range(nn if closed else nn-1):
        m=(k+1)%nn
        for i in range(segments):
            j=(i+1)%segments;f.append((k*segments+i,k*segments+j,m*segments+j,m*segments+i))
    if not closed:
        f.extend([tuple(reversed(range(segments))),tuple((nn-1)*segments+i for i in range(segments))])
    return mesh(name,verts,f,tile,'z',True)
# Flat basket base; genuine dark basket bottom panel and continuous turned foot ring.
circ_shell('woven base panel',[(.166,0),(.170,.006),(.174,.012),(.177,.018),(.174,.029)],1,40,False)
circ_shell('structural tapered basket shell',[(.174,.015),(.179,.04),(.183,.08),(.190,.18),(.197,.30),(.209,.43),(.216,.468),(.217,.485),(.205,.49),(.197,.476),(.191,.43),(.179,.30),(.172,.18),(.165,.08),(.164,.024)],1)
# radial position through heights legacy taper, slightly imperfect hand-built wicker.
def radius(z):
    p=[(0,.170),(.05,.184),(.177,.194),(.315,.203),(.466,.218),(.49,.215)]
    for (z0,r0),(z1,r1) in zip(p,p[1:]):
        if z0<=z<=z1:return r0+(r1-r0)*(z-z0)/(z1-z0)
    return p[-1][1]
# Continuous woven rings: every other crossing climbs over the vertical reed then dips beneath next.
# Tube's cross section is flattened vertically like split willow cane, not a cheap painted pattern.
def row(name,z,r,amp,phase,tile,samples=112,sections=6,vr=.009,rr=.004):
    verts=[];f=[]
    for i in range(samples):
        a=math.tau*i/samples
        rad=r+amp*math.cos(12*a+phase)+.0012*math.sin(5*a+phase*.31)+.0007*math.sin(9*a+.4)
        zz=z+.0008*math.sin(7*a+.14*phase)
        for j in range(sections):
            b=math.tau*j/sections;ro=rad+rr*math.cos(b)
            verts.append((ro*math.cos(a),ro*math.sin(a),zz+vr*math.sin(b)))
    for i in range(samples):
        for j in range(sections):
            a=i*sections+j;b=i*sections+(j+1)%sections;c=((i+1)%samples)*sections+(j+1)%sections;d=((i+1)%samples)*sections+j
            f.append((a,b,c,d))
    return mesh(name,verts,f,tile,'x',True)
# Upright wicker splints, actual slightly irregular taper and repeated alternating intersections.
for i in range(24):
    a=math.tau*i/24
    verts=[];f=[];n=5;layers=8
    for j in range(layers):
        z=.019+.451*j/(layers-1)
        ang=a+.005*math.sin(z*13+i)
        # splints are flat reeds on the wall of basket, not oversized dowels
        rad=radius(z)+.0007*math.sin(z*18+i)
        for k in range(n):
            t=math.tau*k/n; r=rad+.004*math.cos(t); tang=.0075*math.sin(t)
            verts.append((r*math.cos(ang)-tang*math.sin(ang),r*math.sin(ang)+tang*math.cos(ang),z))
    for j in range(layers-1):
        for i1 in range(n):
            a1=j*n+i1;b=j*n+(i1+1)%n;f.append((a1,b,b+n,a1+n))
    f.extend([tuple(reversed(range(n))),tuple((layers-1)*n+i1 for i1 in range(n))])
    mesh('hand-split upright wicker reed',verts,f,3 if i%4==0 else 0,'z',True)
for i in range(17):
    z=.030+i*.026
    row('alternating rattan weave course',z,radius(z)+.001,.0063,math.pi*i,0 if i%3 else 3,72,5,.013,.0044)
# Four circumferential bands retained at original elevations; broad doubled binding strips.
for zi,rad in [(.05,.192),(.177,.202),(.315,.211),(.466,.225)]:
    circ_shell('hand-bound reinforcement strip',[(rad-.008,zi-.010),(rad+.006,zi-.010),(rad+.009,zi-.005),(rad+.009,zi+.005),(rad+.006,zi+.010),(rad-.008,zi+.010)],1,40)
    # Thin upper rounded line follows binding, reed colour reads as polished by handling.
# Braided rolled rim at the mouth, two interlacing rounded reed cords.
def braid(name,phase,tile):
    n=168;ss=6;verts=[];f=[]
    for i in range(n):
        a=math.tau*i/n; r=.2225+.0068*math.cos(a*24+phase); z=.4735+.0098*math.sin(a*24+phase)
        for j in range(ss):
            b=math.tau*j/ss;ro=r+.0066*math.cos(b);verts.append((ro*math.cos(a),ro*math.sin(a),z+.0067*math.sin(b)))
    for i in range(n):
        for j in range(ss):
            a=i*ss+j;b=i*ss+(j+1)%ss;c=((i+1)%n)*ss+(j+1)%ss;d=((i+1)%n)*ss+j;f.append((a,b,c,d))
    return mesh(name,verts,f,tile,'x',True)
braid('intertwined willow rolled edge',0,0)
braid('intertwined willow rolled edge partner',math.pi,3)
# Retain the old pale sage folded laundry insert: rectangular support at .468m,
# hidden beneath FoldedBlankets instances, no extra volume past the original top opening.
molding('folded sage laundry bottom',(-.008,0,0),[(.420,.297,.316,.012),(.427,.310,.330,.014),(.437,.310,.330,.013),(.444,.303,.324,.011)],2)
molding('folded sage top cloth support',(-.008,0,0),[(.440,.304,.324,.011),(.450,.310,.330,.012),(.460,.309,.328,.009),(.468,.29848,.31848,.0065)],2)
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_LaundryHamper'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
m=o.data;m.name='FP_LaundryHamper'
mins=[min(v.co[k] for v in m.vertices) for k in range(3)];maxs=[max(v.co[k] for v in m.vertices) for k in range(3)]
lo=[-.2359347194,-.2359346449,0.0];hi=[.2359347194,.2359347939,.49]
for v in m.vertices:
    for k in range(2):v.co[k]=lo[k]+(v.co[k]-mins[k])*(hi[k]-lo[k])/(maxs[k]-mins[k])
mod=o.modifiers.new('triangulate finished furniture','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';mod.keep_custom_normals=True
bpy.ops.object.modifier_apply(modifier=mod.name)
m=o.data;m.calc_loop_triangles()
assert min(t.area for t in m.loop_triangles)>1e-12
print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
