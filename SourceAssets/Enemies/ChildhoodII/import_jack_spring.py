"""Re-export the user-supplied Jack Spring mesh. No source scripts are executed.

blender --disable-autoexec -b <source.blend> --python-exit-code 1 \
    --python SourceAssets/Enemies/ChildhoodII/import_jack_spring.py
"""
from pathlib import Path
from math import pi
import hashlib
import bpy
import re
import uuid
from mathutils import Matrix, Vector

ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art'
TEX=ART/'Textures'
MATS=ART/'Materials'
source=Path(bpy.data.filepath)
assert source.is_file()
digest=hashlib.sha256(source.read_bytes()).hexdigest()
assert digest=='e9a9b8ec5e6cdb09f8ec00b394ef89782df04ff208412f670f6da7dcf6236d1c', digest
print('Jack Spring source SHA-256:',digest,flush=True)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(meshes)==1 and len(meshes[0].data.vertices)==4988
original=meshes[0]
mesh=original.data
assert len(mesh.polygons)==5103 and mesh.uv_layers.active and len(original.data.materials)==1
mat=original.data.materials[0]
images={i.name:i for i in bpy.data.images}
keys=('texture_0.png','texture_0_normal.png','texture_0_metallic.png','texture_0_roughness.png')
assert all(images[k].packed_file for k in keys)

def guid(key):
    return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/childhood-ii-minor/'+key).hex
def meta(path,contents):
    path.with_name(path.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(path.name)+'\n'+contents)
def tex_meta(path,normal=False,srgb=False):
    meta(path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 1\n'
         f'    sRGBTexture: {int(srgb)}\n  textureType: {int(normal)}\n'
         '  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n'
         '    wrapU: 1\n    wrapV: 1\n')
def store_image(image,path,fmt):
    image.filepath_raw=str(path)
    image.file_format=fmt
    image.save(quality=94)
    # Keep paths relative and all textures available in the optional editable copy.
    if image.packed_file:
        image.unpack(method='REMOVE')
    image.pack()
    image.filepath='//Textures/'+path.name

base=TEX/'JackSpring_Meshy_Base.jpg'
norm=TEX/'JackSpring_Meshy_Normal.png'
mask=TEX/'JackSpring_Meshy_MetalSmooth.png'
color,normals,metal,rough=[images[k] for k in keys]
color.scale(1024,1024); store_image(color,base,'JPEG'); tex_meta(base,srgb=True)
normals.scale(768,768); store_image(normals,norm,'PNG'); tex_meta(norm,normal=True)
n=512
metal.scale(n,n);rough.scale(n,n)
m=list(metal.pixels);r=list(rough.pixels)
combined=bpy.data.images.new('JackSpring metal + smoothness',n,n,alpha=True)
combined.colorspace_settings.name='Non-Color'
combined.alpha_mode='CHANNEL_PACKED'
data=[]
for i in range(0,len(m),4): data.extend((m[i],m[i],m[i],1-r[i]))
combined.pixels.foreach_set(data)
store_image(combined,mask,'PNG');tex_meta(mask)
name='JackSpring_Meshy'
mat.name=name
yaml=(MATS/'JackSpring_0.mat').read_text().replace('m_Name: JackSpring_0','m_Name: '+name)
yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(base.name), yaml)
for prop,p in (('_BumpMap',norm),('_MetallicGlossMap',mask)):
    yaml=yaml.replace(f'- {prop}:\n        m_Texture: {{fileID: 0}}',
                      f'- {prop}:\n        m_Texture: {{fileID: 2800000, guid: {guid(p.name)}, type: 3}}')
yaml=re.sub(r'(_(?:Metallic|Smoothness): ).*',lambda z:z.group(1)+'1',yaml)
material=MATS/(name+'.mat')
material.write_text(yaml)
meta(material,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

# A single source Mesh datablock contains disconnected, textured islands.
# Assign islands, never cut a UV triangle through the middle.
world=[original.matrix_world @ q.co for q in mesh.vertices]
adj=[[] for q in world]
for e in mesh.edges:
    a,b=e.vertices;adj[a].append(b);adj[b].append(a)
groups={}
for i in range(len(world)):
    if i in groups: continue
    ids=[]; pending=[i]; groups[i]='pending'
    while pending:
        k=pending.pop(); ids.append(k)
        for j in adj[k]:
            if j not in groups: groups[j]='pending';pending.append(j)
    pts=[world[j] for j in ids]
    lo=[min(q[k] for q in pts) for k in range(3)]
    hi=[max(q[k] for q in pts) for k in range(3)]
    if lo[2]>.070: group='Head'
    elif hi[0]<-.120 and lo[2]>-.193: group='BrokenLid'
    elif lo[0]>-.075 and hi[0]<.149 and lo[1]>-.157 and hi[1]<.093 and lo[2]>-.418 and hi[2]<.113: group='Spring'
    else: group='Body'
    for j in ids: groups[j]=group
ground=min(q.z for q in world)
rot=Matrix.Rotation(-pi/2,3,'Z')
# The face is askew in the source; turn the complete toy toward the player
# without changing its proportions or rotating the head away from the coil.
aim=Matrix.Rotation(37*pi/180,3,'Z')
offset=Vector((.048,-.062,ground-.012))
def place(p): return rot@(p-offset)

pivots={
    'Body':Vector((.048,-.062,ground-.012)),
    'BrokenLid':Vector((-.131,-.063,-.176)),
    'Spring':Vector((.042,-.067,-.416)),
    'Head':Vector((.085,.019,.106)),
}
parts=[]
uvs=mesh.uv_layers.active.data
for key,pivot in pivots.items():
    faces=[f for f in mesh.polygons if groups[f.vertices[0]]==key]
    assert faces and all(all(groups[k]==key for k in f.vertices) for f in faces)
    ids=sorted({i for f in faces for i in f.vertices})
    idx={v:i for i,v in enumerate(ids)}
    loc=place(pivot)
    data=bpy.data.meshes.new(key)
    data.from_pydata([place(world[i])-loc for i in ids],[],[[idx[i] for i in f.vertices] for f in faces])
    data.update()
    lay=data.uv_layers.new(name='UVMap')
    for f,old in zip(data.polygons,faces):
        f.use_smooth=old.use_smooth
        for a,b in zip(f.loop_indices,old.loop_indices): lay.data[a].uv=uvs[b].uv
    o=bpy.data.objects.new(key,data)
    bpy.context.collection.objects.link(o)
    o.location=aim@loc
    o.rotation_euler=aim.to_euler()
    o.data.materials.append(mat)
    parts.append(o)
    print(key,len(ids),len(faces))
assert sum(len(o.data.polygons) for o in parts)==len(mesh.polygons)
assert sum(len(o.data.vertices) for o in parts)==len(mesh.vertices)
bpy.data.objects.remove(original,do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
fbx=ART/'JackSpring.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True, axis_forward='-Z',axis_up='Y',
   embed_textures=False,path_mode='RELATIVE',add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
old=fbx.with_suffix('.fbx.meta')
header,tail=old.read_text().split('  externalObjects:',1)
_,tail=tail.split('  materials:',1)
old.write_text(header+
    '  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+name+
    '\n    second: {fileID: 2100000, guid: '+guid(material.name)+', type: 2}\n  materials:'+tail)
