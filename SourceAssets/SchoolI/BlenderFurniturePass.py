"""Original game-ready School I furniture. Blender headless, baked with unchanged bounds.

blender -b --python SourceAssets/SchoolI/BlenderFurniturePass.py -- /tmp/school-previews
Writes editable Blender scene and deterministic compressed face source for SchoolILibrary.
"""
import bpy, math, mathutils, pathlib, re, struct, gzip, json, sys, os
from mathutils import Vector
from math import sin,cos,pi
P=pathlib.Path(__file__).resolve().parents[2]
ROOT=P/'Assets/_Game/Floors/SchoolI'
PRE=pathlib.Path(sys.argv[sys.argv.index('--')+1]);PRE.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
materials={};objects=[]
def material(n):
    if n in materials:return materials[n]
    text=(ROOT/'Materials'/f'{n}.mat').read_text()
    tint=tuple(float(i) for i in re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+),',text).groups())
    mat=bpy.data.materials.new(n);mat.use_nodes=True
    nd=mat.node_tree.nodes;p=nd.get('Principled BSDF');p.inputs['Base Color'].default_value=(*tint,1)
    p.inputs['Roughness'].default_value=.86
    img=ROOT/'Materials'/f'{n}.png'
    if img.exists():
        node=nd.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(img));node.image.pack()
        mat.node_tree.links.new(node.outputs['Color'],p.inputs['Base Color'])
    materials[n]=mat;return mat
def done(o,n,mat):
    o.name=n;o.data.materials.append(material(mat));o['mat']=mat
    objects.append(o);return o
def box(n,loc,dim,mat,bevel=.004,tilt=None):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        m=o.modifiers.new('Worn rounded joinery','BEVEL');m.width=min(bevel,min(dim)*.28);m.segments=1
        bpy.ops.object.modifier_apply(modifier=m.name)
        m=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
    if tilt:o.rotation_euler=tilt
    return done(o,n,mat)
def cyl(n,loc,r,depth,mat,axis=(0,0,1),verts=10):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc);o=bpy.context.object
    o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
    for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
    return done(o,n,mat)
def tube(n,pts,r,mat,sides=8):
    # Continuous bent pipe with correctly formed elbow, unlike intersecting rods.
    verts=[];faces=[]
    axes=[(Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(0,i-1)])).normalized() for i in range(len(pts))]
    base=min((Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))),key=lambda ref:max(abs(axis.dot(ref)) for axis in axes))
    for i,co in enumerate(pts):
        point=Vector(co);axis=axes[i]
        u=axis.cross(base);u.normalize();v=axis.cross(u)
        for j in range(sides):
            a=2*pi*j/sides;verts.append(point+r*(u*cos(a)+v*sin(a)))
    for i in range(len(pts)-1):
        for j in range(sides):
            a=i*sides+j;b=i*sides+(j+1)%sides;faces.append((a,b,b+sides,a+sides))
    faces.extend([tuple(reversed(range(sides))),tuple(range((len(pts)-1)*sides,len(pts)*sides))])
    data=bpy.data.meshes.new(n);data.from_pydata(verts,[],faces);data.update()
    o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    for p in data.polygons:p.use_smooth=len(p.vertices)==4
    return done(o,n,mat)
def curved_panel(n,xx,yy,zz,w,d,thick,mat,vertical=False):
    # Pressed plywood seat/back with bent profile and true thickness.
    ncuts=7;v=[];f=[]
    for layer in (-1,1):
      for i in range(ncuts+1):
        x=-w/2+w*i/ncuts
        for j in range(ncuts+1):
          t=j/ncuts
          dy=-d/2+d*t
          shape=.021*(x/(w*.5))**2+.010*cos(t*pi)
          if vertical:v.append((xx+x,yy+shape+layer*thick/2,zz+dy))
          else:v.append((xx+x,yy+dy,zz+shape+layer*thick/2))
    n0=(ncuts+1)**2
    for i in range(ncuts):
      for j in range(ncuts):
        k=i*(ncuts+1)+j;a=(k,k+ncuts+1,k+ncuts+2,k+1)
        if vertical:f.extend([a,tuple(n0+q for q in reversed(a))])
        else:f.extend([tuple(reversed(a)),tuple(n0+q for q in a)])
    rim=[*range(0,n0,ncuts+1),*range(n0-ncuts,n0),*range(n0-ncuts-2,0,-ncuts-1),*range(ncuts,0,-1)]
    # Explicit rim orientation from corresponding surface winding.
    for i,a in enumerate(rim):
      b=rim[(i+1)%len(rim)]
      if a==b:continue
      face=(a,b,b+n0,a+n0)
      f.append(tuple(reversed(face)) if not vertical else face)
    data=bpy.data.meshes.new(n);data.from_pydata(v,[],f);data.update()
    o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    # Recalculate coherent outward normals on closed mesh using bmesh.
    import bmesh
    bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(data);bm.free()
    for p in data.polygons:p.use_smooth=p.index<2*ncuts*ncuts
    return done(o,n,mat)
def desk(double=False):
    w,d,h=(1.22,.57,.76) if double else (.66,.53,.752)
    frame='mint' if double else 'blue'
    box('Thick rounded plywood writing surface',(0,0,h-.021),(w,d,.042),'varnish',.009,tilt=(0,.004,0))
    box('Dark exposed laminated edge',(0,0,h-.044),(w-.015,d-.012,.010),'ink',.002)
    # Round tubular U frames, rubber foot plugs, brace and open book shelf.
    for x in (-w*.397,w*.397):
      pts=[(x,-d*.37,.028),(x+.006,-d*.32,.055),(x+.012,-d*.26,.122),
           (x,0.12,h-.10),(x,.16,h-.065),(x,.12,h-.053),(x,-.15,h-.053)]
      # Front and rear uprights connect into a continuous floor-level U.
      pts=[(x,-d*.32,h-.069),(x,-d*.35,.105),(x,-d*.35,.056),(x,-d*.29,.029),
           (x,d*.29,.029),(x,d*.35,.066),(x,d*.33,.13),(x,d*.27,h-.063)]
      tube('Bent painted tubular desk frame',pts,.019,frame)
      for y in (-d*.35,d*.35):cyl('Worn rubber foot',(x,y,.018),.024,.036,'ink',verts=10)
      box('Welded top mount',(x,0,h-.068),(.06,d*.68,.024),frame,.004)
    box('Open shelf for exercise books',(0,.028,h-.141),(w-.15,d*.65,.024),'wood',.007)
    for x in (-(w-.15)*.47,(w-.15)*.47):box('Raised shelf side',(x,.028,h-.108),(.028,d*.63,.07),frame,.004)
    box('Shelf backboard',(0,d*.28,h-.089),(w-.16,.024,.10),'wood',.005)
    tube('Welded lower support',[(-w*.397,d*.24,.27),(w*.397,d*.24,.27)],.013,frame)
    if double:
      box('Centre shelf divider',(0,.028,h-.11),(.02,d*.62,.07),'wood',.004)
    else:
      box('Recessed old pencil groove',(w*.25,d*.36,h-.0005),(.18,.014,.002),'ink',.0005)
def chair():
    # Bent tubular rails supporting a pressed curved plywood seat and backrest.
    for x in (-.15,.15):
      tube('Continuous worn tubular seat frame',[(x-.012,-.15,.024),(x,-.126,.40),
             (x,-.095,.421),(x,.095,.421),(x,.145,.461),(x,.16,.755)],.017,'mint')
      tube('Splayed rear leg',[(x+.010,.168,.026),(x,.106,.42)],.017,'mint')
      for y in (-.15,.168):cyl('Rubber foot plug',(x,y,.014),.022,.028,'ink',verts=9)
      tube('Cross brace',[(x,-.112,.174),(x,.14,.174)],.010,'mint')
    curved_panel('Pressed plywood seat',0,-.013,.448,.38,.36,.025,'varnish')
    curved_panel('Bent curved plywood back',0,.159,.721,.334,.176,.024,'varnish',vertical=True)
    for x in (-.12,.12):cyl('Small dark backrest mounting bolt',(x,.136,.728),.009,.008,'ink',(0,1,0),verts=8)
def teacher():
    box('Rounded thick varnished desktop',(0,0,.752),(1.34,.66,.056),'varnish',.012)
    box('Dark exposed plywood top edge',(0,0,.717),(1.32,.64,.018),'ink',.004)
    for x in (-.585,.585):
      box('Heavy side leg panel',(x,0,.363),(.042,.55,.726),'wood',.007)
      box('Black floor-protecting shoe',(x,0,.016),(.055,.55,.031),'ink',.004)
    box('Rounded inset modesty panel',(0,.244,.48),(1.15,.045,.42),'wood',.008)
    box('Drawer pedestal with recessed face',(.35,-.015,.35),(.407,.405,.68),'wood',.012)
    for i in range(3):
      z=.135+i*.197
      box('Dark drawer recess',(.35,-.224,z),(.370,.020,.18),'ink',.005)
      box('Rounded individual drawer front',(.35,-.249,z),(.354,.027,.161),'varnish',.006)
      # An actual metal pull rather than a solid flat stripe.
      for xx in (.30,.40):cyl('Drawer pull mounting stem',(xx,-.275,z+.037),.008,.026,'metal',(0,1,0),verts=8)
      cyl('Rounded old drawer pull',(.35,-.287,z+.037),.009,.12,'metal',(1,0,0),verts=10)
    box('Single thin blank desktop note',(-.46,.17,.782),(.19,.094,.004),'paper',.0007,tilt=(0,0,.06))
def cupboard():
    box('Recessed black plinth',(0,0,.04),(.765,.36,.08),'ink',.007)
    for x in (-.381,.381):
      box('Worn thick cabinet sides',(x,0,.89),(.038,.41,1.64),'wood',.007)
    box('Top lip',(0,0,1.695),(.80,.41,.050),'wood',.011)
    box('Rear board',(0,.182,.883),(.73,.028,1.61),'ink',.004)
    box('Bottom frame',(0,0,.112),(.76,.38,.07),'wood',.008)
    for x in (-.193,.193):
      box('Inset panel dark seam',(x,-.175,.895),(.380,.027,1.48),'ink',.004)
      box('Individually rounded cupboard door',(x,-.195,.895),(.366,.029,1.46),'wood',.006)
      # Architectural raised frame, not extra decorative clutter.
      for xx in (x-.148,x+.148):box('Vertical door moulding',(xx,-.213,.895),(.031,.018,1.39),'wood',.004)
      for z in (.217,1.573):box('Horizontal door rail',(x,-.213,z),(.324,.018,.032),'wood',.004)
      hx=x*.22
      box('Handle backing plate',(hx,-.222,.88),(.037,.013,.142),'ink',.003)
      tube('Rounded cast metal handle',[(hx,-.224,.823),(hx,-.247,.835),(hx,-.247,.927),(hx,-.224,.939)],.008,'metal',sides=8)
      for z in (.42,1.40):cyl('Hinge barrel',(x+math.copysign(.173,x),-.214,z),.010,.061,'metal',verts=10)
def library():
    w=1.10;d=.32;h=1.68
    box('Recessed dark base',(0,0,.04),(w-.035,d-.04,.08),'ink',.007)
    for x in (-.53,.53):box('Heavy cabinet side',(x,0,.88),(.038,d,1.60),'wood',.006)
    box('Rounded crown',(0,0,h-.022),(w,d,.044),'wood',.009)
    box('Recessed shelf backing',(0,.145,.84),(w-.025,.029,h-.035),'ink',.004)
    for i,z in enumerate((.145,.455,.782,1.10,1.428)):
      box('Rounded shelf front',(0,0,z),(w-.057,d-.057,.035),'wood',.005)
      x=-w*.427
      for j in range((5,7,4,8,3)[i]):
        ww=.034+((i*3+j*5)%4)*.009;bh=.13+((i*7+j*3)%8)*.015;dep=d*.61
        mat=('mint','wood','blue','ink')[j%4]
        # Cloth-bound spines, cover boards and recessed page blocks as geometry.
        yc=.009+(j%3)*.008
        for side in (-1,1):box('Thin cloth book cover',(x+side*ww*.44,yc,z+.018+bh/2),(ww*.12,dep,bh),mat,0)
        box('Cream visible page edge',(x,yc+.004,z+.018+bh/2),(ww*.76,dep*.89,bh*.91),'paper',0)
        box('Rounded faded spine',(x,yc-dep*.49,z+.018+bh/2),(ww,dep*.14,bh),mat,.002)
        x+=ww+.011
builders={'pupil-desk':lambda:desk(False),'double-desk':lambda:desk(True),'pupil-chair':chair,
          'teacher-desk':teacher,'tall-cupboard':cupboard,'library-shelf':library}
BATCH=os.environ.get('FP_SCHOOL_SERVICE','') or os.environ.get('FP_SCHOOL_FIXTURES','') or os.environ.get('FP_SCHOOL_FACILITIES','')
PREFIX='BlenderFurniture'
if BATCH:
    sys.path.insert(0,str(pathlib.Path(__file__).parent))
    if os.environ.get('FP_SCHOOL_SERVICE'):
        from BlenderServiceModels import build_set
        PREFIX='BlenderService'
    elif os.environ.get('FP_SCHOOL_FIXTURES'):
        from BlenderFixturesModels import build_set
        PREFIX='BlenderFixtures'
    else:
        from BlenderFacilitiesModels import build_set
        PREFIX='BlenderFacilities'
    builders=build_set(globals())
guidm={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.name.removesuffix('.mat.meta') for p in (ROOT/'Materials').glob('*.mat.meta')}
def original(name):
    t=(ROOT/'Library/Meshes'/f'{name}.asset').read_text()
    prefab=(ROOT/'Library/Prefabs'/f'{name}.prefab').read_text()
    mats=[guidm[g] for g in re.findall(r'fileID: 2100000, guid: (\w+)',prefab)]
    v=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',t)[1]);v=list(struct.iter_unpack('<8f',v))
    ix=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',t)[1]);ix=struct.unpack('<'+'H'*(len(ix)//2),ix)
    data=bpy.data.meshes.new(name+' original');data.from_pydata([(a,c,b) for a,b,c,*_ in v],[],[ix[i:i+3] for i in range(0,len(ix),3)]);data.update()
    uv=data.uv_layers.new(name='Original UV')
    for l in data.loops:uv.data[l.index].uv=v[l.vertex_index][6:8]
    for m in mats:data.materials.append(material(m))
    ranges=re.findall(r'firstByte: (\d+)\n    indexCount: (\d+)',t)
    for slot,(first,count) in enumerate(ranges):
        for i in range(int(first)//6,int(first)//6+int(count)//3):data.polygons[i].material_index=slot
    data.normals_split_custom_set_from_vertices([(a,c,b) for _,_,_,a,b,c,_,_ in v])
    o=bpy.data.objects.new(name+' actual original library mesh',data);bpy.context.collection.objects.link(o)
    pts=[Vector((a,c,b)) for a,b,c,*_ in v]
    lo=Vector([min(p[k] for p in pts) for k in range(3)]);hi=Vector([max(p[k] for p in pts) for k in range(3)])
    return o,mats,lo,hi
def assign_uv(o):
    if o.get('custom_uv'):return
    mesh=o.data
    while mesh.uv_layers:mesh.uv_layers.remove(mesh.uv_layers[0])
    uv=mesh.uv_layers.new(name='Original material projection')
    vs=[v.co for v in mesh.vertices];lo=[min(p[k] for p in vs) for k in range(3)];hi=[max(p[k] for p in vs) for k in range(3)]
    for f in mesh.polygons:
        k=max(range(3),key=lambda j:abs(f.normal[j]));a,b=((1,2),(0,2),(0,1))[k]
        for li in f.loop_indices:
            p=vs[mesh.loops[li].vertex_index]
            uv.data[li].uv=((p[a]-lo[a])/max(1e-6,hi[a]-lo[a]),(p[b]-lo[b])/max(1e-6,hi[b]-lo[b]))
def sculpt(name,fn,lo,hi,mats):
    global objects;objects=[];fn()
    bpy.context.view_layer.update()
    pts=[o.matrix_world@v.co for o in objects for v in o.data.vertices]
    mn=Vector([min(p[k] for p in pts) for k in range(3)]);mx=Vector([max(p[k] for p in pts) for k in range(3)])
    scale=Vector([(hi[k]-lo[k])/(mx[k]-mn[k]) for k in range(3)])
    fit=mathutils.Matrix.Diagonal((*scale,1));fit.translation=lo-Vector([mn[k]*scale[k] for k in range(3)])
    data={m:[] for m in mats};triangles=0
    for o in objects:
      assign_uv(o);o.data.transform(fit@o.matrix_world);o.matrix_world=mathutils.Matrix.Identity(4)
      mesh=o.data;mesh.update();mesh.calc_loop_triangles();uv=mesh.uv_layers.active.data
      assert o['mat'] in data,(name,o['mat'])
      for f in mesh.polygons:
        if len(f.vertices) in (3,4):groups=[list(f.loop_indices)]
        else:groups=[list(t.loops) for t in mesh.loop_triangles if t.polygon_index==f.index]
        for group in groups:
          row=[]
          for i in group:
            v=mesh.vertices[mesh.loops[i].vertex_index].co;n=mesh.corner_normals[i].vector
            row.append([round(float(q),7) for q in (v.x,v.z,v.y,n.x,n.z,n.y,*uv[i].uv)])
          data[o['mat']].append(row);triangles+=len(row)-2
    assert all(data.values()),(name,mats)
    return data,triangles,objects[:]
def collection(name,objs):
    c=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(c)
    for o in objs:
        for old in list(o.users_collection):old.objects.unlink(o)
        c.objects.link(o)
    c.hide_render=True;c.hide_viewport=True;return c
export={};pairs={}
for name,fn in builders.items():
    old,mats,lo,hi=original(name);data,tris,objs=sculpt(name,fn,lo,hi,mats)
    export[name]=data
    print(name,tris,'triangles',sum(len(f) for fs in data.values() for f in fs),'faces',flush=True)
    pairs[name]=(collection(name+' original',[old]),collection(name+' Blender refined',objs),lo,hi)
with gzip.GzipFile(filename='',mode='wb',fileobj=open(pathlib.Path(__file__).with_name(PREFIX+'Faces.json.gz'),'wb'),mtime=0) as f:
    f.write(json.dumps(export,separators=(',',':')).encode())
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False
scene.render.resolution_x=560;scene.render.resolution_y=480;scene.render.resolution_percentage=100
scene.world.color=(.11,.11,.11);scene.view_settings.view_transform='AgX'
bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.01));ground=bpy.context.object
mat=bpy.data.materials.new('Preview floor');mat.use_nodes=True;mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.105,.125,.13,1);ground.data.materials.append(mat)
def light(n,pos,power,col,size):
    d=bpy.data.lights.new(n,'AREA');d.energy=power;d.color=col;d.size=size
    o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler();return o
lights=[light('Cold window',(3,3,7),1100,(.72,.84,1),5),light('Warm classroom',(-3,-4,5),1000,(1,.79,.59),4),light('Soft overhead',(0,1,6),500,(.91,.94,1),4)]
cd=bpy.data.cameras.new('Gameplay-like comparison camera');cam=bpy.data.objects.new('Camera',cd);scene.collection.objects.link(cam);scene.camera=cam;cd.type='ORTHO'
for i,(name,(old,new,lo,hi)) in enumerate(pairs.items()):
    if len(sys.argv)>sys.argv.index('--')+2 and str(i) not in sys.argv[sys.argv.index('--')+2].split(','):continue
    ctr=(lo+hi)*.5;size=max(hi-lo);cam.location=ctr+Vector((3,-5.7,4.7))*size
    cam.rotation_euler=(ctr-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=size*1.76
    for label,c in [('before',old),('after',new)]:
      c.hide_viewport=False;c.hide_render=False;scene.render.filepath=str(PRE/f'{i}-{label}.png');bpy.ops.render.render(write_still=True)
      c.hide_viewport=True;c.hide_render=True
for i,(name,(old,new,_,_)) in enumerate(pairs.items()):
    for o in list(old.objects):bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.collections.remove(old);new.hide_viewport=False;new.hide_render=False
    pivot=bpy.data.objects.new(name+' source origin',None);new.objects.link(pivot)
    for o in list(new.objects):
        if o!=pivot:o.parent=pivot
    pivot.location.x=i*2.7
for o in [ground,cam,*lights]:bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(pathlib.Path(__file__).with_name(PREFIX+'Pass.blend')),compress=True)
