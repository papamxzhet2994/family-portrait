"""Blender import recipe for the exact supplied Seam Doll. Run with autoexec disabled:
blender --disable-autoexec -b <original.blend> --python-exit-code 1 \
  --python SourceAssets/Enemies/ChildhoodII/import_seam_doll.py
"""
from pathlib import Path
import hashlib, bpy, bmesh, re, uuid
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIIMinors/Art'
TEX=ART/'Textures'
MATS=ART/'Materials'
source=Path(bpy.data.filepath)
assert source.is_file()
digest=hashlib.sha256(source.read_bytes()).hexdigest()
assert digest=='f55254f41f57ceecb7323864e547fbc9804d7ef4f62ea83d00763edd7356c197', digest
print('Seam Doll source SHA-256:',digest,flush=True)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(meshes)==1 and len(meshes[0].data.vertices)==4962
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

base=TEX/'SeamDoll_Meshy_Base.jpg'
norm=TEX/'SeamDoll_Meshy_Normal.png'
mask=TEX/'SeamDoll_Meshy_MetalSmooth.png'
color,normals,orm=[images[k] for k in keys]
color.scale(1024,1024); store_image(color,base,'JPEG'); tex_meta(base,srgb=True)
normals.scale(640,640); store_image(normals,norm,'PNG'); tex_meta(norm,normal=True)
n=512
orm.scale(n,n)
m=list(orm.pixels)
combined=bpy.data.images.new('SeamDoll metal + smoothness',n,n,alpha=True)
combined.colorspace_settings.name='Non-Color'
combined.alpha_mode='CHANNEL_PACKED'
data=[]
for i in range(0,len(m),4): data.extend((m[i+2],m[i+2],m[i+2],1-m[i+1]))
combined.pixels.foreach_set(data)
store_image(combined,mask,'PNG');tex_meta(mask)
name='SeamDoll_Meshy'
mat.name=name
yaml=(MATS/'SeamDoll_0.mat').read_text().replace('m_Name: SeamDoll_0','m_Name: '+name)
yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
yaml=re.sub(r'fileID: 2800000, guid: [0-9a-f]{32}', 'fileID: 2800000, guid: '+guid(base.name), yaml)
for prop,p in (('_BumpMap',norm),('_MetallicGlossMap',mask)):
    yaml=yaml.replace(f'- {prop}:\n        m_Texture: {{fileID: 0}}',
                      f'- {prop}:\n        m_Texture: {{fileID: 2800000, guid: {guid(p.name)}, type: 3}}')
yaml=re.sub(r'(_(?:Metallic|Smoothness): ).*',lambda z:z.group(1)+'1',yaml)
material=MATS/(name+'.mat')
material.write_text(yaml)
meta(material,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

# Follow the photographed seam from the torso into the tilted head.
# Warp into seam space for a single bisect, then undo the warp precisely.
centerline=((-1,.033),(-.28,.032),(.32,.058),(.48,.039),(.60,-.030),(.78,-.079),(1,-.114))
def line(z):
    for (a,x),(b,y) in zip(centerline,centerline[1:]):
        if z<=b: return x+(y-x)*max(0,(z-a)/(b-a))
    return centerline[-1][1]
world=[original.matrix_world @ q.co for q in mesh.vertices]
ground=min(q.z for q in world)
top=max(q.z for q in world)
scale=.97/(top-ground)
def rest(p): return Vector((p.x*scale,p.y*scale,(p.z-ground)*scale+.015))
def smooth(a,b,x):
    t=min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)
def weight(q,left):
    h=q.z
    # Fold weights are strongest at the cuffs; the stitched middle is anchored.
    arm=(1-smooth(-.23,-.15,q.x))*(1-smooth(.53,.73,h)) if left else smooth(.169,.268,q.x)*(1-smooth(.52,.67,h))*smooth(.22,.37,h)
    foot=(1-smooth(.08,.38,h))*(1-arm)
    return arm,foot
cloth=bpy.data.materials.new('SeamDoll_0')
parts=[]
for left,key in ((True,'BodyLeft'),(False,'BodyRight')):
    bm=bmesh.new();bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    for q in bm.verts:
        p=world[q.index]
        q.co=(p.x-line(p.z),p.y,p.z)
    result=bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
         dist=.000005,plane_co=(0,0,0),plane_no=(1,0,0),clear_outer=left,clear_inner=not left)
    border=[e for e in result['geom_cut'] if isinstance(e,bmesh.types.BMEdge) and e.is_valid and e.is_boundary]
    assert border,(key,'no seam boundary')
    caps=bmesh.ops.holes_fill(bm,edges=border,sides=0)['faces']
    assert caps,(key,'open cut')
    assert all(not e.is_boundary for e in border),(key,'uncapped cut edge')
    uv=bm.loops.layers.uv.verify()
    for f in caps:
        f.material_index=1
        f.smooth=False
        for l in f.loops:
            l[uv].uv=(l.vert.co.y*1.17+.47,l.vert.co.z*1.15+.18)
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    for q in bm.verts:
        x,y,z=q.co
        q.co=rest(Vector((x+line(z),y,z)))
    pivot=Vector(((-.085 if left else .085),0,.41))
    for q in bm.verts: q.co-=pivot
    data=bpy.data.meshes.new(key);bm.to_mesh(data);bm.free()
    data.materials.append(mat);data.materials.append(cloth)
    o=bpy.data.objects.new(key,data);bpy.context.collection.objects.link(o);o.location=pivot;parts.append(o)
    o.shape_key_add(name='Basis',from_mix=False)
    stepping=o.shape_key_add(name='Step',from_mix=False)
    curling=o.shape_key_add(name='Curl',from_mix=False)
    for i,v in enumerate(data.vertices):
        q=v.co+pivot
        arm,foot=weight(q,left)
        stepping.data[i].co.y-=foot*.075 + arm*(.062 if left else -.034)
        stepping.data[i].co.z+=foot*.048 + arm*(.022 if left else .008)
        curling.data[i].co.x+=arm*(.073 if left else -.045)
        curling.data[i].co.y-=arm*.048+smooth(.58,.93,q.z)*.052
        curling.data[i].co.z+=arm*(.075 if left else .037)
    print(key,len(data.vertices),len(data.polygons),'cap faces',sum(f.material_index==1 for f in data.polygons))
bpy.data.objects.remove(original,do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
fbx=ART/'SeamDoll.fbx'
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
refs=''
for m in (name,cloth.name):
    refs+=('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+m+
    '\n    second: {fileID: 2100000, guid: '+guid(m+'.mat')+', type: 2}\n')
old.write_text(header+'  externalObjects:\n'+refs+'  materials:'+tail)
