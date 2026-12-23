"""Original FAMILY PORTRAIT / Delay - compact 1970's tape recorder.
Blender 4.3.2 headless: blender -b -P make_recorder.py.
Geometry includes deep reel bay, two perforated flanges, unequal wound tapes,
guide rollers, tape ribbon, head, worn mechanical keys and original torn masking strip.
No stock assets or baked scene lighting.
"""
import math
from pathlib import Path
import bpy
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/delay'; OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(59921)
T=2*math.pi;pi=math.pi
S=1024
u,v=np.meshgrid((np.arange(S)+.5)/S,(np.arange(S)+.5)/S)
def noise(s):
    img=gaussian_filter(rng.normal(0,1,(S,S)),s,mode='wrap'); return img/(img.std()+1.e-6)
coarse=noise(18); fine=noise(3); dust=noise(.72); grain=noise(6)
mottle=.65*coarse+.35*fine
# Texture atlas: large dedicated front panel (v=.40-.98), plus narrow UV bands
# mapped around molded edges, spools, metal, tape and creased masking paper.
X=(u-.5)/1.44; Y=(v-.69)/1.17
edge=np.clip((np.maximum(abs(X)/.304,abs(Y)/.223)-.84)*2.5,0,1)
scuff=np.clip((fine-.8)*.7,0,1)
base=np.array([103,63,45])+mottle[:,:,None]*[12,9,7]+dust[:,:,None]*[2,2,1.8]
base+=edge[:,:,None]*[22,16,12]+(edge*scuff)[:,:,None]*[29,23,17]
# Dense small rubbed streaks on Bakelite, with a few longer scratches crossing the face edges.
for a,b,c,L in [(-.271,.112,-.21,.097),(.275,-.198,.62,.042),(-.137,-.223,.03,.067),(.211,.216,-.19,.067)]:
    dx=X-a; dy=Y-b
    scratch=np.exp(-((dy-dx*c-.001*np.sin(270*dx))/.0008)**2-((dx/L)**6))
    base+=scratch[:,:,None]*[29,24,17]
band=np.zeros((S,S,3),float)
brass=np.array([165,144,102])+mottle[:,:,None]*[12,10,7]+dust[:,:,None]*[3,3,2]
steel=np.array([99,101,92])+mottle[:,:,None]*[13,12,10]+dust[:,:,None]*[3,3,2]
steel+=np.clip((grain-.8)*1.4,0,1)[:,:,None]*[15,0,-12]
black=np.array([39,35,31])+mottle[:,:,None]*[9,7,5]+dust[:,:,None]*[1.9,1.6,1.2]
dark=np.array([60,48,39])+mottle[:,:,None]*[8,6,6]+dust[:,:,None]*[2,2,1.5]
tape=np.array([77,43,29])+mottle[:,:,None]*[6,4,3]+dust[:,:,None]*[1,1,1]
rings=(.5+.5*np.sin(v*3900+noise(4)*1.7))**5
tape+=rings[:,:,None]*[13,7,4]
paper=np.array([199,173,128])+mottle[:,:,None]*[11,10,7]+dust[:,:,None]*[3,3,2]
crease=(.5+.5*np.sin(21*u+15*v+1.1*np.sin(13*u+8*v)))**9
paper-=crease[:,:,None]*[31,23,14]
paper+=np.exp(-((u-.785)/.12)**2)[:,:,None]*[4,3,1]
red=np.array([171,86,59])+mottle[:,:,None]*[10,7,5]+dust[:,:,None]*[3,2,1]
# bands are spaced so filtering never pulls in the neighbouring material.
for lo,hi,c in [(0,.05,brass),(.05,.101,steel),(.101,.151,black),(.151,.201,dark),(.201,.251,tape),(.251,.310,paper),(.310,.353,red)]:
    band=np.where(((v>=lo)&(v<hi))[:,:,None],c,band)
atlas=np.where((v<.353)[:,:,None],band,base)
img=Image.fromarray(np.uint8(np.clip(atlas[::-1],0,255)))
draw=ImageDraw.Draw(img)
def frontpx(x,y):return((.5+1.44*x)*S,(1-(.69+1.17*y))*S)
def drawline(points,fill,width=1):draw.line([frontpx(*p) for p in points],fill=fill,width=width)
# Original faded legends/rules; use abstract transport pictograms rather than busy type.
for x in [-.199,-.073,.053]:
    drawline([(x-.033,-.203),(x+.033,-.203)],(129,100,68),2)
# Stamped scale below tape guides.
drawline([(-.085,-.078),(.092,-.078)],(139,109,77),1)
for i in range(7):
    x=-.072+i*.024
    drawline([(x,-.078),(x,-.083-(.004 if i%3==0 else .0))],(164,125,79),1)
# A faint hand-drawn '2' on the masking strip, printed within the paper region.
def paperpx(U,V):return (U*S,(1-V)*S)
draw.line([paperpx(x,y) for x,y in [(0.23,.292),(.29,.299),(.345,.296),(.346,.286),(.25,.273),(.243,.267),(.385,.268)]],fill=(118,92,67),width=2)
draw.line([paperpx(x,y) for x,y in [(.41,.270),(.74,.270)]],fill=(124,104,75),width=1)
png=OUT/'RecorderAtlas.png';img.save(png,optimize=True)
# In-game renderer uses one material, with metal & smoothness packed in
# red and alpha. Tinted Bakelite, cloth and oxidized hardware remain distinct.
surface=np.zeros((S,S,4),float);surface[:,:,3]=.46
for lo,hi,metal,sm in [(0,.05,.48,.43),(.05,.101,.65,.38),(.101,.151,0,.18),
                     (.151,.201,0,.11),(.201,.251,0,.39),(.251,.310,0,.12),(.310,.353,0,.42)]:
    sel=(v>=lo)&(v<hi);surface[sel,0]=metal;surface[sel,3]=sm
surface[:,:,3]=np.clip(surface[:,:,3]+noise(5)*.021,.07,.8)
mask=OUT/'RecorderMetalSmooth.png';Image.fromarray(np.uint8(np.round(surface[::-1]*255)),'RGBA').save(mask,optimize=True)
m=bpy.data.materials.new('FP_Recorder');m.use_nodes=True;nt=m.node_tree;sh=nt.nodes.get('Principled BSDF')
tx=nt.nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(png),check_existing=True);nt.links.new(tx.outputs['Color'],sh.inputs['Base Color'])
mt=nt.nodes.new('ShaderNodeTexImage');mt.image=bpy.data.images.load(str(mask),check_existing=True);mt.image.colorspace_settings.name='Non-Color'
mt.image.alpha_mode='CHANNEL_PACKED'
sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(mt.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],sh.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(mt.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],sh.inputs['Roughness'])
mats=[m]
V=[]; UV=[]; F=[]; M=[]; SM=[]
def vert(p):V.append(tuple(float(j) for j in p));return len(V)-1
bands={1:(.006,.044),2:(.056,.095),3:(.109,.145),4:(.208,.244),5:(.257,.304),6:(.318,.345)}
def fuv(i):
    x,y,z=V[i];return(.5+1.44*x,.69+1.17*y)
def guv(i,m):
    x,y,z=V[i]
    if m==0:return fuv(i)
    l,h=bands[m]
    return(.49+x*1.35+.10*y,(l+h)*.5+(h-l)*.31*math.sin(21*y+29*z))
def face(ids,mat=0,coords=None,smooth=True):
    F.append(ids);M.append(mat);SM.append(smooth);UV.append(coords if coords else [guv(i,mat) for i in ids])
def connect(A,B,mat=0,sm=True,uvfunc=None):
    n=len(A)
    assert len(B)==n
    for i in range(n):
        j=(i+1)%n;ids=[A[i],A[j],B[j],B[i]]
        face(ids,mat,uvfunc(i,n,ids) if uvfunc else None,sm)
def cap(ring,point,mat=0,sm=False):
    c=vert(point)
    for i,j in enumerate(ring):face([j,ring[(i+1)%len(ring)],c],mat,None,sm)
def rr(cx,cy,w,h,r,z,N=8):
    ring=[]
    for sx,sy,a0 in [(1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,pi*1.5)]:
        a0= a0
        # Order: rightmost to top, then top to left, then around.
        for j in range(N+1):
            a=a0+(pi/2)*j/N
            ring.append(vert((cx+sx*(w/2-r)+r*math.cos(a),cy+sy*(h/2-r)+r*math.sin(a),z)))
    return ring
def solid_rect(cx,cy,prof,mat,N=8):
    last=None
    for z,w,h,r in prof:
        ring=rr(cx,cy,w,h,r,z,N)
        if last is None:cap(ring,(cx,cy,z),mat)
        else:connect(last,ring,mat)
        last=ring
    cap(last,(cx,cy,prof[-1][0]),mat)
# Large, deep Bakelite case; rounded molding seam catches the light.
shell=[(-.144,.600,.428,.035),(-.131,.640,.468,.043),(-.109,.664,.491,.049),
       (-.024,.671,.498,.049),(-.012,.667,.494,.048),(-.003,.675,.502,.051),(.009,.674,.501,.049),
       (.096,.662,.488,.046),(.124,.640,.470,.035),(.138,.610,.444,.029)]
# Actual cavity: shell face changes from large outer rectangle to a smaller, offset
# reel window; no black plane painted over a solid face.
R0=None
for i,(z,w,h,r) in enumerate(shell):
    R=rr(0,0,w,h,r,z)
    if R0 is None:cap(R,(0,0,z),0)
    else:connect(R0,R,0,True)
    R0=R
# Raised face plateau and chamfer into depressed bay.
R=rr(0,.002,.595,.434,.026,.148);connect(R0,R,1);R0=R
R=rr(0,.057,.539,.256,.025,.148);connect(R0,R,0,False);R0=R
R=rr(0,.057,.522,.240,.023,.139);connect(R0,R,1);R0=R
R=rr(0,.057,.507,.225,.020,.070);connect(R0,R,3);R0=R
R=rr(0,.057,.495,.212,.019,.066);connect(R0,R,3);cap(R,(0,.057,.066),3)
# Panel lower inset: dark trough behind raised keys and stamped ventilator slats.
solid_rect(-.072,-.144,[(.134,.425,.106,.017),(.148,.420,.100,.016),(.150,.409,.091,.012)],3,5)
solid_rect(.229,-.149,[(.135,.098,.127,.013),(.148,.095,.123,.012),(.150,.084,.115,.008)],3,5)
# Real grille louvers. Dark recessed volume visible between each one.
for k in range(5):
    y=-.188+.0196*k
    solid_rect(.229,y,[(.149,.078,.0114,.004),(.157,.081,.013,.004),(.159,.073,.0086,.0038)],1,3)
# Old keys: shaped beveled caps canted downward, not identical floating cubes.
for i,x in enumerate([-.201,-.072,.061]):
    mat=6 if i==2 else 3
    # finger recess under key, then inclined hollow paddles.
    y=-.148;zbase=.145+(.004 if i==1 else 0)
    solid_rect(x,y,[(zbase,.105,.071,.008),(zbase+.012,.108,.073,.009),(zbase+.027,.100,.059,.009),
                 (zbase+.031,.091,.054,.008)],mat,5)
    # Subtle raised transport shapes with physically inset proportions.
    if i==0:
        ids=[vert((x-.013,y-.009,zbase+.032)),vert((x+.015,y,zbase+.033)),vert((x-.013,y+.009,zbase+.032))]
        bot=[vert((V[j][0],V[j][1],V[j][2]-.002)) for j in ids];connect(bot,ids,1,False);face(ids,1,None,False);face(bot[::-1],1,None,False)
    elif i==1:
        solid_rect(x,y,[(zbase+.030,.022,.021,.002),(zbase+.032,.019,.018,.002)],1,2)
    else:
        # Use the simple record dot as part of the key, under the worn red cap.
        solid_rect(x,y,[(zbase+.030,.019,.019,.008),(zbase+.032,.017,.017,.007)],3,4)
# Annular parts: genuine hollow spool rim/hub, wound tape behind visible spokes.
def circle(cx,cy,r,z,n=56,offset=0):
    return [vert((cx+r*math.cos(offset+i*T/n),cy+r*math.sin(offset+i*T/n),z)) for i in range(n)]
def lathe(cx,cy,prof,mat,n=56,closed=True,special=None):
    loops=[circle(cx,cy,r,z,n) for r,z in prof]
    for i in range(len(loops)-1):
        # Machined annular flats must retain planar normals; otherwise
        # windings and flanges look like inflated tubes.
        ra,za=prof[i];rb,zb=prof[i+1]
        connect(loops[i],loops[i+1],mat,abs(zb-za)>.0007 or abs(rb-ra)<.0008,special)
    if closed:
        connect(loops[-1],loops[0],mat,abs(prof[-1][1]-prof[0][1])>.0007,special)
    else:
        cap(loops[0],(cx,cy,prof[0][1]),mat)
        cap(loops[-1],(cx,cy,prof[-1][1]),mat)
# Spool flange is a perimeter ring with a hub & three curved radial spokes; gap
# between hub and rim remains open to reveal the dark wound tape stack.
for cx,full,phase in [(-.139,.080,.3),(.139,.061,-.51)]:
    cy=.060
    # Two radii and several real circumferential layer ridges.
    # Single closed roll with actual layer lips and a fine circumferential
    # winding texture, avoiding stacks of overlapping identical cylinders.
    winding=[(.028,.077),(full-.002,.077),(full,.079),(full-.0007,.089),
             (full,.090),(full-.0007,.101),(full,.102),(full-.001,.111),(.028,.111)]
    def winduv(i,n,ids):
        flat=abs(V[ids[0]][2]-V[ids[2]][2])<.0007
        return [(i/n if k in (0,3) else (i+1)/n,.208+.036*min(1,max(0,((math.hypot(V[j][0]-cx,V[j][1]-cy)-.028)/(full-.028)) if flat else (V[j][2]-.077)/.034))) for k,j in enumerate(ids)]
    lathe(cx,cy,winding,4,36,True,winduv)
    # Back and front flange with large authentic holes.
    lathe(cx,cy,[(.087,.076),(.097,.076),(.101,.079),(.102,.084),(.097,.087),(.087,.087)],1,44)
    lathe(cx,cy,[(.085,.110),(.095,.110),(.102,.114),(.103,.119),(.100,.124),(.088,.124),(.085,.121)],1,44)
    lathe(cx,cy,[(.014,.078),(.032,.078),(.035,.087),(.034,.118),(.031,.125),(.014,.125)],1,32)
    for k in range(3):
        a=phase+k*T/3
        # Across the actual annular gap, flared rounded cast spokes have a real
        # curved (rather than rectangular) planform.
        profile=[(.029,-.19),(.049,-.27),(.076,-.22),(.092,-.15),(.095,.11),(.071,.23),(.047,.23),(.029,.17)]
        rings=[]
        for z,shrink in [(.111,1),(.114,1.04),(.122,.98),(.124,.87)]:
            row=[vert((cx+r*math.cos(a+p*shrink+.25*(r-.03)),cy+r*math.sin(a+p*shrink+.25*(r-.03)),z)) for r,p in profile]
            if rings:connect(rings[-1],row,1,True)
            rings.append(row)
        c0=(cx+.062*math.cos(a),cy+.062*math.sin(a),.111);c1=(c0[0],c0[1],.124)
        cap(rings[0],c0,1);cap(rings[-1],c1,1)
    # Dull spindle head sits in the actual bore.
    lathe(cx,cy,[(.011,.090),(.012,.112),(.012,.130),(.009,.135)],2,24,False)
# Head block and guide rollers behind spools, one smooth tape path between tangencies.
def ribbon(path,width=.012):
    # coordinates are centerline in face-plane. Tape thickness in radial plane,
    # ribbon height projects toward the camera. Closed, watertight strip.
    rows=[]
    for i,(x,y) in enumerate(path):
        prev=Vector(path[max(0,i-1)]);nxt=Vector(path[min(len(path)-1,i+1)])
        d=(nxt-prev).normalized(); n=Vector((-d.y,d.x))*.00125
        row=[vert((x+n.x,y+n.y,.081)),vert((x-n.x,y-n.y,.081)),
             vert((x-n.x,y-n.y,.116)),vert((x+n.x,y+n.y,.116))]
        if rows:connect(rows[-1],row,4,False)
        rows.append(row)
    face(rows[0],4,None,False);face(rows[-1],4,None,False)
ribbon([(-.190,-.002),(-.169,-.044),(-.135,-.051),(-.104,-.055),(-.052,-.057),
        (.057,-.057),(.107,-.052),(.146,-.046),(.177,.010)])
for x in [-.113,.113]:
    lathe(x,-.047,[(.011,.074),(.015,.083),(.015,.110),(.012,.117)],2,24,False)
solid_rect(.001,-.043,[(.067,.091,.043,.007),(.083,.091,.043,.007),(.107,.078,.033,.005),(.113,.066,.030,.005)],2,4)
# Three screw wells + slotted screw heads. Functional fasteners, not arbitrary junk.
for x,y in [(-.282,.186),(.282,-.191),(-.282,-.190)]:
    lathe(x,y,[(.008,.145),(.012,.145),(.013,.149),(.011,.153),(.006,.153)],2,20)
    solid_rect(x,y,[(.146,.017,.017,.006),(.149,.016,.016,.006)],2,3)
    solid_rect(x,y,[(.149,.011,.0027,.001),(.150,.010,.0026,.001)],3,2)
# Existing jack: deep dark center inside a real circular bezel.
lathe(.261,.193,[(.014,.140),(.021,.141),(.022,.148),(.019,.151),(.012,.151),(.011,.141)],2,32)
lathe(.261,.193,[(.011,.141),(.011,.148)],3,24,False)
# Torn paper strip, curled lifted corner, uneven hand-torn edges and creases.
rows=[]
for i in range(17):
    p=i/16; x=-.229+.241*p
    row=[]
    for j in range(4):
        t=j/3; dy=(t-.5)*(.045+.0016*math.sin(i*1.92)+.002*math.cos(2.4*i))
        xx=x+(.0017*math.sin(j*2.7+i*2.4) if i in (0,16) else 0)
        yy=.198-.014*p+dy
        zz=.156+.0035*math.sin(2.5*pi*p)*math.sin(pi*t)+.010*p**14*(.45+.55*t)
        row.append(vert((xx,yy,zz)))
    if rows:
        L=rows[-1]
        for j in range(3):
            p0=(i-1)/16;t=j/3;t1=(j+1)/3
            uv=[(.025+.94*p0,.258+.045*t),(.025+.94*p,.258+.045*t),(.025+.94*p,.258+.045*t1),(.025+.94*p0,.258+.045*t1)]
            face([L[j],row[j],row[j+1],L[j+1]],5,uv,True)
    rows.append(row)
# Paper gets real thickness so raised curl casts a shadow and is visible from reverse.
N=len(V); paper_indices=[i for row in rows for i in row]; dup={}
for i in paper_indices:
    p=V[i];dup[i]=vert((p[0],p[1],p[2]-.0014))
old=[(ids.copy(),uv.copy()) for ids,uv,m in zip(F,UV,M) if m==5]
for ids,us in old:face([dup[i] for i in ids[::-1]],5,us[::-1])
outline=rows[0]+[r[-1] for r in rows[1:]]+rows[-1][-2::-1]+[r[0] for r in rows[-2:0:-1]]
for i,j in zip(outline,outline[1:]+outline[:1]):face([i,j,dup[j],dup[i]],5)
# Bent belt clip from original model. Swept strip with return lip, fits the back
# rather than adding a second decorative board.
R=[]
for i,(y,z) in enumerate([(.143,-.138),(.121,-.164),(.068,-.187),(-.039,-.188),(-.110,-.172),(-.124,-.151)]):
    w=.073-(.026 if i in (0,5) else 0);cx=.096+.009*math.sin(i)
    row=[vert((cx-w/2,y,z)),vert((cx+w/2,y,z)),vert((cx+w/2,y,z-.006)),vert((cx-w/2,y,z-.006))]
    if R:connect(R[-1],row,2,True)
    R.append(row)
face(R[0],2);face(R[-1],2)
# Local front authored along +Z in Unity = Blender -Y.
mesh=bpy.data.meshes.new('RecorderMesh')
# Backward tilt towards the elevated gameplay camera, not a floating screen banner.
tilt=Matrix.Rotation(math.radians(-38),3,'X')
points=[tilt@Vector((x,-z,y)) for x,y,z in V]
mesh.from_pydata(points,[],F);mesh.update()
obj=bpy.data.objects.new('Delay tape recorder',mesh);bpy.context.collection.objects.link(obj)
for mat in mats:mesh.materials.append(mat)
ly=mesh.uv_layers.new(name='Surface')
for p,us,mi,sm in zip(mesh.polygons,UV,M,SM):
    p.material_index=0;p.use_smooth=sm
    for i,coords in zip(p.loop_indices,us):ly.data[i].uv=coords
import bmesh
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('RECORDER',len(V),'verts;',sum(len(f)-2 for f in F),'tris;',np.min(points,axis=0),np.max(points,axis=0),flush=True)
