"""Blender import recipe for the exact supplied Tin Skate. Disable autoexec:
blender --disable-autoexec -b <original.blend> --python-exit-code 1 \
  --python SourceAssets/Enemies/ChildhoodII/import_tin_skate.py
"""
from pathlib import Path
import hashlib, bpy, bmesh, re, uuid
from math import pi
from mathutils import Matrix, Vector

ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art'
TEX=ART/'Textures'
MATS=ART/'Materials'
source=Path(bpy.data.filepath)
assert source.is_file()
digest=hashlib.sha256(source.read_bytes()).hexdigest()
assert digest=='24f8666e427708be02383e2c41512b83e07d3cb62b80f7f6a938c6f15e554c6e', digest
print('Tin Skate source SHA-256:',digest,flush=True)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(meshes)==1 and len(meshes[0].data.vertices)==4872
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

base=TEX/'TinSkate_Meshy_Base.jpg'
norm=TEX/'TinSkate_Meshy_Normal.png'
mask=TEX/'TinSkate_Meshy_MetalSmooth.png'
color,normals,orm=[images[k] for k in keys]
color.scale(1024,1024); store_image(color,base,'JPEG'); tex_meta(base,srgb=True)
normals.scale(640,640); store_image(normals,norm,'PNG'); tex_meta(norm,normal=True)
n=512
orm.scale(n,n)
m=list(orm.pixels)
combined=bpy.data.images.new('TinSkate metal + smoothness',n,n,alpha=True)
combined.colorspace_settings.name='Non-Color'
combined.alpha_mode='CHANNEL_PACKED'
data=[]
for i in range(0,len(m),4): data.extend((m[i+2],m[i+2],m[i+2],1-m[i+1]))
combined.pixels.foreach_set(data)
store_image(combined,mask,'PNG');tex_meta(mask)
name='TinSkate_Meshy'
mat.name=name
yaml=(MATS/'TinSkate_0.mat').read_text().replace('m_Name: TinSkate_0','m_Name: '+name)
yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(base.name), yaml)
for prop,p in (('_BumpMap',norm),('_MetallicGlossMap',mask)):
    yaml=yaml.replace(f'- {prop}:\n        m_Texture: {{fileID: 0}}',
                      f'- {prop}:\n        m_Texture: {{fileID: 2800000, guid: {guid(p.name)}, type: 3}}')
yaml=re.sub(r'(_(?:Metallic|Smoothness): ).*',lambda z:z.group(1)+'1',yaml)
material=MATS/(name+'.mat')
material.write_text(yaml)
meta(material,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

# The Meshy mesh is connected at the axles; use the outer tire envelopes,
# not a planar cut of the entire side of the car.
world=[original.matrix_world @ q.co for q in mesh.vertices]
ground=min(q.z for q in world)
rot=Matrix.Rotation(pi/2,3,'Z')
offset=Vector((.008,0,ground-.024))
factor=.515
def place(v):return (rot@(v-offset))*factor
wheels={
 'WheelRearL': (Vector((.693,.295,-.124)),Vector((0,1,0)),.204,.105),
 'WheelRearR': (Vector((.693,-.139,-.120)),Vector((0,-1,0)),.195,.078),
 'WheelFrontR':(Vector((-.387,-.278,-.145)),Vector((-.75,-.66,-.08)).normalized(),.186,.097)
}
def region(p):
    for name,(center,axis,r,depth) in wheels.items():
        d=p-center; ax=d.dot(axis)
        if -depth<ax<depth*1.35 and (d-ax*axis).length < r:
            return name
    return 'Body'
chosen=[region(sum((world[i] for i in p.vertices),Vector())/len(p.vertices)) for p in mesh.polygons]
rubber=bpy.data.materials.new('TinSkate_1')
parts=[]
luv=mesh.uv_layers.active.data
for key in ('Body',*wheels):
    wheel=wheels.get(key)
    loc=place(wheel[0]) if wheel else Vector()
    if wheel:
        ax=(rot@wheel[1]).normalized()
        up=Vector((0,0,1))
        fwd=ax.cross(up).normalized()
        basis=Matrix((ax,fwd,ax.cross(fwd))).transposed()
        # Stable local X axle, and upright local Z at rest on all three wheels.
        if (basis@Vector((0,0,1))).z<0:
            fwd=-fwd; basis=Matrix((ax,fwd,ax.cross(fwd))).transposed()
    else:
        basis=Matrix.Identity(3)
    inv=basis.transposed()
    faces=[p for p in mesh.polygons if chosen[p.index]==key]
    assert len(faces) > (4000 if key=='Body' else 150), (key,len(faces))
    ids=sorted({i for f in faces for i in f.vertices})
    idx={v:i for i,v in enumerate(ids)}
    data=bpy.data.meshes.new(key)
    data.from_pydata([inv@(place(world[i])-loc) for i in ids],[],[[idx[i] for i in p.vertices] for p in faces])
    data.update()
    lay=data.uv_layers.new(name='UVMap')
    data.materials.append(mat);data.materials.append(rubber)
    for f,oldf in zip(data.polygons,faces):
        f.use_smooth=oldf.use_smooth
        for a,b in zip(f.loop_indices,oldf.loop_indices):lay.data[a].uv=luv[b].uv
    # Close the back of a separated tire and the small axle contact in the hull.
    # Geometry remains UV-identical on every supplied triangle.
    bm=bmesh.new();bm.from_mesh(data)
    free=[e for e in bm.edges if e.is_boundary]
    caps=bmesh.ops.holes_fill(bm,edges=free,sides=0)['faces']
    layer=bm.loops.layers.uv.verify()
    for f in caps:
        f.material_index=1
        for l in f.loops:l[layer].uv=(l.vert.co.y*1.75+.47,l.vert.co.z*1.75+.18)
    bmesh.ops.triangulate(bm,faces=caps)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(data);bm.free()
    o=bpy.data.objects.new(key,data);bpy.context.collection.objects.link(o)
    o.location=loc;o.rotation_euler=basis.to_euler();parts.append(o)
    print(key,len(faces),'source faces',len(data.polygons),'total after caps',flush=True)
assert sum(chosen.count(k) for k in ('Body',*wheels))==10000
bpy.data.objects.remove(original,do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
fbx=ART/'TinSkate.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True, axis_forward='-Z',axis_up='Y',
   embed_textures=False,path_mode='RELATIVE',add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
old=fbx.with_suffix('.fbx.meta')
header,tail=old.read_text().split('  externalObjects:',1)
_,tail=tail.split('  materials:',1)
refs=''
for m in (name,rubber.name):
    refs+=('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+m+
    '\n    second: {fileID: 2100000, guid: '+guid(m+'.mat')+', type: 2}\n')
old.write_text(header+'  externalObjects:\n'+refs+'  materials:'+tail)
