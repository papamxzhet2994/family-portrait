"""Blender 4.3.2: an embossed school honor badge and two folded fabric ribbons on the existing merit card."""
import bpy,bmesh,math,sys,random
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector, Matrix
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
vs=[];fs=[];uvraw=[];groups=[]
tiles=[(4,4,632,632),(640,4,1020,380),(640,388,1020,632),(4,640,316,1020),(324,640,636,1020),(644,640,1020,1020)]
def face(indices,k,uv=None):fs.append(list(indices));groups.append(k);uvraw.append(uv)
def loft(rings,ks,caps,uvmaker=None):
    N=len(rings[0]);offset=len(vs)
    for r in rings:vs.extend(r)
    for j,k in enumerate(ks):
        for i in range(N):
            a=offset+j*N+i;b=offset+j*N+(i+1)%N
            uv=[uvmaker(k,u,v) for u,v in [(j,i),(j,i+1),(j+1,i+1),(j+1,i)]] if uvmaker else None
            face((a,b,b+N,a+N),k,uv)
    if caps[0]!=None:face(reversed(range(offset,offset+N)),caps[0])
    if caps[1]!=None:face(range(offset+(len(rings)-1)*N,offset+len(rings)*N),caps[1])
# Worn paper certificate with softly buckled creases. Full thickness approximately 1.8 mm
# (visual pickup scale), with three corners slightly curling in opposite directions.
R=math.radians(-8.5);cb=cos(R);sb=sin(R)
def card(u,v,zoff):
    x=u*.419;y=v*.389
    # paper edges show small irregular trimmed/ruffled silhouette, diagonal old score and turned corner
    x+=.0013*sin(38*v+u*5)*(abs(u)*2)**8;y+=.0012*sin(31*u+v*5)*(abs(v)*2)**9
    z=-.032+.007*sin(pi*u)*sin(2*pi*v)+.005*(max(0,u+v-.64)*4.5)**2-.005*(max(0,-v+u-.67)*4.4)**2+zoff
    return (cb*x-sb*y,sb*x+cb*y+.012,z)
u=[-.5,-.43,-.30,-.18,-.05,.08,.20,.33,.44,.5]
v=[-.5,-.44,-.30,-.16,-.02,.15,.29,.43,.5];N=len(u);M=len(v)
for layer,zoff in enumerate([-.0012,.0012]):
    offset=len(vs)
    for y in v:
        for x in u:vs.append(card(x,y,zoff))
    for j in range(M-1):
        for i in range(N-1):
            ids=[offset+j*N+i,offset+j*N+i+1,offset+(j+1)*N+i+1,offset+(j+1)*N+i]
            uv=[(u[i]+.5,v[j]+.5),(u[i+1]+.5,v[j]+.5),(u[i+1]+.5,v[j+1]+.5),(u[i]+.5,v[j+1]+.5)]
            if layer:face(ids,0,uv)
            else:face(reversed(ids),5,list(reversed(uv)))
edges=list(range(N))+[j*N+N-1 for j in range(1,M)]+list(range((M-1)*N+N-2,(M-1)*N-1,-1))+[j*N for j in range(M-2,0,-1)]
for j,i in enumerate(edges):
    k=edges[(j+1)%len(edges)];face((i,k,k+N*M,i+N*M),5)
# Two separate folded ribbon tails, attached beneath the badge. Each is a thin draped fabric
# strip sampled across its weave; scalloped V-notched ends and a few short frayed warp threads.
def ribbon(s,degree,offset):
    ang=math.radians(degree);ca=cos(ang);sa=sin(ang);rows=22;cols=13;start=len(vs)
    def pos(t,a,side):
        # t=0 hidden behind pin, t=1 at the torn forked tail
        x=a*(.096-.019*t)
        y=.062-.258*t+(.034*max(0,1-abs(a)*2))*t**11
        x+=.008*sin(t*3.1+s)*t
        z=-.025+offset+.015*sin(t*pi*1.08)+.004*sin(t*11.7+s)+.006*cos(a*2*pi+t*3.4)*sin(pi*t)+.0015*side
        z+=.010*t**8*(.55+.45*cos(a*3.4+s))
        xx=s*.016+ca*x-sa*y;yy=sa*x+ca*y
        # Ribbon must remain behind the stamped brass plate throughout its footprint.
        radial=math.hypot(xx,(yy-.022)/.97);tuck=max(0,min(1,(.140-radial)/.027));tuck=tuck*tuck*(3-2*tuck)
        z=min(z,z*(1-tuck)+(-.024+.0015*side)*tuck)
        return (xx,yy,z)
    for side in (-1,1):
        off=len(vs)
        for j in range(rows):
            t=j/(rows-1)
            for i in range(cols):
                a=i/(cols-1)-.5;vs.append(pos(t,a,side))
        for j in range(rows-1):
            for i in range(cols-1):
                ids=[off+j*cols+i,off+j*cols+i+1,off+(j+1)*cols+i+1,off+(j+1)*cols+i]
                uv=[(i/(cols-1),j/(rows-1)),((i+1)/(cols-1),j/(rows-1)),((i+1)/(cols-1),(j+1)/(rows-1)),(i/(cols-1),(j+1)/(rows-1))]
                if side>0:face(ids,1,uv)
                else:face(reversed(ids),1,list(reversed(uv)))
    outline=list(range(cols))+[j*cols+cols-1 for j in range(1,rows)]+list(range((rows-1)*cols+cols-2,(rows-1)*cols-1,-1))+[j*cols for j in range(rows-2,0,-1)]
    for j,i in enumerate(outline):
        k=outline[(j+1)%len(outline)];a=start+i;b=start+k;face((a,b,b+rows*cols,a+rows*cols),1)
    # Threads built as actual small flattened fabric ribbons, remain below 1% total silhouette.
    for j,a in enumerate([-.46,-.31,-.23,-.09,.22,.40]):
        p=Vector(pos(1,a,1));q=Vector(pos(.97,a,1));d=(p-q).normalized()
        u=Vector((.00070,0,0));v=Vector((0,.00062,0));length=.006+.002*(j%3);pts=[p-u,p+u,p+d*length+u+Vector((.001*(-1)**j,0,.0013)),p+d*length-u+Vector((.001*(-1)**j,0,.0013))]
        k=len(vs);vs.extend(pts);face(range(k,k+4),1,[(.22,.96),(.24,.96),(.25,.99),(.23,.99)])
ribbon(-1,-18,0);ribbon(1,18,.003)
# Genuine stamped badge: a rolled edge, thin worn brass and shallow recess, continuous concentric rim.
# Radial topology preserves the emblem's outline under elevated game camera; no intersecting star bars.
cx=0;cy=.022;cz=-.009
def ring(radius,z,N=80):
    return [(cx+radius*cos(2*pi*i/N)*(1+.0017*sin(2*pi*i/N*7)),cy+radius*.97*sin(2*pi*i/N),cz+z) for i in range(N)]
prof=[(.103,-.012),(.108,-.009),(.112,-.004),(.112,.001),(.109,.006),(.104,.010),(.101,.011),(.098,.007),(.093,.003),(.091,.003)]
loft([ring(r,z) for r,z in prof],[3,3,3,2,2,2,3,4,2],(3,2))
# Inner embossed fine rolled ring, subtly mottled aged gold.
loft([ring(r,z) for r,z in [(.090,.003),(.088,.006),(.086,.007),(.084,.004)]],[3,2,3],(None,None))
# Continuous faceted five-point star. Outer silhouette rises from the plate; long arms fold up
# to a raised central dome. Rounded glint catches the crests, darker skirt separates from field.
N=10
def star_ring(scale,z,pointHeight=0):
    return [(cx+scale*(.079 if i%2==0 else .035)*sin(i*pi/5),cy+scale*(.079 if i%2==0 else .035)*cos(i*pi/5),cz+z+(pointHeight if i%2==1 else 0)) for i in range(N)]
loft([star_ring(1.02,.003),star_ring(1,.0065,.002),star_ring(.95,.013,.004),star_ring(.36,.023,.002)], [4,3,2],(None,None))
# Ten small faces rather than one non-planar ngon at the ridged central crown.
c=len(vs);vs.append((cx,cy,cz+.026))
for j in range(N):
    a=c-N+j;b=c-N+(j+1)%N;face((a,b,c),2)
# FBX uses original visual pivot and material remap. A 54° upward-facing tilt improves legibility.
mesh=bpy.data.meshes.new('EmbossedMeritBadge');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('PerfectChild',mesh);bpy.context.collection.objects.link(obj)
uv=mesh.uv_layers.new(name='MeritAtlas')
for f,k,q in zip(mesh.polygons,groups,uvraw):
    l,t,r,b=tiles[k]
    for j,li in enumerate(f.loop_indices):
        p=mesh.vertices[mesh.loops[li].vertex_index].co
        a,c=q[j] if q else (p.x/.48+.5,p.y/.48+.5)
        uv.data[li].uv=((l+(r-l)*max(.003,min(.997,a)))/1024,1-(b-(b-t)*max(.003,min(.997,c)))/1024)
    f.use_smooth=len(f.vertices)==4 and k!=2
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>.55:e.smooth=False
bm.to_mesh(mesh);bm.free()
mesh.transform(Matrix.Rotation(math.radians(53),4,'X'))
mesh.calc_loop_triangles()
assert min(t.area for t in mesh.loop_triangles)>=1e-12
mat=bpy.data.materials.new('FPR_PerfectChild');mat.diffuse_color=(.65,.43,.16,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
