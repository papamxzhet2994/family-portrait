"""Original FAMILY PORTRAIT pickup; Blender 4.3.2 headless: blender -b -P bake_biscuit.py.
One UV'd mesh and two nonmetallic materials share an atlas. No scan or stock model.
The baked rim, exposed tooth marks and folded chocolate are actual geometry.
"""
import math
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
import bpy
from mathutils import Vector
from mathutils.noise import noise_vector
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/last_cookie'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(7449)
T=2*math.pi
def oven(a):
    return .235+.006*np.sin(3*a+.9)+.005*np.cos(5*a+.1)+.0032*np.sin(9*a-.3)+.0023*np.sin(17*a+2)+.0018*np.cos(25*a)
# Three shallow neighbouring scallops on a *single* deep missing mouthful.
teeth=[(.224,-.082,.071),(.174,-.151,.092),(.107,-.209,.075)]
def outer(a):
    x,y=np.cos(a),np.sin(a); r=oven(a)
    for cx,cy,radius in teeth:
        d=cx*x+cy*y; det=radius**2-(cx*cx+cy*cy-d*d)
        cand=d-np.sqrt(np.maximum(0,det))
        r=np.where((det>0)&(cand>0),np.minimum(r,cand),r)
    return r
def grain(x,y):
    # Larger deformations remain readable even at gameplay scale.
    return (.0028*np.sin(56*x+12*y)*np.sin(38*y-9*x)+.0018*np.sin(74*x-51*y+1)
            +.001*np.cos(119*y+51*x)+.001*np.sin(148*x-139*y))
paths=[
 [(-.225,.027),(-.182,.041),(-.169,.059),(-.124,.045),(-.103,.049),(-.072,.026),(-.039,.028)],
 [(-.17,.058),(-.156,.098),(-.14,.11)], [(-.071,.028),(-.069,.004),(-.048,-.018)],
 [(.003,.229),(.011,.184),(.039,.162),(.042,.14),(.067,.119),(.067,.094),(.087,.077)],
 [(.04,.16),(.013,.146),(.001,.12)],[(.211,.113),(.174,.102),(.161,.075),(.126,.068),(.103,.037)],
 [(.162,.076),(.165,.049),(.152,.028)],
 [(-.054,-.218),(-.073,-.178),(-.066,-.15),(-.082,-.128),(-.06,-.105),(-.06,-.079)],
 [(-.068,-.151),(-.105,-.162),(-.121,-.153)],
 [(.092,-.152),(.084,-.127),(.092,-.106),(.069,-.084),(.065,-.059),(.036,-.049)],
 [(.088,-.109),(.114,-.093),(.114,-.079)]]
def cracks(x,y):
    d=np.full(np.broadcast(x,y).shape,1.0,dtype=np.float32)
    # A slow field kinks the fractures without turning them into speckle.
    xx=x+.0022*np.sin(155*y+17*x)+.001*np.sin(309*x-201*y)
    yy=y+.0024*np.cos(142*x+37*y)+.00085*np.sin(310*y+99*x)
    for path in paths:
        for (ax,ay),(bx,by) in zip(path,path[1:]):
            dx,dy=bx-ax,by-ay
            k=np.clip(((xx-ax)*dx+(yy-ay)*dy)/(dx*dx+dy*dy),0,1)
            d=np.minimum(d,((xx-ax-k*dx)**2+(yy-ay-k*dy)**2)**.5)
    return d
def crown(x,y,d):
    a=np.arctan2(y,x); f=np.minimum(np.hypot(x,y)/oven(a),1.2)
    return (.010+.059*(1-.64*f**2-.35*f**8)+grain(x,y)
            -.006*np.exp(-(d/.0042)**2))
# Atlas: top/bottom planar projection, unwrapped vertical wall band, chocolate inset island.
S=512
col=np.zeros((S,S,3),float)
u,v=np.meshgrid((np.arange(S)+.5)/S,(np.arange(S)+.5)/S)
x=(u-.5)/1.66; y=(v-.55)/1.36
def randfield(sigma):
    n=gaussian_filter(rng.normal(0,1,(S,S)),sigma,mode='wrap')
    return n/(n.std()+1.e-6)
mottle=.60*randfield(11)+.4*randfield(3); coarse=randfield(2.1); micro=randfield(.55)
d=cracks(x,y); rr=np.minimum(np.hypot(x,y)/oven(np.arctan2(y,x)),1.3)
dark=np.clip((rr-.67)*2.7,0,1.0)*.8+.76*np.exp(-(d/.0019)**2)+.19*np.exp(-(d/.0058)**2)
gold=np.array([185.,127.,67.]); brown=np.array([53.,48.,29.])
bump=(mottle*11+coarse*4.8+micro*3.1)
col[:]=gold-dark[:,:,None]*brown+bump[:,:,None]*np.array([.88,.84,.64])
pores=np.clip((-coarse-.94)*2.8,0,1); oats=np.clip((coarse-1.10)*1.9,0,1)
col+=(-pores*16+oats*19)[:,:,None]*[1,.89,.64]
# Dense friable crumb only where the bite exposes it; the unbitten skirt is caramelised.
a=(u)*T
r=outer(a); bitten=np.clip((oven(a)-r-.004)/.013,0,1)
h=np.clip((v-.018)/.124,0,1)
caramel=1-.5*np.sin(np.pi*h)**.8
skin=(np.array([171,108,52])[None,None,:]-caramel[:,:,None]*[44,33,21])
voids=np.clip((-randfield(1.7)-.8)*1.6,0,1); splinters=np.clip((coarse-.6)*2,0,1)
flesh=np.array([194,149,91])+bump[:,:,None]*[.70,.69,.49]-(voids*39)[:,:,None]*[.94,.88,.62]+(splinters*18)[:,:,None]*[1,.9,.7]
side=skin*(1-bitten[:,:,None])+flesh*bitten[:,:,None]+bump[:,:,None]*[.56,.54,.39]
col=np.where((v<.155)[:,:,None],side,col)
# A few streaks of lighter cocoa on the sheared faces, not sprayed white flecks.
streak=(.5+.5*np.sin(147*u+26*np.sin(19*v)+21*v))**6
chcol=np.array([63,35,25])+mottle[:,:,None]*[7,4,3]+micro[:,:,None]*[2,1.6,1.1]+streak[:,:,None]*[9,5,3]
col=np.where((v>.91)[:,:,None],chcol,col)
img=OUT/'OvenCrust.png'; Image.fromarray(np.uint8(np.clip(col[::-1],0,255))).save(img)
mats=[]
for name,rough in [('FP_Biscuit_Crust',.84),('FP_Biscuit_Chocolate',.55)]:
    mat=bpy.data.materials.new(name); mat.use_nodes=True
    bs=mat.node_tree.nodes.get('Principled BSDF'); bs.inputs['Roughness'].default_value=rough
    tex=mat.node_tree.nodes.new('ShaderNodeTexImage'); tex.image=bpy.data.images.load(str(img),check_existing=True)
    mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color']); mats.append(mat)
vs=[]; fs=[]; uvs=[]; mids=[]; smooth=[]
def V(x,y,z):
    vs.append((float(x),float(y),float(z))); return len(vs)-1
def topuv(i):
    x,y,z=vs[i]; return (.5+1.66*x,.55+1.36*y)
def face(ids,uv=None,mat=0,sm=True):
    fs.append(ids); uvs.append(uv if uv is not None else [topuv(i) for i in ids]); mids.append(mat); smooth.append(sm)
N=112; NR=16
# Staggered rings; no triangles bridge the bitten-out area.
rings=[]; top_center=V(0,0,crown(0,0,cracks(0,0)))
for j in range(1,NR+1):
    f=j/NR
    count=14*((j+1)//2)
    aa=(np.arange(count)+(.18*(j%2) if j<NR else 0)+rng.uniform(-.12,.12,count)*(j<NR))*T/count
    rad=outer(aa)*f
    if j<NR: rad+=rng.uniform(-.0028,.0028,count)
    x,y=rad*np.cos(aa),rad*np.sin(aa); z=crown(x,y,cracks(x,y))
    ring=[V(xx,yy,zz) for xx,yy,zz in zip(x,y,z)]; rings.append(ring)
    if j==1:
        for i in range(count):face([top_center,ring[i],ring[(i+1)%count]])
    else:
        # Zipper the sparse central rings to a high-resolution scalloped outline.
        inner=rings[-2]; m=len(inner); i=k=0
        while i<m or k<count:
            if (k+1)*m <= (i+1)*count:
                face([inner[i%m],ring[k%count],ring[(k+1)%count]]); k+=1
            else:
                face([inner[i%m],ring[k%count],inner[(i+1)%m]]); i+=1
a=np.arange(N)*T/N; r=outer(a); bit=np.clip((oven(a)-r-.004)/.010,0,1)
edge=np.array([vs[k][2] for k in rings[-1]])
last=rings[-1]; hlast=1
for f,scale in [(.89,1.007),(.72,1.012),(.55,1.010),(.39,1.006),(.22,.986),(.10,.971),(0,.935)]:
    sc=scale+bit*(rng.uniform(-.027,.023,N)+.008*np.sin(13*a+8*f))
    x,y=sc*r*np.cos(a),sc*r*np.sin(a)
    bot=-.016+.0027*np.sin(a*7)+.0017*np.sin(a*17)
    z=bot+(edge-bot)*f+.0017*np.sin(a*17+2*f)*np.sin(np.pi*f)
    ring=[V(xx,yy,zz) for xx,yy,zz in zip(x,y,z)]
    for i in range(N):
        k=(i+1)%N; l=i/N; q=(i+1)/N
        face([last[k],last[i],ring[i],ring[k]],[(q,.018+.124*hlast),(l,.018+.124*hlast),(l,.018+.124*f),(q,.018+.124*f)])
    last=ring; hlast=f
br=[]
for i in range(N):
    xx,yy,zz=vs[last[i]]; br.append(V(xx*.73,yy*.73,-.022+.0017*np.sin(a[i]*3)))
bc=V(0,0,-.0215)
for i in range(N):
    k=(i+1)%N; face([last[k],last[i],br[i],br[k]]); face([br[k],br[i],bc])
# Embedded, partly melted chocolate. No repeated cube/sphere props or flying debris.
# Each cap is sheared sideways and folded inward into a flattened, asymmetric seam.
chunks=[(-.128,-.079,.042,.029),(-.012,-.111,.036,.027),(.046,-.024,.039,.028),
 (-.073,.057,.032,.024),(-.096,.152,.024,.021),(.018,.126,.043,.028),
 (.127,.073,.031,.023),(-.172,.023,.020,.014),(.12,-.051,.020,.014),(-.03,-.008,.014,.010),(.097,.154,.018,.014)]
for n,(cx,cy,w,b) in enumerate(chunks):
    shard=n in (0,3,5,8,10)
    if shard:b*=.74
    tilt=rng.uniform(-2.2,2.2); co,si=np.cos(tilt),np.sin(tilt)
    m=rng.integers(6,10); angles=(np.arange(m)+rng.uniform(-.17,.17,m))*T/m
    profile=rng.uniform(.78,1.11,m); shift=rng.uniform(-.24,.24)
    base=crown(cx,cy,cracks(cx,cy)); H=(w*.35+rng.uniform(.0005,.004))
    def node(xx,yy,zz):
        return V(cx+xx*co-yy*si,cy+xx*si+yy*co,zz)
    def cuv(ids):
        return [(.52+.92*vs[ii][0],.952+.13*vs[ii][1]) for ii in ids]
    tiers=[]
    profiles=([(1.02,-.42),(.91,.18),(.80,.73),(.49,.81)] if shard else
              [(1.02,-.43),(.91,.29),(.64,.64),(.26,.86)])
    for f,level in profiles:
        row=[]
        for i,ang in enumerate(angles):
            xx=w*(f*np.cos(ang)*profile[i]+(shift+(.25 if shard else -.13))*(1-f))
            yy=b*(f*np.sin(ang)*profile[i]+.27*(1-f))
            rise=level*(.65+.65*np.cos(ang))+.14*f*np.sin(2*ang+n)
            if shard: rise+=.21*(1-f)+.14*np.sin(ang-.5)
            # Rim is actually under the local surface, including high points.
            zz=crown(cx+xx*co-yy*si,cy+xx*si+yy*co,cracks(cx+xx*co-yy*si,cy+xx*si+yy*co))+H*rise-.0015
            row.append(node(xx,yy,zz))
        if tiers:
            for i in range(m):
                k=(i+1)%m; ids=[tiers[-1][i],tiers[-1][k],row[k],row[i]];face(ids,cuv(ids),1,not shard)
        tiers.append(row)
    cap=node(w*(shift+.07),b*.31,base+H*(.78 if shard else 1.09))
    for i in range(m):
        k=(i+1)%m;ids=[tiers[-1][i],tiers[-1][k],cap];face(ids,cuv(ids),1,not shard)
    # Closed base for tools and inspection; entirely inside the dough.
    ids=tiers[0][::-1]; face(ids,cuv(ids),1,False)
mesh=bpy.data.meshes.new('BiscuitCarving');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Last cookie',mesh);bpy.context.collection.objects.link(obj)
for mat in mats:mesh.materials.append(mat)
layer=mesh.uv_layers.new(name='Surface')
for p,us,mi,sm in zip(mesh.polygons,uvs,mids,smooth):
    p.material_index=mi; p.use_smooth=sm
    for i,uv in zip(p.loop_indices,us):layer.data[i].uv=uv
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('BISCUIT',len(vs),'verts;',sum(len(f)-2 for f in fs),'tris; bounds',np.min(vs,axis=0),np.max(vs,axis=0))
