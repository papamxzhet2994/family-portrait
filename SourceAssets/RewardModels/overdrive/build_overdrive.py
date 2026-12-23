"""Overdrive — fictional twin exposed-valve assembly for FAMILY PORTRAIT.
Blender 4.3; front -Y in Blender, Unity +Z at export. Original modeled patina
and two transparent profiled bulb shells with visible warm coiled filaments.
This is decorative game art, not functional electrical hardware.
"""
from pathlib import Path
import math, struct, zlib
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi, tau, exp
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/RewardModels/overdrive'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def png(path,arr):
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=arr[::-1].astype(np.uint8);h,w,c=rows.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows),9))+chunk(b'IEND',b''))
# 4 original surface swatches: cast Bakelite, tarnished brass, charcoal anode plate and ceramic.
N=256; yy,xx=np.mgrid[:N,:N];u=(xx+.5)/N;v=(yy+.5)/N;A=np.zeros((N*2,N*2,3))
for i,base in enumerate([[69,44,30],[141,96,44],[61,60,55],[195,178,134]]):
    rg=np.random.default_rng(128+i)
    field=4*np.sin(tau*(u*1.1+v*1.5))+3*np.cos(tau*(u*4.3-v*.5))+5*np.sin(tau*(u*1.85+v*.74))
    marble=3*np.sin(tau*(u*4.1+v*1.3+2*np.sin(tau*(v*1.2+u*.44)))) if i==0 else 0
    oxid=np.maximum(0,(np.sin(tau*(u*.87+v*1.2))+.4*np.cos(tau*(u*4.4-v*4.1))-.5))
    wear=np.maximum(0,1-np.minimum(u,1-u)*7)+np.maximum(0,1-np.minimum(v,1-v)*9)
    col=np.array(base)+(field+marble+rg.normal(0,2.1,(N,N)))[:,:,None]
    col-=12*oxid[:,:,None]*([.48,.63,.36] if i==1 else [1,.75,.6])
    col+=wear[:,:,None]*(10 if i in (0,1) else 5)*[1,.74,.55]
    if i==1:col+=(3*np.sin(tau*v*104)+2*np.sin(tau*(u*.9+v*220)))[:,:,None]
    if i==2:col+=(2*np.cos(tau*v*90))[:,:,None]
    A[i//2*N:(i//2+1)*N,i%2*N:(i%2+1)*N]=np.clip(col,0,255)
png(OUT/'MaterialAtlas.png',A)
def srgb(a):return a/12.92 if a<=.04045 else ((a+.055)/1.055)**2.4
def mat(name,color,rough,metal=0,tex=None,alpha=1,em=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*map(srgb,color),alpha)
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;p.inputs['Alpha'].default_value=alpha
    if tex:
        t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(str(OUT/tex),check_existing=True);m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    if em:
        p.inputs['Emission Color'].default_value=(*em,1);p.inputs['Emission Strength'].default_value=1
    return m
bak=mat('FP_Overdrive_Bakelite',(1,1,1),.68,tex='MaterialAtlas.png')
brass=mat('FP_Overdrive_Brass',(1,1,1),.38,.67,tex='MaterialAtlas.png')
iron=mat('FP_Overdrive_Anode',(1,1,1),.59,.23,tex='MaterialAtlas.png')
cer=mat('FP_Overdrive_Ceramic',(1,1,1),.52,tex='MaterialAtlas.png')
gl=mat('FP_Overdrive_Glass',(.82,.88,.90),.25,alpha=.10)
heat=mat('FP_Overdrive_Filament',(1,.51,.10),.45,.18,em=(1.35,.25,.025))
label=mat('FP_Overdrive_Label',(1,1,1),.76,tex='VoltsLabel.png')
obs=[]
def uv(zone,u,v):
    if zone is None:return (u,v)
    return ((zone%2+min(1,max(0,u))*.980+.010)*.5,(zone//2+min(1,max(0,v))*.980+.010)*.5)
def geo(name,vs,fs,uvs,mt,smooth=True):
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();ul=me.uv_layers.new(name='SurfaceUV')
    for f in me.polygons:
        f.use_smooth=smooth
        for li in f.loop_indices:ul.data[li].uv=uvs[me.loops[li].vertex_index]
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
    me.materials.append(mt);o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);obs.append(o);return o
def rings(name,vertices,coords,mt,cap=False,smooth=True):
    n=len(vertices[0]);L=len(vertices);fs=[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(L-1) for i in range(n-1)]
    if cap:fs.extend([tuple(range(n-1,0,-1)),tuple((L-1)*n+i for i in range(n-1))])
    return geo(name,[p for q in vertices for p in q],fs,[p for q in coords for p in q],mt,smooth)
def roundbox(name,hx,hy,cx,cy,prof,zone,mt,rc=.024):
    rows=[];uvs=[]
    # Quarter-arc profile at every corner, separate bevel rails around a solid molded section.
    for j,(scale,z) in enumerate(prof):
        row=[];tex=[]
        for k in range(33):
            c=(k//8)%4;t=(k%8)/7
            a=t*pi/2+c*pi/2;sx,sy=[(1,1),(-1,1),(-1,-1),(1,-1)][c]
            x=(hx-rc)*sx+rc*cos(a);y=(hy-rc)*sy+rc*sin(a)
            row.append((cx+scale*x,cy+scale*y,z));tex.append(uv(zone,k/32,j/max(1,len(prof)-1)))
        rows.append(row);uvs.append(tex)
    ob=rings(name,rows,uvs,mt,True)
    # The solid deck is planar UV-mapped; side walls keep their swept UV coordinates.
    for f in ob.data.polygons:
        if len(f.vertices)>4:
            for li in f.loop_indices:
                p=ob.data.vertices[ob.data.loops[li].vertex_index].co
                ob.data.uv_layers.active.data[li].uv=uv(zone,.5+(p.x-cx)/(hx*2),.5+(p.y-cy)/(hy*2))
    return ob
def lathe(name,cx,cy,prof,mt,zone,n=24,yscale=1,sway=0,cap=False):
    rows=[];u=[]
    for j,(r,z) in enumerate(prof):
        row=[];tex=[]
        for k in range(n+1):
            a=tau*k/n;rad=r*(1+sway*sin(a*3+z*9))
            row.append((cx+rad*cos(a),cy+yscale*rad*sin(a),z));tex.append(uv(zone,k/n,j/max(1,len(prof)-1)))
        rows.append(row);u.append(tex)
    return rings(name,rows,u,mt,cap)
def torus_wire(name,path,r,mt,zone,sides=8):
    rows=[];uvs=[]
    for k,p in enumerate(path):
        c=Vector(p)
        d=Vector(path[min(k+1,len(path)-1)])-Vector(path[max(0,k-1)]);d.normalize()
        across=d.cross(Vector((0,1,0)))
        if across.length<.05:across=d.cross(Vector((1,0,0)))
        across.normalize();across2=d.cross(across).normalized()
        row=[];tex=[]
        for j in range(sides+1):
            a=tau*j/sides;row.append(c+r*(across*cos(a)+across2*sin(a)));tex.append(uv(zone,k/(len(path)-1),j/sides))
        rows.append(row);uvs.append(tex)
    return rings(name,rows,uvs,mt,True)
def spline(points,subdiv=5):
    q=[Vector(p) for p in points];out=[]
    for i in range(len(q)-1):
        a,b,c,d=[q[max(0,min(i+j,len(q)-1))] for j in (-1,0,1,2)]
        for k in range(subdiv):
            t=k/subdiv;out.append(((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)*.5)
    return out+[q[-1]]
# Shell, raised deck and its rolled edge are visibly separate molded/stamped pieces.
roundbox('Moulded Bakelite base',.294,.158,0,0,[(.89,-.220),(.96,-.217),(.99,-.205),(1,-.180),
    (1,-.112),(.995,-.092),(.965,-.073),(.90,-.067)],0,bak,rc=.035)
roundbox('Rim of brass chassis',.283,.151,0,0,[(.96,-.077),(1,-.070),(1,-.058),(.986,-.046),(.965,-.040)],1,brass,rc=.027)
# Base underside stays clean, no wire clutter. Four worn mounting screws form a real cross-recess.
for x in (-.248,.248):
    for y in (-.112,.102):
        lathe('Countersunk flat-head screw',x,y,[(.016,-.041),(.016,-.035),(.012,-.031),(.001,-.031)],iron,2,n=16,cap=True)
        for k in (-1,1):
            torus_wire('Screw slot ridge',[(x-.009,y+k*.003,-.0305),(x+.009,y+k*.003,-.0305)],.0012,brass,1,sides=5)
# Separate fluted collars; ceramic insulator surfaces are unglazed cream with brass retainers.
for index,(cx,cy,height) in enumerate([(-.135,-.004,1.00),(.137,.008,.94)]):
    z0=-.037
    lathe('Brass seat rim',cx,cy,[(.092,z0),(.096,z0+.005),(.095,z0+.016),(.087,z0+.022),
        (.074,z0+.019),(.074,z0+.005),(.092,z0)],brass,1,n=24)
    lathe('Cream ceramic collar',cx,cy,[(.082,z0+.014),(.086,z0+.022),(.085,z0+.032),
        (.078,z0+.039),(.076,z0+.050),(.068,z0+.054),(.055,z0+.054),(.053,z0+.043),
        (.053,z0+.029),(.082,z0+.014)],cer,3,n=24)
    lathe('Dark tube socket foot',cx,cy,[(.067,z0+.042),(.071,z0+.049),(.069,z0+.064),(.060,z0+.071),(.004,z0+.071)],bak,0,n=24,cap=True)
    # Profiled bulb: pinch at foot -> fattened envelope -> oblique dome -> sealed tip. Real 2mm wall,
    # including underside; the distinct tube silhouette remains with low opacity.
    seam=z0+.066
    profile=[(.056,.000),(.065,.010),(.069,.030),(.071,.064),(.071,.125),(.070,.172),(.065,.200),
             (.056,.219),(.040,.232),(.024,.238),(.010,.2385),(.006,.245),(.002,.248)]
    outer=[(r,seam+z*height) for r,z in profile]
    inner=[(max(.0008,r-.0018),seam+(z-.0018 if i>0 else z+.0018)*height) for i,(r,z) in enumerate(profile)]
    lathe('Clear shaped valve envelope',cx,cy,outer+inner[::-1]+[outer[0]],gl,None,n=32,yscale=.93,sway=.010)
    # Narrow aged silver getter above the metal stack, leaving both shoulder and feet visibly clear.
    lathe('Silver getter deposit',cx,cy,[(.033,seam+.231*height),(.025,seam+.237*height),
        (.011,seam+.241*height),(.006,seam+.246*height),(.004,seam+.243*height),(.010,seam+.237*height),
        (.021,seam+.234*height),(.033,seam+.231*height)],brass,1,n=24,yscale=.93)
    # Two opposing stamped anode plate flanges, open at the front. Real holes/gaps expose heater;
    # broad dark contrast reads around orange wire on top-down view.
    for hand in [-1,1]:
        xx=cx+hand*.031; y=cy+.008
        # three-dimensional folded trough with a wide, long internal trough
        coords=[(xx-hand*.012,y-.041),(xx+hand*.006,y-.033),(xx+hand*.010,y-.014),
                (xx+hand*.010,y+.019),(xx-hand*.005,y+.034),(xx-hand*.016,y+.035),
                (xx-hand*.013,y+.027),(xx-hand*.003,y+.022),(xx+hand*.001,y-.018),(xx-hand*.003,y-.029),(xx-hand*.012,y-.041)]
        rows=[];ut=[]
        for k,t in enumerate([0,.045,.955,1]):
            z=seam+(.049+.138*t)*height;scale=.9 if k in (0,3) else 1
            rows.append([(xx+(x-xx)*scale,y+(yy-y)*scale,z) for x,yy in coords]);ut.append([uv(2,j/(len(coords)-1),t) for j in range(len(coords))])
        rings('Folded graphite anode',rows,ut,iron,cap=True,smooth=False)
        # Exposed folded brass strips hold the mica support in place.
        torus_wire('Electrode support',[(cx+hand*.038,cy+.014,seam+.020*height),(cx+hand*.038,cy+.014,seam+.208*height)],
           .0048,brass,1,sides=8)
    for h in (.040,.194):
        # Flattened notched mica rings.
        lathe('Mica spacer',cx,cy,[(.050,seam+(h-.003)*height),(.056,seam+h*height),
             (.051,seam+(h+.003)*height),(.016,seam+(h+.003)*height),(.016,seam+(h-.003)*height),(.050,seam+(h-.003)*height)],cer,3,n=20,yscale=.92)
    # Broad central hot cathode and coil, close enough to read but not an opaque rectangle.
    lathe('Warm center cathode',cx,cy-.025,[(.004,seam+.053*height),(.005,seam+.070*height),
         (.005,seam+.166*height),(.004,seam+.176*height)],iron,2,n=12,cap=True)
    path=[]
    for k in range(57):
        t=k/56;a=t*tau*5.25
        path.append((cx+.013*cos(a),cy-.025+.012*sin(a),seam+(.056+.122*t)*height))
    torus_wire('Coiled glowing filament',path,.0038,heat,None,sides=6)
    for j in (-1,1):
        torus_wire('Fine filament lead',spline([(cx+j*.024,cy-.025,seam+.016*height),
            (cx+j*.024,cy-.025,seam+.039*height),(cx+j*.014,cy-.025,seam+.059*height)]),.0025,brass,1,sides=6)
# Bent hand-loop behind both bulbs. Broad arch with one shoulder bent inwards;
# it reads as the assembly's handle without an obtrusive wire cage in front.
for x in (-.230,.230):
    lathe('Guard mounting collar',x,.105,[(.024,-.042),(.026,-.036),(.023,-.026),(.014,-.023),(.014,-.040),(.024,-.042)],brass,1,n=20)
guard=spline([(-.230,.105,-.027),(-.230,.105,.055),(-.231,.107,.240),(-.220,.110,.295),
    (-.175,.107,.320),(-.065,.111,.329),(.060,.105,.320),(.160,.103,.313),(.211,.111,.292),
    (.231,.112,.228),(.230,.109,.068),(.230,.105,-.027)],subdiv=4)
torus_wire('Dented copper-brass carry guard',guard,.011,brass,1,sides=10)
# Fuse holder in the original front right position (not a pedal control).
fuse=lathe('Front panel fuse cap',.204,0,[(.037,-.014),(.039,-.007),(.033,.002),(.030,.021),(.026,.030),(.015,.033),(.003,.034)],bak,0,n=24,cap=True)
fuse.data.transform(Matrix.Translation((0,-.165,-.140)) @ Matrix.Rotation(math.pi/2,4,'X'))
# One aged enamel nameplate, curved at edges and fixed to front face.
plate=roundbox('Voltage legend plate',.110,.030,-.071,0,[(.96,-.003),(1,0),(.97,.003)],None,label,rc=.005)
# replace its wrapped side atlas by an actual legible face UV; front face only is exposed
for f in plate.data.polygons:
    for li in f.loop_indices:
        p=plate.data.vertices[plate.data.loops[li].vertex_index].co
        plate.data.uv_layers.active.data[li].uv=((p.x+.181)/.220,(p.y+.030)/.060)
plate.data.transform(Matrix.Translation((0,-.159,-.146))@Matrix.Rotation(math.pi/2,4,'X'))
# Bake the slight backward lean to expose the valve internals from the overhead camera.
bpy.ops.object.select_all(action='DESELECT')
for ob in obs:ob.select_set(True)
bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();o=bpy.context.object
o.name='Overdrive';o.data.name='TwinValveAssembly'
o.data.transform(Matrix.Translation((0,0,.026))@Matrix.Rotation(math.radians(-18),4,'X')@Matrix.Rotation(math.radians(1.5),4,'Z'))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
   apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
o.data.calc_loop_triangles();print('Overdrive',len(o.data.loop_triangles),'triangles',o.dimensions[:])
