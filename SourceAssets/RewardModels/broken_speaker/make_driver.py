"""Blender 4.3: blender -b -P SourceAssets/RewardModels/broken_speaker/make_driver.py
One object, one UV atlas, one material; geometry is continuous across the diaphragm's tear lips.
The FBX has no camera, animation, light, collider, stand or placard.
"""
import bpy,bmesh,math
from math import sin,cos,pi,exp
from mathutils import Vector,Matrix
from pathlib import Path
out=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/broken_speaker'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
vs=[]; fs=[]; colors=[]
def add(p): vs.append(tuple(p));return len(vs)-1
def face(indices,k):fs.append(tuple(indices));colors.append(k)
def pt(r,a,z):
    return r*cos(a),r*sin(a),z
def emitted(rings,mats,close=True,capends=False,endmat=1):
    grid=[[add(p) for p in ring] for ring in rings]; n=len(grid[0])
    for j in range(len(grid)-1):
        for i in range(n if close else n-1):
            t=(i+1)%n;face([grid[j][i],grid[j+1][i],grid[j+1][t],grid[j][t]],mats[j])
    if capends:
        face(grid[0][::-1],endmat);face(grid[-1],endmat)
    return grid
def shell(rings,front,back,edge,t):
    # Explicit thickness rather than a two-sided shader (Unity backface culling works).
    top=emitted(rings,[front]*(len(rings)-1),False)
    bot=emitted([[(x,y,z-t) for x,y,z in row] for row in rings],[back]*(len(rings)-1),False)
    n,m=len(top),len(top[0]); outline=[(0,j) for j in range(m)]+[(i,m-1) for i in range(1,n)]+[(n-1,j) for j in range(m-2,-1,-1)]+[(i,0) for i in range(n-2,0,-1)]
    for ij,kl in zip(outline,outline[1:]+outline[:1]):
        i,j=ij;k,l=kl;face([top[i][j],top[k][l],bot[k][l],bot[i][j]],edge)
    return top,bot
def cyclic(profile,radial=42,deform=lambda r,a,z:(r,z),mats=None):
    rows=[]
    for r,z in profile:
        row=[]
        for i in range(radial):
            a=2*pi*i/radial; R,Z=deform(r,a,z);row.append(pt(R,a,Z))
        rows.append(row)
    g=emitted(rows,mats[:-1] if mats else [1]*(len(rows)-1))
    for k in range(radial):j=(k+1)%radial;face([g[-1][k],g[0][k],g[0][j],g[-1][j]],mats[-1] if mats else 1)
def band(a,c,w):
    return math.exp(-((math.atan2(sin(a-c),cos(a-c)))/w)**2)
def chassis(r,a,z):
    # A bent lower lip, ding in the right edge, slightly oval pressed chassis.
    return r*(1+.035*cos(2*a)-.043*band(a,-.08,.32)),z-.033*band(a,-.14,.36)+.012*band(a,2.4,.4)
# Cold rolled basket edge: rolled brass-grey edge, enamel face, narrow stamped inner lip.
cyclic([(.233,.04),(.241,.055),(.261,.055),(.274,.067),(.282,.063),(.284,.048),(.273,.038),(.25,.029),(.24,.027)],
       deform=chassis,mats=[0,0,0,1,1,0,0,0,0])
# Four punched through mounting ears. One crumpled mounting tab pulls the silhouette outward.
# Bridge concentric loops offset towards the rim to form stamped teardrop shapes around real bolt holes.
for j,(a,bend) in enumerate([(pi*.24,.046),(pi*.76,0),(pi*1.25,-.010),(pi*1.79,-.025)]):
    loops=[]
    for stage in range(5):
        row=[]
        for i in range(20):
            h=2*pi*i/20
            if stage==0: u,v=.303+.015*cos(h),.015*sin(h);dz=.007
            elif stage==1:u,v=.303+.019*cos(h),.019*sin(h);dz=.010
            elif stage==2:u,v=.286+.045*math.copysign(abs(cos(h))**.69,cos(h)),.039*math.copysign(abs(sin(h))**.71,sin(h));dz=.005
            elif stage==3:u,v=.286+.045*math.copysign(abs(cos(h))**.69,cos(h)),.039*math.copysign(abs(sin(h))**.71,sin(h));dz=-.006
            else:u,v=.303+.015*cos(h),.015*sin(h);dz=-.006
            x,y=u*cos(a)-v*sin(a),u*sin(a)+v*cos(a);z=.052+dz-.027*min(1,max(0,(.292-u)/.044))+bend*max(0,(u-.248)/.074)**1.55
            row.append((x,y,z))
        loops.append(row)
    g=emitted(loops,[1,0,1,0]);
    for i in range(20):j=(i+1)%20;face([g[-1][i],g[0][i],g[0][j],g[-1][j]],1)
# Open, tapered basket. Five folded metal ribs create large daylight apertures in profile.
for k in range(5):
    rows=[];a=2*pi*k/5+.34
    for r,z,w,twist in [(.099,-.168,.41,-.09),(.123,-.141,.38,-.07),(.17,-.092,.235,0),(.225,-.021,.17,.07),(.259,.044,.21,.10)]:
        row=[]
        for v in [-1,-.82,-.68,0,.68,.82,1]:
            A=a+twist+w*v;Z=z+.014*(1-v*v)-.006*max(0,(abs(v)-.68)/.32)
            row.append(pt(r,A,Z))
        rows.append(row)
    shell(rows,0,0,1,.006)
# Magnet case and back plate, solid caps with counterbore for pole vent. No faces overlap.
cyclic([(.019,-.176),(.021,-.207),(.030,-.212),(.097,-.212),(.111,-.202),(.113,-.188),(.117,-.184),(.118,-.152),(.112,-.146),(.115,-.139),(.112,-.131),(.036,-.131)],32,mats=[7,7,7,0,0,1,7,7,1,1,7,7])
# Rippled suspension / spider glimpsed THROUGH the torn region, not pasted over the paper.
cyclic([(.064,-.09),(.070,-.082),(.078,-.084),(.084,-.077),(.092,-.080),(.101,-.071),(.11,-.074),(.119,-.065),(.13,-.069),(.14,-.066),(.148,-.073),(.145,-.079),(.066,-.099)],32,deform=lambda r,a,z:(r,z-.026),mats=[4]*13)
# Former and actual ridged copper winding. The inner lip of the tear exposes the copper.
cyclic([(.055,-.151),(.059,-.150),(.061,-.130),(.061,-.103),(.055,-.103)],32,mats=[5,6,6,4,5])
for i in range(4):
    z=-.133+i*.009
    cyclic([(.061,z),(.066,z+.0015),(.067,z+.004),(.064,z+.006),(.061,z+.006)],22,mats=[6]*5)
# Soft dome with two large dents; concentric flange glues the cap to the diaphragm.
def dome(r,a,z):
    return r*(1+.034*sin(2*a+.22)),z-.031-.019*band(a,.9,.57)*min(1,r/.045)-.009*sin(a-1)*r/.080
cyclic([(.001,.010),(.016,.006),(.035,-.005),(.055,-.034),(.064,-.047),(.075,-.051),(.078,-.056),(.068,-.061),(.001,-.026)],32,deform=dome,mats=[5,5,5,5,3,5,5,5,5])
# Torn cone: two entirely different surviving lips. Tear travels from the voice coil to the rim;
# radial coordinates change each row, making a true gap with a fibrous surface and folded back edges.
prof=[(.062,-.054,-.02,.52),(.071,-.056,-.09,.62),(.083,-.052,-.07,.77),(.099,-.044,-.19,.71),
      (.118,-.034,-.14,.86),(.14,-.021,-.38,.75),(.157,-.011,-.33,.92),(.178,.002,-.43,.88),
      (.184,.008,-.46,.90),(.188,.006,-.48,.93),(.192,.009,-.48,.96),(.197,.015,-.50,.97),(.201,.018,-.53,.96),(.206,.016,-.58,.95),(.212,.023,-.59,.94),(.217,.031,-.58,.90),(.222,.030,-.53,.90),(.228,.035,-.49,.94),(.233,.036,-.45,.95)]
rings=[]
for idx,(r,z,lo,hi) in enumerate(prof):
    row=[];frac=(r-.062)/.171
    for i in range(40):
        s=i/39;a=hi+(2*pi+lo-hi)*s
        uplift=.048*(.3+.7*frac)*exp(-s/.030)  # lighter lifted lip
        buckle=.010*sin(3*a+.4)*(.22+.78*frac) + .008*band(a,-1.47,.37)*sin(pi*frac)
        # One folded section at the far lip; remaining paper has pressed-in radial creases.
        roll=-.021*frac*exp(-(1-s)/.028)+.0023*cos(32*a+.3*sin(7*a))*sin(pi*frac)
        row.append(pt(r*(1+.025*cos(2*a)),a,z+uplift+buckle+roll-.032*(1-frac)**.82))
    rings.append(row)
shell(rings,3,5,4,.008)
# Rubber surround breaks away with cone (also full thickness, lips expose textile cord).
rows=[]
for r,z in [(.226,.032),(.231,.039),(.235,.056),(.243,.068),(.251,.070),(.256,.065),(.261,.05),(.263,.048)]:
    row=[]
    for i in range(40):
        s=i/39;a=.88+5.11*s
        rr,zz=chassis(r,a,z)
        row.append(pt(rr,a,zz+.006*exp(-s/.09)))
    rows.append(row)
shell(rows,2,2,4,.005)
# The torn cone flap is partially attached to the right of the rupture, curls down into the basket.
rows=[]
for r,z,mid,w in [(.13,-.030,.77,.007),(.151,-.016,.71,.041),(.172,-.008,.66,.095),(.194,.004,.62,.14),(.212,.022,.62,.19),(.226,.030,.67,.23)]:
    row=[]
    for i in range(9):
        s=i/8
        a=mid-w+2*w*s
        row.append(pt(r,a,z-.049*(1-s)**1.3*(1-(r-.13)/.13)+.008*s*s))
    rows.append(row)
shell(rows,3,4,4,.005)
# Short stranded, bent tinsel conductor on the exposed side of the basket (not a decorative cable).
def sweep(points,r,kind,sides=8):
    rings=[]
    for j,p in enumerate(points):
        p=Vector(p);t=(Vector(points[min(j+1,len(points)-1)])-Vector(points[max(j-1,0)])).normalized()
        u=t.cross(Vector((0,0,1))).normalized();v=t.cross(u);rings.append([p+r*(cos(i*2*pi/sides)*u+sin(i*2*pi/sides)*v) for i in range(sides)])
    emitted(rings,[kind]*(len(rings)-1),True,True,kind)
sweep([(.068,.010,-.068),(.088,.013,-.070),(.11,.014,-.078),(.14,.013,-.084),(.162,.012,-.072),(.177,.004,-.047),(.192,-.003,-.041)],.0044,6)
mesh=bpy.data.meshes.new('Driver');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('BrokenSpeaker',mesh);bpy.context.collection.objects.link(obj)
uv=mesh.uv_layers.new(name='Atlas')
# Projection from the dominant local plane, with planar correspondence for all the large cone faces.
for poly,tile in zip(mesh.polygons,colors):
    n=poly.normal;mode=2 if abs(n.z)>.44 else (0 if abs(n.x)>abs(n.y) else 1)
    for l in poly.loop_indices:
        p=mesh.vertices[mesh.loops[l].vertex_index].co
        a,b=((p.x,p.y) if mode==2 else (p.y,p.z) if mode==0 else (p.x,p.z))
        u=.5+a/.70;v=.5+b/.70
        uv.data[l].uv=((tile%4+.045+.91*u)/4,(tile//4+.045+.91*v)/2)
    poly.use_smooth=True
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>.93:e.smooth=False
bm.to_mesh(mesh);bm.free()
# 21-degree upward-facing acoustic axis, still reads frontally from the game's 60° downward camera.
mesh.transform(Matrix.Diagonal((1.075,1.075,1.075,1)) @ Matrix.Rotation(math.radians(69),4,'X'))
mat=bpy.data.materials.new('FPR_BrokenSpeaker');mat.diffuse_color=(.21,.17,.13,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
out.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
