"""Blender 4.3+: blender -b --python SourceAssets/Enemies/ChildhoodII/build_minors.py
External authored URP material remaps, Unity forward +Z, vertical +Y. Separate named moving parts.
"""
from pathlib import Path
import math, random, bpy, uuid, re, os
from mathutils import Vector
from math import sin, cos, pi
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art'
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
    'ButtonEye': ('velvet','metal','porcelain','textile'),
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
def button_normal(kind):
    # Tileable tangent normals from periodic height gradients, stored as linear PNG.
    n=256
    name='ButtonEye_'+kind+'Normal'
    p=TEX_DIR/(name+'.png')
    image=bpy.data.images.get(name)
    if image: return image,p
    image=bpy.data.images.new(name,n,n,alpha=False)
    image.colorspace_settings.name='Non-Color'
    def height(x,y):
        u,v=x/n,y/n
        if kind=='Weave':
            a,b=2*pi*37*u,2*pi*39*v
            return .009*(sin(a)+.72*sin(b))+.008*cos(a)*cos(b)+.007*cos(a+b)
        a,b=2*pi*(15*u+3*v),2*pi*(11*v-u)
        return .011*(sin(a)*cos(b))+.006*sin(2*pi*(43*u+7*v))
    data=[]
    for y in range(n):
        for x in range(n):
            dx=(height(x+1,y)-height(x-1,y))*7.5
            dy=(height(x,y+1)-height(x,y-1))*7.5
            unit=Vector((-dx,-dy,1)).normalized()
            data.extend((.5+.5*unit.x,.5+.5*unit.y,.5+.5*unit.z,1))
    image.pixels.foreach_set(data)
    image.filepath_raw=str(p); image.file_format='PNG'; image.save(); image.pack()
    meta(p,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n'
           '    enableMipMap: 1\n    sRGBTexture: 0\n  textureType: 1\n'
           '  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n'
           '    filterMode: 1\n    wrapU: 0\n    wrapV: 0\n')
    return image,p

def material(name,rgb,kind):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    nd=m.node_tree.nodes; bs=nd.get('Principled BSDF')
    metal,smooth=SURFACE_PARAMS[kind]
    bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-smooth
    tex=nd.new('ShaderNodeTexImage'); im=bpy.data.images.new(name+' • chipped surface',N,N,alpha=False)
    rng=random.Random(name)
    sewn_toy=name.startswith('ButtonEye_')
    chips=[]
    for i in range(20):
        chips.append((rng.random(),rng.random(),rng.uniform(.008,.045) if sewn_toy else rng.uniform(.016,.076),rng.uniform(.3,1.3),rng.uniform(.37,.84) if sewn_toy else rng.uniform(.55,1)))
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
    if name in ('ButtonEye_0','ButtonEye_2','ButtonEye_3'):
        glaze=name.endswith('_2')
        relief,relief_path=button_normal('Glaze' if glaze else 'Weave')
        bump=nd.new('ShaderNodeTexImage'); bump.image=relief
        normal=nd.new('ShaderNodeNormalMap')
        strength=.22 if glaze else .46
        normal.inputs['Strength'].default_value=strength
        m.node_tree.links.new(bump.outputs['Color'],normal.inputs['Color'])
        m.node_tree.links.new(normal.outputs['Normal'],bs.inputs['Normal'])
        yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _NORMALMAP')
        yaml=yaml.replace('- _BumpMap:\n        m_Texture: {fileID: 0}',
            '- _BumpMap:\n        m_Texture: {fileID: 2800000, guid: '+guid(relief_path.name)+', type: 3}')
        yaml=re.sub(r'(_BumpScale: ).*',lambda z:z.group(1)+str(strength),yaml)
    mat_path.write_text('\n'.join(line.rstrip() for line in yaml.splitlines())+'\n')
    meta(mat_path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return m
PALETTE={
'ButtonEye': [(.128,.032,.061),(.19,.132,.093),(.72,.65,.53),(.33,.041,.046)],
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

def build_button_eye():
    """A homemade velvet spider repaired with the wrong parts."""
    def curved(points, count=5):
        p=[Vector(x) for x in points]; out=[]
        for i in range(len(p)-1):
            a,b,c,d=p[max(0,i-1)],p[i],p[i+1],p[min(len(p)-1,i+2)]
            for j in range(count):
                t=j/count
                out.append(tuple(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)))
        return out+[tuple(p[-1])]
    def sweep(name, points, widths, material_id, sides=10, aspect=1, smooth=True):
        steps=3 if len(points)>3 else 2
        points=curved(points,steps)
        vertices=[]
        for i,p in enumerate(map(Vector,points)):
            tangent=(Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)])).normalized()
            a=tangent.cross(Vector((0,0,1)))
            if a.length<.05: a=tangent.cross(Vector((0,1,0)))
            a.normalize(); b=tangent.cross(a)
            k=min(i//steps,len(widths)-2); t=(i-k*steps)/steps
            r=widths[k]*(1-t)+widths[k+1]*t
            for j in range(sides):
                h=2*pi*j/sides
                vertices.append(tuple(p+r*(a*cos(h)+b*sin(h)*aspect)))
        faces=[tuple(range(sides-1,-1,-1))]
        for i in range(len(points)-1):
            for j in range(sides):
                k=(j+1)%sides
                faces.append((i*sides+j,i*sides+k,(i+1)*sides+k,(i+1)*sides+j))
        faces.append(tuple(range(len(vertices)-sides,len(vertices))))
        ob=piece(name,vertices,faces,material_id,pivot=points[0])
        for f in ob.data.polygons[1:-1]: f.use_smooth=smooth
        return ob
    def merge(primary, *details):
        bpy.ops.object.select_all(action='DESELECT')
        for o in (primary,*details): o.select_set(True)
        bpy.context.view_layer.objects.active=primary
        bpy.ops.object.join()
        return primary
    # Pattern-sewn pouch: low shoulders, tapered nose, crooked stuffed abdomen.
    n=20
    stations=[
        (-.429,-.071,.275,.030,.037),(-.398,-.080,.293,.123,.082),
        (-.315,-.113,.317,.211,.167),(-.188,-.078,.327,.231,.196),
        (-.057,-.037,.321,.194,.158),(.072,.004,.310,.143,.100),
        (.175,.024,.299,.123,.092),(.245,.039,.282,.076,.064),
        (.273,.039,.278,.021,.023)]
    verts=[]; faces=[]; mat_ids=[]
    for k,(z,x,y,w,h) in enumerate(stations):
        for i in range(n):
            t=2*pi*i/n
            q=1+.034*cos(5*t+.28*k)+.027*sin(3*t-.26*k)
            verts.append((x+w*cos(t)*q,y+h*sin(t)*q,z+.013*cos(t+.43*k)))
    for k in range(len(stations)-1):
        for i in range(n):
            j=(i+1)%n
            faces.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
            mat_ids.append(1 if 10<=i<=19 else 0)
    faces += [tuple(range(n-1,-1,-1)),tuple(range(len(verts)-n,len(verts)))]
    mat_ids += [0,1]
    stomach=piece('Body',verts,faces,0); stomach.data.materials.append(M[1])
    for f,m in zip(stomach.data.polygons,mat_ids):
        f.use_smooth=f.loop_total==4; f.material_index=m
    ridge=[(-.153,.378,-.386),(-.182,.480,-.307),(-.160,.513,-.203),(-.100,.479,-.089),(-.062,.426,.027),(-.043,.394,.112)]
    dressing=[sweep('RaisedSeam',ridge,[.006,.011,.013,.012,.010,.006],1,8)]
    for i,pt in enumerate(curved(ridge,3)[1:-1]):
        x,y,z=pt
        dressing.append(sweep('RepairStitch'+str(i),[(x-.016,y-.006,z-.015),(x-.002,y+.012,z),(x+.017,y-.003,z+.013)],
              [.004,.006,.004],2,6))
    # A bent needle is caught across the dressing, with its thread trailing.
    dressing.append(mark('BentNeedle',(-.208,.451,-.190),(-.059,.489,-.249),1,.009))
    dressing.append(sweep('NeedleThread',[(-.203,.458,-.187),(-.262,.418,-.222),(-.297,.349,-.197),
          (-.299,.272,-.232),(-.333,.208,-.259)], [.008,.008,.006,.006,.003],3,7))
    # Curved patch cut to the stuffed body, not a flat rectangle over the silhouette.
    patch_ix=((2,3),(3,3),(4,3),(4,4),(4,5),(3,5),(2,5),(2,4))
    patch_border=[Vector(verts[a*n+b])+Vector((.003,.009,.001)) for a,b in patch_ix]
    patch_mid=Vector(verts[3*n+4])+Vector((.004,.012,.001))
    patch_vs=[tuple(v) for v in patch_border]+[tuple(patch_mid)]
    patch=piece('HandSewnPatch',patch_vs,[(i,(i+1)%8,8) for i in range(8)],3)
    for f in patch.data.polygons: f.use_smooth=True
    dressing.append(patch)
    for i,a in enumerate(patch_border):
        b=patch_border[(i+1)%8]
        for j in (.28,.72):
            p=a.lerp(b,j)
            inwards=(patch_mid-p).normalized()
            stitch=[tuple(p-inwards*.012+Vector((0,.004,0))),
                    tuple(p+Vector((0,.012,0))),
                    tuple(p+inwards*.014+Vector((0,.005,0)))]
            dressing.append(sweep('PatchBasting',stitch,[.0034,.0043,.0034],2,5))
    # A couple of open loops hang off the uneven corner, like an unfinished repair.
    p=patch_border[0]
    dressing.append(sweep('PatchLooseTail',[tuple(p),tuple(p+Vector((-.006,.008,-.020))),
          tuple(p+Vector((.023,.008,-.043))),tuple(p+Vector((.040,-.017,-.052)))],
          [.005,.006,.005,.003],2,7))
    merge(dressing[0],*dressing[1:])
    legs=[
        ('LegL0', [(-.115,.328,.085),(-.32,.428,.173),(-.44,.253,.260),(-.458,.071,.357),(-.533,.033,.439)], .048),
        ('LegL1', [(-.176,.321,-.084),(-.360,.398,-.125),(-.474,.261,-.094),(-.520,.038,-.135),(-.558,.026,-.183)], .050),
        ('LegL2', [(-.183,.322,-.231),(-.314,.346,-.327),(-.402,.212,-.404),(-.390,.051,-.487),(-.415,.028,-.516)], .041),
        ('LegR0', [(.126,.316,.104),(.293,.468,.181),(.396,.262,.275),(.471,.084,.359),(.475,.024,.460)], .043),
        ('LegR1', [(.142,.332,-.060),(.343,.386,-.056),(.472,.252,-.092),(.52,.047,-.128),(.562,.028,-.177)], .052),
        ('LegR2', [(.105,.322,-.239),(.285,.357,-.309),(.379,.168,-.390),(.443,.050,-.411),(.468,.028,-.445)], .047)]
    for i,(name,pts,r) in enumerate(legs):
        limb=sweep(name,pts,[r,r*.87,r*.68,r*.55,r*.18],1 if i==4 else 0,10,.73 if i in (0,3) else .91)
        a,b,c,d,e=map(Vector,pts)
        k=(c-b).normalized()
        collar=sweep(name+'Knee',[tuple(b-k*.026),tuple(b),tuple(b+k*.029)],
                     [r*.82,r*1.03,r*.80],1 if i!=4 else 2,12)
        forward=Vector((e.x-d.x,0,e.z-d.z)).normalized()
        side_vec=Vector((-forward.z,0,forward.x))
        foot=Vector((e.x,.006,e.z))-forward*.015
        width=r*(.74 if i in (0,3) else .58)
        contour=[(-.036,-.62),(-.012,-1),(.021,-.79),(.036,-.35),
                 (.032,.51),(.014,.83),(-.021,.76),(-.034,.39)]
        floor_pts=[foot+forward*x+side_vec*width*z for x,z in contour]
        vamp=[foot+forward*x*.69+side_vec*width*z*.73+Vector((0,.038-x*.48,0)) for x,z in contour]
        outline=floor_pts+vamp
        polys=[tuple(range(7,-1,-1)),tuple(range(8,16))]
        polys.extend((j,(j+1)%8,(j+1)%8+8,j+8) for j in range(8))
        toe=piece(name+'Toe',outline,polys,2 if i in (0,3) else 1)
        toe.data.materials.append(M[1 if i in (0,3) else 0])
        for f in toe.data.polygons: f.material_index=1 if f.index==0 else 0
        if name=='LegR1':
            # Mended with flattened clockwork plates, leaving an actual gap by the knee.
            bpy.data.objects.remove(limb,do_unlink=True)
            limb=sweep(name,[tuple(a),tuple(a.lerp(b,.55)),tuple(b)],[r,r*.76,r*.78],0,10)
            side=Vector((.015,-.004,.033))
            plates=[sweep('RepairPlate',[tuple(b+sign*side*.70),tuple(c+sign*side),
                    tuple(d+sign*side*.45)], [r*.43,r*.39,r*.27],1,8,.50)
                    for sign in (-1,1)]
            for p in (b,c,d):
                plates.append(sweep('RepairRivet',[tuple(p-side*1.12),tuple(p+side*1.12)],
                    [r*.29,r*.29],2,8))
            merge(limb,collar,toe,*plates)
        else:
            merge(limb,collar,toe)
    # Button is a solid, chipped disc let into an offset padded socket.
    # Four borings are cut through the mesh. The red yarn actually enters them.
    center=Vector((.058,.452,.149))
    u=Vector((.964,.160,-.208)).normalized()
    w=Vector((.173,-.34,.924)); w=(w-w.dot(u)*u).normalized()
    normal=w.cross(u).normalized()
    def pv(x,z,h=0): return tuple(center+u*x+w*z+normal*h)
    def disk(name, rings, matid, chipped=False):
        sides=40; vs=[]; fs=[]
        for j,(r,h) in enumerate(rings):
            for i in range(sides):
                t=i*2*pi/sides
                q=1+.024*sin(3*t)+.020*cos(7*t)
                if chipped and i in (7,8,9,23,24): q-=.10 if i in (8,24) else .063
                vs.append(pv(r*q*cos(t),r*q*sin(t),h+.002*sin(t*5+j)))
        for j in range(len(rings)-1):
            for i in range(sides):
                k=(i+1)%sides; a=j*sides
                fs.append((a+i,a+k,a+sides+k,a+sides+i))
        fs.extend((tuple(range(sides-1,-1,-1)),tuple(range(len(vs)-sides,len(vs)))))
        o=piece(name,vs,fs,matid,pivot=pv(0,0))
        for f in o.data.polygons: f.use_smooth=f.loop_total==4
        return o
    ring_n=40
    folds=((.095,-.131),(.154,-.109),(.218,-.079),(.242,-.047),
           (.245,-.019),(.224,.018),(.208,.007),(.167,-.036))
    rim=[]
    for j,(radius,height) in enumerate(folds):
        for k in range(ring_n):
            t=2*pi*k/ring_n
            pucker=sin(9*t+.40)*sin(3*t-.57)
            r=radius+(0.005 if j<2 else .011)*pucker
            h=height+(.006 if j<2 else .011)*cos(t*6-.7)*sin(t*3)
            rim.append(pv(r*cos(t),r*sin(t),h))
    faces=[tuple(range(ring_n-1,-1,-1))]
    for j in range(len(folds)-1):
        for k in range(ring_n):
            a=j*ring_n; b=(k+1)%ring_n
            faces.append((a+k,a+b,a+b+ring_n,a+k+ring_n))
    faces.append(tuple(range(len(rim)-ring_n,len(rim))))
    seat=piece('EyeSocket',rim,faces,3,pivot=pv(0,0))
    for f in seat.data.polygons: f.use_smooth=f.loop_total==4
    bites=[]
    for i in range(13):
        t=2*pi*i/13+.10*cos(i*1.16)
        # Back-side stitching is under the forward edge and wraps over the crease.
        if sin(t)>.74: continue
        coords=[pv(r*cos(t+d),r*sin(t+d),h) for r,h,d in
                ((.228,-.055,-.042),(.251,-.021,0),(.235,.005,.036))]
        bites.append(sweep('SeatTack',coords,[.004,.005,.0033],2,5))
    merge(seat,*bites)
    eye=disk('Eye',[(.179,-.015),(.210,-.012),(.233,.006),(.234,.030),(.211,.048),(.176,.042),(.135,.025),(.032,.024)],2,True)
    # Outward winding is necessary before taking boolean differences.
    bpy.ops.object.select_all(action='DESELECT')
    eye.select_set(True); bpy.context.view_layer.objects.active=eye
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    for x,z in ((-.061,-.062),(.060,-.061),(-.06,.062),(.060,.063)):
        # Cylinder orientation follows the button normal in Blender coordinates.
        axis=v(*normal)
        bpy.ops.mesh.primitive_cylinder_add(vertices=18,radius=.037,depth=.24,location=v(*pv(x,z,.001)))
        cutter=bpy.context.object
        cutter.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
        bpy.context.view_layer.objects.active=eye
        bpy.ops.object.select_all(action='DESELECT'); eye.select_set(True)
        mod=eye.modifiers.new('Thread boring','BOOLEAN'); mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cutter
        bpy.ops.object.modifier_apply(modifier=mod.name)
        bpy.data.objects.remove(cutter,do_unlink=True)
    trim=[]
    for i,(x,z) in enumerate(((-.061,-.062),(.060,-.061),(-.06,.062),(.060,.063))):
        # Soft dark hole lining beneath, not a dot on the top surface.
        trim.append(sweep('EyeHole'+str(i),[pv(x,z,-.040),pv(x,z,-.029)], [.033,.033],1,12))
    thread=sweep('EyeThread',[pv(-.061,-.062,.008),pv(-.052,-.052,.058),pv(-.005,-.009,.070),
          pv(.038,.041,.067),pv(.059,.061,.009)],[.011,.016,.018,.016,.010],3,10)
    trim.append(sweep('EyeThreadReturn',[pv(.060,-.061,.012),pv(.05,-.049,.057),pv(.004,-.009,.064),
          pv(-.041,.039,.064),pv(-.059,.061,.010)],[.010,.012,.013,.014,.009],3,10))
    for i,(x,z) in enumerate(((.160,.135),(-.190,.062),(-.040,-.206))):
        trim.append(sweep('EyeGlazeCrack'+str(i),[pv(x,z,.052),pv(x*.91,z*.93+.005,.051),pv(x*.81,z*.90-.004,.048)],
              [.0025,.0029,.0013],1,6))
    # Tiny bridge staples interrupt the crack in the old button rim.
    for y in (.129,.151):
        trim.append(sweep('EyeStaple',[pv(-.186,y,.035),pv(-.177,y,.057),
                   pv(-.154,y-.006,.060),pv(-.142,y-.006,.035)],[.005,.006,.006,.005],1,7))
    merge(thread,*trim)


def build(id):
    if id=='ButtonEye':
        build_button_eye()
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

only=os.environ.get('FP_MINOR_ONLY')
if only and only not in PALETTE:
    raise ValueError(f'Unknown minor: {only}')
if only in ('JackSpring','SeamDoll','TinSkate','Viewfinder'):
    raise ValueError(f'{only} uses its dedicated import script and supplied source model')
for id,rgb in PALETTE.items():
    if id in ('JackSpring','SeamDoll','TinSkate','Viewfinder'): continue
    if only and id!=only: continue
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
