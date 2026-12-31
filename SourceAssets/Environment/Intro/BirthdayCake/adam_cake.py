"""FAMILY PORTRAIT: editable Blender source for the handmade walnut honey cake.
Usage: blender -b --factory-startup -t 6 --python adam_cake.py -- OUTPUT_DIRECTORY
The still-life cameras/lights are in the .blend but never exported to the FBX.
"""
import bpy
import math
import random
import sys
import os
import numpy as np
from math import sin, cos, pi, exp, sqrt
from mathutils import Vector

OUT = sys.argv[sys.argv.index('--') + 1]
os.makedirs(OUT, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
rng = random.Random(11118)
tau = 2*pi
parts = []
textures = {}

# The Unity import uses the same authored plates and material names.
def surface(name, base, deep, rough, relief, freq, seed, kind):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.diffuse_color = (*base,1)
    nodes = m.node_tree.nodes
    link = m.node_tree.links.new
    p = nodes.get('Principled BSDF')
    p.inputs['Roughness'].default_value = rough
    p.inputs['Base Color'].default_value = (*base,1)
    p.inputs['Subsurface Weight'].default_value = .024 if kind in ('cream','fruit') else .007
    p.inputs['Subsurface Radius'].default_value = (.31,.19,.1)
    p.inputs['Subsurface Scale'].default_value = .018
    # Periodic wood, crumb and fracture patterns generated in the same UV space as the model.
    n=512
    g=np.random.default_rng(seed)
    y,x=(np.indices((n,n),dtype=np.float32)+.5)/n
    ar=tau*x; br=tau*y
    def wave(k):
        a,b=g.integers(1,k+1,2)
        return np.sin(a*ar+b*br+g.uniform(0,tau))
    cloud=wave(3)*.33+wave(5)*.24+wave(8)*.16+wave(14)*.09
    grains=g.uniform(-1,1,(n,n))
    if kind=='sponge':
        pores=np.zeros((n,n),np.float32)
        for channel in range(2900):
            ix,iy=g.integers(0,n,2)
            w=int(g.choice([1,1,1,2,2,3,5]))
            ix0=np.arange(-w,w+1)
            iy0=np.arange(-w,w+1)
            xx,yy=np.meshgrid(ix0,iy0)
            field=np.exp(-((xx*.91)**2+(yy*1.35)**2)/max(w*.48,1))
            pids=np.ix_((iy+iy0)%n,(ix+ix0)%n)
            pores[pids]=np.maximum(pores[pids],field)
        honey=.29+cloud*.25+pores*.49+grains*.098
        h=cloud*.28-pores*.82+grains*.080
    elif kind=='cream':
        smear=np.sin(5*br+np.sin(2*ar)*1.5+cloud*2)*.34+wave(17)*.09
        honey=.21+cloud*.31+smear*.16+grains*.045
        h=cloud*.19+smear*.62+grains*.07
    elif kind=='nut':
        veins=abs(np.sin(9*ar+cloud*6+np.sin(br*2)*.5))
        honey=.16+cloud*.36+veins**9*.62+grains*.12
        h=cloud*.26-veins**9*.69+grains*.10
    elif kind=='leaf':
        ribs=np.exp(-abs(np.sin(16*br+5*abs(np.sin(ar))))*13)
        honey=.22+cloud*.4+ribs*.28+grains*.07
        h=cloud*.3+ribs*.37+grains*.09
    else:
        bloom=wave(8)*.22+wave(23)*.1
        honey=.27+cloud*.38+bloom*.34+grains*.059
        h=cloud*.13+bloom*.27+grains*.075
    blend=np.clip(honey,0,1)[...,None]
    col=np.array(base)[None,None,:]*(1-blend)+np.array(deep)[None,None,:]*blend
    dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*relief
    dy=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*relief
    nz=(1+dx*dx+dy*dy)**-.5
    nor=np.stack((.5-dx*nz*.5,.5-dy*nz*.5,.5+nz*.5),axis=-1)
    def plate(suffix,arr,is_color):
        img=bpy.data.images.new(name+suffix,width=n,height=n,alpha=False)
        img.colorspace_settings.name='sRGB' if is_color else 'Non-Color'
        pixels=np.concatenate((arr,np.ones((n,n,1))),-1).astype(np.float32)
        img.pixels.foreach_set(pixels.reshape(-1))
        img.file_format='PNG'
        img.filepath_raw=os.path.join(OUT,name+suffix+'.png')
        img.save()
        # The editable .blend is standalone. FBX has no embedded media; Unity uses the sidecars.
        img.pack()
        img.filepath_raw='//'+os.path.basename(img.filepath_raw)
        for packed in img.packed_files: packed.filepath=img.filepath_raw
        return img
    albedo=plate('_Color',col,True)
    normal=plate('_Normal',nor,False)
    t=nodes.new('ShaderNodeTexImage'); t.image=albedo
    link(t.outputs['Color'],p.inputs['Base Color'])
    t=nodes.new('ShaderNodeTexImage'); t.image=normal
    normal_node=nodes.new('ShaderNodeNormalMap')
    normal_node.inputs['Strength'].default_value=.82
    link(t.outputs['Color'],normal_node.inputs['Color'])
    link(normal_node.outputs['Normal'],p.inputs['Normal'])
    textures[name]=(albedo,normal)
    return m

sponge=surface('HoneyCrumb',(.60,.33,.15),(.19,.080,.028),.81,1.42,35,38,'sponge')
cream=surface('SourCream',(.96,.863,.696),(.75,.566,.356),.57,.58,33,81,'cream')
nut=surface('Walnut',(.70,.40,.19),(.285,.144,.065),.57,.82,32,5,'nut')
fruit=surface('Raspberry',(.84,.103,.155),(.35,.019,.047),.38,.55,33,12,'fruit')
leaf=surface('DriedChocolate',(.35,.165,.101),(.10,.040,.026),.56,.60,33,94,'leaf')
dust=surface('ToastedFragments',(.76,.49,.25),(.33,.128,.052),.83,1.24,38,78,'sponge')

def mesh(name,verts,faces,uvs,mat,asset=True):
    geo=bpy.data.meshes.new(name)
    geo.from_pydata(verts,[],faces)
    geo.update()
    uv=geo.uv_layers.new(name='SurfaceUV')
    for loop in geo.loops:
        uv.data[loop.index].uv=uvs[loop.vertex_index]
    obj=bpy.data.objects.new(name,geo)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    for poly in geo.polygons:
        poly.use_smooth=True
    if asset:
        parts.append(obj)
    return obj

def patch(name,n,m,sampler,mat,loft=False,asset=True):
    verts=[]; uvs=[]; faces=[]
    for j in range(m+1):
        for i in range(n+1):
            u,v=i/n,j/m
            verts.append(sampler(u,v))
            uvs.append((u,v))
    for j in range(m):
        for i in range(n):
            p=j*(n+1)+i
            faces.append((p,p+1,p+n+2,p+n+1))
    obj=mesh(name,verts,faces,uvs,mat,asset)
    if loft:
        # Keep the seam UV while welding the coincident geometry for continuous highlights.
        import bmesh
        bm=bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
        bm.to_mesh(obj.data); bm.free()
    return obj

def verts_polar(a,r,z):
    return r*cos(a),r*sin(a),z

# A softly lobed, noncircular footprint; offsets and collapsed corners vary by layer.
def edge(a):
    s=.231+.0041*sin(3*a+.62)+.0027*sin(5*a-.18)+.0018*cos(9*a+.8)
    return s*(1+.023*cos(2*a+.55))+.003*cos(a-.61)
def sheet(a,k):
    return .039+k*.0222+.0013*sin(4*a+.52*k)+.00165*sin(7*a+.48*k)+.00085*sin(13*a+.7*k)
def centerline(a,k):
    return edge(a)+.0022*sin(11*a+.98*k)+.00195*cos(5*a+1.18*k)
def cake_section(u,v,k,iscream):
    a=tau*u
    profile=sin(pi*v)**.57
    r=centerline(a,k)+(profile*.0023 if not iscream else -.0018+profile*.0013)
    if not iscream:
        r+=.0012*sin(a*29.0+v*5)*sin(pi*v)
    z=sheet(a,k)+(.0145 if iscream else -.0006)+(.0109 if iscream else .0164)*v
    return (r*cos(a)+.0014*sin(k),.92*r*sin(a)+.0015*cos(k*1.2),z)

for layer in range(8):
    patch('Oven baked sheet %02d'%(layer+1),112,7,lambda u,v,k=layer: cake_section(u,v,k,False),sponge,True)
    if layer<7:
        patch('Pressed sour cream %02d'%(layer+1),112,5,lambda u,v,k=layer: cake_section(u,v,k,True),cream,True)
    
def top(u,v,side):
    a=tau*u
    twist=2.1*sin(a*2+.18)
    finish=.216+.0017*cos(a*3)+.0014*sin(8*a+.27)+.00085*sin(23*a)
    r=centerline(a,7)+.0022
    if side:
        f=sin(v*pi*.84)**.65
        p=r-.003+.0038*f
        z=(.205+.004*sin(a*11)*.4-.003*cos(3*a))*(1-v)+finish*v
    else:
        p=(1-v)*(r+.0008)+v*.00002
        spiral=sin(93*p+twist+sin(v*8)*.4)*.00096*sin(pi*v)**.7
        crest=.0025*sin(v*pi)*sin(2*pi*v-.4+.9*cos(a*.99))
        z=.216+(finish-.216)*(1-v)+crest+spiral+.0021*v
    return p*cos(a)+.0014*sin(7),.92*p*sin(a)+.0015*cos(8.4),z
patch('Rolled top edge with palette knife marks',144,10,lambda u,v:top(u,v,True),cream,True)
patch('Hand levelled sour cream top',144,52,lambda u,v:top(u,v,False),cream,True)

# Chocolate carried over the lip with a few rounded runs. Keep the centre
# clean for two wax numerals, with the berries nearest the opening camera.
def glaze(u,v):
    a=tau*u
    r=centerline(a,7)
    drops=((.23,.024,.056),(.91,.029,.08),(1.24,.017,.05),(1.46,.048,.057),
           (1.84,.022,.054),(2.24,.038,.06),(2.71,.016,.045),(3.8,.032,.066),
           (4.38,.046,.057),(4.74,.021,.048),(5.16,.031,.07),(5.49,.018,.05))
    spill=sum(h*exp(-((a-pos)/w)**2) for pos,h,w in drops)
    rim=.2185+.0017*cos(a*3)+.0014*sin(a*8+.27)+.00085*sin(a*23)
    base=.207+.002*sin(a*13)+.002*cos(a*5)-spill
    outer=max(r,centerline(a,6),centerline(a,5))+.0035
    inner=r-.021-.004*sin(9*a)
    profile=((r-.003,base+.005),(outer-.0025,base+.0008),(outer-.0006,base),
             (outer+.0004,base+.002),(outer+.0006,(base+rim)*.5),
             (outer,rim-.003),(r+.002,rim-.0005),(r-.001,rim+.0005),
             (inner+.004,rim+.0005),(inner,rim),(inner-.002,rim-.008))
    p,z=profile[round(v*(len(profile)-1))]
    return p*cos(a)+.0014*sin(7),.92*p*sin(a)+.0015*cos(8.4),z
patch('Chocolate lip and drips',384,10,glaze,leaf,True)

# Each rosette is a single squeezed, star-nozzle swirl ending in a bent tip.
def rosette(u,v,x,y,phase,s):
    twist=phase+v*2.15
    a=tau*u+twist
    taper=(1-v)**.67
    r=(.021+.0075*sin(v*pi*1.6))*(.84+.16*cos(tau*7*u)) * taper*s
    drift=.0105*v**3*s
    z=.211+s*(.036*v+.006*v**4+.0011*sin(a*2+phase)*taper)
    return x+r*cos(a)+drift*cos(twist),y+r*sin(a)+drift*sin(twist),z
for i,angle in enumerate([.06,.31,.57,.816,1.12,1.44,1.75,2.1,2.39,2.64,2.91,3.18,
                         3.46,3.73,3.99,4.27,4.55,4.83,5.13,5.43,5.72,6.01]):
    radius=edge(angle)-.043
    x=radius*cos(angle)
    y=.92*radius*sin(angle)
    if .68<angle<2.45:
        # Leave gaps for the fruit crescent.
        if i not in (4,6,8): continue
        x*=1.08; y*=1.08
    patch('Piped cream %02d'%i,42,14,
          lambda u,v:rosette(u,v,x,y,angle*9,.96+.092*sin(i*8.46)),cream,True)

def ellipsoid_fragment(bag,c,s,rot,irregular=.19):
    verts,faces,uv=bag
    start=len(verts)
    axis=Vector((cos(rot),sin(rot),0)); cross=Vector((-sin(rot),cos(rot),0))
    n=6
    verts.append(tuple(c+Vector((0,0,-s[2]*.74))))
    uv.append((rng.random(),rng.random()))
    for ring,z in enumerate((-.38,.35)):
        for j in range(n):
            a=tau*j/n+ring*.26
            h=1+rng.uniform(-irregular,irregular)
            p=c+(axis*(cos(a)*s[0])+cross*(sin(a)*s[1]))*h+Vector((0,0,z*s[2]*h))
            verts.append(tuple(p))
            uv.append((j/n,(ring+1)/3))
    verts.append(tuple(c+Vector((0,0,s[2]))))
    uv.append((rng.random(),rng.random()))
    for j in range(n):
        b=start+1+j; nb=start+1+(j+1)%n
        faces.extend(((start,nb,b),(b,nb,nb+n,b+n),(b+n,nb+n,start+1+2*n)))

# Individual irregular toasted crumbs, not evenly laid decoration. Concentration trails off on the top.
b=([],[],[])
b2=([],[],[])
for i in range(2350):
    a=rng.uniform(-pi,pi)
    z=rng.uniform(.046,.206)
    dense=.66+.24*sin(a*2.9+.9)+.16*sin(z*57)
    if rng.random()>dense: continue
    f=(z-.039)/.0222
    k=max(0,min(7,int(f)))
    r=centerline(a,k)+rng.uniform(-.0020,.0020)
    size=rng.uniform(.0011,.0055)*(1.36 if i%13==0 else .9)
    c=Vector((r*cos(a)+.0014*sin(k),.92*r*sin(a)+.0015*cos(k*1.2),z))
    ellipsoid_fragment(b if i%7 else b2,c,(size,size*rng.uniform(.61,.95),size*.79),a+rng.random())
for i in range(580):
    a=rng.gauss(1.37,.67) if i<460 else rng.uniform(-pi,pi)
    r=edge(a)*rng.uniform(.61,.975)
    size=rng.uniform(.0015,.0043)*(1.23 if i%13==0 else .87)
    c=Vector((r*cos(a),r*.92*sin(a),rng.uniform(.216,.220)))
    ellipsoid_fragment(b if i%5 else b2,c,(size,size*rng.uniform(.57,.98),size*.69),rng.uniform(-pi,pi))
mesh('Loose baked crumbs and torn flakes',*b,dust)
mesh('Roasted walnut slivers',*b2,nut)

# Walnut halves: sunken medial crease, modeled fork lobes/ridges and a rough, closed underside.
def walnut(i,x,y,z,angle,scale):
    def sample(u,v):
        a=tau*u
        rr=sin(pi*v)**.64
        lobes=1+.13*cos(a*6+.43)+.089*sin(9*a-2*pi*v)
        ux=cos(a)*.033*rr*lobes
        uy=sin(a)*.021*rr*(1+.17*sin(a*5+4*v))
        uz=.023*v+.0038*sin(18*uy/.021+9*ux/.033)*sin(pi*v)
        uz-=.0061*exp(-abs(uy)/.0038)*max(0,(v-.48)*1.93)
        return x+scale*(ux*cos(angle)-uy*sin(angle)),y+scale*(ux*sin(angle)+uy*cos(angle)),z+scale*uz
    patch('Split walnut %02i'%i,44,21,sample,nut,True)

for i,(x,y,angle,s) in enumerate([(-.144,.103,.38,.84),(-.113,.147,-1.05,.75),(-.063,.171,.72,.68),
        (.088,.17,2.1,.64),(.13,.135,-.54,.82),(.17,.089,1.05,.57)]):
    walnut(i,x,y,.219,angle,s)

# Raspberries are made of fused-looking seeded drupelets, arranged in a sparse crescent.
berries=[(-.155,.076,.218,1.06),(-.095,.128,.222,.88),(-.048,.154,.218,1.02),
         (.018,.176,.218,.76),(.054,.161,.219,.87),(.105,.128,.220,.93),(.145,.097,.218,1.02),
         (-.055,.128,.225,.63),(.079,.111,.216,.6)]
for idx,(x,y,z,scale) in enumerate(berries):
    verts,faces,uv=[],[],[]
    for lev,(rad,height,count) in enumerate(((.007,.005,7),(.012,.012,10),(.013,.020,11),(.011,.026,10),(.0065,.030,7))):
        for j in range(count):
            angle=tau*(j+.37*lev)/count+.17*idx
            size=scale*rng.uniform(.0043,.00565)
            c=Vector((x+scale*rad*cos(angle),y+scale*rad*sin(angle),z+scale*height))
            ellipsoid_fragment((verts,faces,uv),c,(size,size*.92,size*1.13),angle)
    obj=mesh('Raspberry with drupelets %02i'%(idx+1),verts,faces,uv,fruit)
    sub=obj.modifiers.new('Soften drupelets','SUBSURF')
    sub.levels=1; sub.render_levels=1

# Handmade chocolate fans with fragile broken edges and visible thickness.
for i,(x,y,angle,height,width) in enumerate([(-.113,.111,.28,.052,.049),(-.073,.143,.68,.041,.046),
                                             (.098,.140,-1.4,.035,.041),(.137,.109,-1.84,.033,.031)]):
    def petal(u,v,idx=i,x=x,y=y,angle=angle,h=height,w=width):
        f=(2*u-1)*(.13+.87*sin(pi*v)**.8)
        f*=1+.13*sin(v*41+idx*.34+u*3)+.066*cos(v*81+3*u)
        xx=w*.5*f; yy=(v*.047+.009*sin(pi*v))
        z=.223+h*(sin(v*1.87)*.87)+.008*f*f*sin(pi*v)+.002*sin(10*f+idx)
        return x+xx*cos(angle)-yy*sin(angle),y+xx*sin(angle)+yy*cos(angle),z
    obj=patch('Tempered chocolate petal %02i'%i,20,19,petal,leaf)
    solid=obj.modifiers.new('Paper thin chocolate edge','SOLIDIFY')
    solid.thickness=.0011
    bevel=obj.modifiers.new('Light on broken edge','BEVEL'); bevel.width=.00035; bevel.segments=2

# Glazed porcelain preview-only platter; scene retains the previous tableware.
ivory=bpy.data.materials.new('Studio preview porcelain'); ivory.diffuse_color=(.54,.38,.23,1)
ivory.use_nodes=True
p=ivory.node_tree.nodes.get('Principled BSDF')
p.inputs['Base Color'].default_value=(.54,.38,.23,1);p.inputs['Roughness'].default_value=.32
def plate(u,v):
    a=tau*u; r=.31*v*(1+.028*v**6*cos(14*a))
    return r*cos(a),r*sin(a),.038-.021*(1-v)**.6+.004*(v**6)*cos(14*a)
patch('Preview porcelain',104,30,plate,ivory,True,False)

# Real Blender modifiers are baked on export, retained non-destructively in the .blend.
scene=bpy.context.scene
bpy.ops.object.select_all(action='DESELECT')
export_parts=[]
deps=bpy.context.evaluated_depsgraph_get()
for material in (sponge,cream,nut,fruit,leaf,dust):
    group=[]
    for o in parts:
        if o.data.materials[0]!=material:
            continue
        ev=o.evaluated_get(deps)
        data=bpy.data.meshes.new_from_object(ev,preserve_all_data_layers=True,depsgraph=deps)
        dup=bpy.data.objects.new('ExportPart',data)
        bpy.context.collection.objects.link(dup)
        dup.matrix_world=o.matrix_world.copy()
        dup.select_set(True)
        group.append(dup)
    bpy.context.view_layer.objects.active=group[0]
    bpy.ops.object.join()
    joined=bpy.context.view_layer.objects.active
    joined.name='FP_'+material.name
    joined.data.name=joined.name
    joined.select_set(False)
    export_parts.append(joined)
for o in export_parts:
    o.select_set(True)
bpy.context.view_layer.objects.active=export_parts[0]
print('FP_EXPORT_STATS',[(o.name,len(o.data.vertices),len(o.data.polygons)) for o in export_parts],flush=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,'AdamBirthdayCake.fbx'),use_selection=True,
    object_types={'MESH'}, axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS', bake_anim=False, mesh_smooth_type='FACE',
    use_mesh_modifiers=True,path_mode='STRIP',add_leaf_bones=False)
for o in export_parts:
    bpy.data.objects.remove(o,do_unlink=True)

def aim(o,pt):
    o.rotation_euler=(Vector(pt)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,pt,look,energy,size,color):
    d=bpy.data.lights.new(name,'AREA'); d.energy=energy; d.shape='DISK'; d.size=size; d.color=color
    o=bpy.data.objects.new(name,d); scene.collection.objects.link(o);o.location=pt;aim(o,look)
area('Warm broad window',(.33,.67,.67),(0,0,.13),37,.63,(1,.79,.60))
area('Cool side bounce',(-.57,.12,.43),(0,0,.14),15,.64,(.66,.78,1))
area('Rear pastry rim',(.06,-.63,.65),(0,0,.14),54,.58,(1,.87,.71))
camdata=bpy.data.cameras.new('Close-up camera')
cam=bpy.data.objects.new('Close-up camera',camdata);scene.collection.objects.link(cam);scene.camera=cam
cam.location=(.32,1.13,.73);aim(cam,(0,0,.132));camdata.lens=64
scene.world.color=(.17,.17,.17)
scene.render.engine='CYCLES'; scene.cycles.samples=32; scene.cycles.use_denoising=True
scene.render.resolution_x=960;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='JPEG'
scene.render.image_settings.quality=93
scene.render.filepath='//blender-honey-cake.jpg'
scene.view_settings.view_transform='AgX'
scene.view_settings.exposure=-.44
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'AdamBirthdayCake.blend'),compress=True)
if '--no-preview' not in sys.argv:
    scene.render.filepath=os.path.join(OUT,'blender-honey-cake.jpg')
    bpy.ops.render.render(write_still=True)
print('FP_BLENDER_HONEY_CAKE',len(parts),sum(len(o.data.polygons) for o in parts))
