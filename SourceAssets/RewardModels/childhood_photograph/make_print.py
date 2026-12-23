"""Rebuild: blender -b --python SourceAssets/RewardModels/childhood_photograph/make_print.py
A closed, UV-mapped photographic-paper sheet with a physically rolled dog-ear.
The photograph uses FAMILY PORTRAIT's own existing childhood still (Builders.png),
not stock photography. Metres, Z up, front -Y => exported Unity +Z.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import bpy
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/RewardModels/childhood_photograph'
OUT.mkdir(parents=True,exist_ok=True)
source=ROOT/'Assets/_Game/Resources/FamilyAlbumCut/Prints/Builders.png'
rng=np.random.default_rng(69232)
W,H=.558,.398
N=1024
A=512
# Film reproduction: crop the actual two children to preserve the subject even at game scale.
rgb=np.asarray(Image.open(source).convert('RGB').crop((60,54,420,294)).resize((944,441),Image.Resampling.LANCZOS)).astype(float)/255
# Cropping to the contact-window's physical 2-D proportions (minor resizing affects this
# close viewpoint, not any original cinematics asset). A faded warm silver print.
grey=rgb@np.array([.22,.63,.15])
lift=np.clip(grey*1.49+.035,0,1)
tone=np.stack((lift*1.04+.012,lift*.997,lift*.93-.013),axis=-1)
color=np.clip(rgb*1.37+.027,0,1)
# Keep the red cardigan and ochre sweater recognizable but not conspicuous.
p=np.clip(tone*.42+color*.58,0,1)
p=np.uint8(np.clip(p*255,0,255))
im=Image.new('RGB',(N,A),(203,188,159))
im.paste(Image.fromarray(p),(40,28))
# Photographic emulsion mask: yellowed cream paper, sepia silver print, low-frequency stains
# and a few fine emulsion faults aligned near creased corner, never over both characters.
arr=np.asarray(im).astype(np.float32)
yy,xx=np.mgrid[0:A,0:N]
small=Image.fromarray(np.uint8(rng.uniform(70,170,(13,21)))).resize((N,A),Image.Resampling.BICUBIC)
weather=(np.asarray(small,dtype=np.float32)-120)*.20
grain=rng.normal(0,1.50,(A,N))
ed=np.minimum.reduce((xx,yy,N-1-xx,A-1-yy))
edge=np.exp(-ed/9.3)*(5+6*np.sin(xx/23)**2)
stain=np.exp(-((xx-115)/88)**2-((yy-462)/36)**2)*13 + np.exp(-((xx-854)/92)**2-((yy-102)/53)**2)*3.3
arr+=((weather+grain-edge-stain)[...,None])*np.array([1.0,1.05,1.1])
im=Image.fromarray(np.uint8(np.clip(arr,0,255)))
overlay=Image.new('RGBA',(N,A)); d=ImageDraw.Draw(overlay)
# A silvered diagonal stress crease near lower outside edge. Thin and irregular.
d.line([(744,506),(788,469),(826,436),(867,402),(894,377),(933,350),(1023,282)],fill=(237,225,199,67),width=2)
d.line([(749,509),(792,471),(830,439),(871,402),(897,381),(936,353)],fill=(106,92,76,45),width=1)
d.line([(240,45),(245,77),(245,106),(247,130)],fill=(222,213,199,62),width=2)
d.line([(38,354),(55,351),(74,353),(99,347)],fill=(229,220,203,52),width=2)
im=Image.alpha_composite(im.convert('RGBA'),overlay).convert('RGB')
# Back paper, not a second/repeated photo. Simple period developing marks on reverse only.
back=np.full((A,N,3),(195,181,157),dtype=np.float32)
back+=(weather+grain*.66-edge-stain*.46)[...,None]*np.array([1.,1.05,1.18])
rev=Image.fromarray(np.uint8(np.clip(back,0,255)))
# No plot-dependent handwriting, dates, title labels or unrelated text.
rev_d=ImageDraw.Draw(rev)
for k in range(3):
    rev_d.line([(38+k*4,447),(56+k*4,449)],fill=(161,150,129),width=1)
atlas=Image.new('RGB',(N,N)); atlas.paste(im,(0,0)); atlas.paste(rev,(0,A))
atlas.save(OUT/'DevelopedPrint.png',optimize=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FP_ChildhoodPrint');m.use_nodes=True
bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.77
tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(OUT/'DevelopedPrint.png'))
m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
# Main bow and two localized edge turns. Dog-ear bends continuously about a diagonal
# crease, not a second plane stuck over the photo. The sheet remains a closed volume.
tilt=math.radians(35)
co,si=math.cos(tilt),math.sin(tilt)
nX,nV=.79,-.613107; length=math.hypot(nX,nV);nX/=length;nV/=length
def middle(u,v):
    # Slightly clipped corners typical of cut photographic stock.
    x=u*W; y=v*H
    c=max(0,(abs(u)+abs(v)-.951)/.049)
    x-=math.copysign(.0053*c*c,x); y-=math.copysign(.0048*c*c,y)
    x+=.00095*math.sin(32*v+.45)*abs(u)**8
    y+=.00140*math.cos(39*u+.8)*abs(v)**8
    curve=.021*(2*u)**2 - .010*(2*v)**2+.006*math.sin(4*u-2.8*v)
    # Raised upper-left edge, lower-right corner starts to turn over onto its face.
    curve += .042*(max(0,(-u+v-.55)/.45))**2
    q=max(0,nX*x+nV*y-.225)
    radius=.046
    b=q-radius*math.sin(q/radius)
    x-=nX*b; y-=nV*b
    curve+=radius*(1-math.cos(q/radius))
    return Vector((x,y*si-curve*co,y*co+curve*si))
def normal(u,v):
    e=.00013
    du=middle(u+e,v)-middle(u-e,v); dv=middle(u,v+e)-middle(u,v-e)
    return du.cross(dv).normalized()
nx,ny=40,30
verts=[]; f=[]; uv=[]; smooth=[]
def add(inds,coords):
    f.append(inds);uv.append(coords);smooth.append(True)
def coord(u,v,back=False):
    # leave a tiny texel guard at seam and borders
    x=.001+(u+.5)*.998
    y=.003+(v+.5)*.494 + (0 if back else .5)
    return (1-x if back else x,y)
for side in range(2):
    for j in range(ny+1):
        for i in range(nx+1):
            u,v=i/nx-.5,j/ny-.5
            z=middle(u,v)+normal(u,v)*(.0017 if side==0 else -.0017)
            verts.append(tuple(z))
count=(nx+1)*(ny+1)
def ix(i,j,s=0):return s*count+j*(nx+1)+i
for j in range(ny):
    for i in range(nx):
        pts=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
        for s in range(2):
            t=pts if s==0 else pts[::-1]
            add([ix(x,y,s) for x,y in t],[coord(x/nx-.5,y/ny-.5,s==1) for x,y in t])
# Seal all edges with paper-coloured UVs lying on back.
perimeter=[(i,0) for i in range(nx)]+[(nx,j) for j in range(ny)]+[(i,ny) for i in range(nx,0,-1)]+[(0,j) for j in range(ny,0,-1)]
for a,b in zip(perimeter,perimeter[1:]+perimeter[:1]):
    add([ix(*b),ix(*a),ix(*a,1),ix(*b,1)],[(.01,.22),(.015,.22),(.015,.225),(.01,.225)])
mesh=bpy.data.meshes.new('Curling photographic stock');mesh.from_pydata(verts,[],f);mesh.update()
obj=bpy.data.objects.new('Childhood print',mesh);bpy.context.collection.objects.link(obj)
mesh.materials.append(m)
layer=mesh.uv_layers.new(name='Photographic surface')
for poly,coords in zip(mesh.polygons,uv):
    poly.use_smooth=True
    for i,c in zip(poly.loop_indices,coords):layer.data[i].uv=c
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,
 object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
 apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP',
 add_leaf_bones=False,embed_textures=False)
print('CHILDHOOD_PRINT',len(verts),'vertices',sum(len(p)-2 for p in f),'triangles')
