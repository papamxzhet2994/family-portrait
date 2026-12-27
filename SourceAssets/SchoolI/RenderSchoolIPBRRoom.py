"""Same actual School room art/lighting before and after original PBR maps.
Blender material preview, not Unity gameplay or URP lighting. Optional room art
ID (including -shape/-format) and baseline git revision after output folder.
"""
from pathlib import Path
import bpy,re,struct,subprocess,sys
from mathutils import Vector
P=Path(__file__).resolve().parents[2];ROOT=P/'Assets/_Game/Floors/SchoolI'
ARGS=sys.argv[sys.argv.index('--')+1:];PRE=Path(ARGS[0]).resolve();PRE.mkdir(parents=True,exist_ok=True)
ROOM=ARGS[1] if len(ARGS)>1 else 'classroom-shape';BASE=ARGS[2] if len(ARGS)>2 else 'cf7d7e6dfe6450a35e58f9af8d1b1b915c4b1b28'
OLD=PRE/'baseline-textures';OLD.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False
scene.render.resolution_x=1024;scene.render.resolution_y=768;scene.render.resolution_percentage=100
scene.world.color=(.022,.025,.031);scene.view_settings.view_transform='AgX';scene.view_settings.exposure=-.25
guidm={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.name.removesuffix('.mat.meta') for p in (ROOT/'Materials').glob('*.mat.meta')}
materials={}
def file(name,tag):
    p=ROOT/'Materials'/name
    if tag=='after':return p
    target=OLD/name
    if not target.exists():
        data=subprocess.check_output(['git','show',BASE+':'+str(p.relative_to(P))],cwd=P)
        target.write_bytes(data)
    return target

def mat(name,tag):
    if (name,tag) in materials:return materials[name,tag]
    s=file(name+'.mat',tag).read_text();tint=tuple(float(i) for i in re.search(r'_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+),',s).groups())
    smooth=float(re.search(r'(?m)^    - _Smoothness: (.+)$',s)[1]);metal=float(re.search(r'(?m)^    - _Metallic: (.+)$',s)[1])
    m=bpy.data.materials.new(name+' '+tag);m.use_nodes=True;nt=m.node_tree;p=nt.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*tint,1);p.inputs['Roughness'].default_value=1-smooth;p.inputs['Metallic'].default_value=metal
    repeat=re.search(r'_BaseMap:\n        m_Texture: .*\n        m_Scale: \{x: ([^,]+), y: ([^}]+)\}',s)
    uv=nt.nodes.new('ShaderNodeTexCoord');scale=nt.nodes.new('ShaderNodeVectorMath');scale.operation='MULTIPLY';scale.inputs[1].default_value=(float(repeat[1]),float(repeat[2]),1);nt.links.new(uv.outputs['UV'],scale.inputs[0])
    tex=None
    if (ROOT/'Materials'/f'{name}.png').exists():
        tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(file(name+'.png',tag)),check_existing=True)
        tex.interpolation='Closest' if tag=='before' else 'Linear';nt.links.new(scale.outputs['Vector'],tex.inputs['Vector']);nt.links.new(tex.outputs['Color'],p.inputs['Base Color'])
    if tag=='after' and (ROOT/'Materials'/f'{name}-Surface.png').exists():
        k=nt.nodes.new('ShaderNodeTexImage');k.image=bpy.data.images.load(str(file(name+'-Surface.png',tag)),check_existing=True);k.image.colorspace_settings.name='Non-Color';k.interpolation='Linear';nt.links.new(scale.outputs['Vector'],k.inputs['Vector'])
        sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(k.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],p.inputs['Metallic'])
        mathn=nt.nodes.new('ShaderNodeMath');mathn.operation='SUBTRACT';mathn.inputs[0].default_value=1;nt.links.new(k.outputs['Alpha'],mathn.inputs[1]);nt.links.new(mathn.outputs[0],p.inputs['Roughness'])
        # Modest display approximation of Unity indirect occlusion. No normal
        # map is used in this preview or the native School runtime mesh.
        if tex:
            blend=nt.nodes.new('ShaderNodeMixRGB');blend.blend_type='MULTIPLY';blend.inputs[0].default_value=.78
            nt.links.new(tex.outputs['Color'],blend.inputs[1]);nt.links.new(sep.outputs['Green'],blend.inputs[2]);nt.links.new(blend.outputs[0],p.inputs['Base Color'])
    materials[(name,tag)]=m;return m
f=ROOT/f'Art/school1-{ROOM}.asset';prefab=(ROOT/f'Rooms/school1-{ROOM}.prefab').read_text();block=re.search(r'--- !u!23 &10006\n(.*?)(?=\n--- !u!|\Z)',prefab,re.S)[1];slots=[guidm[g] for g in re.findall(r'fileID: 2100000, guid: (\w+)',block)]
def mesh(tag):
    text=f.read_text();v=list(struct.iter_unpack('<8f',bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',text)[1])));ix=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',text)[1]);idx=struct.unpack('<'+'H'*(len(ix)//2),ix)
    data=bpy.data.meshes.new(tag+' '+ROOM+' Art');data.from_pydata([(a,c,b) for a,b,c,*_ in v],[],[idx[i:i+3] for i in range(0,len(idx),3)]);data.update()
    uv=data.uv_layers.new(name='Exact baked Unity UV')
    for l in data.loops:uv.data[l.index].uv=v[l.vertex_index][6:8]
    ranges=re.findall(r'firstByte: (\d+)\n    indexCount: (\d+)',text);assert len(ranges)==len(slots)
    for name in slots:data.materials.append(mat(name,tag))
    for s,(first,count) in enumerate(ranges):
        for i in range(int(first)//6,int(first)//6+int(count)//3):data.polygons[i].material_index=s;data.polygons[i].use_smooth=True
    data.normals_split_custom_set_from_vertices([(a,c,b) for _,_,_,a,b,c,_,_ in v]);o=bpy.data.objects.new(tag,data);scene.collection.objects.link(o);o.hide_render=True;return o
old=mesh('before');new=mesh('after')
# Neutral floor slab only for legacy rooms with no authored full floor. The
# v3 notched and authored-format Art already contain their complete surfaces.
floors={}
if '-shape' not in ROOM and '-format' not in ROOM:
    for tag in ('before','after'):
        bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.045));o=bpy.context.object;o.dimensions=(15.4,11.6,.09);o.data.materials.append(mat('lino',tag));o.hide_render=True;floors[tag]=o

def light(name,pos,power,col,size,target):
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.color=col;data.size=size
    o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
light('Worn fluorescent pool',(-4.4,2.4,5.6),1200,(.72,.87,.79),3.0,(-1,1,0))
light('Warm peripheral fixture',(5,2,4.6),1050,(1,.68,.38),2.6,(4,2,0))
light('Faint cold spill',(1,-6,5.5),460,(.54,.70,1),5,(0,0,0))
data=bpy.data.cameras.new('Elevated room');cam=bpy.data.objects.new('Camera',data);scene.collection.objects.link(cam);scene.camera=cam;cam.location=(3,-16,18);cam.rotation_euler=(Vector((0,0,.7))-cam.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=25 if '-format' in ROOM else 20
for tag,o in [('before',old),('after',new)]:
    o.hide_render=False
    if tag in floors:floors[tag].hide_render=False
    scene.render.filepath=str(PRE/f'{ROOM}-{tag}.png');bpy.ops.render.render(write_still=True);o.hide_render=True
    if tag in floors:floors[tag].hide_render=True
