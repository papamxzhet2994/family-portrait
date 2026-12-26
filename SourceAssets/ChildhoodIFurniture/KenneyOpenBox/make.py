"""Blender 4.3: original aged kraft corrugated open carton.
Maintains exact Stage04 open-box footprint, side flap slopes and support.
One joined render mesh with genuine walls, cut edges, folded flaps, cavity."""
import bpy,bmesh,math,sys
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ma=bpy.data.materials.new('FPR_KenneyOpenBox');ma.use_nodes=True
n=ma.node_tree.nodes;l=ma.node_tree.links;p=n.get('Principled BSDF')
im=n.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'KraftAlbedo.png'));l.new(im.outputs['Color'],p.inputs['Base Color'])
surf=n.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'KraftSurface.png'));surf.image.colorspace_settings.name='Non-Color'
split=n.new('ShaderNodeSeparateColor');l.new(surf.outputs[0],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(surf.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
verts=[];faces=[];spec=[]
def vertex(v):verts.append(v);return len(verts)-1
def face(ids,tile,axis,limits=None):
    faces.append(tuple(ids));spec.append((tile,axis,limits))
A=.162589; H=.338185; X=.2845307; Z=.43; TH=.0045
# Rounded 1.7 mm scored corners. Each side has 9 interior points plus two
# nearly-corner points. Paperboard compresses inward, never expands beyond
# its original bounding body.
U=[-1,-.988,-.84,-.63,-.42,-.21,0,.21,.42,.63,.84,.988]
N=len(U)*4
def bump(u,z,side):
    # Shallow crushed edges and a diagonal packaging crease, differing per face.
    f=math.sin(math.pi*max(0,min(1,z/H)))**.6
    dent=.0008+.0052*math.exp(-((u-.56+.12*side)/.32)**2-((z-.090-.018*side)/.065)**2)
    dent+=.0020*math.exp(-((u+.42-.7*z/H)/.22)**2-((z-.21)/.15)**2)
    return dent*f
def boundary(side,u,z,inner=False):
    a=A-(TH if inner else 0)
    # close board corners, where board's scored crease adds inward pressure
    w=a*u;inward=bump(u,z,side)
    if abs(u)>.975: inward*=.1
    # a shared corner coordinate at both faces; slight geometric seam
    k=a-inward
    # Front/rear open scored rim slightly crushed in upper middle; endpoints
    # at adjoining X-end hinges remain unchanged.
    if side in (0,2):
        rimWeight=max(0,(z-.296)/(H-.296))
        z-=rimWeight*.0065*math.exp(-((u-.39+.31*side)/.32)**2)*(1-abs(u)**3)
    if side==0:return (w,-k,z)
    if side==1:return (k,w,z)
    if side==2:return (-w,k,z)
    return (-k,-w,z)
# continuous profile from underside to outer walls, thickness on rim, down
# inside to a real flat closed bottom. Geometry is one mathematical shell.
profiles=[(0,False),(.008,False),(.031,False),(.068,False),(.115,False),(.16,False),(.214,False),(.258,False),(.296,False),(.322,False),(H,False),
          (H,True),(.315,True),(.27,True),(.215,True),(.16,True),(.11,True),(.055,True),(.010,True)]
for z,inner in profiles:
    for side in range(4):
        for u in U:vertex(boundary(side,u,z,inner))
for j in range(len(profiles)-1):
    for k in range(N):
        a=j*N+k;b=j*N+(k+1)%N;side=k//len(U);axis='y' if side in (0,2) else 'x'
        tile=(0 if j<10 else (2 if j==10 else 1))
        if j<2 and side in (1,3):tile=4
        face((a,b,b+N,a+N),tile,axis,(-A,A,0,H))
# base support and cavity floor, each cap fan shares every edge of wall.
for j,(z,tile,rev) in [(0,(0,1,True)),(len(profiles)-1,(.010,1,False))]:
    c=vertex((0,0,z))
    for k in range(N):
        f=(c,j*N+k,j*N+(k+1)%N);face(f[::-1] if rev else f,tile,'z',(-A,A,-A,A))
# Original two opposite flap profiles fold outward/upward along X. Each
# flap is a separate real solid sheet extending from the original rim,
# broad crease at the hinge; bent corners remain inside legacy profile.
# Corrugation visible only on 4.5mm cut edge.
def flap(s):
    nu=9;nv=13;start=len(verts)
    for layer in [0,1]:
        for i in range(nu):
            u=i/(nu-1)
            for k in range(nv):
                t=k/(nv-1)*2-1
                # Slightly irregular compressed corners with subtle diagonal
                # fold; no sharp spike or geometry outside legacy flap.
                crease=.0030*math.sin(math.pi*u)*math.sin(t*2.9+s*.7)
                crumple=.0082*u*u*abs(t)**5*(1+.25*s*t) + .0021*math.sin(math.pi*u)*math.sin(t*5+s)**2
                x=s*((A-.0035)+(X-(A-.0035))*u-.0034*u*abs(t)**4)
                y=t*(A-.002*u*abs(t)**3)
                z=H+(Z-H)*u+crease-crumple
                # Outer edge exact maximum at one broad middle section.
                if i==nu-1 and k==nv//2:x=s*X;z=Z
                if layer==1:
                    x+=s*.0019*(1-u*.15);z-=.004
                    x=s*min(abs(x),X-.00015)
                vertex((x,y,z))
    M=nu*nv
    for layer in [0,1]:
        for i in range(nu-1):
            for k in range(nv-1):
                a=start+layer*M+i*nv+k
                face((a,a+1,a+1+nv,a+nv),1 if layer==0 else 0,'z',(-X,X,-A,A))
    edge=list(range(nv))+[i*nv+nv-1 for i in range(1,nu)]+list(range(M-2,M-nv-1,-1))+[i*nv for i in range(nu-2,0,-1)]
    for i,a in enumerate(edge):
        b=edge[(i+1)%len(edge)]
        face((start+a,start+b,start+b+M,start+a+M),2,'edge')
flap(-1);flap(1)
# The other two panels tuck neatly inside the carton, folded flat against
# the liner. Their thick visible edges sit below the rim and do not close
# the opening. Small scores make the once-folded cardboard identifiable.
def inward_flap(sign):
    a=.149;z0=.187;z1=H-.006
    # Rectangular thick panel in front/back inner face, slight curl at bottom
    start=len(verts)
    corners=[(-a,z0+.005),(-.076,z0),(.075,z0+.004),(a,z0+.008),(a,z1),(-a,z1)]
    for layer in [0,1]:
        for x,z in corners:
            f=(z1-z)/(z1-z0)
            y=sign*(A-TH-.0028-.006*f*f-.0033*layer)
            vertex((x,y,z))
    N2=len(corners)
    face(tuple(start+i for i in range(N2)),1,'y',(-a,a,z0,z1))
    face(tuple(start+N2+i for i in range(N2)),1,'y',(-a,a,z0,z1))
    for i in range(N2):j=(i+1)%N2;face((start+i,start+j,start+j+N2,start+i+N2),2,'edge')
inward_flap(1);inward_flap(-1)
# A single faded kraft packing-tape remnant on front panel. It is a thin
# properly curved sheet inside legacy dimensions, not a gratuitous label.
# Tape follows the actual wall's dents with a very small .00035 offset.
def tape():
    start=len(verts);W=.054;cx=.025
    rows=[(.012,1),(.025,1),(.047,.99),(.073,1),(.102,.97),(.124,.93),(.139,.84)]
    ns=5
    for layer in [0,1]:
        for z,q in rows:
            for i in range(ns):
                t=i/(ns-1)*2-1;x=cx+W*.5*t*q
                if z==rows[-1][0]:z0=z+.004*math.sin(t*8)+.002*math.sin(t*13)
                else:z0=z
                # front side is +Y (side 2, reversed perimeter).
                y=min(A-bump(-x/A,z0,2)+.00045,A-.00012)-.0003*layer
                vertex((x,y,z0))
    M=len(rows)*ns
    for layer in [0,1]:
        for j in range(len(rows)-1):
            for i in range(ns-1):
                a=start+layer*M+j*ns+i;face((a,a+1,a+1+ns,a+ns),3,'y',(cx-W/2,cx+W/2,.01,.145))
    edge=list(range(ns))+[j*ns+ns-1 for j in range(1,len(rows))]+list(range(M-2,M-ns-1,-1))+[j*ns for j in range(len(rows)-2,0,-1)]
    for i,a in enumerate(edge):
        b=edge[(i+1)%len(edge)];face((start+a,start+b,start+b+M,start+a+M),3,'edge')
tape()
# Match legacy evaluated bounds exactly. One renderer/material. Preserve
# UV assignment explicitly for each polygon before correcting normals.
lo=[-.2845306992530823,-.162588968873024,-2.648910601976695e-08];hi=[.2845306992530823,.16258904337882996,.43000003695487976]
mn=[min(p[k] for p in verts) for k in range(3)];mx=[max(p[k] for p in verts) for k in range(3)]
verts=[tuple(lo[k]+(v[k]-mn[k])*(hi[k]-lo[k])/(mx[k]-mn[k]) for k in range(3)) for v in verts]
m=bpy.data.meshes.new('FP_KenneyOpenBox');m.from_pydata(verts,[],faces);m.update()
o=bpy.data.objects.new('FP_KenneyOpenBox',m);bpy.context.collection.objects.link(o);o.data.materials.append(ma)
uv=m.uv_layers.new(name='SurfaceUV')
for poly,(tile,axis,limits) in zip(m.polygons,spec):
    ox=.25*(tile%4);oy=.5*(1-tile//4)
    if axis=='edge':
        # long flute texture over board thickness, local orientation follows
        # edge direction; actual cut channel visible from elevated camera.
        pp=[m.vertices[i].co for i in poly.vertices];axis=max(range(3),key=lambda j:max(v[j] for v in pp)-min(v[j] for v in pp))
        mm=min(v[axis] for v in pp);rr=max(v[axis] for v in pp)-mm
        for j,li in enumerate(poly.loop_indices):
            v=m.vertices[m.loops[li].vertex_index].co;u=(v[axis]-mm)/max(1e-8,rr);w=0 if j<2 else 1
            uv.data[li].uv=(ox+.006+.238*u,oy+.009+.482*w)
    else:
        a,b,c,d=limits;axes={'x':(1,2),'y':(0,2),'z':(0,1)}[axis]
        for li in poly.loop_indices:
            v=m.vertices[m.loops[li].vertex_index].co;u=(v[axes[0]]-a)/(b-a);w=(v[axes[1]]-c)/(d-c)
            uv.data[li].uv=(ox+.006+.238*max(0,min(1,u)),oy+.009+.482*max(0,min(1,w)))
    poly.use_smooth=False
# Recalculate correct normals of all individually closed cardboard components;
# keep scored folds and planar facets rather than a rubber-looking smooth box.
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
bpy.context.view_layer.objects.active=o;o.select_set(True)
mod=o.modifiers.new('render ready triangulation','TRIANGULATE');mod.ngon_method='BEAUTY';mod.quad_method='BEAUTY';bpy.ops.object.modifier_apply(modifier=mod.name)
m.calc_loop_triangles();print('triangles',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles));assert min(t.area for t in m.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
