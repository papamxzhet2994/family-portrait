"""Blender 5.2. Локальные координаты декора совпадают с Unity. Ось Y направлена вверх."""
import bpy
import bmesh
from math import sin, cos, pi, radians, atan2, exp
from mathutils import Vector, Matrix
from pathlib import Path
import struct
import re

source = Path(__file__).resolve().parent
game = source.parents[2]/'Assets/_Game'
sets = game/'Floors/ChildhoodII/Tableaux'
art = game/'Art/Environment/ChildhoodII/EverydayDetails'
def reset():
    global material
    groups.clear()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    material = bpy.data.materials.new('FP_Everyday')
    material.use_nodes = True
    nodes = material.node_tree.nodes
    sampler = nodes.new('ShaderNodeTexImage')
    sampler.image = bpy.data.images.load(str(art/'Everyday_Albedo.png'))
    material.node_tree.links.new(sampler.outputs[0],nodes['Principled BSDF'].inputs['Base Color'])

wood, pale, paint, steel, brass, iron, red, ivory, cotton, paper, house, family, tree, letter, tag, slate = range(16)
timber, metal, rust = 'Washed ash veneer', 'Cold cast iron', 'Rust under paint'
enamel, pages, prints = 'Chipped enamel', 'School paper and chalk', 'Silver nitrate contact sheet'
groups = {}
offset = Matrix.Identity(4)
identity = Matrix.Identity(4)

def begin(name, column, row):
    global collection, group
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    group = groups[name] = {}
    collection.instance_offset = (3*column, 2*row, 0)
    collection['layout'] = (3*column, 2*row, 0)

def pose(x=0, y=0, z=0, yaw=0, tilt=0, lean=0):
    return (Matrix.Translation((x,y,z)) @ Matrix.Rotation(radians(yaw),4,'Y')
            @ Matrix.Rotation(radians(tilt),4,'Z') @ Matrix.Rotation(radians(lean),4,'X'))

def emit(label, tile, vertices, faces, bevel=0, smooth=False, uv=None, closed=True, matrix=identity):
    data = bpy.data.meshes.new(label)
    data.from_pydata(vertices,[],faces)
    data.update()
    if closed:
        bm = bmesh.new()
        bm.from_mesh(data)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        if bevel:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2,
                            affect='EDGES', clamp_overlap=True, profile=.5)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts)>4])
        bm.to_mesh(data)
        bm.free()
        data.update()
    coords = [v.co.copy() for v in data.vertices]
    tex = data.uv_layers.new(name='Atlas')
    lo = [min(v[j] for v in coords) for j in range(3)]
    sz = [max(v[j] for v in coords)-lo[j] for j in range(3)]
    for face in data.polygons:
        if smooth and len(face.vertices) == 4:
            face.use_smooth = True
        axis = max(range(3),key=lambda j:abs(face.normal[j]))
        a,b = sorted((j for j in range(3) if j!=axis),key=lambda j:-sz[j])
        for li in face.loop_indices:
            i = data.loops[li].vertex_index
            if uv is not None:
                u,v = uv[i]
            else:
                u,v = [(coords[i][j]-lo[j])/max(sz[j],1e-7) for j in (a,b)]
            tex.data[li].uv = ((tile%4+.06+.88*u)/4,(3-tile//4+.06+.88*v)/4)
    data.transform(Matrix.Rotation(pi/2,4,'X') @ offset @ matrix)
    data.update()
    data.materials.append(material)
    obj = bpy.data.objects.new(label,data)
    collection.objects.link(obj)
    obj.location = collection['layout']
    group.setdefault(slot, []).append(data)

def box(label,tile,center,dims,b=.006,yaw=0,tilt=0,lean=0):
    dx,dy,dz = (a/2 for a in dims)
    verts = [(x,y,z) for z in (-dz,dz) for y in (-dy,dy) for x in (-dx,dx)]
    emit(label,tile,verts,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],
         min(b,dx*.65,dy*.65,dz*.65),matrix=pose(*center,yaw,tilt,lean))

def tube(label,tile,points,r,n=10,loop=False):
    points = list(map(Vector, points))
    verts,faces = [],[]
    a = None
    count = len(points)
    for i,p in enumerate(points):
        direction = (points[(i+1)%count if loop else min(i+1,count-1)] -
                     points[i-1 if loop else max(0,i-1)]).normalized()
        if a is None:
            a = Vector((0,0,1)) if abs(direction.z)<.94 else Vector((1,0,0))
        a = (a-direction*direction.dot(a)).normalized()
        b = direction.cross(a)
        radius = r[i] if isinstance(r,list) else r
        for j in range(n):
            angle = 2*pi*j/n
            verts.append(p + radius*(a*cos(angle)+b*sin(angle)))
            if i or loop:
                k,m = ((i-1)%count)*n,i*n
                faces.append((k+j,k+(j+1)%n,m+(j+1)%n,m+j))
    if not loop:
        faces.extend([tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))])
    emit(label,tile,verts,faces,smooth=True)

def rod(tile,p,q,r,n=12,label='Fastener'):
    tube(label,tile,[p,q],r,n)

def ring(tile,x,y,z,r,width,n=18,label='Ring'):
    tube(label,tile,[(x+r*cos(2*pi*i/n),y+r*sin(2*pi*i/n),z) for i in range(n)],width,7,True)

def sheet(label,tile,point,w=10,h=9,back=False):
    uv = [(i/w,j/h) for j in range(h+1) for i in range(w+1)]
    verts = [point(u,v) for u,v in uv]
    faces = [(a,a+w+1,a+w+2,a+1) for j in range(h) for i in range(w) for a in [j*(w+1)+i]]
    emit(label,tile,verts,faces,smooth=True,uv=uv,closed=False)
    if back:
        emit(label+' backing',paper,verts,[tuple(reversed(f)) for f in faces],smooth=True,uv=uv,closed=False)

def feet(tile,x,z,length,top):
    box('Foot',tile,(x,.03,z),(.125,.06,length),.016)
    box('Upright',tile,(x,(top+.05)/2,z),(.073,top-.05,.075),.012)
    box('Foot collar',brass,(x,.096,z),(.086,.048,.087))

def build_everyday():
    global slot, offset
    reset()
    begin('Rail and keys',0,0)
    slot = timber
    for s in [-1,1]:
        feet(wood,s*.811,.058,.347,.91)
    for z in [-.037,.055,.147]:
        box('Slatted shelf',wood,(0,.148,z),(1.60,.052,.084),.009)
    box('Moulded head rail',wood,(0,.875,.054),(1.69,.13,.076),.014)
    box('Rebated cap',pale,(0,.957,.054),(1.775,.047,.142),.013)
    slot = metal
    tube('Bent steel rail',steel,[(-.846,.49,.06),(-.891,.78,.06),(-.883,.921,.06),(-.835,.977,.06),
          (-.73,.986,.06),(.735,.986,.06),(.84,.966,.06),(.881,.91,.06),(.885,.69,.06)],.025)
    for s in [-1,1]:
        rod(brass,(s*.81,.877,-.007),(s*.81,.877,.02),.025)
        tube('Gusset',iron,[(s*.8,.37,.11),(s*.72,.22,.11),(s*.59,.16,.11)],.014)
    for i,x in enumerate([-.63,-.315,0,.315,.63]):
        slot = rust
        tube('Brass hook',brass,[(x,.873,.035),(x,.869,-.05),(x,.83,-.081),(x,.794,-.087),
             (x,.784,-.107),(x,.801,-.134),(x,.834,-.135)],.012)
        rod(brass,(x,.87,.02),(x,.87,-.009),.032)
        ring(steel,x,.726,-.103,.064,.009)
        slot = metal
        offset = pose(x+.01,.683,-.092,0,[-9,7,-4,12,5][i])
        tone = brass if i%2==0 else steel
        ring(tone,0,-.041,0,.048,.015)
        length = [.295,.217,.271,.313,.253][i]
        rod(tone,(0,-.083,0),(0,-length,0),.017,10,'Key stem')
        for j in range(3):
            box('Key ward',tone,(.022,-length+.018+j*.025,0),(.049+.019*((j+i)%2),.019,.025),.003)
        slot = pages
        offset = pose(x-.046,.682,-.122,0,-22+i*3)
        sheet('Numberless claim tag',tag,lambda u,v:((u-.5)*.117,-.184*(1-v),-.011*(1-v)**2),4,5,True)
        ring(brass,0,-.021,-.004,.012,.004,10,'Eyelet')
        tube('Linen thread',ivory,[(0,-.021,-.006),(0,.009,-.007),(.006,.011,.019),(.006,-.022,.019),(0,-.021,-.005)],.004,6)
        offset = identity

    begin('School wall pieces',1,0)
    slot = timber
    for s in [-1,1]:
        feet(wood,s*.84,.017,.302,1.45)
    offset = pose(0,.29,-.027,0,0,4)
    box('Chalkboard',slate,(0,.575,.012),(1.75,1.145,.058),.018)
    for x in [-.89,.89]:
        box('Worn stile',wood,(x,.575,-.008),(.076,1.16,.093),.012)
    for y in [0,1.151]:
        box('Ogee rail',wood,(0,y,-.008),(1.87,.079,.096),.015)
        box('Inner bead',pale,(0,y+(.055 if y==0 else -.055),-.034),(1.728,.022,.035))
    slot = enamel
    box('Enamel chalk tray',paint,(0,.054,-.154),(1.73,.04,.26),.013)
    box('Tray rolled lip',ivory,(0,.09,-.266),(1.73,.05,.033),.009)
    for i in range(3):
        rod([ivory,red,ivory][i],(-.62+i*.17,.09,-.16),(-.525+i*.17,.09,-.185),.016)
    box('Felt eraser',iron,(.51,.103,-.169),(.23,.059,.11),.014,13)
    box('Eraser handle',pale,(.51,.145,-.169),(.22,.031,.105),.008,13)
    board = offset
    for i,(x,y,a,w,h,tile) in enumerate([(-.574,.90,-8,.38,.55,house),(-.15,1.015,6,.37,.47,tree),
                                        (.255,.95,-6,.36,.53,family),(.627,.84,8,.28,.40,letter),
                                        (-.192,.491,-10,.25,.286,letter),(.182,.386,11,.262,.241,tree)]):
        slot = prints if i in (0,2) else pages
        offset = board @ pose(x,y,-.032-i*.001,0,a)
        def pinned(u,v):
            tip = (1-v)**3
            return ((u-.5)*w,-h*(1-v),-.013*(u-.5)**2-tip*(.046+.041*sin(u*4+i)))
        sheet('Drawing on curled paper',tile,pinned,10,10,True)
        slot = metal
        rod(brass,(0,-.032,.024),(0,-.032,-.018),.009)
        rod(red if i%2 else ivory,(0,-.032,-.01),(0,-.032,-.036),.024)
    offset = identity


    begin('Spool railway',2,0)
    def track(t, side):
        z = .327-.35*t*t+.029*sin(4*t)
        a = atan2(-.70*t+.116*cos(4*t),1)
        return (t-sin(a)*side,z+cos(a)*side,-a*180/pi)

    for i in range(10):
        t = -.93+i*.206
        x,z,a = track(t,0)
        offset = pose(x,0,z,a)
        slot = timber
        box('Beech sleeper',pale if i%3 else wood,(0,.028,0),(.126,.056,.417),.012)
        for s in [-1,1]:
            slot = metal
            box('Tie plate',iron,(0,.061,s*.121),(.087,.012,.09),.004)
            rod(brass,(0,.063,s*.155),(0,.079,s*.155),.011,7)
    offset = identity
    slot = metal
    for side in [-.12,.12]:
        for start,end in ([(-.98,.986)] if side<0 else [(-.98,.253),(.331,.986)]):
            path = [track(start+(end-start)*i/28,side) for i in range(29)]
            tube('Curved rail',steel,[(x,.086,z) for x,z,_ in path],.021,9)
    slot = rust
    for i,t in enumerate([-.72,-.316,.088,.7]):
        x,z,a = track(t,0)
        offset = pose(x,0,z,a)
        tube('Turned spool',pale,[(0,y,0) for y in (.057,.061,.076,.08,.157,.162,.178,.182)],
             [.069,.08,.08,.037,.037,.08,.08,.069],16)
        rod([red,paint,red,ivory][i],(0,.081,0),(0,.16,0),.062,16,'Thread')
        rod(iron,(0,.182,0),(0,.186,0),.025,12,'Spindle socket')
    offset = identity

    begin('Loose cabinet fronts',0,1)
    for i,(x,z,a) in enumerate([(-.858,.015,-10),(-.342,.04,4),(.161,.041,-4),(.683,-.035,9)]):
        offset = pose(x,0,z,a)
        slot = enamel if i%2==0 else timber
        base = [paint,wood,ivory,wood][i]
        h = [.665,.777,.826,.708][i]
        box('Recessed panel',base,(0,.028,0),(.357,.052,h-.098),.014)
        for s in [-1,1]:
            box('Stile',base,(s*.175,.035,0),(.064,.07,h),.009)
            box('Cross rail',base,(0,.035,s*(h/2-.032)),(.288,.07,.064),.008)
            box('Raised moulding',pale if i%2 else base,(s*.133,.059,0),(.018,.021,h-.129))
            box('Panel bead',base,(0,.059,s*(h/2-.074)),(.25,.022,.022))
        slot = metal
        for s in [-1,1]:
            rod(iron,(s*.101,.05,-.062),(s*.101,.073,-.062),.033)
            rod(brass,(s*.101,.072,-.062),(s*.101,.108,-.062),.016)
            if i!=2:
                box('Hinge',steel,(-.174,.075,s*h*.281),(.056,.013,.081))
                rod(brass,(-.209,.073,s*h*.281-.048),(-.209,.073,s*h*.281+.048),.011)
        tube('Arched pull',brass if i%2==0 else steel,[(-.101,.102,-.062),(-.095,.138,-.062),
             (-.076,.148,-.062),(0,.154,-.062),(.076,.148,-.062),(.095,.138,-.062),(.101,.102,-.062)],.017)
    offset = identity

    begin('Open plumbing',1,1)
    for i,x in enumerate([-.823,-.352,.126]):
        slot = rust if i==1 else metal
        tone = brass if i==1 else steel
        h = [1.328,1.396,1.20][i]
        path = [(x,0,.082),(x,.66,.082),(x+.012,.73,.082),(x+.044,.782,.082),
                (x+.26,.917,.082),(x+.286,.963,.082),(x+.295,1.012,.082),
                (x+.295,h-.12,.082),(x+.295,h-.067,.062),(x+.295,h-.034,.019),
                (x+.295,h-.027,-.121)]
        tube('Cold riser',tone,path,.053,16)
        rod(iron,(x,0,.082),(x,.051,.082),.107,16,'Floor flange')
        rod(tone,(x,.051,.082),(x,.097,.082),.077,16,'Collar')
        for y in [.174,.582]:
            rod(iron,(x,y-.006,.082),(x,y+.069,.082),.064)
            rod(brass,(x,y+.006,.082),(x,y+.058,.082),.079,8,'Compression nut')
        rod(tone,(x+.295,h-.027,-.103),(x+.295,h-.027,-.143),.073,16)
        rod(iron,(x+.295,h-.027,-.142),(x+.295,h-.027,-.146),.044,16,'Dark socket')
        slot = enamel
        rod(paint,(x,.24,.082),(x,.576,.082),.054,16,'Enamel sleeve')
        if i!=2:
            rod(brass,(x,.422,.096),(x,.422,-.086),.041)
            rod(steel,(x,.422,-.068),(x,.422,-.16),.024)
            ring(red if i==1 else ivory,x,.422,-.143,.127,.016,24,'Stopcock')
            for k in range(3):
                a=2*pi*k/3
                rod(iron,(x,.422,-.144),(x+.127*sin(a),.422+.127*cos(a),-.144),.012)
            rod(brass,(x,.422,-.156),(x,.422,-.177),.033,6)
    slot = metal
    tube('Waste pipe',steel,[(-1.102,.0985,-.18),(-.17,.0985,-.18),(-.097,.0985,-.19),(-.036,.0985,-.218),
         (.245,.0985,-.396),(.318,.0985,-.418),(.367,.0985,-.419),(.888,.0985,-.419)],.081,18)
    for x,z in [(-1.105,-.18),(-.185,-.18),(.424,-.419),(.884,-.419)]:
        rod(iron,(x-.043,.0985,z),(x+.043,.0985,z),.098,16,'Cast iron coupling')
        rod(brass,(x-.027,.0985,z),(x-.012,.0985,z),.0985,16)
        rod(steel,(x+.008,.0985,z),(x+.02,.0985,z),.0985,16)
    for x,z in [(-1.15,-.18),(.929,-.419)]:
        rod(iron,(x-.004,.0985,z),(x+.004,.0985,z),.068,16)

    begin('Folded floorcloth',2,1)
    slot = 'Threadbare green fabric'
    def fold(u,v):
        # Tuck the near corner diagonally back over the cloth and follow the warp of its edge.
        t = 1.34*v-.17-.215*u
        z = abs(t) - .53 + .052*sin(6*u+2*v) + .019*sin(14*u-3*v)
        x = (u-.5)*1.49 + .045*sin(8*v+3*u)+.033*sin(6*u-2*v)+.08*v*u
        crease = .054*exp(-((u-.42-.11*v)/.059)**2) + .035*exp(-((u-.77+.16*v)/.052)**2)
        y = .007+(.009+.009*cos(32*u+v*5))*(.5+.5*sin(21*v+u)) + crease*(.84+.16*cos(7*v))
        if t<0:
            y = .076 + .009*sin(25*u+3*v)+.012*sin(6*u) + crease*.64
            x -= .153*t
        return (x,y,z)
    sheet('Rumpled weave',cotton,fold,36,28)
    # The return flips orientation. Sew a matching underside to the entire weave.
    sheet('Cotton reverse',cotton,lambda u,v:fold(1-u,v),36,28)
    for edge in [lambda t:fold(t,0),lambda t:fold(t,1),lambda t:fold(0,t),lambda t:fold(1,t)]:
        tube('Corded edge',cotton,[edge(i/36) for i in range(37)],.0035,6)
    for i in range(25):
        x,y,z=fold(.03+.94*i/24,0)
        tube('Worn fringe',ivory,[(x,y,z),(x+.007,y-.009,z+.024),(x+.012*sin(i*7),y-.049,z+.035+i%4*.009)],.0035,5)

    begin('Letter remnants',0,2)
    for i,(x,z,angle,w,h,tile) in enumerate([
            (-.662,.015,-41,.285,.37,letter),(-.26,.18,29,.28,.361,paper),
            (.107,.032,-8,.291,.405,letter),(.543,.158,22,.31,.349,house),
            (-.339,-.21,17,.213,.199,tag),(.508,-.236,-16,.356,.206,tag)]):
        slot = prints if i in (0,3,4) else pages
        offset = pose(x,0,z,angle)
        def note(u,v):
            lift = .051*u**5*v**3+.018*(1-u)**7*(1-v)
            return ((u-.5)*w,.003+lift+.009*abs(u-.5)*2,(v-.5)*h)
        sheet('Creased page',tile,note,10,9,True)
        if i==5:
            def flap(u,v):
                return ((u-.5)*w*(.04+v*.93),.024+.049*u**5*v**5,(v-.5)*h*.87)
            sheet('Envelope flap',paper,flap,10,5,True)
            rod(red,(0,.022,-.079),(0,.033,-.079),.031,14,'Seal')
    offset = identity

    begin('Torn insulation',1,2)
    for i,(x,z,a,w,h) in enumerate([(-.563,-.004,17,.213,.274),(-.367,.347,-30,.244,.348),
                                   (-.097,.063,6,.189,.418),(.192,.298,21,.224,.506),
                                   (.47,.022,-34,.255,.308),(.487,.435,13,.137,.15)]):
        offset = pose(x,0,z,a)
        slot = timber if i%2==0 else enamel
        # Ragged split edges, veneer lifting off the exposed fibres.
        def chip(u,v):
            return ((u-.5)*w,.002+.031*(u**4+.2*v)+.008*sin(v*pi),
                    (v-.5)*h+(.016*sin(38*u+i)+.022*sin(21*u))*v**5)
        sheet('Peeling wall fragment',[wood,ivory,pale,paint,wood,paint][i],chip,16,6,True)
        for j in range(4):
            u=(j+1)*.19
            t = Vector(chip(u,1))
            tube('Splinter',pale,[t,t+Vector((.006,.005,.046+.019*sin(i+j)))],
                 [.006,.001],6)
    offset = identity


    begin('Signal bundle',2,2)
    slot = enamel
    offset = pose(-.434,0,.088,12)
    box('Porcelain terminal base',ivory,(0,.032,0),(.38,.063,.272),.024)
    box('Dark gasket',iron,(0,.068,0),(.367,.011,.259),.005)
    box('Faded porcelain lid',paint,(0,.084,0),(.359,.031,.256),.014)
    box('Embossed inset',ivory,(0,.1,0),(.179,.007,.121),.005)
    slot = metal
    for s in [-1,1]:
        for j in [-1,1]:
            rod(brass,(s*.133,.0985,j*.08),(s*.133,.105,j*.08),.018,10)
            box('Screw slot',iron,(s*.133,.105,j*.08),(.024,.002,.006),.001,28*s)
        for z in [-.058,.058]:
            rod(iron,(s*.17,.037,z),(s*.23,.037,z),.029,12,'Grommet')
    offset = identity
    slot = 'Tarnished black'
    for i in [-1,1]:
        path = []
        for j in range(36):
            t = j/35
            x = -.631-.66*t
            z = .127 + i*(.058+.044*t) - .42*t*t + .054*sin(t*2*pi)
            path.append((x,.018+.019*exp(-10*t),z))
        tube('Old antenna lead',iron if i>0 else red,path,.016,9)
        x,y,z = path[-1]
        rod(brass,(x,y,z),(x-.039,y,z-.041),.008,8,'Cut wire')
    for i in [-1,1]:
        path = []
        for j in range(58):
            t = j/57
            x = -.224+1.414*t
            z = .046+i*(.058+.018*sin(4*t))+.488*t-.405*sin(t*pi)+.052*sin(t*4*pi)
            path.append((x,.02+.017*exp(-13*t),z))
        tube('Paired lead',iron,path,.018,10)
        x,y,z = path[-1]
        rod(iron,(x-.026,y+.003,z-.044),(x+.014,y+.003,z+.018),.023)
        rod(brass,(x,y,z),(x+.056,y,z+.082),.012,8,'Pin')
    # A tied coil with a loose end under the table.
    for j in range(2):
        tube('Coil',iron,[(.393+(.309+j*.042)*cos(a),.018+.016*j,
                            .257+(.176+j*.036)*sin(a)+.11*cos(a)) for a in [2*pi*k/42 for k in range(42)]],
             .016,9,True)
    for x,z in [(.061,.144),(.723,.365)]:
        box('Cloth tape',ivory,(x,.033,z),(.089,.066,.059),.011,18)
    # Match the decorative source originally measured by the hazard fitter to submillimetre precision.
    points = [v.co for meshes in group.values() for mesh in meshes for v in mesh.vertices]
    lower = Vector([min(p[j] for p in points) for j in range(3)])
    upper = Vector([max(p[j] for p in points) for j in range(3)])
    target = Vector((-1.32399181,-.63325270,.00088160))
    for mesh_list in group.values():
        for mesh in mesh_list:
            for v in mesh.vertices:
                v.co = target + Vector([(v.co[j]-lower[j])*length/(upper[j]-lower[j])
                                        for j,length in enumerate((2.6155376,1.04129672,.10593639))])
            mesh.update()


def native(path, vertices, triangles, template):
    assert 0 < len(vertices) < 65536 and len(triangles)%3==0
    data = template.read_text(encoding='utf-8-sig')
    lo = [min(v[i] for v in vertices) for i in range(3)]
    hi = [max(v[i] for v in vertices) for i in range(3)]
    raw = b''.join(struct.pack('<%df'%len(v),*v) for v in vertices)
    def xyz(a):
        return '{x: %.9g, y: %.9g, z: %.9g}'%tuple(a)
    for k,value in [('m_Name',path.stem),('vertexCount',len(vertices)),('m_VertexCount',len(vertices)),
                    ('m_Center',xyz((a+b)/2 for a,b in zip(lo,hi))),
                    ('m_Extent',xyz((b-a)/2 for a,b in zip(lo,hi))),
                    ('indexCount',len(triangles)),('m_DataSize',len(raw)),
                    ('_typelessdata',raw.hex()),('m_IndexBuffer',struct.pack('<%dH'%len(triangles),*triangles).hex())]:
        data,n = re.subn('(?m)^( *'+k+':).*$',lambda m:m[1]+' '+str(value),data)
        assert n==2 if k in ('m_Center','m_Extent') else n==1, k
    data = '\n'.join(line.rstrip() for line in data.split('\n'))
    if path.exists() and path.read_text(encoding='utf8') == data:
        return
    path.write_text(data,encoding='utf8')
    print(path.stem, len(triangles)//3, 'triangles')

def unity(v):
    return (v.x,v.z,-v.y)

def export(path,meshes):
    assert path.parent.is_dir(),path
    vertices,unique,triangles = [],{},[]
    for data in meshes:
        data.calc_tangents()
        for tri in data.loop_triangles:
            if tri.area < 1e-10:
                continue
            for k in tri.loops:
                loop = data.loops[k]
                p = data.vertices[loop.vertex_index].co
                n = data.corner_normals[k].vector
                t = loop.tangent
                if t.length<.9 or abs(n.dot(t))>.001:
                    t = n.orthogonal().normalized()
                vertex = (*unity(p),*unity(n),*unity(t),loop.bitangent_sign,*data.uv_layers.active.data[k].uv)
                if vertex not in unique:
                    unique[vertex] = len(vertices)
                    vertices.append(vertex)
                triangles.append(unique[vertex])
    for i in range(0,len(triangles),3):
        triangle = [vertices[j] for j in triangles[i:i+3]]
        a,b,c = (Vector(v[:3]) for v in triangle)
        normal = (b-a).cross(c-a)
        shading = sum((Vector(v[3:6]) for v in triangle),Vector())
        assert normal.length > 1e-10 and normal.dot(shading) > 0, (path, i//3)
    native(path,vertices,triangles,sets/'DryingNegativesArt/AshFrame.asset')

if __name__ == '__main__':
    build_everyday()
    for name,parts in groups.items():
        for part,meshes in parts.items():
            export(sets/(name+'-'+part+'.asset'),meshes)

    # The floor shader multiplies the actual room colour. No opaque wood patch over tiles.
    def tide(path,spots):
        vertices,triangles = [],[]
        for x,z,w,h,ang in spots:
            first=len(vertices)
            steps=64 if w>1 else 18
            for j,(scale,alpha) in enumerate([(0,.13),(.55,.17),(.73,.22),(.81,.37),(.86,.21),(1,0)]):
                for i in range(steps if j else 1):
                    a = i*2*pi/steps
                    r = scale*(1+.085*sin(7*a+ang)+.047*cos(15*a)+.02*sin(29*a))
                    dx = w*r*cos(a)
                    dz = h*r*sin(a)+.11*dx
                    p = (x+dx*cos(ang)-dz*sin(ang),.003,z+dz*cos(ang)+dx*sin(ang))
                    vertices.append((*p,0,1,0,1,0,0,-1,.18,.28,.26,alpha*(.89+.11*cos(5*a)),.5+.4*p[0],.5+p[2]))
                    if not j:
                        continue
                    b = first+1+(j-1)*steps+i
                    c = first+1+(j-1)*steps+(i+1)%steps
                    if j==1:
                        triangles.extend((first,c,b))
                    else:
                        triangles.extend((b-steps,c,b,b-steps,c-steps,c))
        native(art/(path+'.asset'),vertices,triangles,art.parent/'WornDetails/ParquetSplit0.asset')

    tide('DampEdge',[(.012,-.025,1.103,.29,.12)])
    tide('DampDrops',[(-.78,.178,.174,.075,-.17),(-.49,.199,.063,.042,0),(.72,-.16,.23,.087,.2),
                       (.932,-.102,.089,.055,0),(.499,-.27,.065,.028,0),(-1.082,.031,.067,.041,0)])
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(source/'EverydayDetails.blend'),compress=True)
