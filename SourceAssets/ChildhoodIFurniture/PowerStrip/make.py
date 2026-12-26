"""Blender 4.3: fictional game-art domestic four-way extension cord.
Actual recessed socket cavities, molded housing, non-glowing switch,
continuous legacy cable route with compact molded plug silhouette.
No electrical/mechanical instructions or real-world functionality."""
import bpy,bmesh,math,sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ma=bpy.data.materials.new('FPR_PowerStrip');ma.use_nodes=True
n=ma.node_tree.nodes;l=ma.node_tree.links;p=n.get('Principled BSDF')
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'StripAlbedo.png'));l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'StripSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs[0],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
vs=[];fs=[];tags=[];lookup={}
def vv(p):
    p=tuple(p);k=tuple(round(x,8) for x in p)
    if k not in lookup:lookup[k]=len(vs);vs.append(p)
    return lookup[k]
def F(points,tile,smooth=False):
    ids=tuple(vv(x) for x in points)
    assert len(set(ids))==len(ids)
    fs.append(ids);tags.append((tile,smooth))
def rect(x0,x1,y0,y1,z,nx=8,ny=8):
    return [(x0+(x1-x0)*i/nx,y0,z) for i in range(nx)]+[(x1,y0+(y1-y0)*i/ny,z) for i in range(ny)]+[(x1+(x0-x1)*i/nx,y1,z) for i in range(nx)]+[(x0,y1+(y0-y1)*i/ny,z) for i in range(ny)]
def ring(cx,cy,r,z,reference):
    result=[]
    for x,y,_ in reference:
        a=math.atan2(y-cy,x-cx);result.append((cx+r*math.cos(a),cy+r*math.sin(a),z))
    return result
def bridge(a,b,tile,smooth=True):
    assert len(a)==len(b)
    for i in range(len(a)):
        j=(i+1)%len(a);F((a[i],a[j],b[j],b[i]),tile,smooth)
def cap(a,tile,smooth=False):
    center=tuple(sum(v[i] for v in a)/len(a) for i in range(3))
    for k in range(len(a)):F((center,a[k],a[(k+1)%len(a)]),tile,smooth)
# Main deck has four actual sockets. Square outer cells share edges with
# each other, with annular profiled radial walls to genuine pin recesses.
deck_z=.035;w=.0358
for cy in [-.094,-.034,.026,.086]:
    outer=rect(-w,w,cy-.03,cy+.03,deck_z)
    rings=[outer,ring(0,cy,.0272,.0356,outer),ring(0,cy,.0260,.0400,outer),
           ring(0,cy,.0242,.0400,outer),ring(0,cy,.0229,.0378,outer),
           ring(0,cy,.0217,.0245,outer),ring(0,cy,.0205,.0230,outer)]
    for i in range(len(rings)-1):bridge(rings[i],rings[i+1],0 if i<=1 else 2, i>0)
    # Pin recesses and closed socket cavity bottoms, not black decals.
    floor=rect(-.016,.016,cy-.011,cy+.011,.023)
    bridge(rings[-1],floor,2,False)
    for cx in [-.008,.008]:
        half=rect(cx-.008,cx+.008,cy-.011,cy+.011,.023,nx=4,ny=8)
        hole=ring(cx,cy,.0039,.023,half)
        sink=ring(cx,cy,.00305,.020,half)
        end=ring(cx,cy,.00295,.0185,half)
        bridge(half,hole,2,False);bridge(hole,sink,3);bridge(sink,end,3);cap(end,3)
# Non-socket top ends; matching perimeter sampling lets an integral housing
# wrap around the deck. End-cap corners softened within the old envelope.
top_rear=rect(-w,w,-.140,-.124,deck_z,nx=8,ny=4)
top_front=rect(-w,w,.116,.140,deck_z,nx=8,ny=4)
cap(top_rear,0);cap(top_front,0)
# Find the perimeter of the open deck. Interior common edges already share
# indices; only outer boundary remains. Extrude molded rounded case walls
# around this outline, including seam and shallow foot bevel.
counts={}
for f in fs:
    for a,b in zip(f,f[1:]+f[:1]):
        k=tuple(sorted((a,b)));counts[k]=counts.get(k,0)+1
boundary=[k for k,c in counts.items() if c==1]
adj={}
for a,b in boundary:adj.setdefault(a,[]).append(b);adj.setdefault(b,[]).append(a)
assert all(len(a)==2 for a in adj.values()),[i for i,a in adj.items() if len(a)!=2]
start=min(adj);seq=[start];last=None;a=start
while True:
    b=next(i for i in adj[a] if i!=last)
    if b==start:break
    seq.append(b);last,a=a,b
outline=[vs[i] for i in seq];assert len(outline)==len(adj)
profiles=[outline]
for z,xx,yy in [(.033,.039,.1434),(.028,.040,.1445),(.019,.040,.1445),(.0175,.0394,.1440),
                (.016,.0394,.1440),(.014,.040,.1445),(.006,.0397,.1440),(.0018,.0376,.142), (0,.0358,.140)]:
    profile=[]
    for x,y,_ in outline:
        u=x/w;v=y/.14
        # slight corner bevel along the long case outline
        roundoff=.0018*abs(u*v)**14
        profile.append((u*(xx-roundoff),v*(yy-roundoff),z))
    profiles.append(profile)
for i in range(len(profiles)-1):
    bridge(profiles[i],profiles[i+1],1 if i in (3,4) else 0,True)
cap(profiles[-1],1)
# Small unlit red switch with a real sculpted overmolded frame. Top of
# rocker reaches original overall .042m; no emission/material animations.
def rounded_prism(cx,cy,prof,tile,step=5):
    out=[]
    for z,dx,dy,r in prof:
        q=[]
        for sx,sy,a0 in [(1,1,0),(-1,1,math.pi/2),(-1,-1,math.pi),(1,-1,3*math.pi/2)]:
            for i in range(step+1):
                a=a0+math.pi/2*i/step;q.append((cx+sx*(dx/2-r)+r*math.cos(a),cy+sy*(dy/2-r)+r*math.sin(a),z))
        out.append(q)
    for a,b in zip(out,out[1:]):bridge(a,b,tile)
    cap(out[0],tile);cap(out[-1],tile)
rounded_prism(0,.127,[(.0344,.027,.017,.003),(.0366,.027,.017,.003),(.0385,.024,.0145,.0025)],1)
rounded_prism(0,.127,[(.0378,.020,.0118,.0023),(.040,.020,.0118,.0023),(.042,.0184,.0104,.002)],4)
# Subtle dark side score and two molded screw-heads below (visual art only).
# Cable route measured from actual old disconnected segment centers;
# fillet only the turns to avoid large silhouette/placement changes.
raw=[Vector((0,-.1416,.015)),Vector((-.026,-.202,.012)),Vector((-.100,-.2253,.010)),
     Vector((-.154,-.204,.010)),Vector((-.170,-.156,.009)),Vector((-.192,-.1475,.0085))]
path=[raw[0]]
for i in range(1,len(raw)-1):
    prev,cur,nex=raw[i-1:i+2]
    d=.011
    a=cur+(prev-cur).normalized()*d;b=cur+(nex-cur).normalized()*d
    path.append(a)
    for j in range(1,9):
        t=j/8;path.append(a*(1-t)**2+cur*2*t*(1-t)+b*t*t)
path.append(raw[-1])
# Cable radial profile; a single continuous curved sleeve.
def swept(points,radii,tile,N=14,smooth=True):
    prof=[]
    for i,p in enumerate(points):
        tangent=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
        n=Vector((0,0,1));k=tangent.cross(n).normalized();n=k.cross(tangent).normalized()
        r1,r2=radii[i] if isinstance(radii[i],tuple) else (radii[i],radii[i])
        prof.append([tuple(p+n*r1*math.cos(math.tau*j/N)+k*r2*math.sin(math.tau*j/N)) for j in range(N)])
    for a,b in zip(prof,prof[1:]):bridge(a,b,tile,smooth)
    cap(prof[0],tile);cap(prof[-1],tile)
# thickness near x=-.10 maintains old y extent; curvature fillet within original cable trace.
radii=[(.0062,.0067) for _ in path];swept(path,radii,5)
# molded strain-relief at the cable entry, several subtle ribs molded in
# same dark rubber, curve follows old exit without extra footprint.
direction=(raw[1]-raw[0]).normalized()
pts=[raw[0]+direction*d for d in [0,.003,.006,.009,.012,.015]]
swept(pts,[.009,.009,.008,.0077,.0072,.0069],5,14)
# compact inert molded plug at existing cord end; no functional parts.
# Fit the body and tiny visual plug prongs into the final legacy segment.
a=raw[-1];direction=Vector((-.9535,.301,.0)).normalized();side=direction.cross(Vector((0,0,1))).normalized()
pts=[a+direction*d for d in [-.006,-.003,.001,.006,.010,.0129]]
swept(pts,[(.0058,.007),(.0068,.0091),(.0071,.0095),(.007,.0095),(.0058,.008),(.0045,.0067)],5,16)
for s in [-1,1]:
    pa=a+direction*.0105+side*s*.004
    swept([pa,pa+direction*.0045,pa+direction*.008],[.0014,.0014,.0012],6,10)
# Exactly preserve legacy global bounds; local positions remain close to
# measured body and cord route. One renderer/material.
lo=[-.21349196135997772,-.23164983093738556,-2.2799119037131277e-08];hi=[.03999999910593033,.1445000022649765,.04200001433491707]
mn=[min(p[k] for p in vs) for k in range(3)];mx=[max(p[k] for p in vs) for k in range(3)]
vs=[tuple(lo[k]+(v[k]-mn[k])*(hi[k]-lo[k])/(mx[k]-mn[k]) for k in range(3)) for v in vs]
m=bpy.data.meshes.new('FP_PowerStrip');m.from_pydata(vs,[],fs);m.update()
o=bpy.data.objects.new('FP_PowerStrip',m);bpy.context.collection.objects.link(o);o.data.materials.append(ma)
uv=m.uv_layers.new(name='SurfaceUV')
for poly,(tile,smooth) in zip(m.polygons,tags):
    ox=.25*(tile%4);oy=.5*(1-tile//4)
    poly.use_smooth=smooth
    axis=max(range(3),key=lambda j:abs(poly.normal[j]));axes=[i for i in range(3) if i!=axis]
    for li in poly.loop_indices:
        p=m.vertices[m.loops[li].vertex_index].co
        u=(p[axes[0]]-lo[axes[0]])/(hi[axes[0]]-lo[axes[0]]);v=(p[axes[1]]-lo[axes[1]])/(hi[axes[1]]-lo[axes[1]])
        uv.data[li].uv=(ox+.006+.238*u,oy+.009+.482*v)
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
bpy.context.view_layer.objects.active=o;o.select_set(True)
mod=o.modifiers.new('render ready triangulation','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';bpy.ops.object.modifier_apply(modifier=mod.name)
m.calc_loop_triangles();print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles));assert min(t.area for t in m.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
