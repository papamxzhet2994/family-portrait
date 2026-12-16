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
N=256
SURFACES={
    'ButtonEye': ('ebonite','wood','porcelain','velvet'),
    'JackSpring': ('enamel','velvet','metal','wood'),
    'TinSkate': ('enamel','rubber','enamel','metal'),
    'Viewfinder': ('ebonite','glass','enamel','metal'),
    'SeamDoll': ('textile','textile','linen','velvet'),
    'PullCord': ('ebonite','velvet','linen','enamel'),
}
SURFACE_PARAMS={
    'enamel':(.19,.51), 'ebonite':(.02,.32), 'metal':(.48,.37), 'porcelain':(.01,.56),
    'glass':(.16,.66), 'textile':(0,.15), 'linen':(0,.16), 'velvet':(0,.19), 'rubber':(0,.22),
    'wood':(0,.28)
}
SUBSTRATE={
    'enamel':(.19,.135,.093), 'ebonite':(.155,.073,.042), 'metal':(.088,.064,.043),
    'porcelain':(.22,.15,.077), 'glass':(.055,.107,.099), 'wood':(.19,.103,.057),
    'textile':(.115,.076,.044), 'linen':(.23,.16,.09), 'velvet':(.15,.077,.062), 'rubber':(.1,.076,.058)
}
def material(name,rgb,kind):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    nd=m.node_tree.nodes; bs=nd.get('Principled BSDF')
    metal,smooth=SURFACE_PARAMS[kind]
    bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-smooth
    tex=nd.new('ShaderNodeTexImage'); im=bpy.data.images.new(name+' • chipped surface',N,N,alpha=False)
    rng=random.Random(name)
    chips=[]
    for i in range(20):
        chips.append((rng.random(),rng.random(),rng.uniform(.016,.076),rng.uniform(.3,1.3),rng.uniform(.55,1)))
    scratches=[(rng.random(),rng.random(),rng.uniform(.018,.138),rng.choice((-.28,.12,.43))) for _ in range(19)]
    def tile_dist(a,b):
        z=abs(a-b)
        return min(z,1-z)
    data=[]
    for y in range(N):
        v0=y/N
        for x in range(N):
            u0=x/N
            patch=sin(2*pi*(2*u0+3*v0)+sin(2*pi*v0))*sin(2*pi*(4*u0-v0))
            grain=rng.uniform(-.042,.042)
            cloth=kind in ('textile','linen','velvet')
            if cloth:
                warp=sin(2*pi*64*u0)*(1 if y%8<4 else .61)
                weft=cos(2*pi*72*v0)*(1 if x%8>3 else .65)
                grain+=.085*(warp+weft)
            elif kind in ('wood','ebonite'):
                grain+=.073*sin(2*pi*(3*u0+22*v0)+sin(2*pi*4*u0))
            elif kind=='rubber':
                grain+=.045*sin(2*pi*12*(v0+u0))
            else:
                grain+=.047*sin(2*pi*(31*u0+4*v0))
            uneven=.105*sin(2*pi*(3*u0-v0))+.044*sin(2*pi*(12*u0+7*v0))
            damage=0.0
            for cx,cy,r,aspect,strength in chips:
                dx,dy=tile_dist(u0,cx),tile_dist(v0,cy)*aspect
                q=(dx*dx+dy*dy)/(r*r)
                edge=1+.25*sin(2*pi*(15*u0+17*v0))+.12*cos(2*pi*(47*u0-43*v0))
                if q<edge:
                    damage=max(damage,strength*(.54 if cloth else .93))
                elif q<edge+.12:
                    uneven+=.1 if kind not in ('glass','rubber') else .035
            scuff=0.0
            for sx,sy,length,slope in scratches:
                dx=(u0-sx+.5)%1-.5
                if 0<dx<length and tile_dist(v0,(sy+slope*dx)%1)<.003:
                    scuff+=.12*(1-dx/length)
            wear=.09*patch+grain+uneven
            subs=SUBSTRATE[kind]
            data.extend([max(.008,min(1,k*(1+wear)*(1-damage)+sb*damage+scuff*(.36 if cloth else .72)))
                for k,sb in zip(rgb,subs)]+[1])
    im.pixels.foreach_set(data)
    image_path=TEX_DIR/(name+'.png')
    im.filepath_raw=str(image_path); im.file_format='PNG'; im.save(); im.pack(); tex.image=im
    meta(image_path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 1\n    sRGBTexture: 1\n  textureType: 0\n  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n    wrapU: 0\n    wrapV: 0\n')
    mat_path=MAT_DIR/(name+'.mat')
    yaml=TEMPLATE.replace('m_Name: Toy_Felt','m_Name: '+name)
    yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(image_path.name), yaml)
    yaml=re.sub(r'(_(?:BaseColor|Color): )\{[^}]*\}',r'\1{r: 1, g: 1, b: 1, a: 1}',yaml)
    yaml=re.sub(r'(_Metallic: ).*',lambda z:z.group(1)+str(metal),yaml)
    yaml=re.sub(r'(_Smoothness: ).*',lambda z:z.group(1)+str(smooth),yaml)
    mat_path.write_text('\n'.join(line.rstrip() for line in yaml.splitlines())+'\n')
    meta(mat_path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return m
PALETTE={
'ButtonEye': [(.045,.037,.033),(.37,.191,.082),(.89,.73,.47),(.25,.035,.038)],
'JackSpring': [(.38,.037,.052),(.051,.23,.17),(.69,.53,.27),(.51,.21,.076)],
'TinSkate': [(.034,.32,.29),(.076,.073,.068),(.96,.43,.075),(.30,.085,.043)],
'Viewfinder': [(.22,.059,.044),(.045,.19,.225),(.78,.62,.31),(.28,.22,.154)],
'SeamDoll': [(.29,.089,.126),(.07,.22,.28),(.75,.56,.365),(.52,.037,.044)],
'PullCord': [(.29,.252,.071),(.073,.035,.029),(.66,.32,.127),(.57,.043,.039)],
}
def piece(name,vs,faces,m, pivot=None):
    verts=[v(*p) for p in vs]
    mid=sum(verts,Vector())/len(verts) if pivot is None else v(*pivot)
    me=bpy.data.meshes.new(name);me.from_pydata([p-mid for p in verts],[],faces);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);ob.location=mid;ob.data.materials.append(M[m])
    uv=me.uv_layers.new()
    # Project per dominant face axis in authored world dimensions, so neighboring
    # polygons on the same panel have continuous wear, not repeated circular swatches.
    offset=random.Random(name)
    u_off,v_off=offset.random(),offset.random()
    for poly in me.polygons:
        axis=max(range(3),key=lambda j:abs(poly.normal[j]))
        axes=tuple(i for i in range(3) if i!=axis)
        for k in poly.loop_indices:
            p=verts[me.loops[k].vertex_index]
            uv.data[k].uv=(u_off+p[axes[0]]*1.72,v_off+p[axes[1]]*1.72)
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
def panel(name, points, m, pivot=None):
    # Folded damaged sheet has actual thickness and reads on either camera side.
    n=len(points)
    pts=[Vector(p) for p in points]
    normal=(pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized()
    points=list(points)+[tuple(p-normal*.009) for p in pts]
    faces=[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]
    faces.extend((i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n))
    return piece(name, points, faces, m, pivot=pivot)

def ring_plate(name, x, y, z, r, m):
    # Recessed rim: keep a real opening rather than stamping a flat circle.
    n=14
    pts=[(x+cos(i*2*pi/n)*rr,y+dy,z+sin(i*2*pi/n)*rr)
         for rr,dy in ((r*.84,-.016),(r,0),(r,.022),(r*.65,.024),(r*.63,-.007))
         for i in range(n)]
    faces=[(j*n+i,j*n+(i+1)%n,(j+1)% (len(pts)//n)*n+(i+1)%n,(j+1)% (len(pts)//n)*n+i)
           for j in range(len(pts)//n) for i in range(n)]
    return piece(name,pts,faces,m)

def build(id):
    if id=='ButtonEye':
        # A punctured tin sewing toy whose body hangs from one tilted button.
        # Legs deliberately open to a scissor stance; don't fill its central silhouette.
        tube('Body',[(-.10,.29,-.32),(-.21,.37,-.15),(-.18,.43,.01),(-.04,.46,.15),(.10,.39,.19)],
             [.061,.118,.123,.123,.069],0,9)
        tube('BrokenSideShell',[(-.18,.46,-.156),(-.13,.53,-.043),(-.03,.56,.091),(.087,.494,.179)],
             [.028,.049,.043,.017],3,7)
        ring_plate('Eye',.012,.507,.206,.246,2)
        ring_plate('EyeSocket',.012,.503,.206,.154,0)
        panel('Pupil',[(-.095,.507,.111),(.106,.507,.107),(.11,.507,.296),(-.097,.507,.302)],3)
        for k,(dx,dz) in enumerate(((-.056,-.052),(.056,-.052),(-.056,.053),(.056,.053))):
            tube('EyeHole'+str(k),[(dx+.012,.505,dz+.206),(dx+.012,.539,dz+.206)],[.035,.035],0,9)
        tube('EyeThread',[(-.048,.529,.155),(-.02,.566,.177),(.016,.572,.224),(.071,.529,.260)],[.016,.025,.025,.016],3)
        mark('EyeSewingPin',(.115,.533,.327),(.173,.595,.356),2,.014)
        for name,points,radii,m in (
            ('LegL0',[(-.105,.43,.114),(-.284,.489,.201),(-.439,.219,.299),(-.475,.045,.396)],[.047,.051,.035,.017],1),
            ('LegL1',[(-.213,.388,-.012),(-.365,.355,-.077),(-.454,.132,-.203),(-.482,.042,-.193)],[.047,.043,.026,.014],0),
            ('LegL2',[(-.196,.336,-.208),(-.295,.29,-.328),(-.252,.054,-.402)],[.042,.035,.019],3),
            ('LegR0',[(.073,.432,.120),(.305,.356,.254),(.466,.099,.302),(.433,.047,.399)],[.045,.049,.035,.016],1),
            ('LegR1',[(-.064,.418,.016),(.206,.366,-.024),(.389,.153,-.149),(.464,.035,-.106)],[.049,.043,.023,.014],0),
            ('LegR2',[(-.076,.371,-.159),(.137,.268,-.294),(.319,.051,-.321)],[.036,.032,.014],3)):
            tube(name,points,radii,m,8)
        tube('UnthreadedEyelet',[(-.268,.416,-.211),(-.270,.451,-.095),(-.282,.51,-.015),(-.309,.507,.028),(-.343,.436,.016)],
             [.014,.013,.012,.010,.008],2)
        for i in range(3):
            mark('TinSplit',(-.263+i*.019,.475,-.136+i*.039),(-.209+i*.022,.487,-.139+i*.039),2,.012)

        # Bent, flattened cutting edges read as feet, not extra legs.
        for name,pts in (
            ('LegL0Blade',[(-.416,.195,.275),(-.518,.147,.311),(-.596,.058,.452),(-.490,.050,.390),(-.459,.137,.312)]),
            ('LegR0Blade',[(.412,.183,.279),(.546,.120,.324),(.585,.050,.432),(.439,.055,.386),(.466,.116,.330)])):
            panel(name,pts,2)

    elif id=='JackSpring':
        # Hollow, rectangular jack-in-box rather than a puck base.
        # Rim cap + interior were authored as walls so the black opening remains real.
        box=[(-.243,.025,-.199),(.22,.025,-.218),(.231,.025,.166),(-.23,.025,.188)]
        rim=[(-.255,.268,-.198),(.221,.244,-.208),(.238,.222,.188),(-.228,.283,.175)]
        inner=[(-.209,.24,-.154),(.182,.211,-.157),(.187,.187,.144),(-.18,.25,.135)]
        verts=box+rim+inner+[(x,.067,z) for x,y,z in inner]
        faces=[(0,1,2,3),(12,15,14,13)]
        for j in range(4):
            k=(j+1)%4
            faces += [(j,k,k+4,j+4),(j+4,k+4,k+8,j+8),(j+8,k+8,k+12,j+12)]
        piece('Body',verts,faces,0)
        panel('TornInnerLining',[(-.187,.078,-.151),(-.212,.189,-.153),(-.198,.214,.134),(-.170,.168,.132),(-.136,.119,.122)],1)
        panel('BrokenLid',[(-.245,.24,-.217),(.209,.228,-.212),(.285,.515,-.381),(.207,.585,-.405),(.111,.53,-.419),(-.236,.563,-.397)],0,pivot=(-.01,.234,-.216))
        tube('LidBentMetal',[(-.239,.563,-.396),(.092,.556,-.419),(.108,.528,-.419),(.205,.586,-.405),(.282,.515,-.383)],
             [.020,.019,.012,.018,.012],2)
        mark('LidHinge',(-.227,.246,-.217),(.177,.237,-.218),1,.033)
        panel('PeeledToyLabel',[(-.177,.059,.188),(.076,.056,.182),(.101,.153,.177),(.038,.197,.173),(-.189,.206,.175)],2)
        tube('RippedLidCord',[(.208,.241,-.213),(.279,.219,-.173),(.296,.149,-.205),(.291,.103,-.24)],[.018,.015,.013,.008],3)
        pts=[]
        for i in range(59):
            t=i/58; a=t*2*pi*4.4
            pts.append((.094*cos(a)-.157*t*t,.127+.506*t+.038*sin(a)*t,.02+.12*sin(a)*(1-.32*t)+.104*t*t))
        tube('Spring',pts,[.024-.006*i/58 for i in range(59)],2)
        tube('Head',[(-.151,.606,.095),(-.160,.647,.114),(-.203,.701,.121),(-.226,.77,.128),(-.239,.841,.109)],
             [.056,.099,.133,.123,.07],3,11)
        tube('CapProngLeft',[(-.224,.789,.101),(-.300,.831,.096),(-.370,.829,.068),(-.408,.757,.052),(-.366,.687,.064)],
             [.061,.061,.045,.036,.016],1,8)
        tube('CapProngBroken',[(-.184,.818,.109),(-.126,.875,.111),(-.086,.874,.134)],[.06,.042,.022],1,8)
        tube('DarkEye',[(-.275,.745,.205),(-.247,.77,.231),(-.226,.754,.243)],[.020,.024,.017],0)
        tube('Grin',[(-.277,.706,.185),(-.216,.672,.218),(-.151,.689,.218),(-.124,.727,.196)],
             [.014,.019,.013,.009],0)
        mark('ChippedLatch',(.134,.174,.198),(.154,.101,.208),2,.033)

        # Broad tilted mask and fabric points give the head a readable jester shape from above.
        panel('JesterMask',[(-.312,.815,.140),(-.215,.861,.164),(-.135,.814,.225),(-.130,.763,.254),(-.210,.697,.248),(-.297,.734,.215)],2)
        panel('JesterEye',[(-.278,.789,.200),(-.230,.812,.216),(-.216,.784,.231),(-.251,.764,.229)],0)
        panel('JesterGrin',[(-.260,.752,.231),(-.186,.773,.244),(-.194,.737,.257),(-.226,.723,.253)],0)
        tube('JesterCap',[(-.195,.809,.115),(-.099,.875,.033),(.038,.886,-.018),(.104,.813,.005),(.082,.748,.064)],[.070,.064,.055,.042,.016],1,8)
        tube('JesterBell',[(.082,.77,.063),(.092,.727,.073),(.093,.695,.075)],[.029,.039,.025],2,10)
        panel('LidLining',[(-.204,.286,-.246),(.167,.271,-.239),(.245,.509,-.368),(.134,.523,-.392),(-.191,.517,-.371)],1)

    elif id=='TinSkate':
        # Airy pressed-steel pedal racer; front quarter torn off and one wheel gone.
        # Wedge uses explicitly drawn asymmetric stations, not a centered round hull.
        a=[(-.165,.075,-.444),(.137,.075,-.438),(.218,.091,-.198),(.208,.089,.111),(.136,.068,.436),(-.082,.071,.467),(-.232,.101,.249),(-.256,.11,-.115)]
        b=[(-.168,.233,-.407),(.135,.211,-.420),(.204,.238,-.207),(.166,.20,.129),(.118,.178,.409),(-.094,.208,.443),(-.233,.274,.211),(-.245,.248,-.112)]
        c=[(-.128,.281,-.353),(.095,.259,-.375),(.146,.285,-.168),(.113,.24,.087),(.071,.207,.343),(-.071,.262,.376),(-.165,.333,.181),(-.184,.336,-.104)]
        pocket=[(-.108,.211,-.298),(.068,.206,-.316),(.108,.172,-.127),(.072,.144,.069),(.039,.144,.284),(-.063,.166,.301),(-.141,.186,.139),(-.141,.196,-.078)]
        faces=[tuple(range(7,-1,-1)),tuple(range(24,32))]
        for layer in (0,8,16):
            for j in range(8):
                k=(j+1)%8
                if layer==8 and j==4: continue # frontal damage, not a fourth identical fender
                faces.append((layer+j,layer+k,layer+k+8,layer+j+8))
        piece('Body',a+b+c+pocket,faces,0)
        wheel('WheelBackL',-.242,.126,-.260,.108,1)
        wheel('WheelBackR',.214,.121,-.276,.103,1)
        # Tilted surviving front wheel (turn still rotates around its local X pivot).
        tube('WheelFrontL',[(-.306,.107,.194),(-.292,.122,.201),(-.251,.146,.213),(-.227,.159,.219)],
             [.097,.114,.117,.090],1,12)
        mark('BareFrontSpindle',(.102,.132,.231),(.313,.113,.246),3,.027)
        mark('BareAxleCap',(.302,.112,.247),(.323,.113,.247),2,.045)
        panel('BentNoseSkin',[(-.167,.25,.283),(-.131,.267,.379),(-.086,.274,.402),(-.044,.246,.348),(-.069,.21,.272)],0)
        tube('BentBumper',[(-.201,.117,.315),(-.176,.087,.445),(-.087,.077,.471),(.027,.102,.434),(.105,.141,.403)],
             [.019,.019,.021,.015,.011],3)
        tube('SteeringColumn',[(-.015,.164,-.195),(-.035,.297,-.165),(-.044,.404,-.131)],[.021,.020,.020],1)
        ring=[(-.043+.078*cos(t),.414+.024*sin(t),-.131+.06*sin(t)) for t in (i*2*pi/14 for i in range(15))]
        tube('SteeringWheel',ring,[.014]*len(ring),3,6)
        for i in range(3):
            x=-.072+i*.046
            tube('ExposedEnginePipe',[(x,.154,.078),(x,.235,.093),(x,.266,.163),(x+.019,.226,.228)],
                 [.020,.019,.016,.013],1,7)
        tube('PedalCrank',[(-.072,.207,-.075),(-.007,.214,-.057),(.032,.175,-.03),(.083,.173,-.031)],
             [.014,.014,.013,.015],2,6)
        panel('FadedSideNumber',[(-.245,.227,-.149),(-.234,.29,-.083),(-.21,.307,.037),(-.234,.236,.065),(-.254,.194,.032)],2)
        tube('NumberStroke',[(-.253,.225,-.084),(-.243,.26,-.026),(-.237,.258,.011),(-.252,.212,-.025)],[.013,.013,.012,.010],1)
        # Chequered, staggered traffic stripes on the flattened racer nose.
        # Large patches, not readable text, so the racer still reads in motion.
        for i in range(3):
            x=-.09+i*.049
            panel('NoseStripe'+str(i),[(x,.266-i*.013,.306),(x+.035,.263-i*.013,.309),
                 (x+.03,.239-i*.006,.400),(x-.014,.241-i*.006,.394)],2)
        tube('ExhaustStack',[(.135,.184,-.270),(.203,.215,-.285),(.251,.223,-.34),(.261,.228,-.423)],
             [.030,.036,.034,.045],3,8)
        for i in range(2):
            x=.144+i*.043
            mark('EngineBridge'+str(i),(x,.213,-.036),(x+.017,.215,.157),2,.020)

    elif id=='Viewfinder':
        # Tall torn stereoscope on three unequal riveted splints. Broad optical "face"
        # has an empty lens cage on one side and a telescoping glass eye on the other.
        profile=[(-.25,.25),(-.32,.68),(-.17,.87),(.19,.81),(.31,.60),(.22,.31),(.06,.22)]
        profile2=[(x*.87+.03,y-.026) for x,y in profile]
        n=len(profile)
        piece('Body',[(x,y,.11) for x,y in profile]+[(x,y,-.19) for x,y in profile2],
              [tuple(range(n)),tuple(range(n*2-1,n-1,-1))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],0)
        panel('BakeliteFront',[(x*.93,y*.95+.025,.124) for x,y in profile],3)
        lens('Lens',.061,.61,.201,.165,2)
        tube('LensRecoilCollar',[(.061,.61,.118),(.061,.61,.155),(.061,.61,.22)],
             [.192,.187,.135],0,15)
        ring=[(-.209+.09*cos(i*2*pi/13),.445+.083*sin(i*2*pi/13),.153) for i in range(10)]
        tube('BrokenSocketCage',ring,[.024]*len(ring),2,6)
        for k,points in enumerate([
            [(-.20,.31,-.015),(-.29,.155,.04),(-.42,.045,.18)],
            [(.14,.28,.036),(.25,.113,.11),(.34,.035,.23)],
            [(-.015,.29,-.15),(.015,.205,-.29),(.115,.033,-.44)]
        ]):
            tube('Foot'+str(k),points,[.064,.047,.03 if k!=1 else .043],1,6)
            a=points[-1]
            mark('Rivet'+str(k),a,(a[0]+.069,a[1]+.002,a[2]+.035),2,.024)
        panel('ExposedSlide',[(-.215,.775,-.113),(-.24,.881,-.13),(-.104,.945,-.22),(.072,.91,-.205),(.124,.796,-.144)],2)
        panel('BurnedNegative',[(-.2,.812,-.121),(-.188,.878,-.145),(-.104,.914,-.196),(.045,.882,-.182),(.071,.822,-.141)],1)
        tube('SlideLever',[(.217,.68,-.031),(.348,.74,-.08),(.426,.65,-.102),(.40,.58,-.113)],[.044,.034,.028,.018],2)
        tube('FilmRibbon',[(-.236,.771,-.137),(-.318,.685,-.225),(-.379,.516,-.24),(-.315,.438,-.305)],[.027,.023,.020,.011],1,5)
        # An upright reel flange with a broken rim and visibly missing bites.
        # Saw-tooth rim silhouette is in the mesh, not a texture overlay.
        path=[(-.21+.182*cos(i*2*pi/20),.803+.165*sin(i*2*pi/20),-.16-.15*sin(i*2*pi/20)) for i in range(17)]
        tube('FilmReel',path,[.028 if i%4!=3 else .018 for i in range(17)],2,8)
        for k in (0,5,10,15):
            q=path[k]
            tube('FilmReelSpoke'+str(k),[(-.21,.803,-.16),q],[.023,.029],0,6)
        ring_plate('FilmReelHub',-.21,.82,-.16,.045,2)

    elif id=='SeamDoll':
        # Stitched "two dolls in one": one drooping arm nearly drags, the other
        # side is overstuffed. Cloth masses sit apart with a real negative-space seam.
        lathe('BodyLeft',[(.16,.093,.076),(.27,.151,.117),(.43,.11,.105),(.57,.059,.074),(.65,.025,.053)],0,11,.26,-.103,-.015)
        lathe('BodyRight',[(.26,.056,.076),(.36,.129,.124),(.53,.137,.118),(.65,.113,.089),(.71,.055,.064)],1,11,.29,.135,-.013)
        tube('Arm-1',[(-.17,.47,.02),(-.297,.349,.115),(-.331,.22,.173),(-.405,.084,.257),(-.428,.045,.30)],[.072,.053,.041,.045,.021],0,7)
        tube('Arm1',[(.203,.602,.015),(.332,.546,.003),(.454,.551,.092),(.465,.469,.165)],[.109,.107,.079,.047],1,8)
        tube('Leg-1',[(-.115,.263,.003),(-.158,.142,.024),(-.199,.045,.152)],[.073,.063,.029],0)
        tube('Leg1',[(.145,.32,.014),(.14,.186,.035),(.222,.043,.10),(.275,.041,.167)],[.064,.062,.047,.027],1)
        for i in range(7):
            y=.255+i*.051
            tube('Thread'+str(i),[(-.075,y,.108),(-.016,y+.026,.145),(.078,y-.008,.119)],[.012,.013,.012],3,6)
        lathe('Head',[(.606,.05,.06),(.664,.111,.088),(.755,.151,.101),(.84,.125,.089),(.894,.055,.054)],2,13,.22,.106,.022)
        panel('ButtonMask',[(.011,.703,.109),(.007,.793,.101),(.066,.856,.094),(.132,.831,.146),(.122,.725,.141),(.061,.684,.122)],0)
        lens('Button',.174,.761,.104,.047,3)
        tube('UnevenDollSmile',[(.098,.687,.118),(.139,.698,.143),(.201,.681,.119)],[.012,.014,.010],3)
        for i in range(5):
            x=.142+i*.024
            tube('LooseYarn'+str(i),[(x,.846,-.037),(x+.019,.865,-.118),(x+.084,.757,-.18)],[.019,.020,.009],1)
        panel('ShoulderPatch',[(.193,.679,.033),(.313,.641,.04),(.363,.579,.071),(.313,.543,.124),(.242,.572,.103)],2)
        tube('LooseHemThread',[(-.106,.215,-.04),(-.211,.222,-.151),(-.223,.124,-.229)],[.019,.012,.008],2)
        # Flat, irregular apron and a wide frayed braid. Colour bands sit on real folds.
        panel('ApronLeft',[(-.237,.411,.077),(-.129,.46,.115),(-.050,.417,.138),
             (-.068,.252,.129),(-.126,.223,.142),(-.237,.266,.112)],2)
        panel('ApronRight',[(.035,.441,.125),(.164,.515,.092),(.252,.434,.074),(.25,.316,.145),
             (.138,.293,.156),(.077,.324,.14)],1)
        for k in range(4):
            t=k/3
            tube('BraidTail'+str(k),[(.11+t*.064,.813,-.063),(.203+t*.064,.831,-.179),
                 (.239+t*.065,.723,-.253),(.276+t*.038,.603,-.281)],
                 [.024,.03,.021,.009],1,7)

    elif id=='PullCord':
        # Low forward-hunched bell, split into a hood and a separately hinged jaw.
        # The mouth is open geometry, not painted on. Long red loop reads from above.
        lathe('Body',[(.078,.204,.163),(.144,.29,.196),(.267,.27,.189),(.418,.209,.168),(.548,.138,.143),(.598,.077,.084)],0,12,.24,-.048,-.073)
        panel('MouthCavity',[(-.232,.177,.167),(-.209,.361,.162),(.228,.379,.151),(.239,.206,.183),(.105,.131,.183),(-.119,.128,.179)],1)
        tube('UpperLip',[(-.263,.29,.199),(-.183,.424,.216),(.017,.462,.232),(.199,.394,.233),(.249,.336,.197)],[.043,.061,.071,.061,.036],0,8)
        panel('Jaw',[(-.248,.231,.166),(-.19,.093,.279),(-.058,.064,.339),(.108,.077,.335),(.222,.151,.268),(.215,.237,.16)],3,pivot=(-.015,.234,.16))
        tube('JawRim',[(-.241,.226,.173),(-.173,.095,.301),(-.039,.068,.361),(.11,.087,.355),(.224,.164,.265),(.221,.231,.16)],[.034,.046,.048,.041,.038,.026],2,7)
        for i,x in enumerate((-.14,-.066,.066,.148)):
            y=.386 + .035*sin(i*1.1)
            mark('SpeakerTooth'+str(i),(x,y,.242),(x+.009,y-.078+(i%2)*.018,.254),2,.020)
        lens('Eye',-.159,.483,.088,.071,2)
        lens('EyeSmaller',.089,.495,.094,.051,3)
        for s in (-1,1):
            tube('Stump'+str(s),[(s*.17,.194,-.11),(s*.232,.114,-.142),(s*.29,.037,-.109 + .032*s)],[.079,.066,.043],1)
        tube('Cord',[(-.05,.461,-.199),(.09,.449,-.297),(.278,.387,-.359),(.413,.285,-.349),(.49,.135,-.317)],[.026,.028,.024,.021,.015],2,7)
        ring=[(.547+.098*cos(i*2*pi/18),.147+.045*sin(i*2*pi/18),-.323-.061*sin(i*2*pi/18)) for i in range(19)]
        tube('PullRing',ring,[.023]*len(ring),3,8)
        for s in (-1,1):
            tube('HoodBreak'+str(s),[(s*.11,.554,-.071),(s*.18,.513,-.13),(s*.158,.44,-.202)],[.019,.016,.009],2,6)

        # Sloped Bakelite speaker panel with deep, uneven ribs.
        panel('RadioGrille',[(-.249,.397,-.027),(-.160,.535,-.063),(.064,.591,-.104),
             (.207,.524,-.024),(.168,.442,.121),(-.181,.428,.107)],1)
        for k in range(5):
            z=-.009+k*.030
            tube('GrilleRib'+str(k),[(-.212,.453+k*.003,z),(-.048,.573-k*.017,z+.004),
                 (.108,.559-k*.020,z-.022),(.185,.493-k*.007,z-.043)],[.017,.020,.020,.014],2,6)
        tube('HandleBracket',[(-.228,.366,-.094),(-.338,.439,-.164),(-.377,.415,-.253),
              (-.306,.326,-.269),(-.211,.305,-.193)],[.028,.036,.030,.037,.026],0,7)

for id,rgb in PALETTE.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    M=[material(id+'_'+str(i),c,SURFACES[id][i]) for i,c in enumerate(rgb)]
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
