"""Render actual before/after School I room Art mesh (not Unity gameplay).
Optional arguments after output directory: room ID and baseline git revision.
"""
from pathlib import Path
import bpy,re,struct,subprocess,sys
from mathutils import Vector
P=Path(__file__).resolve().parents[2]
ROOT=P/'Assets/_Game/Floors/SchoolI'
PRE=Path(sys.argv[sys.argv.index('--')+1]);PRE.mkdir(parents=True,exist_ok=True)
ARGS=sys.argv[sys.argv.index('--')+1:]
ROOM=ARGS[1] if len(ARGS)>1 else 'classroom'
BASE=ARGS[2] if len(ARGS)>2 else 'b2c36986f6b2bca8cf8f9629888e1d0d0525da17'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False
scene.render.resolution_x=960;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.world.color=(.09,.09,.09);scene.view_settings.view_transform='AgX'
guidm={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.name.removesuffix('.mat.meta') for p in (ROOT/'Materials').glob('*.mat.meta')}
materials={}
def mat(name):
    if name in materials:return materials[name]
    s=(ROOT/'Materials'/f'{name}.mat').read_text();tint=tuple(float(i) for i in re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+),',s).groups())
    m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*tint,1)
    p.inputs['Roughness'].default_value=.82
    f=ROOT/'Materials'/f'{name}.png'
    if f.exists():
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(f),check_existing=True)
        repeat=re.search(r'_BaseMap:\n        m_Texture: .*\n        m_Scale: \{x: ([^,]+), y: ([^}]+)\}',s)
        if repeat:
            uv=m.node_tree.nodes.new('ShaderNodeTexCoord');node=m.node_tree.nodes.new('ShaderNodeVectorMath');node.operation='MULTIPLY';node.inputs[1].default_value=(float(repeat[1]),float(repeat[2]),1)
            m.node_tree.links.new(uv.outputs['UV'],node.inputs[0]);m.node_tree.links.new(node.outputs['Vector'],t.inputs['Vector'])
        m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    materials[name]=m;return m
f=ROOT/f'Art/school1-{ROOM}.asset'
prefab_path=ROOT/f'Rooms/school1-{ROOM}.prefab'
def slots(prefab):
    block=re.search(r'--- !u!23 &10006\n(.*?)(?=\n--- !u!|\Z)',prefab,re.S)[1]
    return [guidm[g] for g in re.findall(r'fileID: 2100000, guid: (\w+)',block)]
old_slots=slots(subprocess.check_output(['git','show',BASE+':'+str(prefab_path.relative_to(P))],cwd=P,text=True))
new_slots=slots(prefab_path.read_text())
def mesh(text,tag,mats):
    v=list(struct.iter_unpack('<8f',bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',text)[1])))
    ix=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',text)[1]);idx=struct.unpack('<'+'H'*(len(ix)//2),ix)
    data=bpy.data.meshes.new(tag+' '+ROOM+' Art mesh');data.from_pydata([(a,c,b) for a,b,c,*_ in v],[],[idx[i:i+3] for i in range(0,len(idx),3)]);data.update()
    uv=data.uv_layers.new(name='Exact baked Unity UV')
    for l in data.loops:uv.data[l.index].uv=v[l.vertex_index][6:8]
    ranges=re.findall(r'firstByte: (\d+)\n    indexCount: (\d+)',text)
    assert len(mats)==len(ranges)
    for name in mats:data.materials.append(mat(name))
    for slot,(first,count) in enumerate(ranges):
        for i in range(int(first)//6,int(first)//6+int(count)//3):data.polygons[i].material_index=slot;data.polygons[i].use_smooth=True
    data.normals_split_custom_set_from_vertices([(a,c,b) for _,_,_,a,b,c,_,_ in v])
    o=bpy.data.objects.new(tag,data);scene.collection.objects.link(o);o.hide_render=True
    return o
old=mesh(subprocess.check_output(['git','show',BASE+':'+str(f.relative_to(P))],cwd=P,text=True),'before',old_slots)
new=mesh(f.read_text(),'after',new_slots)
# Neutral floor slab to show authored furniture relative to game-sized room; no fake Unity shell.
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.045));floor=bpy.context.object;floor.dimensions=(15.4,11.6,.09)
floor.data.materials.append(mat('lino'))
def light(n,pos,power,col,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.color=col;data.size=size
    o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
light('Cool classroom ceiling',(0,0,8),1350,(.77,.91,1),6)
light('Warm peripheral fixture',(-5,3.8,5.5),1650,(1,.79,.53),3.7)
light('Dim backfill',(5,4,5.7),900,(.56,.75,1),4)
light('Front reflected fill',(0,-7,4.2),650,(.79,.86,1),7)
data=bpy.data.cameras.new('Elevated classroom view');cam=bpy.data.objects.new('Camera',data);scene.collection.objects.link(cam);scene.camera=cam
cam.location=(3,-16,18);cam.rotation_euler=(Vector((0,0,.7))-cam.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=20
for tag,o in [('before',old),('after',new)]:
    o.hide_render=False;scene.render.filepath=str(PRE/f'{ROOM}-{tag}.png');bpy.ops.render.render(write_still=True);o.hide_render=True
