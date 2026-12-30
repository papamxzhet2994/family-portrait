from pathlib import Path
import bpy,bmesh,math,sys,json
from math import sin,cos,pi
from mathutils import Vector
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
room=repo/'Assets/_Game/Floors/ChildhoodII/RoomSurfaces'
finishes=repo/'Assets/_Game/Art/Environment/Finishes'
legacy=repo/'SourceAssets/ChildhoodIFurniture/DrawerChest/make.py'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def textured(n,texture,finish,metal,rough):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];l=m.node_tree.links
    p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(room/(texture+'.png')));l.new(a.outputs['Color'],p.inputs['Base Color'])
    nn=m.node_tree.nodes.new('ShaderNodeTexImage');nn.image=bpy.data.images.load(str(finishes/(finish+' Relief.png')));nn.image.colorspace_settings.name='Non-Color'
    norm=m.node_tree.nodes.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=.8;l.new(nn.outputs['Color'],norm.inputs['Color']);l.new(norm.outputs[0],p.inputs['Normal'])
    s=m.node_tree.nodes.new('ShaderNodeTexImage');s.image=bpy.data.images.load(str(finishes/(finish+' Surface.png')));s.image.colorspace_settings.name='Non-Color'
    inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(s.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
    # original surfaces have no broad metallic base under the finish
    return m
def simple(n,col,metal,rough):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*col,1);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
    return m
def approved_atlas(n,folder,albedo,metalmap):
    assets=repo/'Assets/_Game/Resources/ChildhoodIFurniture'/folder
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];l=m.node_tree.links
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(assets/albedo));l.new(a.outputs['Color'],p.inputs['Base Color'])
    mm=m.node_tree.nodes.new('ShaderNodeTexImage');mm.image=bpy.data.images.load(str(assets/metalmap));mm.image.colorspace_settings.name='Non-Color'
    l.new(mm.outputs['Color'],p.inputs['Metallic'])
    inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(mm.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
    return m
ash=approved_atlas('Washed ash veneer','DrawerChest','WalnutAlbedo.png','WalnutSurface.png')
enamel=approved_atlas('Chipped enamel','EnamelBucket','BucketAlbedo.png','BucketSurface.png')
paper=textured('School paper and chalk','School paper and chalk','Paper',0,.88)
iron=approved_atlas('Cold cast iron','MetalToolbox','ToolboxAlbedo.png','ToolboxSurface.png')
rust=approved_atlas('Rust under paint','MetalToolbox','ToolboxAlbedo.png','ToolboxSurface.png')
mat=ash
exec(legacy.read_text(encoding='utf-8-sig').split('parts=[]',1)[1].split('# true frame rather than solid chest',1)[0].join(['parts=[]','']))
# finish/box/tube use approved furniture geometry helpers but new bespoke profiles below.
forged=[];cans=[];contacts=[]
def geom(name,v,f,grain='x',smooth=False,bevel=.0,uv=None):
    m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o
    for p in m.polygons:p.use_smooth=smooth
    if uv:
        u=m.uv_layers.new(name='SurfaceUV')
        for q in m.polygons:
            for i,l in enumerate(q.loop_indices):u.data[l].uv=uv(q,i,l)
    if bevel:
        o.select_set(True);mod=o.modifiers.new('Rounded forged or worked edge','BEVEL');mod.width=bevel;mod.segments=2;mod.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
    finish(o,name,0,grain)
    return o
def profilepost(x,y):
    # full-height ash leg with soft square tapered base and a slight memory warp in one leg.
    verts=[];faces=[];profile=[(0,.034),(.015,.038),(.04,.035),(.20,.031),(.42,.032),(.70,.038),(.757,.038)]
    for z,r in profile:
        offset=.008*sin(pi*z/.757) if x>0 and y<0 else 0
        ring=[(r*.65,r),(-r*.65,r),(-r,r*.65),(-r,-r*.65),(-r*.65,-r),(r*.65,-r),(r,-r*.65),(r,r*.65)]
        verts.extend([(x+a+offset,y+b,z) for a,b in ring])
    for h in range(len(profile)-1):
        for j in range(8):
            k=(j+1)%8;faces.append((h*8+j,h*8+k,(h+1)*8+k,(h+1)*8+j))
    faces.extend([tuple(reversed(range(8))),tuple((len(profile)-1)*8+j for j in range(8))])
    return geom('Tapered old square timber upright',verts,faces,'z',False,.003)
def cylinder_component(name,x,y,z,profile,variant,onematerial=None,side=40,dent=.0,caps=True):
    # True rolled-edge hollow metal container profile; individual seamless wall, bottom, lip/rim.
    v=[];f=[];U=[]
    for i,(h,r) in enumerate(profile):
        for j in range(side):
            a=2*pi*j/side
            # dent follows a broad angle and tapers back to the rolled lips, not sawtooth distortion.
            q=dent*max(0,1-abs(h-profile[-1][0]*.52)/max(.009,profile[-1][0]*.40))*max(0,cos(a*1+variant))**5
            v.append((x+(r-q)*cos(a),y+(r-q)*sin(a),z+h))
    totalh=max(q[0] for q in profile)-min(q[0] for q in profile)
    for i in range(len(profile)-1):
        for j in range(side):
            k=(j+1)%side
            f.append((i*side+j,i*side+k,(i+1)*side+k,(i+1)*side+j))
            U.append(((j/side,profile[i][0]/max(.001,totalh)),((j+1)/side,profile[i][0]/max(.001,totalh)),((j+1)/side,profile[i+1][0]/max(.001,totalh)),(j/side,profile[i+1][0]/max(.001,totalh))))
    if caps:
        f.extend([tuple(reversed(range(side))),tuple((len(profile)-1)*side+j for j in range(side))])
        U.extend([tuple(((.5+.47*cos(2*pi*j/side)),(.5+.47*sin(2*pi*j/side))) for j in reversed(range(side))),tuple(((.5+.47*cos(2*pi*j/side)),(.5+.47*sin(2*pi*j/side))) for j in range(side))])
    return geom(name,v,f,'z',True,0,lambda poly,i,l:U[poly.index][i])
def rimmedRect(name,x,y,z,dim,thick,height,rounded=.02,open=True):
    # Rounded sheet-metal bends and thin real rolled wall lips, an actual empty tray.
    w,d=dim;vs=[];fs=[]
    def roundedcorners(w,d,r):
        pts=[]
        for sx,sy,start in [(1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,1.5*pi)]:
            for k in range(5):a=start+(pi/2)*k/4;pts.append((sx*(w/2-r)+r*cos(a),sy*(d/2-r)+r*sin(a)))
        return pts
    # low base -> rounded outer wall -> folded rim -> inside wall -> bottom inset.
    rings=[(0,w-.017,d-.016,rounded*.82),(.006,w,d,rounded),(height-.011,w,d,rounded),(height-.003,w+.002,d+.002,rounded),(height,w-.006,d-.006,max(.008,rounded-.004)),(height-.006,w-2*thick,d-2*thick,max(.005,rounded-thick)),(.014,w-2*thick,d-2*thick,max(.005,rounded-thick))]
    for h,a,b,r in rings:vs.extend([(x+xx,y+yy,z+h) for xx,yy in roundedcorners(a,b,r)])
    n=20
    for i in range(len(rings)-1):
        for j in range(n):
            k=(j+1)%n;fs.append((i*n+j,i*n+k,(i+1)*n+k,(i+1)*n+j))
    fs.extend([tuple(reversed(range(n))),tuple((len(rings)-1)*n+j for j in range(n))])
    return geom(name,vs,fs,'x',False,.0)
# 4 ash uprights, two enamel shelves. Existing root solid collider unchanged 1.76 x .70 x .60.
# New width centered on actual existing visual center .05, old corner measured [-.826,.929].
# Depth .60, within old .733 m visual envelope; preserves route, aligns with actual blocker depth.
parts=[];mat=ash
for x in [-.748,.747]:
    for y in [-.253,.253]:profilepost(x,y)
# Genuine shelf load-bearing solid ash rails and ends. Slender frame and a pair of angle braces.
for y in [-.246,.246]:
    box('Top load-bearing ash stretcher',(0.02,y,.731),(1.49,.051,.056),0,'x',.006,3)
    box('Lower load-bearing ash stretcher',(0.02,y,.190),(1.49,.051,.051),0,'x',.006,3)
for x in [-.747,.747]:
    box('Side upper load brace',(x,0,.731),(.054,.50,.056),0,'y',.006,3)
    box('Side lower load brace',(x,0,.19),(.054,.50,.053),0,'y',.006,3)
# Steel sheet flat trays with low rolled edge, original shelf top contact levels .796,.236.
mat=enamel
# Solid top working surface .796 (old), folded apron below. Worn slight sag in lower sheet visible only along lip.
box('Top enamel plate',(0.05,0,.782),(1.755,.6,.028),0,'x',.013,4)
box('Lower enamel plate',(0.05,0,.222),(1.566,.56,.028),0,'x',.011,4)
for sy in [-1,1]:
    box('Top rolled sheet fold',(0.05,sy*.278,.757),(1.715,.041,.045),0,'x',.009,3)
    box('Lower rolled sheet fold',(0.05,sy*.258,.198),(1.532,.037,.040),0,'x',.008,3)
for sx in [-1,1]:
    box('Top end folded lip',(0.05+sx*.857,0,.759),(.041,.562,.042),0,'y',.008,3)
    box('Lower end folded lip',(0.05+sx*.764,0,.198),(.039,.527,.042),0,'y',.008,3)
# Real cross brace and hardware: forge diagonal bars along back of open frame.
mat=iron
def bar(name,a,b,width,depth):
    a=Vector(a);b=Vector(b);v=b-a
    o=box(name,(a+b)*.5,(width,depth,v.length),0,'z',.003,2)
    o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return o
bar('Rear diagonal tension brace',(-.722,-.271,.25),(.714,-.271,.702),.028,.018)
bar('Rear diagonal tension brace',(.722,-.271,.25),(-.714,-.271,.702),.028,.018)
for x in [-.745,.745]:
    for y in [-.244,.244]:
        # actual steel angle plate wraps upper rail/leg join, small dark bolt is visible.
        box('Steel corner angle bracket',(x,y,.70),(.073,.073,.074),0,'z',.006)
        for z in [.688,.717]:
            cylinder_component('Pressed screw head',x,y+(.038 if y>0 else -.038),z,[(0,.009),(.003,.011),(.005,.007)],3,side=10)
        box('Worn metal leg shoe',(x,y,.015),(.086,.087,.030),0,'z',.006,3)
# Five old angular top cans replaced, exact X center/order and base not penetrating shelf.
# physical old top heights .9495,1.0435,1.1375,.9495,1.0435; new heights seat at .796.
legacyx=[-.606,-.328,-.048,.232,.512]
legacywidth=[.190,.199,.210,.220,.228]
topz=[.9495,1.0435,1.1375,.9495,1.0435]
for i,(x,w,h0) in enumerate(zip(legacyx,legacywidth,topz)):
    y=.060+.005*sin(i);z=.796;h=h0-z;r=w/2-.002
    # squat and tall tall tins have different rolled-lid/open mouth silhouettes
    # One low can remains open; other four retain realistic raised removable lids.
    mat=enamel if i in (0,2,4) else rust
    openmouth=i==3
    lidheight=(.032 if i==2 else .018) if not openmouth else 0
    wh=h-lidheight
    shoulder=.90 if i==2 else .98
    profile=[(0,r*.91),(.004,r*.98),(.009,r),(.016,r*.96),(wh*.24,r*.96),(wh*.257,r*.986),(wh*.275,r*.961),(wh*.64,r*.963),(wh*.66,r*.987),(wh*.675,r*.96),(wh-.028,r*.957),(wh-.014,r*shoulder),(wh-.007,r*shoulder),(wh,r*shoulder)]
    shell=profile[:]
    if openmouth:profile += [(wh-.002,r*.90),(wh-.009,r*.89),(.017,r*.883),(.013,r*.87)]
    cylinder_component('Dented tall enamel/oxidized supply tin '+str(i+1),x,y,z,profile,i+.33,dent=.007 if i==1 else .004)
    mat=iron
    if not openmouth:
        # Distinct pressed concave cap, broad indent/ribs not a floating sphere.
        R=r*shoulder
        p=[(wh-.002,R*.94),(wh,R*.997),(wh+.004,R*.997),(wh+.006,R*.92),(wh+.009,R*.88),(wh+.006,R*.81),(wh+.006,R*.72),(wh+.010,R*.68),(wh+.007,R*.59),(wh+.008,R*.52),(wh+.011,R*.47),(wh+.014,R*.42),(wh+.018,R*.37)]
        cylinder_component('Pressed tin rolled lid '+str(i+1),x,y,z,p,i+.5,dent=.002)
        if i==2:
            coords=[(x-.034+.068*k/12,y,z+wh+.016+.012*sin(pi*k/12)) for k in range(13)]
            tube('Pressed loop handle on tall can lid',coords,.004,0,9)
    else:cylinder_component('Exposed rolled iron rim',x,y,z,[(wh-.005,r*.95),(wh-.003,r),(wh,r),(wh+.001,r*.91),(wh-.004,r*.89),(wh-.005,r*.95)],i,dent=0,caps=False)
    # Rolled base ring and vertical seam on a can, using original substrate material.
    cylinder_component('Folded tin lower seam '+str(i+1),x,y,z,[(.004,r*.99),(.007,r),(.010,r*.982),(.012,r*.95),(.004,r*.99)],i,caps=False)
    # Original label centered .845, same paper texture; now wraps cylinder naturally.
    mat=paper
    labelh=min(.106,h-.036);bottom=z+.020
    labelang=.80 if i%2==0 else .7
    n=18;rows=5;verts=[];faces=[];uvlist=[]
    def on_shell(h,a,extra):
        h=h-z;radius=r*.96
        for k in range(len(shell)-1):
            h1,r1=shell[k];h2,r2=shell[k+1]
            if h1<=h<=h2 and h2>h1:
                radius=r1+(r2-r1)*(h-h1)/(h2-h1);break
        dent=.007 if i==1 else .004
        q=dent*max(0,1-abs(h-wh*.52)/max(.009,wh*.40))*max(0,cos(a+i+.33))**5
        return radius-q+extra
    for row in range(rows+1):
        for j in range(n+1):
            t=j/n;a=pi/2-labelang+2*labelang*t
            torn=.0025*sin(7*pi*t+i)+.0014*cos(11*pi*t+i)
            hh=bottom+row/rows*labelh+torn*(2*row/rows-1)
            rr=on_shell(hh,a,.0016)
            verts.append((x+rr*cos(a),y+rr*sin(a),hh))
    for k in range(rows):
        for j in range(n):
            a=k*(n+1)+j
            faces.append((a,a+1,a+n+2,a+n+1));uvlist.append(((j/n,k/rows),((j+1)/n,k/rows),((j+1)/n,(k+1)/rows),(j/n,(k+1)/rows)))
    geom('Curved aged inventory paper label '+str(i+1),verts,faces,'z',True,0,lambda poly,i,l:uvlist[poly.index][i])
    # Small stamped ink lines are physical marks in old iron color, no invented text/graphics.
    mat=iron
    for k in range(2 if i%2 else 3):
        hh=bottom+labelh*(.30+.19*k)
        coords=[]
        for j in range(8):
            a=pi/2-.37+.74*j/7
            rr=on_shell(hh,a,.0032);coords.append((x+rr*cos(a),y+rr*sin(a),hh))
        tube('Worn blank stock-code strokes',coords,.0015,0,6)
    cans.append({'number':i+1,'x':x,'blenderY':y,'base':z,'top':h0,'radius':r,'open':openmouth})
    contacts.append({'component':'tin '+str(i+1),'base':z,'shelfTop':.796,'gap':0})
# Lower original alternating iron and ash bins; build true shallow working trays rather than prism boxes.
low=[(-.602,.297,.353,'iron'),(-.322,.276,.336,'ash'),(-.043,.25,.31,'ash'),(.233,.276,.323,'iron'),(.512,.304,.344,'ash')]
for i,(x,w,d,m) in enumerate(low):
    z=.236; y=0;h=.09
    if m=='iron':
        mat=iron
        rimmedRect('Shallow dark pressed metal parts bin '+str(i+1),x,y,z,(w,d),.014,h,.037)
        mat=rust
        # low oxidized rim rolled by previous use, on one side only.
        box('Repaired rust seam tray flange',(x,y-d*.43,z+.057),(w*.76,.012,.014),0,'x',.004,2)
    else:
        mat=ash
        # Open wooden utility tray with 4 real walls and bottom slats. Existing lower box footprint exact.
        for j in [-1,0,1]:box('Open ash tray bottom plank',(x,y+j*d*.255,z+.012),(w-.027,d*.255,.024),0,'y',.004,2)
        for sx in [-1,1]:box('Dovetailed wooden side wall',(x+sx*(w/2-.012),y,z+h*.55),(.024,d-.008,h*.90),0,'y',.006,3)
        for sy in [-1,1]:
            box('Dovetailed wooden end wall',(x,y+sy*(d/2-.011),z+.035),(w-.026,.023,.070),0,'x',.005,3)
            # cutout-style lip and real horizontal handle grip over opening; no arbitrary debris.
            box('End handle bridge',(x,y+sy*(d/2-.012),z+.082),(w*.44,.027,.014),0,'x',.004,2)
        mat=iron
        for sx in [-1,1]:
            for sy in [-1,1]:box('Pressed small corner bracket',(x+sx*(w/2-.015),y+sy*(d/2-.015),z+.040),(.026,.026,.057),0,'z',.004)
    contacts.append({'component':'lower bin '+str(i+1),'base':z,'shelfTop':.236,'gap':0})
# Assign real UV to flat/wood pieces; precomputed curved UVs retained on metal cans and paper wraps.
def project_uv(o,grain):
    m=o.data
    if m.uv_layers:return
    uv=m.uv_layers.new(name='SurfaceUV')
    for f in m.polygons:
        axis=max(range(3),key=lambda j:abs(f.normal[j]));a={'x':0,'y':1,'z':2}.get(grain,0);axes=[i for i in range(3) if i!=axis]
        if a not in axes:a=axes[0]
        b=next(i for i in axes if i!=a)
        for li in f.loop_indices:
            p=m.vertices[m.loops[li].vertex_index].co
            # use reasonable .3 m grain scale (Unity imported material textures already tiled).
            uv.data[li].uv=(p[a]*2.8,p[b]*2.8)
for o,t,g in parts:
    project_uv(o,g)
    M=o.data.materials[0]
    if M==paper:continue
    # Reuse actual approved atlas regions; never map across adjacent color/material tiles.
    if M==ash:region=(.018,.518,.464,.464)
    elif M==enamel:region=(.015,.025,.470,.950)
    elif M==rust:region=(.515,.025,.215,.45)
    elif any(w in o.name.lower() for w in ['lid','rim','seam','screw','corner bracket','shoe','handle']):region=(.015,.025,.22,.45)
    else:region=(.515,.525,.22,.45)
    uv=o.data.uv_layers.active; mn=[min(v.uv[k] for v in uv.data) for k in range(2)];mx=[max(v.uv[k] for v in uv.data) for k in range(2)]
    for li in uv.data:
        uu=(li.uv.x-mn[0])/max(mx[0]-mn[0],.000001);vv=(li.uv.y-mn[1])/max(mx[1]-mn[1],.000001)
        li.uv=(region[0]+uu*region[2],region[1]+vv*region[3])
models=[]
groups=[(M,[o for o,t,g in parts if o.data.materials[0]==M]) for M in [ash,enamel,iron,rust,paper]]
for M,group in groups:
    assert group
    bpy.ops.object.select_all(action='DESELECT')
    for o in group:o.select_set(True)
    bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();o=bpy.context.object;o.name='CH2_SupplyWorkshop_'+M.name.replace(' ','')
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b=bmesh.new();b.from_mesh(o.data);bmesh.ops.recalc_face_normals(b,faces=b.faces[:]);b.to_mesh(o.data);b.free()
    o.data.update();o.data.calc_loop_triangles();models.append(o)
for im in bpy.data.images:
    if im.filepath and im.size[0]>0:im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'SupplyWorkshop_Source.blend'))
stats=[{'name':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'boundsXYZ':[[min(v.co[k] for v in o.data.vertices),max(v.co[k] for v in o.data.vertices)] for k in range(3)]} for o in models]
(out/'supply-workshop-stats.json').write_text(json.dumps({'models':stats,'fiveTopTins':cans,'contacts':contacts,'existingRootCollider':{'center':[0,.35,0],'size':[1.76,.7,.60],'unchanged':True},'oldRoomPlacements':[{'room':'ch2-missing-water','position':[4.65,0,-2.7],'scale':.89,'rotation':0},{'room':'ch2-supply-counter','position':[-4.64,0,3.19],'scale':1,'rotation':11}]},indent=2),encoding='utf8')
# Real Blender inspection, studio only.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True
scene.view_settings.exposure=-.25
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1200;scene.render.resolution_y=900;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(simple('Review floor only',(.081,.091,.092),0,.87))
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.03,.52))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.1,3.9,3.4),650,(1,.82,.65),3.7);lamp((-2.8,2.4,2.7),380,(.70,.83,1),2.6);lamp((0,-2.8,3.6),400,(.87,.91,1),3.7)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale in [('SupplyWorkshop_34',(1.72,4.2,2.55),2.37),('SupplyWorkshop_52',(.63,3.1,.56+math.hypot(.63,3.1)*math.tan(math.radians(52))),2.35)]:
    cam.location=pos;cam.rotation_euler=(Vector((.03,.02,.56))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
