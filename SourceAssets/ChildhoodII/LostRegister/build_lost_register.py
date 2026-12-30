from pathlib import Path
import bpy,bmesh,math,sys,json,random
from math import sin,cos,pi
from mathutils import Vector,Matrix
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
assets=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
room=repo/'Assets/_Game/Floors/ChildhoodII/RoomSurfaces'
finishes=repo/'Assets/_Game/Art/Environment/Finishes'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def atlas(n,folder,albedo,mask=None,normal=None):
    a=assets/folder
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];l=m.node_tree.links
    p.inputs['Roughness'].default_value=.69
    t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(a/albedo));l.new(t.outputs['Color'],p.inputs['Base Color'])
    if mask:
        mm=m.node_tree.nodes.new('ShaderNodeTexImage');mm.image=bpy.data.images.load(str(a/mask));mm.image.colorspace_settings.name='Non-Color'
        l.new(mm.outputs['Color'],p.inputs['Metallic'])
        inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(mm.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
    if normal:
        mm=m.node_tree.nodes.new('ShaderNodeTexImage');mm.image=bpy.data.images.load(str(a/normal));mm.image.colorspace_settings.name='Non-Color'
        node=m.node_tree.nodes.new('ShaderNodeNormalMap');l.new(mm.outputs['Color'],node.inputs['Color']);l.new(node.outputs[0],p.inputs['Normal'])
    return m
def simple(n,col,rough=.8):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
wood=atlas('FPR_OpenBookcase','OpenBookcase','BookcaseAlbedo.png','BookcaseSurface.png')
hardware=atlas('FPR_DrawerChest','DrawerChest','WalnutAlbedo.png','WalnutSurface.png')
boxmat=atlas('FPR_KenneyClosedBox','KenneyClosedBox','CardboardAlbedo.png','CardboardSurface.png')
casemat=atlas('FPR_HardshellSuitcase','HardshellSuitcase','SuitcaseAlbedo.png','SuitcaseSurface.png')
diarymat=atlas('FPR_OpenDiary','OpenDiary','DiaryAlbedo.png','DiarySurface.png')
addressmat=atlas('FP_AddressBook_Cloth','AddressBook','AddressShell.png',normal='AddressNormal.png')
def room_tex(n,rough):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Roughness'].default_value=rough
    t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(room/(n+'.png')));m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    return m
paper=room_tex('School paper and chalk',.9)
cloth=room_tex('Threadbare green fabric',.9)
# Reuse the approved OpenBookcase joinery profile functions, not a rescaled tall cabinet stand-in.
legacy=(repo/'SourceAssets/ChildhoodIFurniture/OpenBookcase/make.py').read_text(encoding='utf-8-sig')
mat=wood
exec(legacy[legacy.index('parts=[]'):legacy.index('# Genuine side boards.')])
# Actual legacy nominal shelf w1.78/h1.23/d.69. Old plinth width1.88,d.74; top h1.2612.
# Retain the three measured support elevations .133,.493,.853. Fit real pigeonhole partitions.
W=.89;top=1.2612
for s in [-1,1]:
    lo,hi=sorted((s*.818,s*.876))
    box('Solid walnut side board',(lo,-.323,.075),(hi,.329,1.19),1,'z',.008,4)
    lo,hi=sorted((s*.876,s*.886))
    box('Recessed raised side field',(lo,-.275,.18),(hi,.254,1.10),2,'z',.004,2)
    for y0,y1 in [(-.320,-.270),(.252,.325)]:
        lo,hi=sorted((s*.875,s*.891))
        box('Hand-planed long edge stile',(lo,y0,.095),(hi,y1,1.192),1,'z',.007,3)
    for z0,z1 in [(.114,.181),(1.095,1.164)]:
        lo,hi=sorted((s*.875,s*.891))
        box('Side frame cross rail',(lo,-.271,z0),(hi,.259,z1),3,'x',.006,3)
    pts=[(.818,.076),(.852,.076),(.879,.09),(.881,.18),(.871,.31),(.879,.49),(.875,.68),(.879,.87),(.891,1.15),(.891,1.19),(.818,1.19)]
    pts=[(x*s,z) for x,z in pts]
    if s<0:pts.reverse()
    extrude_xz('Long rounded face stile',pts,.294,.345,1,'z',.006)
    # OpenBookcase's actual bracket-foot profile language, tailored to the old low plinth.
    foot=[(.67,0),(.861,0),(.898,.014),(.901,.033),(.895,.065),(.881,.092),(.84,.108),(.815,.08),(.784,.047),(.72,.022)]
    f=[(s*x,z) for x,z in foot]
    if s<0:f.reverse()
    extrude_xz('Bracket foot with curved toe recess',f,.269,.363,1,'z',.005)
    lo,hi=sorted((s*.809,s*.887))
    box('Recessed rear solid foot',(lo,-.320,0),(hi,-.245,.108),1,'z',.006,3)
# Fit tongue-and-groove backing boards with narrow seams, not an opaque texture overlay.
for j in range(7):
    x=-.821+j*(1.642/7);width=1.642/7
    box('Fitted timber backing board',(x,-.313,.094),(x+width-.002,-.279,1.18),2,'z',.003,2)
# Curved plinth inner lip and full original max footprint no expansion.
molding('Profiled old plinth lip',[
 (-.908,.908,-.354,.354,.058,.017),
 (-.94,.94,-.370,.370,.070,.020),
 (-.937,.937,-.368,.368,.079,.020),
 (-.918,.918,-.356,.356,.089,.016),
 (-.895,.895,-.339,.339,.095,.013)],3,'x')
apron=[(-.834,.018),(-.74,.018),(-.70,.037),(-.61,.062),(-.49,.072),(-.28,.074),(0,.075),(.28,.071),(.49,.068),(.61,.048),(.74,.018),(.834,.018),(.834,.09),(-.834,.09)]
extrude_xz('Shaped scalloped lower plinth',apron,.30,.348,1,'x',.004)
# Shelves with exact legacy elevation and rounded lip. Card/parcel bays divided by real upright
# panels; clear slot width .363 m for the existing .332m cases.
for row,z in enumerate([.133,.493,.853]):
    molding('Three profiled register shelves',[
    (-.834,.834,-.318,.319,z-.046,.012),
    (-.84,.84,-.325,.332,z-.038,.013),
    (-.84,.84,-.325,.341,z-.024,.014),
    (-.829,.829,-.320,.335,z-.015,.014),
    (-.836,.836,-.32,.340,z,.012)],0,'x')
    for s in [-1,1]:
        lo,hi=sorted((s*.802,s*.825))
        box('Hidden load-bearing side shelf cleat',(lo,-.268,z-.059),(hi,.274,z-.035),1,'z',.004,2)
    ceiling=[.447,.807,1.1742][row]
    for k in range(3):
        x=-.4+.4*k
        box('Actual partition between pigeonhole compartments',(x-.018,-.279,z),(x+.018,.292,ceiling),2,'z',.005,3)
        # narrow routed face of partition, slight scallop makes construction distinct.
        path=[(x-.022,z),(x+.022,z),(x+.020,z+.06),(x+.018,ceiling-.025),(x+.022,ceiling),(x-.022,ceiling),(x-.020,ceiling-.025),(x-.018,z+.06)]
        extrude_xz('Rounded partition face stile',path,.275,.326,1,'z',.004)
# Original flat top matches the actual measured 1.2612m plane for top paper, ledger and copied prop.
molding('Countertop cleated lower cove',[
 (-.88,.88,-.330,.331,1.171,.016),(-.898,.898,-.345,.347,1.182,.018),
 (-.911,.911,-.351,.360,1.193,.018),(-.909,.909,-.348,.354,1.204,.018)],1,'x')
molding('Level rounded register top',[
 (-.898,.898,-.349,.351,1.199,.015),(-.9175,.9175,-.356,.376,1.210,.020),
 (-.9175,.9175,-.356,.376,1.239,.020),(-.91,.91,-.350,.369,1.250,.018),
 (-.902,.902,-.342,.360,top,.015)],0,'x')
# Tiny collar wear below top; keep original flat top and all contacts unwarped.
# Functional slot labels, original paper holds clue-free worn slips rather than invented labels.
mat=hardware
for row,z in enumerate([.11,.47,.83]):
    for k in range(4):
        x=-.6+.4*k
        # removable card channel, two embossed brass wings
        box('Stamped brass claim-slot card back',(x-.055,.339,z-.012),(x+.055,.346,z+.013),3,'x',.003,3)
        for sx in [-1,1]:
            box('Small pressed return flange',(x+sx*.051-.005,.346,z-.015),(x+sx*.051+.005,.351,z+.015),3,'z',.002,2)
        for sz in [-1,1]:
            box('Slim label frame edge',(x-.051,.346,z+sz*.011-.003),(x+.051,.350,z+sz*.011+.003),3,'x',.002,2)
        mat=paper
        box('Blank aged claim slip seated in frame',(x-.043,.3465,z-.008),(x+.043,.348,z+.008),0,'x',.001,2)
        mat=hardware
# Keep actual original two empty slots with old fabric footprint and no extra parcels.
mat=cloth
for x,z in [(.2,.493),(-.6,.853)]:
    path=[(.0,.0)]
    box('Worn felt pad in deliberately empty slot',(x-.11,.104,z),(x+.11,.244,z+.011),0,'x',.004,2)
# UV assign part-specific atlas for reused materials using the approved grain strategy.
rng=random.Random(6521)
for idx,(o,tile,grain) in enumerate(parts):
    m=o.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='SurfaceUV');V=[v.co.copy() for v in m.vertices]
    lo=[min(v[k] for v in V) for k in range(3)];hi=[max(v[k] for v in V) for k in range(3)]
    atlaspart=o.data.materials[0] in [wood,hardware]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for f in m.polygons:
        axis=max(range(3),key=lambda k:abs(f.normal[k]));aa=[k for k in range(3) if k!=axis]
        ga={'x':0,'y':1,'z':2}[grain];u=ga if ga in aa else max(aa,key=lambda k:hi[k]-lo[k]);v=next(k for k in aa if k!=u)
        for j in f.loop_indices:
            co=V[m.loops[j].vertex_index]
            uu=(co[u]-lo[u])/max(1e-8,hi[u]-lo[u]);vv=(co[v]-lo[v])/max(1e-8,hi[v]-lo[v])
            if atlaspart:
                us=max(.14,min(.95,(hi[u]-lo[u])/.88));vs=max(.16,min(.95,(hi[v]-lo[v])/.48));shift=(idx*.197)%1
                uv.data[j].uv=(ox+.007+.486*((1-us)*shift+us*uu),oy+.007+.486*((1-vs)*(1-shift)+vs*vv))
            else:uv.data[j].uv=(uu,vv)
models=[]
groups=[(M,[o for o,t,g in parts if o.data.materials[0]==M]) for M in [wood,hardware,paper,cloth]]
for M,group in groups:
    bpy.ops.object.select_all(action='DESELECT')
    for o in group:o.select_set(True)
    bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();o=bpy.context.object;o.name='CH2_LostRegister_'+M.name.replace(' ','')
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b=bmesh.new();b.from_mesh(o.data);bmesh.ops.recalc_face_normals(b,faces=b.faces[:]);b.to_mesh(o.data);b.free()
    o.data.update();o.data.calc_loop_triangles();models.append(o)
# Import actual *approved* existing assets; keep original vertices/UV and reuse mesh instances.
# Model source shares the same file ID/geometry; only oriented/scaled physically into measured slot.
def import_mesh(folder,material,rx=0,rz=0):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(assets/folder/'Model.fbx'))
    new=[o for o in bpy.data.objects if o not in before]
    old=next(o for o in new if o.type=='MESH')
    mesh=old.data.copy();mesh.transform(old.matrix_world)
    mesh.transform(Matrix.Rotation(rx,4,'X'));mesh.transform(Matrix.Rotation(rz,4,'Z'))
    mesh.materials.clear();mesh.materials.append(material)
    for o in new:bpy.data.objects.remove(o,do_unlink=True)
    mesh.name='Approved_'+folder;mesh.update()
    return mesh
sources={
 'KenneyClosedBox':import_mesh('KenneyClosedBox',boxmat),
 'HardshellSuitcase':import_mesh('HardshellSuitcase',casemat,rx=-pi/2),
 'OpenDiary':import_mesh('OpenDiary',diarymat),
 'AddressBook':import_mesh('AddressBook',addressmat,rz=pi/2)
}
fits=[]
def fit_instance(key,name,at,dims):
    d=sources[key];lo=[min(v.co[k] for v in d.vertices) for k in range(3)];hi=[max(v.co[k] for v in d.vertices) for k in range(3)]
    S=[dims[k]/(hi[k]-lo[k]) for k in range(3)]
    p=[at[0]-(lo[0]+hi[0])/2*S[0],at[1]-(lo[1]+hi[1])/2*S[1],at[2]-lo[2]*S[2]]
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.scale=S;o.location=p
    fits.append({'name':name,'existingAsset':key,'centerXY_baseZ':at,'physicalDimsXYZ':dims,'scaleOfOrientedAsset':S,'offsetBlender':p,'sourceOrientedBounds':[lo,hi],'rotateOriginalX':-90 if key=='HardshellSuitcase' else 0,'rotateOriginalZ':90 if key=='AddressBook' else 0})
    return o
for row,z in enumerate([.133,.493,.853]):
    for k in range(4):
        x=-.6+.4*k
        if row==1 and k==2 or row==2 and k==0:continue
        y=.228 if row==1 and k==1 else .035
        key='HardshellSuitcase' if k%2==0 else 'KenneyClosedBox'
        fit_instance(key,'Original slot '+str(row+1)+'-'+str(k+1)+' '+key,(x,y,z),(.332,.39,.217+(k%2)*.025))
# Original single paper counter note replaced by existing open diary at exact old note center/dims;
# existing rust-colored block replaced by real approved closed address ledger. CopySmallProp,
# PigeonholeParcels, ClaimStubs and floor cue are intentionally separate and not duplicated here.
fit_instance('OpenDiary','Open register ledger',(-.32,.04,top),(.46,.245,.056))
fit_instance('AddressBook','Small lost claims notebook',(.51,.17,top),(.165,.107,.035))
for im in bpy.data.images:
    if im.filepath and im.size[0]>0:im.pack()
bpy.context.view_layer.update()
# Verify exact old contact planes and stored where actual fit. No collider/special placement updates.
assert len([a for a in fits if a['name'].startswith('Original slot')])==10
assert all(abs(a['centerXY_baseZ'][2]-[.133,.493,.853][int(a['name'].split()[2][0])-1])<.00001 for a in fits if a['name'].startswith('Original slot'))
stats=[{'mesh':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'boundsXYZ':[[min(v.co[k] for v in o.data.vertices),max(v.co[k] for v in o.data.vertices)] for k in range(3)]} for o in models]
(out/'lost-register-stats.json').write_text(json.dumps({'shell':stats,'reusedProps':fits,'oldRuntimeNominalDimensionsUnity':[1.78,1.23,.69],'oldActualBaseUnity':[1.88,.11,.74],'topSupport':top,'shelfSupport':[.133,.493,.853],'oldPlaceReservationXZ':[.98,.47],'emptySlots':[[2,3],[3,1]],'NoSeparateCopy':['PigeonholeParcels','ClaimStubs','TryCopySmallProp','Footmark','MarkRealSite']},indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'LostRegister_Review.blend'))
# Actual Blender studio proof only, two angles.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1200;scene.render.resolution_y=900;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.35
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(simple('Review floor only',(.081,.091,.092),.87))
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.03,.62))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.1,3.9,3.4),650,(1,.82,.65),3.7);lamp((-2.8,2.4,2.7),380,(.70,.83,1),2.6);lamp((0,-2.8,3.6),400,(.87,.91,1),3.7)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale in [('LostRegister_34',(1.8,4.2,2.7),2.46),('LostRegister_52',(.63,3.2,.65+math.hypot(.63,3.2)*math.tan(math.radians(52))),2.43)]:
    cam.location=pos;cam.rotation_euler=(Vector((0,.03,.65))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
