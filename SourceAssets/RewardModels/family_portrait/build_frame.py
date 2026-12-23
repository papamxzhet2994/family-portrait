"""FAMILY PORTRAIT — the worn framed family picture.
blender -b -P SourceAssets/RewardModels/family_portrait/build_frame.py
Original hand-profiled walnut frame, recessed physical photograph, glass slip,
solid back, and a subtle corner crease. Uses the actual interlude artwork
prepared by extract_family_photo.py; see provenance in README.
Game dimensions are meters, export Z-forward Y-up.
"""
from pathlib import Path
import math, struct, zlib
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi, tau, exp
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/RewardModels/family_portrait'
bpy.ops.wm.read_factory_settings(use_empty=True)
def png(path,arr):
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=arr[::-1].astype(np.uint8);h,w,c=rows.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows),9))+chunk(b'IEND',b''))
def srgb(a):return a/12.92 if a<=.04045 else ((a+.055)/1.055)**2.4
def make_mat(name,color,rough,image=None,metal=0.,alpha=1.):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*map(srgb,color),alpha)
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;p.inputs['Alpha'].default_value=alpha
    if image:
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(OUT/image))
        m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    return m
# Growth rings run along each piece of the mitered molding, with the stain rubbed
# away over selected exposed shoulders. This map is wood, not stickers on the frame.
rng=np.random.default_rng(433);N=512
i,j=np.mgrid[:N,:N];u=(j+.5)/N;v=(i+.5)/N
grain=(v*29+1.4*np.sin(tau*(u*.87+v*.21))+ .85*np.sin(tau*(u*2.7-v*1.41))
      +.22*np.sin(tau*(v*7.7+u*5.2))+.4*np.sin(tau*(u*1.4+v*5.3)))
k=np.sin(tau*grain)
dark=(.5+.5*k)**7
stain=5*np.sin(tau*(u*1.4-v*1.2))+6*np.sin(tau*(u*.21+v*3.1))+3*np.sin(tau*(u*4.1+v*2.1))
scrape=(np.maximum(0,np.cos(tau*(u*4.6-.32+v*.33)))**8)*np.exp(-((v-.495)/.10)**2)
col=np.array([85,55,34.])+stain[:,:,None]+(13*k-14*dark+rng.normal(0,1.8,(N,N)))[:,:,None]*[1,.76,.53]
# Scattered localized abrasion at the bead rather than an even shiny stripe.
scrape*=.68+.32*np.cos(tau*v*4)
endWear=(np.exp(-((u-.008)/.030)**2)+np.exp(-((u-.990)/.024)**2))*(.48+.52*np.cos(tau*(v*7.9+u*5.7))**2)
col+=endWear[:,:,None]*[16,13,9]
col+=(43*scrape+22*np.exp(-((v-.72)/.06)**2)+19*np.exp(-((v-.35)/.035)**2))[:,:,None]*[1,.85,.58]
png(OUT/'Walnut.png',np.clip(col,0,255))
wood=make_mat('FP_Frame_Walnut',(1,1,1),.68,'Walnut.png')
photo=make_mat('FP_Frame_Photograph',(1,1,1),.90,'FamilyPrint.png')
back=make_mat('FP_Frame_Backing',(.29,.215,.145),.92)
glass=make_mat('FP_Frame_Glass',(.80,.86,.89),.39,alpha=.065)
# The glass has no opaque baked reflection. Edge highlights react to real room lighting.
glass.node_tree.nodes.get('Principled BSDF').inputs['IOR'].default_value=1.47
allob=[]
def make(name,verts,faces,uvs,mat, smooth):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    lay=mesh.uv_layers.new(name='SurfaceUV')
    for f in mesh.polygons:
        f.use_smooth=smooth
        for li in f.loop_indices:lay.data[li].uv=uvs[mesh.loops[li].vertex_index]
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]);bm.to_mesh(mesh);bm.free();mesh.update()
    mesh.materials.append(mat);ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);allob.append(ob);return ob
# Contour: slightly relaxed old wood joinery. Miter samples are shared so the
# corners are sealed, rather than four overlapping sticks.
w,h=.592,.436
# clockwise rectangle starting on top-left's miter. Independent gentle curvature on each long rail.
K=16
def contour(inset,thick,side,t):
    # top, right, bottom, left. The miter at each end has a .7mm worn chipping
    # at selected outer bands. No huge noisy tears in the rectangular silhouette.
    xx=w/2-inset; yy=h/2-inset
    sx,sy=[(-1,1),(1,1),(1,-1),(-1,-1)][side]
    ex,ey=[(1,1),(1,-1),(-1,-1),(-1,1)][side]
    x=xx*(sx*(1-t)+ex*t); y=yy*(sy*(1-t)+ey*t)
    bulge=(.0007*sin(pi*t)+.00048*sin(6*pi*t)*sin(pi*t)**2)
    if side in (0,2):y+=sy*bulge
    else:x+=sx*bulge
    chip=.0037*exp(-((t-.895)/.029)**2)*exp(-((inset-.003)/.005)**2)*(side==0)
    x+=-sx*chip if side in (1,3) else 0
    y+=-sy*chip if side in (0,2) else 0
    # profiles are the same rail cross-section; mitered wood seam depth only 0.4mm
    wear=.0005*exp(-((t-.995)/.035)**2)*sin(pi*t)
    z=thick-.0012*cos(tau*((side+t)*.25))-wear
    return (x,y,z)
# Full moulding section including rear wall, subtle worn outer bead, ogee and fine recessed inner lip.
# Shape, not albedo, supplies bevel highlights.
profile=[(0,-.021),(.0015,-.025),(.007,-.028),(.017,-.028),(.037,-.028),(.042,-.021),
(.044,-.010),(.045,.000),(.043,.010),(.040,.012),(.040,.022),(.038,.027),(.035,.028),
(.031,.024),(.028,.0165),(.025,.013),(.022,.014),(.020,.023),(.017,.0305),
(.014,.035),(.010,.036),(.006,.032),(.002,.026),(0,.021),(-.0008,.011),(0,-.015),(0,-.021)]
# UV along individual rails; keep all interpolation in one rail's longitudinal wood coordinates.
V=[];UV=[];F=[]
for s in range(4):
    b=len(V)
    for k in range(K+1):
        t=k/K
        for j,(ins,z) in enumerate(profile):
            V.append(contour(ins,z,s,t))
            UV.append((t,j/(len(profile)-1)))
    a=len(profile)
    for k in range(K):
        for j in range(a-1):
            c=b+k*a+j;F.append((c,c+a,c+a+1,c+1))
make('Mitred, carved walnut molding',V,F,UV,wood,True)
def slab(name,hx,hy,z1,z2,mt,crease=0,steps=12,top=True):
    # Solid plate two sides + edges, UVs cover the entire print. A fine worn
    # paper curl raises one corner on the photograph, behind the glass.
    verts=[];uvs=[];faces=[]
    for z in [z1,z2]:
        for j in range(steps+1):
            v=j/steps
            for i in range(steps+1):
                u=i/steps; x=(u-.5)*2*hx;y=(v-.5)*2*hy; zz=z
                if crease:zz+=crease*(max(0,1-(u+v)*5)**2)
                verts.append((x,y,zz));uvs.append((u,v))
    m=(steps+1)**2;r=steps+1
    for j in range(steps):
        for i in range(steps):
            a=j*r+i;b=a+m
            faces +=[(a,a+r,a+r+1,a+1),(b,b+1,b+r+1,b+r)]
    for k in range(steps):
        a=k; b=steps*r+k;c=k*r;d=k*r+steps
        faces +=[(a,a+1,a+1+m,a+m),(b,b+m,b+1+m,b+1),
                (c,c+m,c+r+m,c+r),(d,d+r,d+r+m,d+m)]
    return make(name,verts,faces,uvs,mt,True)
slab('Recessed solid card backing',.255,.177,-.018,-.003,back,steps=1)
slab('Actual family photographic paper',.2525,.1745,.001,.005,photo,crease=.003,steps=8)
# 1.6 mm glass slip, pressed under the inner lip; alpha is deliberately low.
slab('Window of clear glass',.253,.175,.012,.0136,glass,steps=1)
# UV-mapped art has its bottom at -Y. Rotate the face toward the overhead game
# camera, then the original pickup pivot's runtime yaw 180 faces toward -Z.
bpy.ops.object.select_all(action='DESELECT')
for ob in allob:ob.select_set(True)
bpy.context.view_layer.objects.active=allob[0];bpy.ops.object.join();obj=bpy.context.object
obj.name='Family_Portrait';obj.data.name='FramedFamilyPhotograph'
obj.data.transform(Matrix.Scale(.960,4)@Matrix.Translation((0,0,-.023))@Matrix.Rotation(math.radians(30),4,'X')@Matrix.Rotation(math.radians(-5),4,'Z'))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
obj.data.calc_loop_triangles();print("FBX frame:",len(obj.data.loop_triangles),"triangles",obj.dimensions[:])
