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
            # Broad faded wear, pinhead gouges and edge grime. Keep chest/face markings
            # in geometry so they still hold up after the texture mips down.
            tarnish=.034*sin(x*.103-y*.074)+.038*sin(x*.035+y*.028)
            density=.23 if kind=='metal' else .14
            fine*=density
            grain=.095*patch+tarnish+fine
            if (x+y*11)%83==0 and rng.random()<.54: grain-=.105
            data.extend([max(0,min(1,k+grain*k+.3*grain)) for k in rgb]+[1])
    im.pixels.foreach_set(data)
    image_path=TEX_DIR/(name+'.png')
    im.filepath_raw=str(image_path); im.file_format='PNG'; im.save(); im.pack(); tex.image=im
    meta(image_path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 1\n    sRGBTexture: 1\n  textureType: 0\n  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n    wrapU: 0\n    wrapV: 0\n')
    mat_path=MAT_DIR/(name+'.mat')
    yaml=TEMPLATE.replace('m_Name: Toy_Felt','m_Name: '+name)
    yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(image_path.name), yaml)
    yaml=re.sub(r'(_(?:BaseColor|Color): )\{[^}]*\}',r'\1{r: 1, g: 1, b: 1, a: 1}',yaml)
    mat_path.write_text('\n'.join(line.rstrip() for line in yaml.splitlines())+'\n')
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
def panel(name, points, m):
    # Folded damaged sheet has actual thickness and reads on either camera side.
    n=len(points)
    pts=[Vector(p) for p in points]
    normal=(pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized()
    points=list(points)+[tuple(p-normal*.009) for p in pts]
    faces=[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]
    faces.extend((i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n))
    return piece(name, points, faces, m)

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
        # Reversed missing-eye socket and a thread pulled across the crown.
        lens('EmptyButtonSocket',-.119,.391,.089,.056,3)
        tube('LooseCrownThread',[(-.10,.405,.11),(-.15,.443,.026),(-.10,.474,-.079),(.015,.452,-.118),(.108,.406,-.15)],
             [.013,.014,.011,.010,.007],2)
        panel('TornFeltNotch',[(.115,.418,-.06),(.153,.372,-.128),(.207,.314,-.073),(.167,.356,-.052)],3)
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
        tube('Grin',[(-.071,.663,.112),(-.01,.632,.127),(.057,.647,.123),(.079,.677,.106)],
             [.013,.014,.014,.009],0)
        # Lid snapped off the hinge, visible from high gameplay camera.
        panel('BrokenLid',[(.097,.267,-.133),(.199,.267,-.063),(.347,.36,-.128),(.334,.46,-.233),(.29,.418,-.243),(.261,.453,-.265)],0)
        tube('BrokenLidFray',[(.261,.453,-.265),(.29,.418,-.243),(.334,.46,-.233),(.347,.36,-.128)],[.015,.014,.013,.008],2)
        for x,y,z in ((-.17,.225,.21),(.12,.217,.217),(-.13,.061,.225)):
            mark('TinClasp',(x,y-.025,z),(x+.008,y+.013,z+.014),2,.031)
        panel('PeelingPaint',[(.11,.265,.072),(.166,.266,.067),(.16,.263,.137),(.125,.268,.147),(.132,.269,.094)],3)
    elif id=='TinSkate':
        lathe('Body',[(.08,.13,.225),(.13,.21,.33),(.21,.245,.37),(.29,.181,.306),(.34,.119,.205)],0,12,.16)
        lathe('Cabin',[(.30,.13,.126),(.40,.12,.112),(.46,.073,.092)],1,8,.06,0,-.065)
        for s in (-1,1):
            wheel('WheelFront'+str(s),s*.21,.119,.193,.108,1)
            wheel('WheelBack'+str(s),s*.21,.119,-.192,.108,1)
            mark('RacerStripe',(s*.094,.31,-.183),(s*.094,.31,.215),2,.021)
        lens('FrontLamp',0,.223,.326,.079,2)
        tube('BentBumper',[(-.15,.128,.344),(-.11,.115,.368),(.073,.111,.356),(.153,.083,.32)],[.023,.022,.021,.017],3)
        # Two painted number strokes survive amid a missing panel and exposed gears.
        panel('WornRacingRoundel',[(-.101,.348,.09),(-.113,.337,.156),(-.082,.345,.216),(-.016,.345,.194),(.009,.345,.133),(-.027,.348,.103)],2)
        tube('PaintedNumber',[(-.095,.361,.132),(-.057,.363,.171),(-.059,.362,.137),(-.06,.361,.116)],[.010,.010,.011,.010],1)
        tube('LooseRearAxle',[(.03,.22,-.292),(.105,.23,-.33),(.148,.196,-.369),(.205,.153,-.303)],[.013,.018,.021,.012],3)
    elif id=='Viewfinder':
        shell('Body',0,.167,0,.29,.327,.134,0)
        shell('Grip',0,.02,-.019,.107,.232,.085,3)
        for x in (-.138,.138): lens('Lens',x,.352,.137,.099,2)
        tube('SlideLever',[(.21,.43,-.04),(.33,.51,-.07),(.37,.45,-.04)],[.028,.024,.021],2)
        for i in range(6): mark('MouldLines',(-.16+i*.064,.454,-.092),(-.143+i*.064,.481,.024),3,.014)
        tube('CrackedGlass',[(-.19,.39,.189),(-.145,.354,.197),(-.147,.337,.199),(-.095,.323,.187)],[.007,.010,.006,.003],3)
        mark('GlintGlass',(.105,.382,.195),(.155,.397,.183),2,.007)
        panel('PaperSlideExposed',[(-.149,.506,-.08),(-.145,.512,-.155),(-.037,.551,-.222),(.081,.516,-.174),(.102,.505,-.084)],2)
        panel('SlideBurnImage',[(-.118,.514,-.121),(-.037,.541,-.196),(.053,.519,-.165),(.078,.510,-.115)],1)
        mark('RivetMark',(.245,.412,-.035),(.262,.448,-.038),2,.022)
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
        tube('UnevenDollSmile',[(-.088,.658,.092),(-.041,.642,.117),(.037,.651,.121),(.076,.638,.108)],[.012,.013,.009,.007],3)
        panel('ShoulderPatch',[(.027,.60,.031),(.126,.56,.052),(.146,.478,.104),(.103,.462,.119),(.031,.511,.117)],2)
        for i in range(3): mark('PatchThread',(.048+i*.026,.511+i*.013,.120),(.060+i*.026,.497+i*.013,.122),3,.008)
        tube('LooseHemThread',[(-.097,.307,-.073),(-.173,.267,-.075),(-.175,.235,-.098),(-.135,.178,-.103)],[.014,.012,.008,.004],2)
        for i in range(5):
            tube('LooseYarn',[(-.10+i*.045,.831,-.036),(-.12+i*.048,.873,-.05),(-.145+i*.051,.82,-.145)],[.022,.017,.007],1)
    else:
        lathe('Body',[(.1,.10,.097),(.21,.22,.18),(.39,.256,.218),(.55,.20,.168),(.654,.10,.084)],0,11,.16)
        lathe('Jaw',[(.18,.091,.093),(.21,.14,.121),(.28,.155,.132)],3,9,.13,0,.13)
        for s in (-1,1):
            lens('Eye',s*.092,.476,.164,.067,1)
            tube('Stump'+str(s),[(s*.126,.235,0),(s*.19,.126,0),(s*.22,.035,.075)],[.067,.06,.052],2)
        tube('Cord',[(0,.45,-.13),(.104,.39,-.248),(.245,.29,-.324),(.336,.17,-.319),(.387,.104,-.282)],[.016]*5,2)
        ring=[(.432+.062*cos(t),.104+.052*sin(t),-.282) for t in (i*2*pi/15 for i in range(16))]
        tube('PullRing',ring,[.016]*len(ring),3)
        for i in range(5): mark('Grill',(-.09+i*.044,.33,.204),(-.079+i*.042,.371,.211),1,.014)
        # Ripped speaker surround, tiny fasteners and bent stamped crown.
        tube('SpeakerSplit',[(-.158,.401,.143),(-.169,.366,.166),(-.132,.333,.177),(-.134,.297,.186),(-.093,.272,.201)],
             [.014,.013,.012,.010,.006],3)
        for x,z in ((-.099,.047),(.115,.046),(-.128,-.048)):
            mark('StampedFastener',(x,.567,z),(x-.013,.592,z-.015),2,.023)
        panel('PaintLossPatch',[(-.043,.613,-.031),(.042,.622,-.047),(.100,.587,-.073),(.071,.578,.014),(.006,.607,.011)],1)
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
