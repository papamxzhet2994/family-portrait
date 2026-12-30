"""Re-export the three supplied .blend models, with Blender autoexec disabled:
blender --disable-autoexec -b <original.blend> --python-exit-code 1 \
    --python SourceAssets/Environment/Intro/AdamBedroom/ImportOwnerProps.py
"""
from pathlib import Path
import bpy
import hashlib
import math
import re
import uuid
from mathutils import Matrix

ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Assets/_Game/Resources/FamilyAlbumCut/Bedroom'
TEX=OUT/'OwnerTextures'
MATS=OUT/'OwnerMaterials'
SOURCE=Path(bpy.data.filepath)
DIGEST=hashlib.sha256(SOURCE.read_bytes()).hexdigest()
CONFIG={
    '03352299d9e23b2b6a07008ae8614d42c01dd3da3feccc9ecb597aa694b21e3e': ('DeskLamp',.430,math.radians(-90)),
    'bb44a08e8cf106e950425cae4a3441deaee350ca0401a52f009434bce0fd1e55': ('VeneerWardrobe',2.032,math.pi),
    '380376700271c74f0bed2b24fa3e283adf9b788b9ef922cda84bd64ae9eb18d7': ('Radiator',.615,math.pi),
}
NAME,height,turn=CONFIG[DIGEST]
print('EXPORT',NAME,DIGEST,flush=True)
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(objects)==1 and len(objects[0].data.materials)==1
obj=objects[0]
mesh=obj.data
assert mesh.uv_layers.active and len(mesh.polygons)>9500
ref=ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art/Materials/JackSpring_0.mat'
TEMPLATE=ref.read_text()
def guid(key):
    return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/adam-bedroom-owner-props/'+key).hex
def meta(path,contents):
    path.with_name(path.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(path.name)+'\n'+contents)
for directory in (TEX,MATS):
    directory.mkdir(exist_ok=True)
    meta(directory,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
def make_texture(image, suffix, format, size=None, normal=False, srgb=False):
    if size: image.scale(size,size)
    path=TEX/(NAME+suffix)
    image.filepath_raw=str(path)
    image.file_format=format
    image.save(quality=94)
    meta(path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 1\n'
         f'    sRGBTexture: {int(srgb)}\n  textureType: {int(normal)}\n'
         '  textureShape: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n'
         '    wrapU: 1\n    wrapV: 1\n')
    return path
images={i.name:i for i in bpy.data.images}
keys=(('texture_0.png','texture_0_normal.png','texture_0_metallic.png','texture_0_roughness.png')
      if NAME=='Radiator' else ('Image_0','Image_1','Image_2'))
assert all(images[k].packed_file for k in keys)
albedo=make_texture(images[keys[0]],'_Color.jpg','JPEG',768,srgb=True)
nmap=make_texture(images[keys[1]],'_Normal.png','PNG',512,normal=True)
n=384
maps=[images[k] for k in keys[2:]]
for atlas in maps: atlas.scale(n,n)
a=list(maps[0].pixels); b=list(maps[-1].pixels)
orm=bpy.data.images.new(NAME+'MetalSmooth',n,n,alpha=True)
orm.colorspace_settings.name='Non-Color'
orm.alpha_mode='CHANNEL_PACKED'
data=[]
for i in range(0,len(a),4):
    metal,rough=(a[i],b[i]) if len(maps)==2 else (a[i+2],a[i+1])
    data.extend((metal,metal,metal,1-rough))
orm.pixels.foreach_set(data)
packed=make_texture(orm,'_MetalSmooth.png','PNG')
def material(label,shade):
    mat=MATS/(label+'.mat')
    yaml=TEMPLATE.replace('m_Name: JackSpring_0','m_Name: '+label)
    keywords=['_METALLICSPECGLOSSMAP','_NORMALMAP'] if not shade else [
        '_EMISSION','_ENVIRONMENTREFLECTIONS_OFF','_SPECULARHIGHLIGHTS_OFF']
    yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:'+
        ''.join('\n  - '+k for k in keywords))
    yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(albedo.name), yaml)
    if not shade:
        for prop,path in (('_BumpMap',nmap),('_MetallicGlossMap',packed)):
            yaml=yaml.replace(f'- {prop}:\n        m_Texture: {{fileID: 0}}',
                              f'- {prop}:\n        m_Texture: {{fileID: 2800000, guid: {guid(path.name)}, type: 3}}')
    else:
        yaml=yaml.replace('- _EmissionMap:\n        m_Texture: {fileID: 0}',
            '- _EmissionMap:\n        m_Texture: {fileID: 2800000, guid: '+guid(albedo.name)+', type: 3}')
        yaml=re.sub(r'(_EmissionColor: )\{[^}]*\}',r'\1{r: 0.095, g: 0.066, b: 0.040, a: 1}',yaml)
    floats={'Metallic':0 if shade else 1,'Smoothness':.16 if shade else .78,
            'BumpScale':.60,'SpecularHighlights':0 if shade else 1,'EnvironmentReflections':0 if shade else 1}
    for prop,value in floats.items():
        yaml=re.sub(r'(_'+prop+r': ).*',lambda z:z.group(1)+str(value),yaml)
    mat.write_text(yaml)
    meta(mat,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    return mat
label='Owner'+NAME
materials=[material(label,False)]
mesh.materials[0].name=label
if NAME=='DeskLamp':
    shade='OwnerLampShade'
    mesh.materials.append(bpy.data.materials.new(shade))
    materials.append(material(shade,True))
    # Material separation on the same continuous mesh. Do not cut the top
    # or put a replacement fabric over the user's UVs.
    for p in mesh.polygons:
        z=sum((obj.matrix_world@mesh.vertices[i].co).z for i in p.vertices)/len(p.vertices)
        if z>.139:p.material_index=1
world=[obj.matrix_world@v.co for v in mesh.vertices]
flo=min(q.z for q in world); top=max(q.z for q in world)
rot=Matrix.Rotation(turn,3,'Z')
scale=height/(top-flo)
center=([.5*(min(q[i] for q in world)+max(q[i] for q in world)) for i in range(2)]
        if NAME!='DeskLamp' else [-.465,0])
if NAME=='VeneerWardrobe': offset=.019
elif NAME=='Radiator':offset=.006
else:offset=0
obj.matrix_world=Matrix.Identity(4)
for v,p in zip(mesh.vertices,world):
    p.x-=center[0]; p.y-=center[1];p.z-=flo
    if NAME=='DeskLamp' and p.x>.43:
        # Keep the trailing lead inside the desk footprint, without clipping it.
        p.x=.43+(p.x-.43)*.42
    p=rot@p*scale
    p.y+=offset
    p.z+=.018 if NAME=='Radiator' else .001 if NAME=='DeskLamp' else 0
    v.co=p
obj.name=label
mesh.name=label
bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
fbx=OUT/(NAME+'.fbx')
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True, axis_forward='-Z',axis_up='Y',
   embed_textures=False,path_mode='RELATIVE',add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
old=fbx.with_suffix('.fbx.meta')
header,tail=old.read_text().split('  externalObjects:',1)
_,tail=tail.split('  materials:',1)
refs=''
for p in materials:
    refs+=('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+p.stem+
    '\n    second: {fileID: 2100000, guid: '+guid(p.name)+', type: 2}\n')
old.write_text(header+'  externalObjects:\n'+refs+'  materials:'+tail)
