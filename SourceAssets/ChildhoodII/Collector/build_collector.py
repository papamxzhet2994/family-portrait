from pathlib import Path
import bpy,bmesh,math,sys,json,random
from math import sin,cos,pi
from mathutils import Vector,Matrix
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
assets=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
room=repo/'Assets/_Game/Floors/ChildhoodII/RoomSurfaces'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def atlas(n,folder,albedo,mask):
    a=assets/folder;m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];l=m.node_tree.links
    t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(a/albedo));l.new(t.outputs['Color'],p.inputs['Base Color'])
    mm=m.node_tree.nodes.new('ShaderNodeTexImage');mm.image=bpy.data.images.load(str(a/mask));mm.image.colorspace_settings.name='Non-Color'
    l.new(mm.outputs['Color'],p.inputs['Metallic']);inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(mm.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
    return m
def simple(n,col,rough=.8):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
wood=atlas('FPR_CornerDisplayCabinet_Wood','CornerDisplayCabinet','WalnutAlbedo.png','WalnutSurface.png')
hardware=atlas('FPR_DrawerChest','DrawerChest','WalnutAlbedo.png','WalnutSurface.png')
paper=bpy.data.materials.new('School paper and chalk');paper.use_nodes=True;p=paper.node_tree.nodes['Principled BSDF'];p.inputs['Roughness'].default_value=.9;t=paper.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(room/'School paper and chalk.png'));paper.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
materials={}
for n,A,S in [
 ('StackingRings','ToyLacquer.png','ToySurface.png'),
 ('TinToyRobot','TinAlbedo.png','TinSurface.png'),
 ('ToyDrum','DrumAlbedo.png','DrumSurface.png'),
 ('WoodToyTrain','TrainAlbedo.png','TrainSurface.png'),
 ('RecordSleeve','SleeveArt.png','SleeveSurface.png'),
 ('FilmCamera','CameraAlbedo.png','CameraSurface.png'),
 ('PocketRadio','RadioAlbedo.png','RadioSurface.png'),
 ('Satchel','SatchelAlbedo.png','SatchelSurface.png'),
 ('KenneyClosedBox','CardboardAlbedo.png','CardboardSurface.png'),
 ('ToyTrunk','TrunkAlbedo.png','TrunkSurface.png'),
 ('HardshellSuitcase','SuitcaseAlbedo.png','SuitcaseSurface.png')
]:materials[n]=atlas('FPR_'+n,n,A,S)
mat=wood
legacy=(repo/'SourceAssets/ChildhoodIFurniture/OpenBookcase/make.py').read_text(encoding='utf-8-sig')
exec(legacy[legacy.index('parts=[]'):legacy.index('# Genuine side boards.')])
# Actual source nominal 1.91×1.71×.65 (base 2.01×.70, top .99*1.71+.0435=1.7364).
# Preserve original open horizontal 3 display shelves and twelve independent stands.
H=1.7364
for s in [-1,1]:
    lo,hi=sorted((s*.885,s*.946))
    box('Display cabinet solid side return',(lo,-.302,.083),(hi,.305,1.665),1,'z',.008,4)
    lo,hi=sorted((s*.946,s*.954))
    box('Routed side field',(lo,-.255,.22),(hi,.256,1.568),2,'z',.005,3)
    for y0,y1 in [(-.300,-.253),(.252,.300)]:
        lo,hi=sorted((s*.948,s*.959))
        box('Narrow framed side stile',(lo,y0,.11),(hi,y1,1.66),1,'z',.006,3)
    for z0,z1 in [(.144,.202),(.868,.922),(1.581,1.645)]:
        lo,hi=sorted((s*.945,s*.959))
        box('Raised old panel rail',(lo,-.258,z0),(hi,.259,z1),3,'x',.005,3)
    # Cabinet display cabinet's traditional shaped stile/crown, no bulky shelf partitions.
    st=[(.883,.084),(.93,.084),(.948,.10),(.960,.22),(.948,.42),(.947,.65),(.950,.89),(.948,1.10),(.958,1.38),(.959,1.59),(.971,1.66),(.883,1.66)]
    st=[(s*x,z) for x,z in st]
    if s<0:st.reverse()
    extrude_xz('Routed standing front stile',st,.274,.324,1,'z',.006)
    foot=[(.74,0),(.93,0),(.956,.01),(.961,.029),(.953,.055),(.949,.08),(.90,.106),(.872,.08),(.838,.054),(.79,.026)]
    foot=[(s*x,z) for x,z in foot]
    if s<0:foot.reverse()
    extrude_xz('Traditional carved bracket foot',foot,.255,.340,1,'z',.005)
    lo,hi=sorted((s*.878,s*.95))
    box('Grounded rear heel',(lo,-.31,0),(hi,-.23,.105),1,'z',.006,3)
# Distinct aged museum-like cabinet back instead of twelve pigeonholes.
for i in range(7):
    x=-.893+i*1.786/7;wx=1.786/7-.0015
    box('Recessed fitted display backing', (x,-.306,.092),(x+wx,-.266,1.661),2,'z',.003,2)
molding('Dark molded lower plinth',[
 (-.975,.975,-.337,.337,.050,.016),(-1.005,1.005,-.35,.35,.064,.021),
 (-1.005,1.005,-.35,.35,.079,.021),(-.982,.982,-.337,.337,.091,.017),
 (-.957,.957,-.321,.321,.103,.015)],3,'x')
apron=[(-.931,.017),(-.83,.017),(-.78,.036),(-.68,.065),(-.56,.075),(0,.079),(.56,.073),(.68,.056),(.78,.032),(.83,.017),(.931,.017),(.931,.104),(-.931,.104)]
extrude_xz('Hand-shaped solid plinth fascia',apron,.285,.331,1,'x',.005)
shelves=[.1445,.6345,1.1245]
for z in shelves:
    molding('Level three profiled collection shelves',[
    (-.913,.913,-.302,.309,z-.049,.015),(-.92,.92,-.308,.322,z-.040,.017),
    (-.918,.918,-.307,.331,z-.024,.018),(-.906,.906,-.300,.319,z-.013,.015),(-.913,.913,-.301,.325,z,.014)],0,'x')
    for s in [-1,1]:
        lo,hi=sorted((s*.866,s*.889))
        box('Shelf support cleat',(lo,-.242,z-.064),(hi,.256,z-.039),1,'z',.004,2)
# Hand-routed shaped crown, top remains level for existing (conditional) borrowed prop.
fascia=[(-.938,1.598),(-.87,1.605),(-.78,1.625),(-.48,1.641),(0,1.65),(.48,1.641),(.78,1.625),(.87,1.605),(.938,1.598),(.938,1.676),(-.938,1.676)]
extrude_xz('Scalloped old display crown fascia',fascia,.270,.327,1,'x',.005)
molding('Carved dark crown cove',[
 (-.933,.933,-.323,.328,1.661,.016),(-.949,.949,-.335,.338,1.673,.019),
 (-.976,.976,-.344,.351,1.685,.021),(-.9825,.9825,-.344,.354,1.695,.022)],1,'x')
molding('Flat display cabinet crown',[
 (-.972,.972,-.337,.349,1.689,.021),(-.9825,.9825,-.3365,.3565,1.701,.021),
 (-.9825,.9825,-.3365,.3565,1.724,.021),(-.968,.968,-.328,.348,H,.019)],0,'x')
# Old plinth in each slot is .277×.101×.335; 3 empty plinths remain with their actual unfilled space.
# Model as cast wooden plinth with real routed raised profile and bronze/paper inventory holder.
plinthTop=[]
for row,z in enumerate(shelves):
    for k in range(4):
        x=-.66+.44*k;y=.145;top=z+.105
        mat=wood
        molding('Individual routed collection base',[
          (x-.129,x+.129,y-.153,y+.153,z,.013),
          (x-.1385,x+.1385,y-.1675,y+.1675,z+.012,.015),
          (x-.136,x+.136,y-.164,y+.164,z+.027,.014),
          (x-.123,x+.123,y-.152,y+.152,z+.045,.012),
          (x-.132,x+.132,y-.161,y+.161,z+.060,.014),
          (x-.135,x+.135,y-.164,y+.164,z+.087,.015),
          (x-.129,x+.129,y-.156,y+.156,top,.013)],2 if (row+k)%2 else 1,'x')
        mat=hardware
        box('Pressed aged brass inventory-card frame',(x-.071,.309,z+.044),(x+.071,.315,z+.083),3,'x',.003,3)
        mat=paper
        box('Blank old inventory slip',(x-.060,.315,z+.051),(x+.060,.3165,z+.076),0,'x',.001,2)
        if row==2 and k==1:
            # Very thin record sleeve is actually supported by a pair of brass retaining strips.
            mat=hardware
            box('Record display rear retaining rail',(x-.09,.268,top-.001),(x+.09,.277,top+.011),3,'x',.002,2)
            box('Record display front retaining rail',(x-.09,.290,top-.001),(x+.09,.298,top+.009),3,'x',.002,2)
        plinthTop.append({'row':row,'col':k,'x':x,'depthY':y,'top':top,'empty':(k+row)%4==2})
# The separate old MountCases corner gets two actual props and three individual toy rings.
# All ring shapes preserve original radius IDs and are seated on cases (no floor pickup).
# Extract the exact approved turned ring profiles from existing StackingRings mesh through material/geometry selection below.
shellParts=parts[:]
def uv_regular(parts):
    for idx,(o,tile,grain) in enumerate(parts):
        m=o.data
        while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
        uv=m.uv_layers.new(name='SurfaceUV');V=[v.co.copy() for v in m.vertices]
        lo=[min(v[k] for v in V) for k in range(3)];hi=[max(v[k] for v in V) for k in range(3)];atlaspart=o.data.materials[0] in [wood,hardware]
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
uv_regular(parts)
groups=[(M,[o for o,t,g in parts if o.data.materials[0]==M]) for M in [wood,hardware,paper]]
models=[]
for M,group in groups:
    bpy.ops.object.select_all(action='DESELECT')
    for o in group:o.select_set(True)
    bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();o=bpy.context.object;o.name='CH2_CollectorShelf_'+M.name.replace(' ','')
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b=bmesh.new();b.from_mesh(o.data);bmesh.ops.recalc_face_normals(b,faces=b.faces[:]);b.to_mesh(o.data);b.free()
    o.data.update();o.data.calc_loop_triangles();models.append(o)
def import_mesh(folder,rx=0,rz=0):
    before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(assets/folder/'Model.fbx'))
    new=[o for o in bpy.data.objects if o not in before];old=next(o for o in new if o.type=='MESH')
    mesh=old.data.copy();mesh.transform(old.matrix_world);mesh.transform(Matrix.Rotation(rx,4,'X'));mesh.transform(Matrix.Rotation(rz,4,'Z'))
    mesh.materials.clear();mesh.materials.append(materials[folder])
    for o in new:bpy.data.objects.remove(o,do_unlink=True)
    mesh.name='Approved_'+folder;mesh.update();return mesh
sources={}
for n in materials:sources[n]=import_mesh(n,rx=-pi/2 if n in ('RecordSleeve','HardshellSuitcase') else 0)
fits=[]
def fit_instance(key,name,at,dims,uniform=True,studioOffset=0):
    d=sources[key];lo=[min(v.co[k] for v in d.vertices) for k in range(3)];hi=[max(v.co[k] for v in d.vertices) for k in range(3)]
    S=[dims[k]/(hi[k]-lo[k]) for k in range(3)]
    if uniform:S=[min(S)]*3
    P=[at[0]-(lo[0]+hi[0])/2*S[0],at[1]-(lo[1]+hi[1])/2*S[1],at[2]-lo[2]*S[2]]
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.scale=S;o.location=(P[0]+studioOffset,P[1],P[2])
    fits.append({'name':name,'existingAsset':key,'centerXY_baseZ':at,'maxPhysicalDimsXYZ':dims,'actualDimsXYZ':[(hi[k]-lo[k])*S[k] for k in range(3)],'scaleOfOrientedAsset':S,'offsetBlender':P,'sourceOrientedBounds':[lo,hi],'rotateOriginalX':-90 if key in ('RecordSleeve','HardshellSuitcase') else 0,'studioOffsetOnly':studioOffset,'uniformScale':uniform})
    return o
# Original style of orb vs ring is reinterpreted as memory objects in a coherent old collector
# gallery; every occupied stand still has only one thing. Three empty bases remain truly empty.
items={(0,0):'StackingRings',(0,1):'PocketRadio',(0,3):'FilmCamera',(1,0):'Satchel',(1,2):'WoodToyTrain',(1,3):'TinToyRobot',(2,1):'RecordSleeve',(2,2):'ToyDrum',(2,3):'KenneyClosedBox'}
for t in plinthTop:
    r,k=t['row'],t['col']
    if t['empty']:assert (r,k) not in items;continue
    key=items[(r,k)];dims=(.242,.265,.29) if (r+k)%2 else (.218,.216,.254)
    # A shelf deep enough to hold items is occluding centrally positioned pieces from the 52-degree camera.
    # Align their real FRONT edges just inside the original shelf lip, rather than enlarging stand or room footprint.
    d=sources[key];lo=[min(v.co[q] for v in d.vertices) for q in range(3)];hi=[max(v.co[q] for v in d.vertices) for q in range(3)]
    fit=min(dims[q]/(hi[q]-lo[q]) for q in range(3));depth=(hi[1]-lo[1])*fit
    fy=.292-depth/2 if key!='RecordSleeve' else .2835
    fit_instance(key,'Collector display '+str(r+1)+'-'+str(k+1)+' '+key,(t['x'],fy,t['top']),dims,True)
# Two separate corner cases, original dimensions and centers: preserve the old case volumes.
# Fit the actual approved trunk and horizontally oriented hard case. BVH samples of the old folded cardboard roof revealed a 6 cm unsupported gap; flat trunk lid supports both original ring locations.
ox=1.86
fit_instance('ToyTrunk','Mount case: old wooden trunk',(-.28,-.046,0),(.48,.49,.41),False,ox)
fit_instance('HardshellSuitcase','Mount case: old hard-shell suitcase',(.234,.065,.007),(.49,.42,.24),False,ox)
# Build three *existing approved ring shapes* by extracting disconnected actual turned meshes
# from the reused StackingRings FBX. Their original vertex UVs/materials stay exactly.
d=sources['StackingRings'];parents=list(range(len(d.vertices)))
def root(i):
    if parents[i]!=i:parents[i]=root(parents[i])
    return parents[i]
def join(a,b):parents[root(a)]=root(b)
lookup={}
for v in d.vertices:
    key=tuple(round(float(x),6) for x in v.co)
    if key in lookup:join(v.index,lookup[key])
    else:lookup[key]=v.index
for f in d.polygons:
    for v in f.vertices[1:]:join(f.vertices[0],v)
comps={}
for v in d.vertices:comps.setdefault(root(v.index),[]).append(v.index)
rings=[]
for ids in comps.values():
    lo=[min(d.vertices[i].co[k] for i in ids) for k in range(3)];hi=[max(d.vertices[i].co[k] for i in ids) for k in range(3)]
    if .067 < lo[2] < .251 and hi[2]-lo[2]<.055 and max(hi[0]-lo[0],hi[1]-lo[1])>.10:rings.append((ids,lo,hi))
rings.sort(key=lambda t:t[1][2])
assert len(rings)>=3,[(len(ids),lo,hi) for ids,lo,hi in rings]
for i,(idx,target,at) in enumerate([(2,.074,(-.30,.060,.41)),(1,.101,(-.082,.060,.41)),(0,.128,(.136,.060,.247))]):
    ids,lo,hi=rings[idx];pool=set(ids);mapv={v:k for k,v in enumerate(ids)}
    verts=[d.vertices[k].co.copy() for k in ids];faces=[];oldPolys=[]
    for f in d.polygons:
        if all(v in pool for v in f.vertices):
            faces.append([mapv[v] for v in f.vertices]);oldPolys.append(f)
    mesh=bpy.data.meshes.new('Original approved ring component '+str(i+1));mesh.from_pydata(verts,[],faces);mesh.update();mesh.materials.append(materials['StackingRings'])
    uv=mesh.uv_layers.new(name='SurfaceUV')
    for f,old in zip(mesh.polygons,oldPolys):
        f.use_smooth=old.use_smooth
        for l,ol in zip(f.loop_indices,old.loop_indices):uv.data[l].uv=d.uv_layers.active.data[ol].uv
    # Actual old torus outer radius (radius+wire .018). Keep each ring scaled to that envelope
    # and flatten modestly to old thickness 0.036; place on real case tops rather than floating.
    dims=(2*(target+.018),2*(target+.018),.036)
    S=[dims[k]/(hi[k]-lo[k]) for k in range(3)]
    for v in mesh.vertices:v.co=((v.co.x-(lo[0]+hi[0])/2)*S[0]+at[0],(v.co.y-(lo[1]+hi[1])/2)*S[1]+at[1],(v.co.z-lo[2])*S[2]+at[2])
    mesh.update()
    o=bpy.data.objects.new('CH2_MountCase_loose_ring_'+str(i+1),mesh);bpy.context.collection.objects.link(o);o.location.x=ox
    fits.append({'name':o.name,'existingAsset':'StackingRings isolated component','sourceRingIndex':idx,'centerXY_baseZ':at,'actualDimsXYZ':dims,'studioOffsetOnly':ox})
# Save source with explicit two separate groups: visual studio spacing is not runtime room pose.
for im in bpy.data.images:
    if im.filepath and im.size[0]>0:im.pack()
bpy.context.view_layer.update()
assert len(items)==9 and len([t for t in plinthTop if t['empty']])==3
stats=[{'mesh':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.polygons),'boundsXYZ':[[min(v.co[k] for v in o.data.vertices),max(v.co[k] for v in o.data.vertices)] for k in range(3)]} for o in models]
(out/'collector-stats.json').write_text(json.dumps({'shell':stats,'plinths':plinthTop,'reusedProps':fits,'shelfSupport':shelves,'shelfTop':H,'originalNominalShelf':[1.91,1.71,.65],'originalFootprint':[2.01,.70],'originalPlaceReservations':{'shelf':[1.06,.43],'case':[.68,.40]},'runtimeSeparate':['CollectorShelf','MountCases','ClaimStubs','TryCopySmallProp'],'studioOnlyCaseOffset':ox},indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Collector_Review.blend'))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1260;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.35
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(simple('Review floor only',(.081,.091,.092),.87))
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((.45,.03,.77))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.1,3.9,3.4),650,(1,.82,.65),3.7);lamp((-2.8,2.4,2.7),380,(.70,.83,1),2.6);lamp((0,-2.8,3.6),400,(.87,.91,1),3.7)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale,focus in [('Collector_34',(2.4,5.2,2.9),4.0,(.72,.03,.78)),('Collector_52',(1.18,4.0,.78+math.hypot(.46,4)*math.tan(math.radians(52))),3.95,(.72,.03,.78))]:
    cam.location=pos;cam.rotation_euler=(Vector(focus)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
