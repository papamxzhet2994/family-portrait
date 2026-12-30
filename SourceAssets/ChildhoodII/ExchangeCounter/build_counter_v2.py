from pathlib import Path
import bpy,bmesh,math,sys,json,numpy as np
from math import sin,cos,pi
from mathutils import Vector
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
source=repo/'SourceAssets/ChildhoodIFurniture/DrawerChest/make.py'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
# Original project walnut/varnish atlas is kept. Create game-ready second finish for aged shop paint.
wal=bpy.data.images.load(str(shared/'DrawerChest/WalnutAlbedo.png'))
ww,hh=wal.size
pixels=np.array(wal.pixels[:],dtype=np.float32).reshape((hh,ww,4));tex=pixels.copy()
# Source pixels are managed scene-linear during generation. Muted grey green pigment on old wood.
rng=np.random.default_rng(1407)
# patch broad wear along grain rather than artificial uniformly noisy speckles
for tile in [0,1,2]:
    y0=(1-tile//2)*hh//2; x0=(tile%2)*ww//2
    reg=pixels[y0:y0+hh//2,x0:x0+ww//2,:3]
    l=reg.mean(axis=2);v=(l-np.median(l))/(np.std(l)+1e-4)
    h,w=l.shape
    # Grain highlights show through thin finish; infrequent damaged paint follows wood grain,
    # palette is restrained rather than pure saturated mint.
    base=np.array([.135,.195,.165],dtype=np.float32)
    light=np.clip(1+.15*v,.68,1.35)
    coat=base[None,None,:]*light[:,:,None]
    y,x=np.mgrid[0:h,0:w]
    scratches=np.clip((v-1.42)*.23,0,.4)*(.57+.43*np.sin(x*.019+np.sin(y*.04)*2)**2)
    tex[y0:y0+h,x0:x0+w,:3]=np.clip(coat*(1-scratches[:,:,None])+reg*scratches[:,:,None],0,1)
paintim=bpy.data.images.new('PatinatedShopGreen',width=ww,height=hh,alpha=True)
paintim.colorspace_settings.name='sRGB'
paintim.pixels.foreach_set(tex.ravel())
paintim.filepath_raw=str(out/'PatinatedShopGreen.png');paintim.file_format='PNG';paintim.save()
def atlas_mat(name,img,detail,tint=(1,1,1),metal_scale=1):
    m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];L=m.node_tree.links
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=img
    f=m.node_tree.nodes.new('ShaderNodeMixRGB');f.blend_type='MULTIPLY';f.inputs[0].default_value=1;f.inputs[2].default_value=(*tint,1)
    L.new(a.outputs['Color'],f.inputs[1]);L.new(f.outputs[0],p.inputs['Base Color'])
    s=m.node_tree.nodes.new('ShaderNodeTexImage');s.image=detail;detail.colorspace_settings.name='Non-Color'
    mult=m.node_tree.nodes.new('ShaderNodeMath');mult.operation='MULTIPLY';mult.inputs[1].default_value=metal_scale;L.new(s.outputs['Color'],mult.inputs[0]);L.new(mult.outputs[0],p.inputs['Metallic'])
    inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(s.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
    return m
details=bpy.data.images.load(str(shared/'DrawerChest/WalnutSurface.png'))
wood=atlas_mat('FPR_CH2_ExchangeWarmWalnut',wal,details,(.78,.74,.66))
paint=atlas_mat('FPR_CH2_ExchangeFadedShopPaint',paintim,details,(1,1,1),.2)
deskimg=bpy.data.images.load(str(shared/'WritingDesk/DeskVeneer.png'))
deskdetails=bpy.data.images.load(str(shared/'WritingDesk/DeskSurface.png'))
topmat=atlas_mat('FPR_CH2_ExchangeOakWorkSurface',deskimg,deskdetails,(.71,.66,.54))
legacy=source.read_text(encoding='utf-8-sig')
helpers=legacy[legacy.index('parts=[]'):legacy.index('# true frame rather than solid chest')]
mat=wood
exec(helpers)
def atlas_parts():
    for o,tile,grain in parts:
        d=o.data
        while d.uv_layers:d.uv_layers.remove(d.uv_layers[0])
        uv=d.uv_layers.new(name='SurfaceUV');mn=[min(v.co[k] for v in d.vertices) for k in range(3)];mx=[max(v.co[k] for v in d.vertices) for k in range(3)]
        ox=(tile%2)*.5;oy=(1-tile//2)*.5
        for f in d.polygons:
            axis=max(range(3),key=lambda j:abs(f.normal[j]));a={'x':0,'y':1,'z':2}.get(grain,0);axes=[i for i in range(3) if i!=axis]
            if a not in axes:a=axes[0]
            b=next(i for i in axes if i!=a)
            for li in f.loop_indices:
                p=d.vertices[d.loops[li].vertex_index].co;u=(p[a]-mn[a])/max(mx[a]-mn[a],.000001);v=(p[b]-mn[b])/max(mx[b]-mn[b],.000001)
                uv.data[li].uv=(ox+.018+.464*u,oy+.018+.464*v)
def join_parts(name):
    atlas_parts()
    bpy.ops.object.select_all(action='DESELECT')
    for o,t,g in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(o.data);bm.free()
    o.data.update();o.data.calc_loop_triangles();return o
def mesh(name,verts,faces,tile,grain='x', bevel=0):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o
    if bevel:
        o.select_set(True);mod=o.modifiers.new('Soft hand-worked timber edges','BEVEL');mod.width=bevel;mod.segments=2;mod.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
    return finish(o,name,tile,grain)
def extrusion(name,poly,axis,f0,f1,tile,grain,bevel=.004):
    # poly is profile in the other two dimensions (axes in order).
    inds=[i for i in range(3) if i!=axis];v=[]
    for q in [f0,f1]:
        for u,w in poly:
            p=[0.,0.,0.];p[axis]=q;p[inds[0]]=u;p[inds[1]]=w;v.append(p)
    n=len(poly);faces=[tuple(reversed(range(n))),tuple(range(n,n*2))]
    for j in range(n):k=(j+1)%n;faces.append((j,k,k+n,j+n))
    return mesh(name,v,faces,tile,grain,bevel)
def post(name,x,y,sgn):
    # Signed slight rake, eight-corner squared tapered section; not a cylindrical turned leg.
    heights=[(0,.039),(.016,.043),(.043,.043),(.073,.029),(.19,.035),(.34,.036),(.54,.048),(.62,.049),(.73,.043),(.91,.047)]
    vv=[];ff=[];n=8
    for z,r in heights:
        f=1-z/.91;cx=x+sgn*.023*f;cy=y-.016*f*math.copysign(1,y)
        ring=[(r*.64,r),(-r*.64,r),(-r,r*.64),(-r,-r*.64),(-r*.64,-r),(r*.64,-r),(r,-r*.64),(r,r*.64)]
        vv.extend([(cx+a,cy+b,z) for a,b in ring])
    for h in range(len(heights)-1):
        for j in range(n):
            k=(j+1)%n;ff.append((h*n+j,h*n+k,(h+1)*n+k,(h+1)*n+j))
    ff.extend([tuple(reversed(range(n))),tuple((len(heights)-1)*n+i for i in range(n))])
    return mesh(name,vv,ff,0,'z',.003)
def body(variant):
    global parts,mat
    parts=[];mat=paint
    # Open, tall legged joinery instead of solid plinth or 4 box cupboards.
    # Front is -Y local, later rotated using original Unity quaternion.
    for sx in [-1,1]:
        for sy in [-1,1]:post('Raked tapered square counter leg',sx*.408,sy*.262,sx)
    # Continuous apron strips, profiled front rails, physical underside of the top.
    box('Top front rail',(0,-.268,.867),(.822,.059,.084),1,'x',.009,3)
    box('Top rear rail',(0,.268,.867),(.822,.059,.084),1,'x',.009,3)
    for sx in [-1,1]:
        box('Tenoned side rail',(sx*.408,0,.867),(.067,.495,.084),1,'y',.007,3)
        # small lower shoulder brackets support the drawer without a bulky drawer face rail
        poly=[(-.25,.84),(.25,.84),(.25,.77),(.17,.752),(.11,.737),(.05,.722),(-.05,.72),(-.14,.741),(-.25,.77)]
        extrusion('Shaped solid side bracket',poly,0,sx*.406-.031,sx*.406+.031,0,'y')
    # Real rails/runner shelf at original .59 drawer-bottom height, connected to the face posts.
    box('Drawer bearing left',(-.378,-.025,.576),(.055,.54,.037),1,'y',.005)
    box('Drawer bearing right',(.378,-.025,.576),(.055,.54,.037),1,'y',.005)
    box('Under drawer cross member',(0,-.274,.563),(.79,.055,.06),1,'x',.007)
    # Genuine dark recessed drawer housing behind the extended drawer; no floating board.
    box('Recessed drawer back board',(0,.203,.718),(.794,.04,.205),1,'x',.006)
    box('Drawer ceiling under top apron',(0,.015,.817),(.794,.445,.024),1,'x',.004)
    for sx in [-1,1]:box('Drawer housing side cheek',(sx*.375,.005,.705),(.038,.45,.197),1,'y',.004)
    # Open lower bays visibly stretch the stand length. No opaque plinth.
    for sx in [-1,1]:box('Open shelf rail',(sx*.405,0,.204),(.052,.51,.051),1,'y',.006)
    for sy in [-1,1]:box('Slender lower rail',(0,sy*.257,.199),(.80,.058,.068),1,'x',.006)
    # Original warped memory: visibly forked center leg subtly shifted on middle two modules.
    # Closed panel is only an end infill (two outer sections); middle display bays have open sides.
    end= None if variant in ['B','C'] else (1 if variant=='A' else -1)
    if end:
        # Framed end gable cut into tall curved foot relief, genuine recess not a solid block.
        yz=[(-.239,.799),(.239,.799),(.239,.264),(.18,.235),(.095,.277),(.03,.337),(-.06,.322),(-.14,.266),(-.239,.249)]
        extrusion('Counter end shaped solid framed side',yz,0,end*.418-.019,end*.418+.019,0,'z',.006)
        mat=wood
        inset=[(-.179,.744),(.179,.744),(.179,.351),(.125,.330),(.045,.390),(-.045,.382),(-.179,.326)]
        extrusion('Real inset end-grain panel',inset,0,end*.418-.022,end*.418+.023,1,'z',.006)
        mat=paint
    # Rear slatted wall and exposed display shelf provide useful storage, not a writing table.
    # Five slats with restrained curve, no full end-to-end opaque cabinet box.
    for k in range(5):
        x=-.318+k*.159
        box('Back tongue and groove slat',(x,.235,.388),(.150,.029,.319),0,'z',.004,2)
    mat=wood
    # Recessed hardwood shelf: three tongue-and-groove planks, curved slender front lip.
    for k in range(3):
        box('Open shelf hardwood plank',(0,-.168+k*.168,.24),(.809,.164,.035),2,'x',.005,3)
    box('Rounded oak tray edge',(0,-.257,.244),(.816,.036,.038),1,'x',.009,3)
    # One asymmetric raised shallow partition in the second bay (no random decor).
    if variant=='B':
        yz=[(-.193,.258),(.199,.258),(.199,.45),(.085,.45),(.06,.412),(-.01,.386),(-.086,.352),(-.193,.326)]
        extrusion('Angled parcel shelf divider',yz,0,.07,.092,2,'y',.004)
    # Narrow support below the worktop, contact kept on top.
    o=join_parts('ExchangeOpenCounter_'+variant)
    # 1.5 cm twist on one rail/foot is localized, all upper supports remain at original top.
    side=-1 if variant in ['A','C'] else 1
    for v in o.data.vertices:
        x,y,z=v.co;q=sin(pi*max(0,min(1,z/.91)))**2
        v.co.x=x+side*.009*q*(1-abs(x)/.50);v.co.y=y+.013*q*math.sin(5.3*x+side*.65)
        if variant=='C' and x>.22 and y<-.10:v.co.x+=.014*(1-z/.91)
    o.data.update();o.data.calc_loop_triangles()
    return o
def top():
    global parts,mat
    parts=[];mat=topmat
    # Original .98 m top remains level. Use a single slender solid slab, top .042m thick,
    # a stepped edge with a 10 mm radius, and actual additional 15 mm below for support.
    # Three tongue-and-groove boards join along depth grain; separations are shallow grooves.
    for sy in [-1,0,1]:
        box('Slim rounded plank',(0,sy*.242,.018),(1.034,.242,.043),0,'x',.008,4)
    # Continuous lip across the long front/rear faces (profile extrusion).
    for sy in [-1,1]:
        outline=[(sy*.334,-.027),(sy*.352,-.027),(sy*.370,-.014),(sy*.375,.005),(sy*.375,.022),(sy*.361,.034),(sy*.335,.034)]
        extrusion('Long profiled worktop edge',outline,0,-.523,.523,2,'y',.003)
    # fixed joinery bead under ends, slightly narrower than top so no box silhouette
    for sx in [-1,1]:
        box('Small end grain edging',(sx*.513,0,.009),(.022,.725,.052),2,'y',.007,3)
    o=join_parts('ExchangeSlimWorktop')
    # exact constant top y=.98, preserve old max footprint 1.05x.75 and support accessories.
    for v in o.data.vertices:
        if v.co.z>.037:v.co.z=.04
    o.data.update();o.data.calc_loop_triangles();return o
def drawer(variant):
    global parts,mat
    parts=[];mat=wood
    # Drawer lower position/root retained but less chunky .17 projection.
    # Build actual full pocket and bent joinery with recessed face, varnished routed edge.
    box('Drawer tray floor',(0,-.115,.024),(.794,.323,.038),1,'x',.005)
    for sx in [-1,1]:
        box('Drawer side wood',(sx*.385,-.119,.087),(.048,.285,.142),0,'z',.004)
    box('Drawer back',(0,-.264,.088),(.744,.023,.14),1,'z',.004)
    box('Wide curved molding drawer substrate',(0,.049,.107),(.829,.055,.187),1,'x',.012,4)
    box('Recessed face field',(0,.078,.107),(.738,.024,.126),0,'x',.009,4)
    # Thin dark keyhole brass label plate, part of exchange function not new clutter.
    # Old pull slot is a separate real anchor.
    box('Inset aged brass keyhole plate',(.285,.091,.132),(.046,.008,.040),3,'x',.005,3)
    o=join_parts('ExchangeRoutedDrawer_'+variant)
    # Intentional memory warped drawer gap: keep pull at x center and edge contact fixed.
    for v in o.data.vertices:
        x,y,z=v.co
        if variant=='C':v.co.z=z+.008*(abs(x)/.42)**2
        elif variant=='B':v.co.z=z-.006*(abs(x)/.42)**2
    o.data.update();o.data.calc_loop_triangles()
    return o
def pull():
    global parts,mat
    parts=[];mat=wood
    # Hardware is a tarnished cast bail on real stemmed rosettes.
    for sx in [-1,1]:
        lathe('Stamped brass rosette',sx*.078,.044,[(-.07,.009),(-.063,.017),(-.056,.022),(-.049,.022),(-.043,.017),(-.034,.016)],3,'y',16)
        lathe('Small pin post',sx*.078,.044,[(-.043,.009),(-.031,.0075),(-.008,.008)],3,'y',12)
    coords=[]
    for j in range(19):
        t=j/18;coords.append((-.078+.156*t,-.012+.036*sin(pi*t),.044-.025*sin(pi*t)))
    tube('Cast hanging brass bail',coords,.0075,3,12)
    o=join_parts('ExchangeStampedBrassBail');return o
models=[]
B=[body(v) for v in 'ABCD'];T=top();D=[drawer(v) for v in 'ABCD'];P=pull()
models=B+[T]+D+[P]
for im in [wal,paintim,details,deskimg,deskdetails]:im.pack()
for i,o in enumerate(models):o.location=(i*1.35,0,0)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ExchangeCounterV2_Source.blend'))
# Compose exact old authored module centers and yaws. Find transform by direct world root + old
# stall parent yaw 180; no synthetic gameplay environment or arbitrary props.
instances=[]
for j,(x,bodyyaw,topyaw) in enumerate([(-1.56,174,180),(-.52,184,179),(.52,174,178),(1.56,184,177)]):
    for n,model,pos,yaw in [('Open body',B[j],(x,0,0),bodyyaw),('Slim top',T,(x,0,.94),topyaw),('Routed drawer',D[j],(x,.4,.59),0),('Brass bail',P,(x,.55,.62),0)]:
        o=bpy.data.objects.new(n+' '+str(j+1),model.data);bpy.context.collection.objects.link(o);o.location=pos;o.rotation_euler[2]=math.radians(yaw);instances.append(o)
for o in models:o.hide_render=True
bpy.context.view_layer.update()
stats=[{'model':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'boundsXYZ':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)]} for o in models]
(out/'counter-v2-stats.json').write_text(json.dumps({'models':stats,'oldLocationsUnity':[[-5.87,.46,4.65],[-4.83,.46,4.65],[-3.79,.46,4.65],[-2.75,.46,4.65]],'oldBodyScale':[.98,.90,.68],'oldTopScale':[1.05,.08,.75],'colliders':'none changed, separate integration pending'},indent=2),encoding='utf8')
def plain(n,c,rough):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(plain('Review only charcoal floor',(.081,.091,.092),.85))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1400;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.1,.48))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.1,3.9,3.4),650,(1,.82,.65),3.7);lamp((-2.8,2.4,2.7),380,(.70,.83,1),2.6);lamp((0,-2.8,3.6),400,(.87,.91,1),3.7)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale in [('ExchangeCounterV2_34',(-3.3,6.8,2.65),4.8),('ExchangeCounterV2_52',(-.8,4.1,.48+math.hypot(.8,4.1)*math.tan(math.radians(52))),4.8)]:
    cam.location=pos;cam.rotation_euler=(Vector((0,.12,.48))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
