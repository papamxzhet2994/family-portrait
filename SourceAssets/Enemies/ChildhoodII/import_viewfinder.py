"""Blender import recipe for the exact supplied Viewfinder. Disable autoexec:
blender --disable-autoexec -b <original.blend> --python-exit-code 1 \
  --python SourceAssets/Enemies/ChildhoodII/import_viewfinder.py
"""
from pathlib import Path
import hashlib, bpy, bmesh, re, uuid
from mathutils import Matrix, Vector

ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art'
TEX=ART/'Textures'
MATS=ART/'Materials'
source=Path(bpy.data.filepath)
assert source.is_file()
digest=hashlib.sha256(source.read_bytes()).hexdigest()
assert digest=='37290a58b21af85f42e118bfb413b7447388a7804b92c5f740fb7e55785e1c72', digest
print('Viewfinder source SHA-256:',digest,flush=True)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(meshes)==1 and len(meshes[0].data.vertices)==4908
original=meshes[0]
mesh=original.data
assert len(mesh.polygons)==10000 and mesh.uv_layers.active and len(original.data.materials)==1
mat=original.data.materials[0]
images={i.name:i for i in bpy.data.images}
keys=('Image_0','Image_1','Image_2')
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

base=TEX/'Viewfinder_Meshy_Base.jpg'
norm=TEX/'Viewfinder_Meshy_Normal.png'
mask=TEX/'Viewfinder_Meshy_MetalSmooth.png'
color,normals,orm=[images[k] for k in keys]
color.scale(1024,1024); store_image(color,base,'JPEG'); tex_meta(base,srgb=True)
normals.scale(640,640); store_image(normals,norm,'PNG'); tex_meta(norm,normal=True)
n=512
orm.scale(n,n)
m=list(orm.pixels)
combined=bpy.data.images.new('Viewfinder metal + smoothness',n,n,alpha=True)
combined.colorspace_settings.name='Non-Color'
combined.alpha_mode='CHANNEL_PACKED'
data=[]
for i in range(0,len(m),4): data.extend((m[i+2],m[i+2],m[i+2],1-m[i+1]))
combined.pixels.foreach_set(data)
store_image(combined,mask,'PNG');tex_meta(mask)
name='Viewfinder_Meshy'
mat.name=name
yaml=(MATS/'Viewfinder_0.mat').read_text().replace('m_Name: Viewfinder_0','m_Name: '+name)
yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(base.name), yaml)
for prop,p in (('_BumpMap',norm),('_MetallicGlossMap',mask)):
    yaml=yaml.replace(f'- {prop}:\n        m_Texture: {{fileID: 0}}',
                      f'- {prop}:\n        m_Texture: {{fileID: 2800000, guid: {guid(p.name)}, type: 3}}')
yaml=re.sub(r'(_(?:Metallic|Smoothness): ).*',lambda z:z.group(1)+'1',yaml)
material=MATS/(name+'.mat')
material.write_text(yaml)
meta(material,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

# Keep the entire remeshed optical assembly connected. A soft displacement
# moves the front barrel and glass together without cutting across the lens.
world=[original.matrix_world @ q.co for q in mesh.vertices]
ground=min(q.z for q in world)
top=max(q.z for q in world)
factor=.985/(top-ground)
offset=Vector((.002,-.006,ground-.024))
def place(v):return (v-offset)*factor
def smooth(a,b,x):
    t=min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)
original.name='Optics'
original.matrix_world=Matrix.Identity(4)
for vertex,source_point in zip(mesh.vertices,world):
    vertex.co=place(source_point)
original.shape_key_add(name='Basis',from_mix=False)
focus=original.shape_key_add(name='Focus',from_mix=False)
recoil=original.shape_key_add(name='Recoil',from_mix=False)
for i,p in enumerate(world):
    # Radial mask over the large lens, not the lower empty socket.
    r=((p.x-.122)**2+(p.z-.586)**2)**.5
    lens=(1-smooth(.171,.238,r))*(1-smooth(-.421,-.306,p.y))
    # The amber slide is a connected shape too; lift only the exposed portion.
    slide=smooth(.793,.893,p.z)*(1-smooth(.10,.23,abs(p.x+.10)))
    focus.data[i].co+=Vector((-.011*lens,-.038*lens,.018*slide))
    recoil.data[i].co+=Vector((.017*lens,.051*lens,-.007*slide))
bpy.ops.object.select_all(action='DESELECT')
original.select_set(True);bpy.context.view_layer.objects.active=original
fbx=ART/'Viewfinder.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True, axis_forward='-Z',axis_up='Y',
   embed_textures=False,path_mode='RELATIVE',add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
old=fbx.with_suffix('.fbx.meta')
header,tail=old.read_text().split('  externalObjects:',1)
_,tail=tail.split('  materials:',1)
tail=tail.replace('importBlendShapes: 0','importBlendShapes: 1')
# Generic keeps the blend shapes on a SkinnedMeshRenderer even without animation clips.
tail=tail.replace('  animationType: 0','  animationType: 2')
if 'blendShapeNormalImportMode:' not in tail:
    tail=tail.replace('    tangentImportMode: 3','    tangentImportMode: 3\n    blendShapeNormalImportMode: 2')
refs=('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+name+
      '\n    second: {fileID: 2100000, guid: '+guid(name+'.mat')+', type: 2}\n')
old.write_text(header+'  externalObjects:\n'+refs+'  materials:'+tail)
