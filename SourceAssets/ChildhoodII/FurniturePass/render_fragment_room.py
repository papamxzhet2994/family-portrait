"""Blender room-scale preview of actual prefab arrangement, not Unity gameplay.
Uses exact nested prefab matrices from ch2-double-bedroom and native meshes.
Shell/lighting are illustrative cutaway only. Render after/before.
"""
import bpy,math,mathutils,re,pathlib,struct,sys,subprocess
from mathutils import Vector, Matrix,Quaternion
P=pathlib.Path(__file__).resolve().parents[3]
K=P/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms';D=K/'Detailed'
R=K.parent/'Rooms/ch2-double-bedroom.prefab'
PRE=pathlib.Path(sys.argv[sys.argv.index('--')+1]);PRE.mkdir(exist_ok=True,parents=True)
before_commit=sys.argv[sys.argv.index('--')+2]
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def guid(p):return re.search(r'guid: (\w+)',p.with_suffix(p.suffix+'.meta').read_text())[1]
def chunks(t):return {int(i):(int(c),b) for c,i,b in re.findall(r'--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=\n--- !u!|\Z)',t,re.S)}
def id_(b,key):return int(re.search(key+r': \{fileID: (-?\d+)',b)[1])
def vf(b,k):return [float(x) for x in re.findall(r'\w: ([^,}]+)',re.search(k+r': \{([^}]+)\}',b)[1])]
swap=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
def trs(p,s,q):
    m=Quaternion((q[3],q[0],q[1],q[2])).to_matrix().to_4x4()@Matrix.Diagonal((*s,1));m.translation=Vector(p)
    return m
def source_transform(b):return trs(vf(b,'m_LocalPosition'),vf(b,'m_LocalScale'),vf(b,'m_LocalRotation'))
mats={guid(f):f for f in list((K.parent/'Materials').glob('*.mat'))+list((K.parent/'RoomSurfaces').glob('*.mat'))+list(D.glob('*.mat'))}
meshes={guid(f):f for f in list(K.glob('Inexact profile *.asset'))+list(D.glob('*.asset'))}
mcache={};meshcache={}
def material(g):
    if g in mcache:return mcache[g]
    f=mats[g];t=f.read_text();m=bpy.data.materials.new(f.stem);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');col=tuple(float(x) for x in re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)',t).groups())
    p.inputs['Base Color'].default_value=col
    p.inputs['Roughness'].default_value=.68
    tex=D/(f.stem+'Atlas.png') if f.parent==D else f.with_suffix('.png')
    if tex.exists():
        node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(tex))
        m.node_tree.links.new(node.outputs['Color'],p.inputs['Base Color'])
    if f.parent==D and (D/(f.stem+'MetallicSmoothness.png')).exists():
        node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(D/(f.stem+'MetallicSmoothness.png')));node.image.colorspace_settings.name='Non-Color'
        sep=m.node_tree.nodes.new('ShaderNodeSeparateColor');m.node_tree.links.new(node.outputs['Color'],sep.inputs['Color']);m.node_tree.links.new(sep.outputs['Red'],p.inputs['Metallic'])
        inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1
        m.node_tree.links.new(node.outputs['Alpha'],inv.inputs[1]);m.node_tree.links.new(inv.outputs[0],p.inputs['Roughness'])
    mcache[g]=m;return m
def geom(g,mat):
    key=(g,mat)
    if key in meshcache:return meshcache[key]
    f=meshes[g];t=f.read_text()
    raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',t)[1]);v=list(struct.iter_unpack('<8f',raw))
    idx=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',t)[1]);i=list(struct.iter_unpack('<3H',idx))
    me=bpy.data.meshes.new(f.stem);me.from_pydata([(x,z,y) for x,y,z,*_ in v],[],[(a,c,b) for a,b,c in i]);me.update()
    uv=me.uv_layers.new(name='Native exported UV')
    for li in me.loops:uv.data[li.index].uv=v[li.vertex_index][6:8]
    for poly in me.polygons:poly.use_smooth=True
    me.normals_split_custom_set_from_vertices([(a,c,b) for _,_,_,a,b,c,_,_ in v])
    me.materials.append(material(mat));meshcache[key]=me;return me
def create_group(tag):
    c=bpy.data.collections.new(tag);bpy.context.scene.collection.children.link(c)
    gs={guid(f):f for f in K.glob('*.prefab')}
    for _,(typ,b) in chunks(R.read_text()).items():
      if typ!=1001:continue
      ref=re.search(r'm_SourcePrefab: \{fileID: 100100000, guid: (\w+)',b)
      if not ref or ref[1] not in gs:continue
      path=gs[ref[1]];name=path.stem
      t=path.read_text()
      if tag=='before' and name in {'Clock with no numbers','Soft toy loop','Hollow nightstand'}:
        t=subprocess.check_output(['git','show',before_commit+':'+str(path.relative_to(P))],cwd=P,text=True)
      docs=chunks(t);overrides={}
      for target,key,value,obj in re.findall(r'target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s*propertyPath: ([^\n]+)\n\s*value: ([^\n]*)\n\s*objectReference: (\{[^}]+\})',b):
        overrides[(int(target),key.strip("'"))]=(value,obj)
      tr={k:v for k,(typ,v) in docs.items() if typ==4}
      root=next(k for k,v in tr.items() if id_(v,'m_Father')==0)
      def transformed(trid):
        v=tr[trid];p=vf(v,'m_LocalPosition');s=vf(v,'m_LocalScale');q=vf(v,'m_LocalRotation')
        for prop,arr,fields in [('m_LocalPosition',p,'xyz'),('m_LocalScale',s,'xyz'),('m_LocalRotation',q,'xyzw')]:
          for i,f in enumerate(fields):
            if (trid,prop+'.'+f) in overrides:arr[i]=float(overrides[(trid,prop+'.'+f)][0])
        m=trs(p,s,q)
        parent=id_(v,'m_Father')
        return transformed(parent)@m if parent else m
      trbygo={id_(v,'m_GameObject'):k for k,v in tr.items()}
      filterbygo={id_(v,'m_GameObject'):v for _,(typ,v) in docs.items() if typ==33}
      for rid,(typ,v) in docs.items():
        if typ!=23 or 'm_Enabled: 1' not in v:continue
        go=id_(v,'m_GameObject')
        g=re.search(r'm_Mesh: .*guid: (\w+)',filterbygo[go])[1]
        mat=re.search(r'm_Materials:\n  - \{fileID: 2100000, guid: (\w+)',v)[1]
        if (rid,'m_Materials.Array.data[0]') in overrides:mat=re.search(r'guid: (\w+)',overrides[(rid,'m_Materials.Array.data[0]')][1])[1]
        if g not in meshes or mat not in mats:continue
        o=bpy.data.objects.new(name,geom(g,mat));c.objects.link(o);o.matrix_world=swap@transformed(trbygo[go])@swap
    c.hide_render=True;return c
before=create_group('before');after=create_group('after')
# Neutral illustrative room envelope at actual 16x12 scale. No gameplay claims.
def flat(n,col):
    m=bpy.data.materials.new(n);m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*col,1)
    m.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.9;return m
floor=flat('Muted illustrative floor',(.11,.15,.15));wall=flat('Muted illustrative wall',(.08,.13,.14))
def bx(n,loc,dim,mat):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(mat);return o
bx('Cutaway floor',(0,0,-.10),(16,12,.20),floor)
bx('Back wall',(0,5.88,1.30),(16,.24,2.60),wall)
bx('Left wall',(-7.88,0,1.30),(.24,12,2.6),wall)
for i in range(-19,20):
    y=i*.30; bx('Floorboard divide',(0,y,-.0005),(15.9,.012,.003),wall)
def lamp(n,pos,power,col,size,target):
    d=bpy.data.lights.new(n,'AREA');d.energy=power;d.color=col;d.shape='DISK';d.size=size
    o=bpy.data.objects.new(n,d);bpy.context.scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
lamp('Cold window',(3,3,7),2200,(.72,.84,1),7,(-1,1,0));lamp('Warm room',(-6,-4,8),2700,(1,.82,.62),6,(-2,2,0));lamp('Soft overhead',(0,0,10),1400,(.92,.94,1),9,(0,0,0))
sc=bpy.context.scene;sc.world.color=(.13,.13,.13);sc.render.engine='CYCLES';sc.cycles.samples=48;sc.cycles.use_denoising=False
sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
camd=bpy.data.cameras.new('Elevated room check');cam=bpy.data.objects.new('Elevated room check',camd);sc.collection.objects.link(cam);sc.camera=cam;camd.type='ORTHO'
target=Vector((0,.6,.35));cam.location=(7,-14,17);cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();camd.ortho_scale=18.5
for c in (before,after):
    c.hide_render=False;sc.render.filepath=str(PRE/f'bedroom-{c.name}.png');bpy.ops.render.render(write_still=True);c.hide_render=True
