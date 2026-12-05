"""Normalize official pack extracts to editable Unity FBX with URP materials.

Usage: blender -b -P prepare.py -- /path/to/extract-parent
Expected subfolders: food, soviet, dusk-models, clutter (official ZIP layouts).
The delivered Unity assets do not need this script at runtime.
"""
import bpy
import bmesh
import csv
import json
import re
import shutil
import sys
import uuid
from mathutils import Vector
from pathlib import Path

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[2]
ART = PROJECT/'Assets/_Game/Art/Environment'
OUT = ART/'Stage04/RoomClutter'
SRC = Path(sys.argv[sys.argv.index('--')+1]).resolve()

USED = {
    'Dusk': {'Bottles','Tins','Mug','Calendar','CookingPot','GlassShards','Litter','Newspapers',
             'DecalCracks','DecalDirtPatch','DecalMold','DecalFootprints','DecalLeak'},
    'Soviet': {'RolyPolyDoll','RainbowSpring','ShockGum','StrawberryBag','BlueFaceMug','CoffeeTin','RedCoffeeMug'},
    'Everyday': {'Camcorder','CassettePlayer','CrushedCans','FoldedClothes','LavaLamp','PlushBunny',
                 'PowerDrill','RubberDuck','Shoebox','SodaBottle','SprayPaint','TissueBox'},
    'Food': {'Apple','AppleHalf','Bread','CheeseCut','Bowl','Plate','CupTea','Cookie','Egg','Onion',
             'BottleOil','CanOpen','Jam','Banana','FishBones','CupSaucer','CartonSmall','CakeBirthday'},
}

def guid(rel):
    return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/clutter-pass/'+str(rel)).hex

def meta(path, data):
    path.with_name(path.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(path.relative_to(OUT))+'\n'+data)

def clean(text):
    return '\n'.join(line.rstrip() for line in text.splitlines())+'\n'

def cap(value):
    return ''.join(w[0].upper()+w[1:] for w in re.split('[-_ ]',value) if w)

packs = {
    'Dusk': sorted((SRC/'dusk-models').rglob('*.fbx')),
    'Soviet': sorted((SRC/'soviet').rglob('*.glb')),
    'Everyday': sorted((SRC/'clutter/psx-everyday-clutter-free/glb').glob('*.glb')),
    'Food': sorted((SRC/'food/Models/GLB format').glob('*.glb')),
}
materials_base = (ART/'Childhood/Materials/Household.mat').read_text()
texture_base = (ART/'Childhood/Textures/Household.png.meta').read_text().split('TextureImporter:',1)[1]
fbx_base = (ART/'Stage04/Electronics/PleatedFloorLamp.fbx.meta').read_text()
fbx_base = 'ModelImporter:'+fbx_base.split('ModelImporter:',1)[1]
fbx_base = re.sub(r'  externalObjects:\n.*?(?=  materials:)', '  externalObjects:\n',fbx_base,flags=re.S)

def make_material(pack, key, image, imgfile=None, alpha=False):
    key = re.sub(r'[^a-zA-Z0-9_]+','_',key)
    bname = pack+'_'+key
    tex = OUT/'Textures'/(bname+'.png')
    mat = OUT/'Materials'/(bname+'.mat')
    if mat.exists(): return bname, guid(mat.relative_to(OUT))
    if imgfile and imgfile.exists():
        if imgfile.suffix.lower()=='.png':
            shutil.copyfile(imgfile,tex)
        else:
            loaded=bpy.data.images.load(str(imgfile))
            loaded.filepath_raw=str(tex);loaded.file_format='PNG';loaded.save()
    elif image:
        if image.packed_file and image.packed_file.data.startswith(bytes.fromhex('89504e470d0a1a0a')):
            tex.write_bytes(image.packed_file.data)
        else:
            image.filepath_raw=str(tex);image.file_format='PNG';image.save()
    else:
        raise ValueError(f'No base color image: {bname}')
    body=texture_base.replace('filterMode: 2','filterMode: 0')
    if alpha:
        body=body.replace('alphaUsage: 0','alphaUsage: 1').replace('alphaIsTransparency: 0','alphaIsTransparency: 1')
    meta(tex,clean('TextureImporter:'+body))
    body=materials_base.replace('m_Name: Household','m_Name: '+bname)
    body=body.replace('234e3be5998a6da458943e7adc84abdf',guid(tex.relative_to(OUT)))
    body=re.sub(r'- _BaseColor: .*','- _BaseColor: {r: 0.72, g: 0.68, b: 0.59, a: 1}' if pack=='Food' else
                 '- _BaseColor: {r: 0.9, g: 0.87, b: 0.81, a: 1}',body)
    body=re.sub(r'- _Color: .*','- _Color: {r: 0.9, g: 0.87, b: 0.81, a: 1}',body)
    body=re.sub(r'- _Smoothness: .*','- _Smoothness: 0.12',body)
    if alpha:
        body=body.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _ALPHATEST_ON')
        body=body.replace('RenderType: Opaque','RenderType: TransparentCutout').replace('m_CustomRenderQueue: -1','m_CustomRenderQueue: 2450')
        body=body.replace('_AlphaClip: 0','_AlphaClip: 1').replace('_Cull: 2','_Cull: 0').replace('_Cutoff: 0.5','_Cutoff: 0.23')
    mat.write_text(clean(body))
    meta(mat,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    return bname,guid(mat.relative_to(OUT))

def normalise(pack, source):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system='METRIC'
    if source.suffix=='.glb':
        bpy.ops.import_scene.gltf(filepath=str(source), import_pack_images=True)
    else:
        bpy.ops.import_scene.fbx(filepath=str(source))
    raw = source.stem.removeprefix('psx_prop_').removeprefix('psx_house_').removesuffix('_01')
    name = pack+cap(raw)
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.data.polygons]
    matrices={o.name:o.matrix_world.copy() for o in meshes}
    if not meshes: raise ValueError(source)
    bpy.ops.object.select_all(action='DESELECT')
    mat_links={}
    for o in meshes:
        o.animation_data_clear()
        o.parent=None
        o.matrix_world.identity()
        o.location=(0,0,0);o.rotation_euler=(0,0,0);o.scale=(1,1,1)
        if o.data.users>1: o.data=o.data.copy()
        o.data.transform(matrices[o.name])
        for m in o.data.materials:
            if not m or m.name in mat_links: continue
            original=m.name
            image=next((n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image),None) if m.use_nodes else None
            if pack=='Food':
                key='FoodPalette'
                file=SRC/'food/Models/GLB format/Textures/colormap.png'
            elif pack=='Everyday':
                key='ClutterPalette'
                file=SRC/'clutter/psx-everyday-clutter-free/textures/atlas.png'
            elif pack=='Dusk':
                key=original
                file=SRC/'dusk-models/DuskHousePSX/Textures'/(original+'.png')
            else:
                key=original
                file=None
            mat_name,mg=make_material(pack,key,image,file,'decal' in original or 'shards' in original or 'glass' in original)
            mat_links[original]=(mat_name,mg)
        o.select_set(True)
    active=meshes[0]
    bpy.context.view_layer.objects.active=active
    if len(meshes) > 1:
        bpy.ops.object.join()
    active.name=name
    active.data.name=name
    # Merge repeated linked slots to preserve batching on Unity's URP material.
    coords=[v.co.copy() for v in active.data.vertices]
    low=[min(c[i] for c in coords) for i in range(3)]
    high=[max(c[i] for c in coords) for i in range(3)]
    pivot=Vector(((low[0]+high[0])*.5,(low[1]+high[1])*.5,low[2]))
    for v in active.data.vertices: v.co-=pivot
    material_for_name = {}
    mapped_slots = []
    for m in active.data.materials:
        if not m or m.name not in mat_links:
            raise ValueError(f'Unmapped material in {name}')
        new_name = mat_links[m.name][0]
        if new_name not in material_for_name:
            material_for_name[new_name] = m
        mapped_slots.append(new_name)
    mapping = {n: i for i, n in enumerate(material_for_name)}
    polygon_materials = [mapping[mapped_slots[p.material_index]] for p in active.data.polygons]
    active.data.materials.clear()
    for new_name, material in material_for_name.items():
        material.name = new_name
        active.data.materials.append(material)
    for polygon, index in zip(active.data.polygons, polygon_materials):
        polygon.material_index = index
    bm = bmesh.new()
    bm.from_mesh(active.data)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    invalid = [face for face in bm.faces if face.calc_area() < 1e-8]
    if invalid:
        bmesh.ops.delete(bm, geom=invalid, context='FACES_ONLY')
    bm.to_mesh(active.data)
    bm.free()
    active.data.update()
    active.data.calc_loop_triangles()
    folder=OUT/pack;folder.mkdir(exist_ok=True)
    fbx=folder/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=False,mesh_smooth_type='OFF')
    links=''.join('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n'+
         f'      name: {mn}\n    second: {{fileID: 2100000, guid: {mg}, type: 2}}\n'
         for mn,mg in sorted(set(mat_links.values())))
    meta(fbx,clean(fbx_base.replace('  externalObjects:\n','  externalObjects:\n'+links if links else '  externalObjects: {}\n')))
    width,depth,height=[high[i]-low[i] for i in range(3)]
    if not active.data.uv_layers: raise ValueError(f'Missing UV {name}')
    return dict(name=name,pack=pack,width=width,height=height,depth=depth,triangles=len(active.data.loop_triangles),
                planned=cap(raw) in USED[pack],source=str(source.relative_to(SRC)),material_count=len(set(mat_links.values())))

def main():
    for path in [OUT,OUT/'Materials',OUT/'Textures',*(OUT/p for p in packs)]:
        path.mkdir(parents=True,exist_ok=True)
        meta(path,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    values=[normalise(pack,src) for pack,sources in packs.items() for src in sources]
    inventory=OUT/'Inventory.csv'
    with inventory.open('w',newline='') as f:
        out=csv.DictWriter(f, fieldnames=values[0].keys(), lineterminator='\n');out.writeheader();out.writerows(values)
    meta(inventory,'TextScriptImporter:\n  externalObjects: {}\n')
    for pack,files in packs.items():
        print('PACK',pack,len(files),flush=True)
    print('TOTAL',len(values),flush=True)
if __name__=='__main__': main()
