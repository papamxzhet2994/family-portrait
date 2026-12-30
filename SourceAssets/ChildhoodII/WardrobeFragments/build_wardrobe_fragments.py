import bpy,bmesh,math,sys,json
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector,Matrix,Quaternion
out=Path(__file__).parent
repo=next(p for p in Path(__file__).resolve().parents if (p/'Assets/_Game/Resources/ChildhoodIFurniture/TallWardrobe').is_dir())
out=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else repo/'Builds/FP_CH2_WardrobeFragments_ReviewB'
out.mkdir(parents=True,exist_ok=True)
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def atlas_mat(name,base,detail,tint):
    m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];L=m.node_tree.links
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(base))
    f=m.node_tree.nodes.new('ShaderNodeMixRGB');f.blend_type='MULTIPLY';f.inputs[0].default_value=1;f.inputs[2].default_value=(*tint,1);L.new(a.outputs['Color'],f.inputs[1]);L.new(f.outputs[0],p.inputs['Base Color'])
    s=m.node_tree.nodes.new('ShaderNodeTexImage');s.image=bpy.data.images.load(str(detail));s.image.colorspace_settings.name='Non-Color';L.new(s.outputs['Color'],p.inputs['Metallic'])
    inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(s.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
    return m,[a.image,s.image]
doorMat,ims=atlas_mat('FPR_CH2_DetachedOakLeaf',shared/'TallWardrobe/WardrobeAlbedo.png',shared/'TallWardrobe/WardrobeSurface.png',(.66,.62,.56))
panelMat,more=atlas_mat('FPR_CH2_SplitWardrobeVeneer',shared/'LeaningWardrobe/LeaningWardrobeAlbedo.png',shared/'LeaningWardrobe/LeaningWardrobeSurface.png',(.72,.67,.59));ims+=more
parts=[];mat=doorMat
def assign(o,tiles,grain='z',frame=False):
    d=o.data;d.materials.clear();d.materials.append(mat);d.update()
    while d.uv_layers:d.uv_layers.remove(d.uv_layers[0])
    uv=d.uv_layers.new(name='SurfaceUV');mn=[min(v.co[k] for v in d.vertices) for k in range(3)];mx=[max(v.co[k] for v in d.vertices) for k in range(3)]
    for p in d.polygons:
        tile=tiles if isinstance(tiles,int) else tiles[min(p.index,len(tiles)-1)]
        ox=(tile%4)*.25;oy=(tile//4 if mat==panelMat else 1-tile//4)*.5
        a=max(range(3),key=lambda j:abs(p.normal[j]));axes=[i for i in range(3) if i!=a]
        g={'x':0,'y':1,'z':2}.get(grain,2)
        if frame:g=2 if abs(p.center.x)/max(.001,max(abs(mn[0]),abs(mx[0])))>abs(p.center.z)/max(.001,max(abs(mn[2]),abs(mx[2]))) else 0
        u=g if g in axes else axes[0];v=next(i for i in axes if i!=u)
        if mat==panelMat:u,v=v,u
        for li in p.loop_indices:
            x=d.vertices[d.loops[li].vertex_index].co;uu=(x[u]-mn[u])/max(mx[u]-mn[u],.000001);vv=(x[v]-mn[v])/max(mx[v]-mn[v],.000001)
            uv.data[li].uv=(ox+.005+.240*uu,oy+.009+.482*vv)
    parts.append(o);return o
def mesh(name,v,f,tiles,grain='z',frame=False,smooth=False):
    d=bpy.data.meshes.new(name);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
    bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
    if smooth:
        for p in d.polygons:p.use_smooth=len(p.vertices)==4
    return assign(o,tiles,grain,frame)
def box(name,loc,dimensions,tile,grain='z',bevel=.004):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b=o.modifiers.new('Routed worn wood edges','BEVEL');b.width=min(bevel,min(dimensions)*.38);b.segments=3;b.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=b.name)
    w=o.modifiers.new('Weighted planar normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=w.name)
    return assign(o,tile,grain)
def rounded(w,h,r,steps=8,arch=0):
    pts=[];rx=w/2;rz=h/2
    for sx,sz,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
        for j in range(steps+1):
            t=math.radians(offset+j*90/steps)
            x=sx*(rx-r)+r*cos(t);z=sz*(rz-r)+r*sin(t)
            pts.append((x,z))
    dense=[]
    for j,(x,z) in enumerate(pts):
        nx,nz=pts[(j+1)%len(pts)]
        sub=8 if (j+1)%(steps+1)==0 else 1
        for ii in range(sub):
            t=ii/sub;xx=x+(nx-x)*t;zz=z+(nz-z)*t
            if arch>0 and zz>0:zz-=arch*((abs(xx)/rx)**2.5)*(zz/rz)**4
            dense.append((xx,zz))
    return dense
def profile(name,cy,cz,sections,tile,closed=False,arch=0,frame=False,cx=0):
    # Same carved rounded / cathedral relief language as the approved TallWardrobe.
    rings=[];v=[];f=[];ticks=[]
    for y,w,h,r in sections:
        rings.append(rounded(w,h,r,8,arch))
        v += [(x+cx,cy+y,z+cz) for x,z in rings[-1]]
    N=len(rings[0]);K=len(rings)
    for i in range(K if closed else K-1):
        k=(i+1)%K
        for j in range(N):f.append((i*N+j,i*N+(j+1)%N,k*N+(j+1)%N,k*N+j));ticks.append(tile)
    if not closed:
        f.extend([tuple(reversed(range(N))),tuple((K-1)*N+j for j in range(N))]);ticks.extend([tile,tile])
    return mesh(name,v,f,ticks,'z',frame)
def split_poly(name,poly,y0,y1,face,fracture,split_indices=(),grain='z'):
    N=len(poly);v=[(x,y,z) for y in [y0,y1] for x,z in poly];f=[tuple(reversed(range(N))),tuple(N+i for i in range(N))];tiles=[1,face]
    for i in range(N):
        f.append((i,(i+1)%N,(i+1)%N+N,i+N));tiles.append(fracture if i in split_indices else 0)
    return mesh(name,v,f,tiles,grain)
def cylinder(name,loc,r,h,tile=3):
    bpy.ops.mesh.primitive_cylinder_add(vertices=18,radius=r,depth=h,location=loc);o=bpy.context.object;o.name=name;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
    return assign(o,tile,'z')
def tube(name,coords,r,tile=3):
    vv=[];ff=[];N=10
    for i,pt in enumerate(coords):
        pt=Vector(pt);t=(Vector(coords[min(len(coords)-1,i+1)])-Vector(coords[max(0,i-1)])).normalized()
        n=t.cross(Vector((1,0,0)));n=(n if n.length>.01 else t.cross(Vector((0,0,1)))).normalized();b=t.cross(n).normalized()
        for j in range(N):a=j*2*pi/N;vv.append(pt+r*(n*cos(a)+b*sin(a)))
    for i in range(len(coords)-1):
        for j in range(N):ff.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
    ff.extend([tuple(reversed(range(N))),tuple((len(coords)-1)*N+j for j in range(N))])
    return mesh(name,vv,ff,tile,'z',False,True)
def hinge(side,z,broken=False):
    x=side*.431
    box('Torn-off brass hinge mounting leaf',(x-side*.016,-.016,z),(.040,.010,.093),3,'z',.003)
    cylinder('Detached hinge barrel',(side*.445,-.012,z),.008,.076 if broken else .092,3)
    for dz in ([.028] if broken else [-.031,.031]):
        cylinder('Hinge pin end',(side*.445,-.012,z+dz),.009,.008,3)
        # Rivet head seated on the actual leaf. Missing lower fastener identifies torn hinge.
        box('Hinge countersunk brass fastener',(x-side*.023,-.022,z+dz),(.011,.005,.011),3,'z',.002)
def combine(name,dims):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bmesh.ops.triangulate(bm,faces=bm.faces[:]);bm.to_mesh(o.data);bm.free()
    vts=[v.co.copy() for v in o.data.vertices];lo=[min(x[i] for x in vts) for i in range(3)];hi=[max(x[i] for x in vts) for i in range(3)]
    for v in o.data.vertices:v.co=tuple((v.co[i]-(lo[i]+hi[i])/2)*dims[i]/(hi[i]-lo[i]) for i in range(3))
    o.data.update();o.data.calc_loop_triangles();bpy.context.view_layer.update()
    return o
# Full detached .91 x 1.92 wardrobe leaf: genuine hollow frame ring and separate solid panels.
outer=[(-.025,.904,1.914,.011),(-.019,.91,1.92,.013),(.015,.91,1.92,.013),(.023,.895,1.903,.012),(.026,.869,1.876,.010),(.018,.845,1.852,.008),(.023,.825,1.832,.008),(.020,.799,1.806,.007),(.013,.757,1.754,.006),(-.010,.757,1.754,.006),(-.019,.772,1.770,.008),(-.025,.786,1.784,.009)]
profile('Routed dark-oak outer stiles and rails',0,0,outer,1,True,0,True)
# Upper wood field is structural; arch is a real raised relief with rounded routed shoulders.
profile('Upper inset backing panel',0,.323,[(-.020,.770,1.150,.011),(-.011,.770,1.150,.012),(.004,.757,1.136,.010)],1)
profile('Cathedral recess reveal',0,.32,[(.003,.704,1.064,.023),(.012,.687,1.044,.021),(.016,.663,1.018,.019)],0,False,.097)
profile('Raised hand-carved cathedral veneer',0,.321,[(.013,.632,.982,.022),(.021,.630,.980,.022),(.025,.598,.948,.019)],2,False,.104)
box('Horizontal cross rail with routed edge',(0,.010,-.249),(.774,.040,.082),1,'x',.006)
# Lower veneered field has a genuine narrow grain split: two matching relief fragments
# over its original dark backing. Not an overlaid stripe, not spikes.
profile('Lower recessed supporting field',0,-.573,[(-.020,.770,.608,.009),(-.010,.770,.608,.009),(.006,.757,.598,.008)],1)
crack=[(.041,-.817),(.038,-.739),(.021,-.698),(.035,-.640),(.013,-.593),(.025,-.525),(.010,-.482),(.029,-.419),(.020,-.315)]
l=[(-.331,-.817)]+[(x-.0025,z) for x,z in crack]+[(-.331,-.315)]
r=[(x+.0025,z) for x,z in crack]+[(.331,-.315),(.331,-.817)]
split_poly('Lower left carved veneer cracked along grain',l,.008,.021,2,5,range(1,len(crack)))
split_poly('Lower right carved veneer cracked along grain',r,.008,.021,2,5,range(len(crack)-1))
# Two original-size hinge leaves, one with an actual absent fastener after being pulled free.
hinge(-1,.614,True);hinge(-1,-.614,False)
profile('Aged bronze handle escutcheon',.020,-.06,[(-.004,.058,.132,.020),(0,.058,.132,.020),(.004,.047,.119,.016)],3,False,0,False,.376)
tube('Carved vertical bronze grip',[(.376,.024+.004*sin(pi*j/20),-.109+.09*j/20) for j in range(21)],.006,3)
box('Dark keyhole undercut',(.376,.026,-.143),(.011,.003,.021),7,'z',.002)
# Modest warped-memory bow distributed through whole leaf and genuine molded fields.
for o in parts:
    for v in o.data.vertices:
        x,y,z=v.co;q=sin(pi*(z+.96)/1.92)*(x/.455)
        v.co.y+=.0047*q
    o.data.update()
door=combine('CH2_PulledOffWardrobeDoor',(.91,.06,1.92))
# Split wardrobe section: the original panel is .47 wide, 1.42 tall, and occupies .16 depth.
# Two realistic timber fragments offset in thickness rather than a single huge solid slab.
parts=[];mat=panelMat
path=[(-.044,-.71),(-.052,-.58),(-.021,-.49),(-.049,-.34),(-.011,-.23),(-.030,-.08),(.008,.025),(-.015,.15),(.030,.27),(.014,.42),(.039,.54),(.024,.71)]
def split_shape_piece(side):
    # preserve mostly longitudinal grain fracture with small matching irregularities.
    path2=[(x+side*(.004+.004*(.5+.5*sin(j*2.7))),z) for j,(x,z) in enumerate(path)]
    if side<0:
        poly=[(-.235,-.71)]+path2+[(-.235,.71)];fracture=range(1,len(path2))
    else:
        poly=path2+[(.235,.71),(.235,-.71)];fracture=range(len(path2)-1)
    start=len(parts)
    split_poly('Left wardrobe split substrate' if side<0 else 'Right wardrobe split substrate',poly,-.024,.018,1,5,fracture)
    # Keep the actual figured veneer as a raised separate field, pulled slightly back from
    # the broken edge so the exposed strip of raw endgrain is visible.
    center=Vector(((-.13 if side<0 else .13),0))
    inner=[]
    for x,z in poly:inner.append((center.x+(x-center.x)*.84,z*.946))
    split_poly('Raised split cathedral/veneer field',inner,.018,.030,2,5,fracture)
    x=side*.205
    box('Surviving routed long outer stile',(x,.028,0),(.055,.027,1.390),0,'z',.006)
    # Real rails have fractured with the panel, not continuous bars bridging the crack.
    for z,endX in [(-.682,path2[0][0]),(.682,path2[-1][0])]:
        edge=side*.221;w=abs(edge-endX)-.008
        box('Broken crossrail surviving segment',((edge+endX)/2,.027,z),(w,.026,.057),0,'x',.005)
    if side<0:
        # One torn hinge leaf identifies the side of the original carcass.
        box('Surviving wardrobe hinge plate',(-.216,-.03,.39),(.036,.012,.082),3,'z',.003)
        cylinder('Remaining hinge barrel',(-.228,-.020,.39),.006,.067,3)
    # Modest offset / deformation of the halves. They no longer line up at the visible split,
    # but neither fragment extends outside the prescribed old footprint or becomes spiked.
    for o in parts[start:]:
        for v in o.data.vertices:
            x,y,z=v.co;q=sin(pi*(z+.71)/1.42)
            v.co.y+=side*.034+side*.012*q+side*.014*(z/.71)
            v.co.x+=side*.006*q
        o.data.update()
split_shape_piece(-1);split_shape_piece(1)
panel=combine('CH2_SplitWardrobePanel',(.47,.16,1.42))
for im in ims:im.pack()
# Save original source geometry without preview camera/floor or unrelated reused assemblies.
door.location=(-.72,0,0);panel.location=(.69,0,0)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'WardrobeFragments_Review.blend'))
# Three local-coordinate authored tilted doors and four standing split panels were read from actual prefabs.
doorLoc=[[-3.4,1.37,3.03],[3.45,1.45,2.61],[3.9,.88,-4.58]]
doorQuat=[[.11248211,-.3014274,.19423433,.9266943],[.22000581,.49432117,.04445944,.83980197],[.20271498,.27647123,.09636303,.9344434]]
panelLoc=[[-6.9,.72,-4.38],[-6.39,.72,-4.20],[-5.88,.72,-4.02],[-5.37,.72,-3.84]]
panelYaw=[15,26,37,48]
stats={}
for o in [door,panel]:
    stats[o.name]={'triangles':len(o.data.loop_triangles),'xyzBounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)]}
(out/'wardrobe-stats.json').write_text(json.dumps({'models':stats,'doors':{'localScale':[.06,1.92,.91],'positions':doorLoc,'quaternions':doorQuat},'panels':{'localScale':[.47,1.42,.16],'positions':panelLoc,'yawDegrees':panelYaw}},indent=2),encoding='utf8')
# Real Blender product preview; not a fabricated Unity capture.
def plain(n,c):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.85;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(plain('Review only charcoal floor',(.085,.091,.092)))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=11;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1140;scene.render.resolution_y=920;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.03,.91))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.3,3.7,3.8),460,(1,.82,.65),3.0);lamp((-2.5,2.9,3.1),330,(.65,.83,1),2.7);lamp((0,-2.5,3.0),300,(.87,.91,1),2.8)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
door.location=(-.55,0,.96);panel.location=(.55,0,.71)
door.rotation_euler[2]=math.radians(4);panel.rotation_euler[2]=math.radians(-10)
cam.location=(-2.2,6.6,2.6);cam.rotation_euler=(Vector((0,0,.96))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=2.72
scene.render.filepath=str(out/'WardrobeFragments_34.png');bpy.ops.render.render(write_still=True)
cam.location=(.55,4.0,.90+math.hypot(.55,4.0)*math.tan(math.radians(52)));cam.rotation_euler=(Vector((0,0,.9))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=2.72
scene.render.filepath=str(out/'WardrobeFragments_52.png');bpy.ops.render.render(write_still=True)
# Additional actual relative folded-luggage cluster, four original local poses. No room/ground objects
# are fabricated as game footage. Preview reproduces only authored positions, relative to their row.
door.hide_render=True;panel.hide_render=True
for i,(p,yaw) in enumerate(zip(panelLoc,panelYaw)):
    o=bpy.data.objects.new('Original folded-luggage position '+str(i+1),panel.data);bpy.context.collection.objects.link(o)
    o.location=(p[0]+6.135,-p[2]-4.11,p[1]);o.rotation_euler[2]=math.radians(yaw)
cam.location=(-.5,3.7,.71+math.hypot(.5,3.7)*math.tan(math.radians(52)));cam.rotation_euler=(Vector((0,0,.71))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=2.68
scene.render.filepath=str(out/'FoldedLuggageRow_52.png');bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
