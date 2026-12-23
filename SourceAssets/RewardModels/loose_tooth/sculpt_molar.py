"""Original FAMILY PORTRAIT molar. Build with Blender 4.3: blender -b -P path/to/sculpt_molar.py
Implicit hand-shaped crown, occlusal fissures, cervical roll and bifurcating radicular body.
No external assets/packages. Produces a joined UV'd FBX and non-lightmapped enamel atlas.
"""
from pathlib import Path
import math
import bpy
import numpy as np
from mathutils import Matrix

OUT=Path(__file__).resolve().parents[3]/"Assets/_Game/Resources/RewardModels/loose_tooth"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
exp=np.exp; sin=np.sin; cos=np.cos; abs_=np.abs; clip=np.clip

def smin(a,b,k):
    h=np.maximum(k-abs_(a-b),0)/k
    return np.minimum(a,b)-h*h*k*.25

def dent(x,y):
    # Four main cusps, a smaller distal cusp, and an irregular Y/H shaped groove.
    a=.025+.105*sin(3.2*x)-.075*sin(7.*x+.45)
    middle=exp(-((y-a)/.071)**2)*exp(-((x+.05)/.73)**6)
    b=.035+.17*y+.070*sin(6.5*y-.25)
    cross=exp(-((x-b)/.080)**2)*exp(-((y+.015)/.58)**6)
    twig=exp(-((y-(.12+.72*(x+.47)))/.058)**2)*exp(-((x+.37)/.18)**4)
    pit=exp(-((x+.25)/.105)**2-((y+.035)/.092)**2)
    return middle,cross,twig,pit

def top(x,y):
    m,c,t,p=dent(x,y)
    z=.76
    for cx,cy,hi,wx,wy in [(-.48,-.30,.244,.43,.37),(.40,-.33,.286,.45,.31),
                                (-.42,.34,.251,.43,.30),(.38,.30,.218,.44,.34),(.82,-.05,.095,.15,.22)]:
        z+=hi*exp(-((x-cx)/wx)**2-((y-cy)/wy)**2)
    return z-.084*m-.092*c-.035*t-.033*p

def shape(x,y,z):
    # Enamel body: convex rounded-square cheeks, different inclinations per side.
    zz=z-.475
    xw=x+.040*y+.057*zz+.010*sin(7*y+2*z)
    yw=y+.017*sin(5*x+3*z)-.042*zz
    ax=.987+.038*sin(4*y)+.027*x+.025*cos(6*x-3*y)
    ay=.705+.020*sin(5*x)-.026*x
    body=(((abs_(xw)/ax)**3.50+(abs_(yw)/ay)**3.50)**(2.90/3.50)+(abs_(zz)/.57)**2.90)**(1/2.90)-1.
    crown=-smin(-body,-(z-top(x,y)),.077)
    # The distal cusp has one worn facet and a shallow irregular chip on its lip.
    facet=(1.34*x-1.10*y+.86*z-2.10)/1.93
    crown=-smin(-crown,-facet,.033)
    nick=(np.sqrt(((x-.813)/.19)**2+((y+.545)/.23)**2+((z-.782)/.113)**2)-1)*.119
    crown=-smin(-crown,nick,.022)
    # Roots are swept along two independent curved tracks rather than scaled teeth or cones.
    def root(side,limit):
        tt=clip((.23-z)/(.23-limit),0,1)
        if side<0:
            xc=-.39-.35*tt-.09*sin(np.pi*tt)+.025*sin(2*np.pi*tt)
            yc=.01+.205*tt**2-.045*sin(np.pi*tt)
            w=.43*(1-.79*tt**1.25); d=.43*(1-.76*tt**1.10)
        else:
            xc=.40+.31*sin(1.47*tt)-.16*tt**4
            yc=-.015-.23*sin(1.8*tt)+.19*tt**3
            w=.40*(1-.83*tt**1.38); d=.43*(1-.80*tt**1.18)
        # Longitudinal fluting, and asymmetrical slightly blunted, closed apices.
        theta=np.arctan2((y-yc)/d,(x-xc)/w)
        fl=1.+(.035+.03*tt)*cos(3*theta+.70*tt)+.017*sin(5*theta-tt)
        h=np.maximum(z-.23, 0.)/.25+np.maximum(limit-z,0.)/.080
        return (np.sqrt(((x-xc)/(w*fl))**2+((y-yc)/d)**2+h*h)-1.)*(w+d)*.5
    rr=smin(root(-1,-.97),root(1,-1.23),.24)
    return smin(crown,rr,.24)

def extract():
    # Deterministic marching tetrahedra, only evaluating mixed cells. Axes in sculpt units.
    axes=[np.linspace(-1.22,1.22,91),np.linspace(-.94,.94,73),np.linspace(-1.40,1.22,99)]
    X,Y,Z=np.meshgrid(*axes,indexing='ij')
    val=shape(X,Y,Z); mask=val<0
    q=np.array([[0,0,0],[1,0,0],[0,1,0],[1,1,0],[0,0,1],[1,0,1],[0,1,1],[1,1,1]])
    dim=np.array(mask.shape)-1
    cells=[mask[d[0]:d[0]+dim[0],d[1]:d[1]+dim[1],d[2]:d[2]+dim[2]] for d in q]
    coords=np.array(np.where(np.any(cells,axis=0)&~np.all(cells,axis=0))).T
    ids=coords[:,None,:]+q
    pos=np.stack([axes[d][ids[:,:,d]] for d in range(3)],axis=-1)
    f=val[ids[:,:,0],ids[:,:,1],ids[:,:,2]]
    tris=[]
    for tet in [[0,1,3,7],[0,3,2,7],[0,2,6,7],[0,6,4,7],[0,4,5,7],[0,5,1,7]]:
        sf=f[:,tet]; pts=pos[:,tet]; patterns=(sf<0)@np.array([1,2,4,8])
        for bits in range(1,15):
            active=patterns==bits
            if not np.any(active):continue
            ins=[i for i in range(4) if (bits>>i)&1]; outs=[i for i in range(4) if i not in ins]
            small,large=(ins,outs) if len(ins)<=len(outs) else (outs,ins)
            def inter(a,b):
                u=sf[active,a]/(sf[active,a]-sf[active,b])
                return pts[active,a]+(pts[active,b]-pts[active,a])*u[:,None]
            if len(small)==1:
                tris.append(np.stack([inter(small[0],k) for k in large],axis=1))
            else:
                p,q_,r,s=inter(small[0],large[0]),inter(small[0],large[1]),inter(small[1],large[0]),inter(small[1],large[1])
                tris.extend([np.stack([p,q_,r],axis=1),np.stack([q_,s,r],axis=1)])
    tris=np.concatenate(tris)
    n=np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0]); tris=tris[np.linalg.norm(n,axis=1)>1.e-10]
    n=np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0]); center=tris.mean(axis=1)
    grad=np.stack([(shape(*(center+np.eye(3)[i]*.002).T)-shape(*(center-np.eye(3)[i]*.002).T)) for i in range(3)],axis=-1)
    flip=np.sum(grad*n,axis=-1)<0; tris[flip]=tris[flip][:,[2,1,0]]
    verts,ind=np.unique(np.round(tris.reshape((-1,3)),7),axis=0,return_inverse=True)
    return verts,ind.reshape((-1,3))

def finishmesh():
    v,f=extract(); mesh=bpy.data.meshes.new("Worn molar • cusp and root sculpt"); mesh.from_pydata(v.tolist(),[],f.tolist()); mesh.update()
    obj=bpy.data.objects.new("LooseTooth_Sculpt",mesh); bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj; obj.select_set(True)
    dec=obj.modifiers.new('Curvature-preserving retopology','DECIMATE'); dec.ratio=min(1.,4200/len(f)); bpy.ops.object.modifier_apply(modifier=dec.name)
    mesh=obj.data
    # Stitch tiny coincident tips, recalc normals, triangulate once, UV unwrap.
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.00002)
    bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.uv.smart_project(angle_limit=math.radians(63),island_margin=.025,scale_to_bounds=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in mesh.polygons:p.use_smooth=True
    return obj

def surface(x,y,z):
    # Object-space pigment; no baked direction, cast shadows, or showroom highlights.
    tau=np.pi*2
    mott=.43*sin(14*x+8*y-5*z+1.4*sin(6*y))+.30*sin(25*y+6*x+8*z)+.27*cos(38*z-19*x+9*y)
    streak=sin(63*x+11*z+4*sin(10*y)+2*sin(9*z))
    line=.023+.046*sin(3.6*x-1.6*y)+.068*(y+.22)**2
    enamel=clip((z-line+.12)/.245,0,1)
    neck=exp(-((z-line+.065)/.12)**2)
    occlusal=clip((z-.64)/.075,0,1)
    m,c,t,p=dent(x,y)
    groove=clip(.76*m+.66*c+.44*t+.70*p,0,1)*occlusal
    darken=.07*mott+.035*streak*clip((-z+.35),0,1)
    # Warm brown dentine roots / muted tea-stained ivory / deeper fissures and rubbed crown.
    base=np.array([.865,.778,.630])[:,None]*enamel+np.array([.743,.640,.500])[:,None]*(1-enamel)
    base+=np.array([.04,.046,.048])[:,None]*clip(z+.2,0,1)+darken*np.array([.51,.49,.43])[:,None]
    base-=np.array([.138,.136,.112])[:,None]*neck
    flute=(.5+.5*cos(31*x+7*y+3*z+sin(11*y)))**4
    base-=np.array([.036,.040,.044])[:,None]*flute*clip(-z+.2,0,1)
    wear=exp(-((x-.81)/.18)**2-((y+.48)/.25)**2-((z-.80)/.14)**2)
    base-=np.array([.24,.23,.17])[:,None]*wear
    base-=np.array([.410,.393,.320])[:,None]*groove
    # Two short branching hairline stains down the front cheek; intentionally tiny at game scale.
    front=clip((-y-.40)/.16,0,1)
    ca=np.interp(z,[-2,.20,.305,.382,.418,.522,.555,.690,.780,2],[.405,.402,.349,.365,.327,.323,.360,.289,.308,.32])
    crack=exp(-((x-ca)/.013)**2)*clip((z-.12)/.12,0,1)*clip((.85-z)/.08,0,1)
    branch=exp(-((x-(ca-.33*(.57-z)))/.010)**2)*clip((.58-z)/.06,0,1)*clip((z-.29)/.09,0,1)
    base-=np.array([.25,.236,.205])[:,None]*clip(crack+.7*branch,0,1)*front
    return clip(base.T,.04,.98)

def atlas(obj):
    m=obj.data; uv=m.uv_layers.active; W=512
    verts=np.array([v.co[:] for v in m.vertices]); field=np.empty((W,W,3),float); filled=np.zeros((W,W),bool)
    for p in m.polygons:
        t=np.array([uv.data[i].uv[:] for i in p.loop_indices])*W-.5
        a,b,c=t; e=b-a; f=c-a; den=e[0]*f[1]-e[1]*f[0]
        if abs(den)<1e-10:continue
        lo=np.maximum(0,np.ceil(t.min(0)).astype(int)); hi=np.minimum(W-1,np.floor(t.max(0)).astype(int))
        if (hi<lo).any():continue
        yy,xx=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1]; dx=xx-a[0];dy=yy-a[1]
        u=(dx*f[1]-dy*f[0])/den; v=(dy*e[0]-dx*e[1])/den; mask=(u>=-1e-6)&(v>=-1e-6)&(u+v<=1.000001)
        i,j=yy[mask],xx[mask]; q=verts[list(p.vertices)]
        field[i,j]=q[0]+u[mask,None]*(q[1]-q[0])+v[mask,None]*(q[2]-q[0]); filled[i,j]=True
    rgb=np.zeros((W,W,3)); rgb[filled]=surface(*field[filled].T)
    # Atlas padding for mip bleed in Unity.
    for _ in range(12):
        missing=~filled; added=np.zeros_like(filled)
        for dy,dx in [(-1,0),(1,0),(0,1),(0,-1),(-1,-1),(1,1)]:
            use=missing & np.roll(filled,(dy,dx),(0,1)); rgb[use]=np.roll(rgb,(dy,dx),(0,1))[use]; added|=use
        filled|=added
    rgb[~filled]=[.74,.65,.49]
    # Write real sRGB pixel values, not renderer-transformed colors.
    import struct,zlib
    def chunk(tag,data):return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=np.uint8(np.round(rgb[::-1]*255)); raw=b''.join(b'\0'+r.tobytes() for r in rows)
    tex=OUT/'Molar_Albedo.png'
    tex.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',W,W,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))
    im=bpy.data.images.load(str(tex))
    for name,rough in [('FP_Molar_Enamel',.37),('FP_Molar_Dentine',.69)]:
        mat=bpy.data.materials.new(name); mat.use_nodes=True
        bs=mat.node_tree.nodes.get('Principled BSDF'); bs.inputs['Roughness'].default_value=rough
        bs.inputs['Metallic'].default_value=0.; node=mat.node_tree.nodes.new('ShaderNodeTexImage'); node.image=im
        mat.node_tree.links.new(node.outputs['Color'],bs.inputs['Base Color']); m.materials.append(mat)
    for p in m.polygons:
        x,y,z=p.center
        p.material_index=int(z<.023+.046*math.sin(3.6*x-1.6*y)+.068*(y+.22)**2)

if __name__=="__main__":
    obj=finishmesh(); atlas(obj)
    # Front is Blender -Y (Unity +Z); lay the roots slightly toward camera to open the fork
    # in the high gameplay view rather than hiding it behind the occlusal table.
    rot=Matrix.Rotation(math.radians(13),4,'Y') @ Matrix.Rotation(math.radians(-18),4,'X')
    shift=Matrix.Translation((0,0,.081))
    obj.data.transform(shift @ rot @ Matrix.Scale(.192,4))
    bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
        use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
    print("MOLAR",len(obj.data.vertices),len(obj.data.polygons),"triangles; bounds",np.array([v.co[:] for v in obj.data.vertices]).min(0),np.array([v.co[:] for v in obj.data.vertices]).max(0),flush=True)
