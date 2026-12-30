import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
wood=mat('FP_PaperLayers_OldLathWood',(.31,.211,.119),.90,0,'wood')
dark=mat('FP_PaperLayers_DarkCradle',(.18,.12,.074),.89,0,'wood')
plaster=mat('FP_PaperLayers_CrumbledPlaster',(.56,.51,.43),.98,0,'bare')
under=mat('FP_PaperLayers_OldUnderpaper',(.47,.35,.23),.96,0,'bare')
paper=mat('FP_PaperLayers_AgedLetterPaper',(.67,.58,.42),.96,0,'bare')
cream=mat('FP_PaperLayers_FadedCreamPaper',(.58,.52,.43),.96,0,'bare')
ink=mat('FP_PaperLayers_OldInk',(.11,.078,.051),.95,0,'bare')
wax=mat('FP_PaperLayers_DriedWax',(.38,.09,.062),.73,0,'bare')
cord=mat('FP_PaperLayers_FadedThread',(.40,.16,.115),.94,0,'bare')
iron=mat('FP_PaperLayers_OldNail',(.22,.23,.21),.78,.41,'bare')
# Original wallpaper designs, not flat color: small worn historic geometric/botanical motifs,
# stained edges and subtle fiber/grain. Four themed layers on the actual ripped physical surfaces.
def wallpaper(name,rgb,decor,kind):
    N=512;x,y=np.meshgrid(np.linspace(0,1,N),np.linspace(0,1,N));noise=rng.random((N,N));small=.5+.24*np.sin(18*x+13*y)+.18*np.cos(29*x-17*y)+.08*np.sin(11*x-37*y)
    u=(x*4+.5*(np.floor(y*6)%2))%1-.5;v=(y*6)%1-.5
    def line(d,w=.035):return np.exp(-((d/w)**2))
    if kind=='floral':
        petal=np.zeros_like(x)
        for a in range(6):
            th=a*pi/3;du=u-.15*cos(th);dv=v-.15*sin(th);petal=np.maximum(petal,np.exp(-((du/.07)**2+(dv/.10)**2)))
        pattern=np.maximum(petal,np.exp(-((u/.065)**2+(v/.065)**2)))
        pattern=np.maximum(pattern,.50*line(abs(u)-.09-.12*np.sin(v*9),.022)*np.exp(-(v/.33)**4))
    elif kind=='diamond':
        pattern=line(abs(u)+abs(v)-.31,.025)+.55*line(abs(u)+abs(v)-.40,.018)
        pattern=np.maximum(pattern,.75*np.exp(-((u/.066)**2+(v/.066)**2)))
    elif kind=='stripe':
        pattern=.56*line(abs(u)-.32,.045)+.45*line(abs(u)-.19,.015)+.42*line(u,.022)*np.exp(-(v/.35)**4)
        pattern=np.maximum(pattern,.65*np.exp(-((u/.08)**2+(v/.13)**2)))
    else:
        pattern=.70*line(v-.135*np.cos(u*9),.024)*np.exp(-(u/.28)**4)+.48*line(v+.13*np.cos(u*9),.023)
    pat=np.clip(pattern,0,1)
    fade=.76+.12*small+.12*noise
    stain=.88+.12*np.sin(x*12+y*9)+.07*np.cos(x*31-y*17)
    for sx,sy,rx,ry in [(.22,.25,.034,.056),(.76,.80,.060,.036),(.45,.06,.10,.01)]:stain*=1-.15*np.exp(-((x-sx)**2/rx+(y-sy)**2/ry))
    col=np.array(rgb)[None,None,:]*(1-pat[:,:,None]*.85)+np.array(decor)[None,None,:]*pat[:,:,None]*.85
    rgba=np.ones((N,N,4),dtype=np.float32);rgba[:,:,:3]=col*fade[:,:,None]*stain[:,:,None]
    im=bpy.data.images.new(name,N,N);im.pixels.foreach_set(rgba.ravel());im.filepath_raw=os.path.join(out,name+'.png');im.file_format='PNG';im.save();im.pack()
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*rgb,1);nt=m.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Roughness'].default_value=.96;q=nt.nodes.new('ShaderNodeTexImage');q.image=im;nt.links.new(q.outputs['Color'],p.inputs['Base Color']);return m
wp=[wallpaper('FP_PaperLayers_FadedRustFloral',(.48,.28,.22),(.65,.48,.31),'floral'),wallpaper('FP_PaperLayers_MutedSageStripe',(.35,.43,.33),(.59,.57,.40),'stripe'),wallpaper('FP_PaperLayers_OchreDiamond',(.53,.43,.29),(.34,.25,.18),'diamond'),wallpaper('FP_PaperLayers_SlateLeaf',(.36,.44,.47),(.59,.55,.42),'leaf')]
# Low old display cradle with grounded slot/base. No tall doorway/threshold; five narrow recovered samples.
box('Low solid floor supported wooden cradle',(0,-.11,.0795),(2.0,.64,.159),dark,.013)
box('Worn cradle inner support surface',(0,-.11,.168),(1.91,.54,.026),wood,.005)
box('Rear sample retaining rail',(0,-.364,.194),(1.91,.055,.052),wood,.005)
box('Front sample retaining rail',(0,.043,.194),(1.91,.045,.052),wood,.005)
# Genuine thin irregular layered slabs. Front-facing toward +Y; tilt toward back as they rise.
# Local outline points are normalized x,z, per-panel transform preserves old row sizes.
explicit=[]
def panel(n,cx,cy,base,w,h,poly,depth,thick,m,lean=.085,curl=None):
    verts=[];N=len(poly)
    for side in (-1,1):
        for u,v in poly:
            f=v;yy=cy-lean*f+depth+side*thick/2
            if curl:yy+=curl(u,v)
            verts.append((cx+u*w,yy,base+v*h))
    # Tessellate concave planar outline, then use real thickness. Front surface has +Y normal.
    points=[Vector((u,v,0)) for u,v in poly];tris=tessellate_polygon([points]);idx={tuple(p):i for i,p in enumerate(points)}
    tri=[tuple(t) if isinstance(t[0],int) else tuple(idx[tuple(q)] for q in t) for t in tris]
    # x,z outline counter-clockwise -> normal -Y; reverse for front
    faces=[tuple(t) for t in tri]+[tuple(N+i for i in reversed(t)) for t in tri]
    faces+=[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    me=bpy.data.meshes.new(n);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    uv=me.uv_layers.new(name='PropUV')
    for f in me.polygons:
        for l in f.loop_indices:
            u,v=poly[me.loops[l].vertex_index%N];uv.data[l].uv=(u+.5,v)
    explicit.append(o);return o
# Sub-centimetre frayed edges around the authored larger tears, not generic angular slabs.
def torn(poly,w,h,amp,salt):
    result=[]
    for i,a in enumerate(poly):
        b=poly[(i+1)%len(poly)];dx=(b[0]-a[0])*w;dz=(b[1]-a[1])*h;L=(dx*dx+dz*dz)**.5
        if L<.008:result.append(a);continue
        n=max(1,int(L/.025));nx=-dz/L;nz=dx/L
        for j in range(n):
            t=j/n;off=0 if j==0 else amp*(.64*sin(i*7.7+j*2.9+salt)+.36*cos(i*4.3+j*5.1-salt))
            u=a[0]+(b[0]-a[0])*t+nx*off/w;v=a[1]+(b[1]-a[1])*t+nz*off/h
            result.append((u,v))
    return result
outlines=[
 [(-.48,0),(.46,0),(.50,.28),(.42,.64),(.50,.88),(.30,.97),(.10,.94),(-.08,1.0),(-.31,.91),(-.49,.94),(-.46,.56),(-.50,.24)],
 [(-.48,0),(.49,0),(.47,.30),(.50,.67),(.34,.85),(.47,.99),(.05,1.0),(-.18,.92),(-.40,.98),(-.49,.75),(-.46,.45)],
 [(-.46,0),(.47,0),(.50,.34),(.38,.54),(.49,.85),(.29,.98),(.13,.91),(-.08,1.0),(-.30,.98),(-.49,.89),(-.50,.50)],
 [(-.48,0),(.49,0),(.48,.29),(.50,.68),(.42,.89),(.20,1),(-.01,.93),(-.22,.96),(-.45,.88),(-.49,.47)],
 [(-.49,0),(.49,0),(.45,.42),(.50,.61),(.39,.91),(.18,.99),(-.12,.91),(-.30,1),(-.47,.94),(-.50,.49)]
]
patches=[
 [(-.43,.04),(.43,.035),(.42,.27),(.25,.36),(.32,.54),(.06,.61),(.18,.79),(-.11,.87),(-.31,.91),(-.43,.85)],
 [(-.43,.12),(.42,.07),(.41,.44),(.25,.58),(.37,.73),(.18,.85),(-.06,.96),(-.22,.82),(-.40,.91),(-.42,.51)],
 [(-.43,.08),(.44,.07),(.38,.24),(.48,.42),(.19,.46),(.31,.64),(.16,.76),(-.14,.90),(-.39,.86),(-.42,.44)],
 [(-.44,.14),(.42,.08),(.39,.43),(.21,.49),(.41,.68),(.15,.83),(-.08,.82),(-.27,.91),(-.44,.81),(-.43,.50)],
 [(-.44,.04),(.42,.05),(.39,.26),(.18,.35),(.34,.50),(.08,.58),(.20,.75),(-.06,.88),(-.31,.92),(-.44,.77)]
]
for i in range(5):
    cx=-.72+i*.36;cy=-.208-(i%3)*.035;base=.181;w=.338;h=[1.11,1.115,1.035,1.00,.92][i];lean=.086+(i%2)*.018
    # Plaster and exposed lath each occupy true thickness with irregular, chipped silhouettes.
    panel('Old narrow lath-backed sample '+str(i),cx,cy,base,w,h,outlines[i],0,.031,wood,lean)
    # A few damaged backing laths visible near the worn upper edge of selected boards.
    if i in (0,2,4):
        for j in range(3):
            z=.65+j*.10;y=cy-lean*z+.018
            box('Physical exposed timber lath',(cx,y,base+h*z),(w*.80,.022,.035),wood,.002)
    pshape=[(u*.95,v*.985) for u,v in outlines[i]]
    # irregular plaster segment with intentionally exposed upper/right lath, never a fake void.
    pshape= [(u,v*(.91 if i in (0,2,4) and v>.70 else 1.0)) for u,v in pshape]
    panel('Chipped real plaster skin '+str(i),cx,cy,base,w,h,torn(pshape,w,h,.004,i),.021,.022,plaster,lean)
    panel('Older torn brown underpaper '+str(i),cx,cy,base,w,h,torn([(u*.96,v*.96) for u,v in patches[i]],w,h,.0023,i+5),.034,.006,under,lean)
    # Shallow loose wallpaper curls and sharply irregular torn edge. Actual physical+layered paper.
    shape=[(u*.88,v*.94) for u,v in patches[i]]
    curl=lambda u,v: .016*max(0,(v-.58)/.42)**2*(.55+.45*sin(u*12+i))+.010*max(0,(u-.21)/.25)**2
    panel('Peeling historic wallpaper layer '+str(i),cx,cy,base,w,h,torn(shape,w,h,.0032,i+10),.039,.003,wp[i%4],lean,curl)
    # One small authentic torn paper fragment curled away from a lower corner.
    frag=[(-.36,.40),(-.12,.39),(-.22,.56),(-.34,.66),(-.42,.56)]
    frag=[(u,v+.061*(i%3-1)) for u,v in frag] if i%2==0 else [(-u,v+.061*(i%3-1)) for u,v in reversed(frag)]
    f0=min(v for u,v in frag)
    panel('Small curling remnant '+str(i),cx,cy,base,w,h,torn(frag,w,h,.003,i+20),.044,.003,wp[(i+1)%4],lean,lambda u,v:.060*max(0,(v-f0)/.26)**2)
    for z in(.10,.86):
        y=cy-lean*z+.048
        cyl('Old rusted sample retaining nail',(cx-.129,y,base+h*z),.007,.010,iron,'y',10)
    # Each recovered panel physically leans in a cut slot in the cradle.
    box('Narrow timber sample foot stop',(cx,cy+.061,.193),(.307,.036,.051),dark,.004)
# Consolidation preserves explicitly authored wallpaper UV coordinates.
def finish(name):
    objs=[o for o in bpy.context.scene.objects if o.type in ('MESH','CURVE') and not o.get('finished',False)]
    for o in objs:
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
        if o not in explicit:
            while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
            bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='PropUV'
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        if o.type=='MESH' and not o.get('finished',False):o.select_set(True)
    bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles();o['finished']=True;explicit.clear()
    report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers]}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    return o,report
layers,layr=finish('PaperLayers')
# Separate packet: five actual thin folded letter sheets at original scale, top sealed envelope.
def flat_sheet(n,cx,cy,z,w,d,a,m,fold=.0):
    poly=[(-.5,-.46),(-.42,-.50),(.48,-.48),(.50,-.34),(.48,.48),(.36,.50),(-.48,.46),(-.50,.25)]
    verts=[];N=len(poly)
    for h in(-.002,.002):
        for u,v in poly:
            X=w*u;Y=d*v;zz=z+h+.005*sin((u+.5)*pi)+fold*max(0,(v-.25)/.25)**2
            verts.append((cx+X*cos(a)-Y*sin(a),cy+X*sin(a)+Y*cos(a),zz))
    faces=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    me=bpy.data.meshes.new(n);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    return o
# Older documents partly overlap rather than large upright slabs; grounded stack retains paper motif.
for i,(x,y,a,m) in enumerate([(-.22,.05,-.13,cream),(-.12,-.07,.08,paper),(.00,.065,-.075,cream),(.13,-.04,.115,paper)]):
    z=.006+.007*i
    flat_sheet('Old folded letter sheet '+str(i),x,y,z,.389,.262,a,m,.007)
    for j in range(3):
        box('Faded unreadable writing mark',(x-.038,y-.062+.030*j,z+.008),(.185-.024*j,.003,.001),ink,.0005,a)
# Top envelope with physical folded pocket and triangular sealing flap, at tiny paper-like height.
cx=.205;cy=.034;z=.036
flat_sheet('Old envelope pocket',cx,cy,z,.39,.258,-.06,paper,.003)
# Raised triangular flap with a visibly folded crease and actual thickness.
vs=[(cx-.188,cy+.112,z+.006),(cx+.186,cy+.112,z+.007),(cx+.015,cy-.005,z+.018),(cx-.006,cy+.023,z+.010)]
me=bpy.data.meshes.new('Folded triangular envelope flap');me.from_pydata(vs,[],[(0,1,2,3)]);me.update();o=bpy.data.objects.new('Folded triangular envelope flap',me);bpy.context.collection.objects.link(o);me.materials.append(cream)
md=o.modifiers.new('Thick folded paper','SOLIDIFY');md.thickness=.003
for a,b in [((cx-.186,cy-.114,z+.008),(cx-.010,cy+.008,z+.010)),((cx+.187,cy-.114,z+.008),(cx+.007,cy+.009,z+.011))]:tube('Raised paper seam',[a,b],.0013,under)
# Sealing wax on actual flap and one restrained red string crossing the old packet.
cyl('Dried sealing wax',(cx+.004,cy-.003,z+.022),.031,.006,wax,'z',28)
cyl('Indented wax impression',(cx+.004,cy-.003,z+.026),.019,.002,under,'z',24)
tube('Old red tying thread',[(-.37,.185,.014),(-.223,.10,.023),(-.071,.028,.040),(.09,-.030,.049),(.25,-.11,.049),(.42,-.17,.017)],.0045,cord)
envelope,envr=finish('FoldedEnvelope')
report={'meshes':{'PaperLayers':layr,'FoldedEnvelope':envr},'source':'FloorSession.ChildhoodIISpecialArt.cs SpecialInterior.PaperLayers/FoldedEnvelope; original Place(far,1.09,.43), Place(near,.62,.38); no collider or actual secret door/interaction','legacy_envelope':{'base_width':2.0,'base_depth':.64,'slabs_top':1.32,'paper_extent_x':[-.464,.515],'paper_extent_z':[-.208,.286]},'geometry':'five real leaning lath/plaster/torn wallpaper samples and single packet of five folded letters, physical layers/thickness, no false passage'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'PaperLayersFoldedEnvelope.blend'))
# Local studio assembly; individual scene P pivots untouched.
layers.location=(-.46,0,0);envelope.location=(1.34,.11,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.7))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),480,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.45
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('PaperLayersFoldedEnvelope_ThreeQuarter',65,24),('PaperLayersFoldedEnvelope_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((.12,0,.65));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_PAPER_LAYERS',json.dumps(report))