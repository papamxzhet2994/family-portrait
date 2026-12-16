"""Blender 4.3+: blender -b --python SourceAssets/Enemies/ChildhoodII/build_minors.py
External authored URP material remaps, Unity forward +Z, vertical +Y. Separate named moving parts.
"""
from pathlib import Path
import math, random, bpy, uuid, re
from mathutils import Vector
from math import sin, cos, pi
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIIMinors/Art'
OUT.mkdir(parents=True,exist_ok=True)
def guid(key): return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/childhood-ii-minor/'+key).hex
def meta(path,fmt):
    path.with_name(path.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(path.name)+'\n'+fmt)
for folder in (OUT.parent,OUT):
    if not folder.with_name(folder.name+'.meta').exists(): meta(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
def v(x,y,z): return Vector((x,-z,y))  # y up / z forward authored in Unity space
MAT_DIR=OUT/'Materials'; TEX_DIR=OUT/'Textures'
for folder in (MAT_DIR,TEX_DIR):
    folder.mkdir(exist_ok=True)
    meta(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
TEMPLATE=next((ROOT/'Assets/_Game/Floors/ChildhoodI/ClassicArt/Materials').glob('Toy_Felt.mat')).read_text()
N=128
def material(name,rgb,kind):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    nd=m.node_tree.nodes; bs=nd.get('Principled BSDF');bs.inputs['Roughness'].default_value=.82
    tex=nd.new('ShaderNodeTexImage'); im=bpy.data.images.new(name+' Worn Surface',N,N,alpha=False)
    rng=random.Random(name); scratches=[(rng.randrange(N),rng.randrange(N),rng.randrange(4,27)) for _ in range(35)]
    data=[]
    for y in range(N):
        for x in range(N):
            patch=sin(x*.13+y*.28+sin(y*.17))*sin(y*.048-x*.04)
            fine=rng.uniform(-.05,.05)
            if kind=='textile': fine+=.07*((x%3==0)-(y%4==0))
            if kind=='metal' and any(abs(x-i)<=1 and j<=y<j+n for i,j,n in scratches): fine+=.18
            if kind=='wood': fine+=.085*sin(y*.41+sin(x*.095))
            grain=.07*patch+fine
            data.extend([max(0,min(1,k+grain*k+.3*grain)) for k in rgb]+[1])
    im.pixels.foreach_set(data)
    image_path=TEX_DIR/(name+'.png')
    im.filepath_raw=str(image_path); im.file_format='PNG'; im.save(); im.pack(); tex.image=im
    meta(image_path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 1\n    sRGBTexture: 1\n  textureType: 0\n  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n    wrapU: 0\n    wrapV: 0\n')
    mat_path=MAT_DIR/(name+'.mat')
    yaml=TEMPLATE.replace('m_Name: Toy_Felt','m_Name: '+name)
    yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(image_path.name), yaml)
    yaml=re.sub(r'(_(?:BaseColor|Color): )\{[^}]*\}',r'\1{r: 1, g: 1, b: 1, a: 1}',yaml)
    mat_path.write_text(yaml)
    meta(mat_path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return m
PALETTE={
'ButtonEye': [(.10,.059,.044),(.50,.37,.22),(.84,.72,.44),(.38,.095,.07)],
'JackSpring': [(.35,.07,.092),(.19,.24,.21),(.73,.58,.35),(.46,.22,.11)],
'TinSkate': [(.09,.30,.31),(.26,.26,.23),(.86,.43,.115),(.46,.12,.08)],
'Viewfinder': [(.31,.115,.061),(.075,.16,.17),(.67,.54,.27),(.38,.24,.16)],
'SeamDoll': [(.36,.22,.27),(.23,.35,.34),(.68,.55,.44),(.46,.10,.08)],
'PullCord': [(.32,.23,.095),(.21,.122,.073),(.69,.38,.16),(.44,.082,.053)],
}
def piece(name,vs,faces,m, pivot=None):
    verts=[v(*p) for p in vs]
    mid=sum(verts,Vector())/len(verts) if pivot is None else v(*pivot)
    me=bpy.data.meshes.new(name);me.from_pydata([p-mid for p in verts],[],faces);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);ob.location=mid;ob.data.materials.append(M[m])
    uv=me.uv_layers.new()
    for poly in me.polygons:
        shift=(poly.index*13)%31/31
        for j,k in enumerate(poly.loop_indices):
            # individual panels sample locally varying worn texture while avoiding degenerate UVs.
            t=j/len(poly.loop_indices)*2*pi
            uv.data[k].uv=(.50+.32*cos(t)+.08*shift,.50+.32*sin(t)-.08*shift)
    return ob
def lathe(name,rg,m, n=12, dent=.05, cx=0, cz=0):
    # rg: y, x radius, z radius with intentional warps.
    vs=[]; fs=[]
    for j,(y,rx,rz) in enumerate(rg):
        for i in range(n):
            t=2*pi*i/n; q=1+dent*sin(3*t+j*.71)
            vs.append((cx+cos(t)*rx*q,y+dent*.14*sin(t+j),cz+sin(t)*rz*q))
    for j in range(len(rg)-1):
        for i in range(n):
            k=(i+1)%n;fs.append((j*n+i,(j+1)*n+i,(j+1)*n+k,j*n+k))
    fs.append(tuple(range(n))); fs.append(tuple(range(len(vs)-1,len(vs)-n-1,-1)))
    return piece(name,vs,fs,m)
def tube(name,pts,rs,m,n=7):
    points=[Vector(x) for x in pts];vs=[]; fs=[]
    for i,p in enumerate(points):
        tangent=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
        axis=tangent.cross(Vector((0,0,1)))
        if axis.length<.05: axis=tangent.cross(Vector((1,0,0)))
        axis.normalize(); across=tangent.cross(axis)
        for k in range(n):
            t=2*pi*k/n;vs.append(tuple(p+rs[i]*(cos(t)*axis+sin(t)*across)))
    for j in range(len(points)-1):
        for i in range(n):
            k=(i+1)%n;fs.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
    fs.append(tuple(range(n-1,-1,-1)));fs.append(tuple(range(len(vs)-n,len(vs))))
    return piece(name,vs,fs,m,pivot=pts[0])
def mark(name,a,b,m,r=.012): return tube(name,[a,b],[r,r],m,5)
def shell(name,x,y,z,w,h,d,m):
    return lathe(name,[(y,w*.8,d*.87),(y+.035,w,d),(y+h-.036,w*.97,d*.95),(y+h,w*.82,d*.85)],m,8,.073,x,z)
def wheel(name,x,y,z,r,m):
    tube(name,[(x-.065,y,z),(x-.045,y,z),(x+.044,y,z),(x+.065,y,z)],[r*.83,r,r,r*.79],m,10)
    mark(name+'Axle',(x-.078,y,z),(x+.078,y,z),2,r*.33)
def lens(name,x,y,z,r,m):
    tube(name,[(x,y,z-.045),(x,y,z),(x,y,z+.035)],[r*.91,r,r*.86],m,13)
    tube(name+'Glass',[(x,y,z+.026),(x,y,z+.055),(x,y,z+.064)],[r*.74,r*.61,r*.18],1,13)
def build(id):
    if id=='ButtonEye':
        lathe('Body',[(.12,.08,.08),(.19,.235,.21),(.27,.26,.238),(.41,.19,.156),(.47,.055,.07)],0,11,.22)
        lens('Eye',.03,.34,.185,.146,1)
        mark('Pupil',(.03,.309,.245),(.03,.375,.264),2,.024)
        for s in (-1,1):
            for i in range(3):
                zz=.14-i*.13
                tube(('LegL' if s<0 else 'LegR')+str(i),[(s*.13,.24,zz),(s*(.25+i*.025),.30,zz+.05),(s*(.40-i*.028),.07,zz-.034),(s*(.47-i*.04),.035,zz+.053)],[.031,.034,.022,.010],1 if i==1 else 0)
        for i in range(5): mark('Seam',(-.12+i*.045,.377,.17),(-.097+i*.045,.40,.182),3,.011)
    elif id=='JackSpring':
        shell('Body',0,.018,0,.235,.26,.218,0)
        for s in (-1,1):
            for z in (-.143,.143): shell('CornerGuard',s*.157,.027,z,.057,.228,.045,2)
        pts=[(.107*cos(t),.27+.29*i/55,.105*sin(t)) for i in range(56) for t in (i*2*pi/13,)]
        tube('Spring',pts,[.024]*len(pts),2)
        lathe('Head',[(.54,.053,.045),(.603,.164,.114),(.675,.205,.135),(.81,.125,.095),(.84,.022,.027)],3,13,.18)
        for s in (-1,1):
            mark('DarkEye',(s*.085,.713,.107),(s*.070,.728,.133),0,.025)
            tube('CapProng',[(s*.08,.78,0),(s*.19,.865,0),(s*.25,.78,.014)],[.055,.041,.018],1)
        mark('Grin',(-.075,.636,.12),(.074,.648,.128),0,.016)
    elif id=='TinSkate':
        lathe('Body',[(.08,.13,.225),(.13,.21,.33),(.21,.245,.37),(.29,.181,.306),(.34,.119,.205)],0,12,.16)
        lathe('Cabin',[(.30,.13,.126),(.40,.12,.112),(.46,.073,.092)],1,8,.06,0,-.065)
        for s in (-1,1):
            wheel('WheelFront'+str(s),s*.21,.119,.193,.108,1)
            wheel('WheelBack'+str(s),s*.21,.119,-.192,.108,1)
            mark('RacerStripe',(s*.094,.31,-.183),(s*.094,.31,.215),2,.021)
        lens('FrontLamp',0,.223,.326,.079,2)
        mark('BentBumper',(-.135,.12,.34),(.154,.104,.32),3,.022)
    elif id=='Viewfinder':
        shell('Body',0,.167,0,.29,.327,.134,0)
        shell('Grip',0,.02,-.019,.107,.232,.085,3)
        for x in (-.138,.138): lens('Lens',x,.352,.137,.099,2)
        tube('SlideLever',[(.21,.43,-.04),(.33,.51,-.07),(.37,.45,-.04)],[.028,.024,.021],2)
        for i in range(6): mark('MouldLines',(-.16+i*.064,.454,-.092),(-.143+i*.064,.481,.024),3,.014)
        mark('CrackedGlass',(-.167,.37,.192),(-.097,.329,.19),3,.009)
        for s in (-1,1): tube('Foot',[(s*.04,.113,0),(s*.1,.058,.07),(s*.17,.025,.082)],[.04,.037,.026],1)
    elif id=='SeamDoll':
        for s in (-1,1):
            lathe('BodyLeft' if s<0 else 'BodyRight',[(.20,.064,.071),(.29,.116,.109),(.46,.125,.106),(.60,.071,.074)],int(s>0),9,.19,s*.074)
            tube('Arm'+str(s),[(s*.12,.51,0),(s*.25,.43,.01),(s*.29,.31,.073),(s*.28,.26,.08)],[.060,.047,.044,.024],int(s>0))
            tube('Leg'+str(s),[(s*.08,.24,0),(s*.106,.12,.021),(s*.123,.045,.092),(s*.138,.034,.12)],[.049,.037,.045,.027],int(s>0))
        lathe('Head',[(.56,.05,.05),(.61,.12,.11),(.71,.146,.121),(.81,.12,.093),(.86,.042,.035)],2,12,.15)
        for i in range(8):
            y=.33+i*.055
            mark('Thread',(-.037,y,.108 if i<5 else .105),(.037,y+.018,.126 if i<5 else .11),3,.011)
        lens('Button',-.072,.743,.1,.041,3)
        for i in range(5):
            tube('LooseYarn',[(-.10+i*.045,.831,-.036),(-.12+i*.048,.873,-.05),(-.145+i*.051,.82,-.145)],[.022,.017,.007],1)
    else:
        lathe('Body',[(.1,.10,.097),(.21,.22,.18),(.39,.256,.218),(.55,.20,.168),(.654,.10,.084)],0,11,.16)
        lathe('Jaw',[(.18,.091,.093),(.21,.14,.121),(.28,.155,.132)],3,9,.13,0,.13)
        for s in (-1,1):
            lens('Eye',s*.092,.476,.164,.067,1)
            tube('Stump'+str(s),[(s*.126,.235,0),(s*.19,.126,0),(s*.22,.035,.075)],[.067,.06,.052],2)
        tube('Cord',[(0,.45,-.13),(.082,.42,-.238),(.12,.34,-.34),(.07,.22,-.38),(.012,.13,-.39)],[.016]*5,2)
        ring=[(.012+.055*cos(t),.104+.046*sin(t),-.39) for t in (i*2*pi/15 for i in range(16))]
        tube('PullRing',ring,[.016]*len(ring),3)
        for i in range(5): mark('Grill',(-.09+i*.044,.33,.204),(-.079+i*.042,.371,.211),1,.014)
for id,rgb in PALETTE.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    M=[material(id+'_'+str(i),c,['textile','wood','metal','wood'][i]) for i,c in enumerate(rgb)]
    build(id)
    # Ensure closed disconnected surfaces have consistent outward winding.
    for o in bpy.context.scene.objects:
        bpy.context.view_layer.objects.active=o;o.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    file=OUT/(id+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True, axis_forward='-Z',axis_up='Y',embed_textures=False,path_mode='RELATIVE',add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
    refs=''.join('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+m.name+'\n    second: {fileID: 2100000, guid: '+guid(m.name+'.mat')+', type: 2}\n' for m in M)
    meta(file,'ModelImporter:\n  serializedVersion: 24300\n  internalIDToNameTable: []\n  externalObjects:\n'+refs+'  materials:\n    materialImportMode: 2\n    materialLocation: 1\n  meshes:\n    globalScale: 1\n    useFileScale: 1\n    bakeAxisConversion: 0\n    importBlendShapes: 0\n    importCameras: 0\n    importLights: 0\n  tangentSpace:\n    normalImportMode: 0\n    tangentImportMode: 3\n  importAnimation: 0\n  animationType: 0\n')
    print(id,len(bpy.context.scene.objects),sum(len(o.data.polygons) for o in bpy.context.scene.objects))
