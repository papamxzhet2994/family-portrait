"""Original intro-bedroom set. Blender 4.3+, exports original UV-bearing meshes.
  blender -b --factory-startup --python-exit-code 1 -P BuildAdamBedroom.py -- <resources> <source>
Model coordinates are metres; Z is up and +Y is the front of furniture.
"""
import bpy
import bmesh
import math
import random
import sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
args=sys.argv[sys.argv.index('--')+1:]
out,src=map(Path,args[:2])
out.mkdir(parents=True,exist_ok=True)
src.mkdir(parents=True,exist_ok=True)
model_names=set(args[2:])
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
materials={}
config={
 'Beech':((.50,.32,.18),'Veneer',.43,0),
 'Walnut':((.30,.17,.10),'Veneer',.52,0),
 'Edge':((.38,.22,.11),'Veneer',.34,0),
 'Dark':((.085,.102,.107),'Enamel',.68,0),
 'Cream':((.58,.53,.42),'Enamel',.45,0),
 'Ivory':((.75,.71,.51),'Enamel',.5,0),
 'Sage':((.27,.35,.32),'Enamel',.38,0),
 'Steel':((.42,.39,.33),'Enamel',.35,.76),
 'Bronze':((.53,.39,.22),'Enamel',.37,.64),
 'Blue':((.20,.26,.30),'Cloth',.91,0),
 'Curtain':((.55,.47,.35),'Cloth',.89,0),
 'Rust':((.49,.21,.15),'Enamel',.66,0),
 'Paper':((.74,.65,.49),'Cloth',.89,0),
 'Runner':((1,1,1),'Runner',.97,0),
 'Glass':((.10,.17,.19),'Enamel',.26,.15),
 'Lamp':((.94,.72,.4),'Enamel',.56,0),
 'DeskPaint':((1,1,1),'DeskOilPaint',.54,0),
 'CabinetPaint':((1,1,1),'CabinetOilPaint',.61,0),
 'PleatedShade':((.66,.47,.29),'Cloth',.83,0),
 'ShadeBinding':((.29,.15,.087),'Cloth',.88,0),
 'Maroon':((1,1,1),'LampMaroon',.44,0),
 'Score':((1,1,1),'ScorePaper',.89,0),
 'WornRed':((.30,.105,.093),'Cloth',.83,0),
 'Wool':((.20,.26,.23),'Cloth',.89,0),
 'WoolSeam':((.31,.35,.29),'Cloth',.89,0),
 'Formica':((.43,.30,.15),'Veneer',.38,0),
}
for name,(tint,tex,rough,metal) in config.items():
    material=bpy.data.materials.new(name);material.diffuse_color=(*tint,1);material.use_nodes=True
    nd=material.node_tree.nodes;links=material.node_tree.links; p=nd.get('Principled BSDF')
    p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    albedo=nd.new('ShaderNodeTexImage');albedo.image=bpy.data.images.load(str(out/(tex+'.png')),check_existing=True)
    mul=nd.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1)
    links.new(albedo.outputs['Color'],mul.inputs[1]);links.new(mul.outputs[0],p.inputs['Base Color'])
    normal=nd.new('ShaderNodeTexImage'); normal.image=bpy.data.images.load(str(out/(({'Runner':'Cloth','ScorePaper':'Cloth','DeskOilPaint':'Enamel','CabinetOilPaint':'Enamel','LampMaroon':'Enamel'}.get(tex,tex))+'Normal.png')),check_existing=True)
    normal.image.colorspace_settings.name='Non-Color'
    normalmap=nd.new('ShaderNodeNormalMap');normalmap.inputs['Strength'].default_value=.5
    links.new(normal.outputs['Color'],normalmap.inputs['Color']);links.new(normalmap.outputs['Normal'],p.inputs['Normal'])
    materials[name]=material

def take(obj,name,mat):
    obj.name=mat+'__'+name;obj.data.materials.append(materials[mat]);return obj
def bevel(o,amount,segments=3):
    bpy.context.view_layer.objects.active=o
    b=o.modifiers.new('Softened manufactured edges','BEVEL');b.width=amount;b.segments=segments;b.limit_method='ANGLE'
    bpy.ops.object.modifier_apply(modifier=b.name)
    n=o.modifiers.new('Stable highlight normals','WEIGHTED_NORMAL');n.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=n.name)
def uv(o,reorient=False):
    m=o.data; u=m.uv_layers.active or m.uv_layers.new()
    dims=[max(.018,max(v.co[j] for v in m.vertices)-min(v.co[j] for v in m.vertices)) for j in range(3)]
    lo=[min(v.co[j] for v in m.vertices) for j in range(3)]
    for p in m.polygons:
        axes=sorted(range(3),key=lambda j:abs(p.normal[j]))[:2]
        if (dims[axes[0]] < dims[axes[1]]) == reorient: axes.reverse()
        for li in p.loop_indices:
            v=m.vertices[m.loops[li].vertex_index].co
            u.data[li].uv=((v[axes[0]]-lo[axes[0]])/dims[axes[0]],(v[axes[1]]-lo[axes[1]])/dims[axes[1]])
def box(name,loc,dim,mat,r=.008,rot=0,segments=3):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc,rotation=(0,0,rot));o=bpy.context.object;o.scale=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    take(o,name,mat)
    if r: bevel(o,r,segments)
    uv(o)
    return o
def mesh(name,v,f,mat,smooth=True):
    m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
    o=bpy.data.objects.new(name,m);scene.collection.objects.link(o);take(o,name,mat)
    if smooth:
        for p in m.polygons:p.use_smooth=True
    uv(o);return o
def sweep(name,points,r,mat,res=8,sides=3):
    cr=bpy.data.curves.new(name,'CURVE');cr.dimensions='3D';cr.resolution_u=res;cr.bevel_depth=r;cr.bevel_resolution=sides;cr.use_fill_caps=True
    sp=cr.splines.new('BEZIER');sp.bezier_points.add(len(points)-1)
    for bp,p in zip(sp.bezier_points,points):bp.co=p;bp.handle_left_type=bp.handle_right_type='AUTO'
    ob=bpy.data.objects.new(name,cr);scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.object.convert(target='MESH');take(ob,name,mat);uv(ob);return ob
def lathe(name,origin,profile,mat,segments=40):
    ox,oy,oz=origin
    v=[(ox+cos(j*2*pi/segments)*r,oy+sin(j*2*pi/segments)*r,oz+z) for r,z in profile for j in range(segments)]
    f=[(i*segments+j,i*segments+(j+1)%segments,(i+1)*segments+(j+1)%segments,(i+1)*segments+j) for i in range(len(profile)-1) for j in range(segments)]
    return mesh(name,v,f,mat)
def uhandle(name,x,y,z,w,mat='Bronze'):
    sweep(name,[(x-w/2,y,z),(x-w*.46,y+.022,z),(x-w*.28,y+.034,z+.006),(x+w*.28,y+.034,z+.006),(x+w*.46,y+.022,z),(x+w/2,y,z)],.007,mat)
    for a in (-1,1):box(name+' escutcheon',(x+a*w/2,y,z),(.028,.009,.021),mat,.004)
def rod(name,a,b,r,mat):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=18,radius=r,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    take(o,name,mat);bevel(o,.002,2);uv(o);return o
def book(name,x,y,z,w,h,th,angle,col):
    box(name+' board bottom',(x,y,z+.003),(w,h,.006),col,.003,angle)
    box(name+' writing block',(x,y,z+th*.5),(w-.009,h-.007,th-.010),'Paper',.004,angle)
    box(name+' board top',(x,y,z+th-.003),(w,h,.006),col,.003,angle)
    box(name+' rounded spine',(x-w*.44*cos(angle),y-w*.44*sin(angle),z+th*.5),(.019,h,th),col,.005,angle)
def contour(points, count=4):
    """Centripetal-looking closed curve, clamped within the authored envelope."""
    def sample(k,t):
        a,b,c,d=[Vector(points[(k+i)%len(points)]) for i in (-1,0,1,2)]
        q=(b*2+(c-a)*t+(a*2-b*5+c*4-d)*t*t+(-a+b*3-c*3+d)*t*t*t)*.5
        return tuple(max(min(b[j],c[j])-.007,min(max(b[j],c[j])+.007,q[j])) for j in range(2))
    return [sample(k,i/count) for k in range(len(points)) for i in range(count)]

def shaped(name, outline, layers, mat, place, smooth=True):
    """Multi-ring solid. place maps (plan x, plan y, depth, ring scale) to xyz."""
    import bmesh
    from mathutils.geometry import tessellate_polygon
    n=len(outline)
    vs=[place(x,y,depth,scale) for depth,scale in layers for x,y in outline]
    # The cap tessellation preserves the scallops and crown silhouette.
    poly=[Vector((x,y,0)) for x,y in outline]
    ids={tuple(v):i for i,v in enumerate(poly)}
    tris=[tuple(v if isinstance(v,int) else ids[tuple(v)] for v in tri) for tri in tessellate_polygon([poly])]
    fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(layers)-1) for i in range(n)]
    offset=n*(len(layers)-1)
    fs+= [tuple(reversed(t)) for t in tris]+[tuple(x+offset for x in t) for t in tris]
    o=mesh(name,vs,fs,mat,smooth)
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
    # Hard cap, rounded perimeter. Parallel strips between rings catch the highlight.
    for p in list(o.data.polygons)[(len(layers)-1)*n:]:p.use_smooth=False
    uv(o)
    return o

def top(name,outline,x,y,layers,mat):
    return shaped(name,contour(outline),layers,mat,lambda a,b,z,k:(x+a*k,y+b*k,z))

def panel(name,outline,x,y,z,layers,mat,bow=0):
    return shaped(name,contour(outline),layers,mat,
                  lambda a,b,d,k:(x+a*k,y+d+bow*max(0,1-(2*a/(max(w[0] for w in outline)-min(w[0] for w in outline)))**2),z+b*k))

def fascia(w,h,arch=.038):
    return [(-w*.5,-h*.32),(-w*.46,-h*.47),(-w*.28,-h*.48),(0,-h*.5),
            (w*.28,-h*.48),(w*.46,-h*.47),(w*.5,-h*.32),
            (w*.5,h*.31),(w*.43,h*.43),(w*.28,h*.43),(0,h*.5+arch),
            (-w*.28,h*.43),(-w*.43,h*.43),(-w*.5,h*.31)]

def bent_leg(name, profile, mat):
    """Swept tapered legs with flared ankles and wider knees in both planes."""
    n=12;rings=[]
    for x,y,z,rx,ry in profile:
        for i in range(n):
            angle=2*pi*i/n
            # Rounded square rather than a pipe.
            a=cos(angle);b=sin(angle)
            rings.append((x+math.copysign(abs(a)**.72,a)*rx,y+math.copysign(abs(b)**.72,b)*ry,z))
    f=[tuple(reversed(range(n)))]+[(k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j)
      for k in range(len(profile)-1) for j in range(n)]+[tuple((len(profile)-1)*n+i for i in range(n))]
    return mesh(name,rings,f,mat)

def desk():
    # Keep deepest dimension .86 and highest point .858. Curve the visitor edge
    # and taper the left return; there is still a full writing surface at the keyboard.
    plan=[(-.751,-.400),(-.39,-.428),(.44,-.428),(.711,-.402),(.785,-.309),
          (.781,.218),(.706,.358),(.533,.422),(.344,.417),(.071,.386),
          (-.168,.384),(-.395,.426),(-.605,.406),(-.741,.324),(-.781,.212),(-.778,-.263)]
    top('asymmetric writing top',plan,0,0,[(.792,.978),(.806,.995),(.831,1),(.848,.998),(.858,.981)],'Beech')
    top('dark lamination on lip',plan,0,0,[(.782,.937),(.789,.969),(.802,.976),(.808,.952)],'Edge')
    for s in (-1,1):
        bent_leg('swept oak trestle',[
            (-.732,s*.340,0,.033,.036),(-.735,s*.344,.031,.040,.038),(-.707,s*.328,.087,.033,.031),
            (-.672,s*.298,.198,.031,.034),(-.663,s*.283,.340,.036,.038),(-.681,s*.297,.493,.043,.041),
            (-.686,s*.318,.615,.054,.047),(-.657,s*.329,.734,.060,.053),(-.640,s*.327,.801,.048,.045)],'Walnut')
    sweep('bowed knee stretcher',[(-.67,-.29,.306),(-.55,-.33,.327),(-.27,-.32,.361),(.133,-.301,.330)],.022,'Walnut')
    panel('scalloped front apron',[(-.424,.033),(.408,.033),(.421,-.024),(.30,-.045),(.10,-.025),
          (-.07,-.009),(-.24,-.019),(-.391,-.079),(-.429,-.049)],-.24,.318,.743,
          [(-.011,.976),(.002,1),(.026,.967)],'Walnut',.025)
    bank=[(-.254,-.33),(.233,-.33),(.274,-.27),(.263,.228),(.218,.30),(0,.32),(-.201,.287),(-.271,.22)]
    top('rounded cabinet flank',bank,.439,.009,[(.081,.94),(.116,1),(.715,.99),(.782,1)],'DeskPaint')
    for z,h in ((.675,.137),(.503,.158),(.307,.198)):
        outline=fascia(.448,h,.003)
        panel('bookmatched convex drawer face',outline,.444,.324,z,[(-.013,.92),(0,1),(.022,.99),(.035,.932)],'DeskPaint',.041)
        panel('bowed central cartridge',fascia(.389,h-.024,.003),.444,.359,z,[(-.012,1),(.008,.96)],'DeskPaint',.038)
        uhandle('tarnished drop pull',.444,.401,z,.161)
    top('setback drawer base',bank,.439,.009,[(0,.79),(.033,.86),(.080,.98),(.104,.98)],'Edge')

def nightstand():
    plan=[(-.30,-.265),(-.209,-.299),(.221,-.296),(.313,-.251),(.321,.123),
          (.256,.245),(.132,.285),(-.014,.306),(-.164,.286),(-.269,.229),(-.325,.108)]
    for s in (-1,1):
        for dir in (-1,1):
            bent_leg('cabriole foot',[(s*.261,dir*.238,0,.031,.033),(s*.261,dir*.24,.038,.033,.034),
             (s*.223,dir*.211,.118,.036,.037),(s*.238,dir*.220,.173,.044,.038),
             (s*.262,dir*.225,.236,.05,.044),(s*.262,dir*.226,.28,.044,.044)],'Walnut')
    top('waisted bowed case',plan,0,0,[(.152,.864),(.196,.895),(.298,.915),(.475,.88),(.587,.928),(.667,.965)],'CabinetPaint')
    top('contoured table top',plan,0,0,[(.653,.944),(.67,1),(.704,1),(.718,.943)],'Walnut')
    top('turned lower rail',plan,0,0,[(.155,.85),(.173,.971),(.196,.965),(.207,.89)],'Edge')
    for z,h,w,y,bow in ((.556,.168,.477,.254,.067),(.319,.262,.499,.261,.064)):
        panel('bow-front cabinet face',fascia(w,h,.012),0,y,z,[(-.021,.975),(0,1),(.022,.98),(.04,.914)],'CabinetPaint',bow)
        panel('toned bookmatch inset',fascia(w-.052,h-.043,.011),0,y+.045,z,[(-.011,1),(.009,.98)],'CabinetPaint',bow)
        uhandle('small brass bail',0,y+.103,z,.129)

def wardrobe():
    plan=[(-.69,-.334),(-.61,-.368),(.61,-.368),(.687,-.325),(.707,.226),(.664,.313),
          (.548,.349),(.333,.352),(0,.349),(-.333,.352),(-.548,.349),(-.664,.313),(-.707,.226)]
    top('rounded shoulder veneer case',plan,0,0,[(.116,.953),(.182,.953),(1.682,1),(1.807,.981),(1.887,.94)],'Walnut')
    top('swept moulding and plinth',plan,0,0,[(.018,.989),(.049,1.008),(.1,.989),(.157,.96)],'Edge')
    curved=[(-.699,-.059),(-.505,-.067),(-.292,-.073),(0,-.076),(.292,-.073),(.505,-.067),(.699,-.059),
            (.708,.012),(.574,.018),(.429,.040),(.229,.101),(0,.127),(-.229,.101),(-.429,.04),(-.574,.018),(-.708,.012)]
    panel('camelback crown',curved,0,.335,1.923,[(-.102,.967),(-.038,1),(.014,1),(.039,.961)],'Edge',.024)
    sweep('shaped crown bead',[(-.65,.366,1.926),(-.51,.374,1.938),(-.27,.383,2.008),(0,.39,2.045),
                              (.27,.383,2.008),(.51,.374,1.938),(.65,.366,1.926)],.008,'Beech')
    for side in (-1,1):
        x=side*.324
        panel('curved solid door with integral mullion',fascia(.625,1.68,.016),x,.355,.999,
              [(-.015,.968),(0,1),(.018,.995),(.033,.961)],'Formica',.020)
        for z,h,arch in ((.482,.453,.008),(1.281,1.023,.047)):
            inset=fascia(.506,h,arch)
            panel('routed arch edge',inset,x,.394,z,[(-.006,.994),(.009,1),(.019,.968)],'Walnut',.017)
            panel('figured raised heartwood',fascia(.457,h-.047,arch),x,.416,z,[(-.01,.983),(.006,1),(.017,.954)],'Formica',.015)
        hx=x-side*.235
        uhandle('turned cabinet pull',hx,.413,1.021,.074)
        for z in (.393,1.60):
            rod('butt hinge pin',(x+side*.30,.404,z-.031),(x+side*.30,.404,z+.031),.007,'Bronze')

def chair():
    for s in (-1,1):
        for front in (-1,1):
            bent_leg('sculpted chair leg',[(s*.244,front*.208,0,.026,.026),(s*.247,front*.214,.039,.028,.03),
                (s*.219,front*.196,.134,.023,.025),(s*.195,front*.18,.268,.027,.028),
                (s*.199,front*.181,.39,.033,.037),(s*.211,front*.175,.46,.046,.039)],'Walnut')
        sweep('laminated side rail',[(s*.204,.187,.404),(s*.182,0,.374),(s*.202,-.184,.405)],.022,'Edge')
        sweep('steamed back arm',[(s*.199,-.177,.338),(s*.213,-.206,.521),(s*.211,-.246,.706),
                                (s*.198,-.222,.810),(s*.166,-.191,.85)],.023,'Walnut')
    seat=[(-.224,-.124),(-.153,-.211),(0,-.225),(.155,-.207),(.229,-.119),(.247,.062),
          (.213,.170),(.112,.209),(0,.187),(-.119,.207),(-.214,.172),(-.245,.063)]
    top('sculpted laminate seat',seat,0,0,[(.405,.862),(.419,.963),(.441,1),(.454,.97)],'Beech')
    # A saddle rather than a rounded box: raised corners and slightly dipped front.
    shaped('stitched saddle upholstery',contour(seat),[(.448,.93),(.467,.942),(.49,.923),(.505,.812)],'WornRed',
           lambda a,b,z,k:(a*k,b*k,z-.024*cos(pi*a/.49)*max(0,.35+b*3)))
    crest=[(-.22,-.064),(-.203,-.121),(-.095,-.131),(0,-.099),(.094,-.126),(.197,-.119),
           (.228,-.061),(.219,.044),(.176,.079),(.102,.121),(0,.136),(-.110,.113),(-.172,.081),(-.218,.04)]
    panel('arched plywood backrest',crest,0,-.201,.731,[(-.040,.94),(-.027,1),(.012,.99),(.027,.91)],'Beech',.039)
    panel('upholstered shaped lumbar pad',[(x*.79,z*.71) for x,z in crest],0,-.173,.727,
          [(-.004,.86),(.016,1),(.040,.916)],'WornRed',.033)
    # Adam's old sweatshirt hangs over the back. A tailored gridded cloth has
    # a taper, overhang, drape ridges, irregular hem and visible seam.
    verts=[];f=[]; rows,cols=28,31
    for j in range(rows):
        t=j/(rows-1)
        for i in range(cols):
            u=i/(cols-1)
            w=.190+.099*sin(pi*t*.68)+.047*sin(pi*t)
            x=-.048+(u-.5)*w+.078*t*t
            zz=.865-.379*t+.018*sin(u*3*pi)*t**3
            yy=-.226-.105*sin(min(1,t*3.1)*pi/2)+.018*sin(u*6*pi+t*.42)*(1-.24*t)
            verts.append((x,yy,zz))
    for j in range(rows-1):
        for i in range(cols-1):
            k=j*cols+i;f.append((k,k+1,k+cols+1,k+cols))
    drape=mesh('sweatshirt folds over top rail',verts,f,'Wool')
    bpy.context.view_layer.objects.active=drape
    mod=drape.modifiers.new('Backed cloth thickness','SOLIDIFY');mod.thickness=.003
    bpy.ops.object.modifier_apply(modifier=mod.name)
    sweep('turned sweatshirt hem',verts[-cols::4],.003,'WoolSeam')

def lamp():
    # A smaller relative of the lamp from the dining room: sewn cloth,
    # an oblong scalloped hem, and a turned brass column. Preserve the old
    # height and desktop footprint so the existing light and framing still fit.
    lathe('weighted lacquer shoe',(0,0,0),[(0,.001),(.085,.001),(.097,.006),
          (.099,.013),(.093,.024),(.074,.032),(.040,.034),(0,.034)],'Maroon',64)
    lathe('turned brass stem',(0,0,0),[(.038,.033),(.035,.044),(.023,.055),
          (.020,.081),(.024,.102),(.021,.124),(.013,.161),(.012,.288),
          (.026,.309),(.017,.331),(.012,.364)],'Bronze',40)
    v=[]; f=[]; sides=120
    def hem(a,t):
        folds=.5+.5*cos(a*20)
        ring=(1-t)*.141+t*.066
        ring+=((1-t)*.007+t*.002)*folds+.005*sin(pi*t)
        bottom=.267-.008*cos(5*a)+.002*cos(20*a)
        z=bottom*(1-t)+.429*t
        return (ring*cos(a),.83*ring*sin(a)+.025-.023*t,z)
    for k in range(9):
        for j in range(sides):
            v.append(hem(j*2*pi/sides,k/8))
    for k in range(8):
        for j in range(sides):
            a=k*sides+j; b=k*sides+(j+1)%sides
            f.append((a,b,b+sides,a+sides))
    shade=mesh('twenty sewn pleats',v,f,'PleatedShade')
    layer=shade.data.uv_layers.active
    for p in shade.data.polygons:
        for i,k in enumerate(p.loop_indices):
            segment=p.index%sides
            layer.data[k].uv=((segment + (i in (1,2)))/sides, (p.index//sides+(i in (2,3)))/8)
    bpy.context.view_layer.objects.active=shade
    solid=shade.modifiers.new('Backed linen thickness','SOLIDIFY');solid.thickness=.002
    bpy.ops.object.modifier_apply(modifier=solid.name)
    for t,name in ((0,'Bias tape along the scallops'),(1,'Top binding')):
        rail=[]; faces=[]; section=6
        for j in range(sides):
            a=j*2*pi/sides; x,y,z=hem(a,t)
            for k in range(section):
                b=k*2*pi/section
                rail.append((x+.0032*cos(a)*cos(b),y+.0032*sin(a)*cos(b),z+.0032*sin(b)))
        for j in range(sides):
            for k in range(section):
                a=j*section+k; b=((j+1)%sides)*section+k
                c=((j+1)%sides)*section+(k+1)%section; d=j*section+(k+1)%section
                faces.append((a,b,c,d))
        mesh(name,rail,faces,'ShadeBinding')
    lathe('frosted lamp bulb',(0,.023,0),[(0,.288),(.018,.293),(.027,.311),(.026,.335),
          (.015,.352),(0,.358)],'Lamp')
    sweep('cloth covered cable',[(.052,-.049,.011),(.124,-.086,.008),(.17,-.168,.007),(.148,-.238,.01)],.003,'Dark')

def case_rings(name, x, z, rings, mat, *, n=48, power=.46, cap=True):
    """Rounded-rectangle sections in the X/Z plane, from rear to front.
    Rings are (depth, half-width, half-height, centre crown in metres).
    """
    v=[]; f=[]
    for y, rx, rz, crown in rings:
        for i in range(n):
            angle=2*pi*i/n
            u=math.copysign(abs(cos(angle))**power,cos(angle))
            w=math.copysign(abs(sin(angle))**power,sin(angle))
            v.append((x+u*rx,y+crown*(1-.5*(u*u+w*w)),z+w*rz))
    for k in range(len(rings)-1):
        for i in range(n):
            j=(i+1)%n; f.append((k*n+i,(k+1)*n+i,(k+1)*n+j,k*n+j))
    if cap:
        f.insert(0,tuple(range(n)))
        f.append(tuple(range(len(v)-1,len(v)-n-1,-1)))
    return mesh(name,v,f,mat)

def desk_speaker(x, active):
    case_rings('slanted speaker cabinet',x,.105,
        [(-.139,.043,.091,0),(-.129,.048,.095,0),(-.056,.060,.101,0),(-.008,.057,.096,0)],'Cream',n=32)
    case_rings('recessed cloth grille',x,.127,
        [(-.014,.047,.070,0),(.002,.047,.070,0),(.008,.039,.061,0)],'Blue',n=32)
    for dx in (-.033,.033):
        for dy in (-.102,-.017):
            box('speaker rubber foot',(x+dx,dy,.006),(.021,.026,.012),'Dark',.004)
    if active:
        dial=lathe('speaker volume and notch',(0,0,0),
            [(0,0),(.014,0),(.016,.006),(.014,.011),(0,.011)],'Dark',24)
        dial.location=(x,.006,.034); dial.rotation_euler.x=-pi/2
        box('tarnished indicator lens',(x-.034,.009,.038),(.008,.005,.006),'Bronze',.0018)
    sweep('speaker lead',[(x,-.135,.026),(x,-.16,.009),(x*.83,-.181,.006),(x*.58,-.16,.006)],.0026,'Dark')

def work():
    # The humped tube and two-part shell catch the same warm edge light as the
    # dining-room CRT, but this is an off-white computer monitor, not another TV.
    top('swivel pad',[(-.143,-.132),(-.070,-.162),(.07,-.162),(.143,-.132),(.166,-.05),
        (.135,.093),(.078,.132),(-.078,.132),(-.135,.093),(-.166,-.05)],0,-.045,
        [(.001,.88),(.008,1),(.027,.98),(.043,.83)],'Dark')
    lathe('tilt mount',(0,-.052,0),[(.084,.034),(.091,.046),(.076,.070),(.067,.101),
        (.074,.137),(.095,.164),(.089,.174)],'Sage',36)
    case_rings('rounded picture tube housing',0,.322,
        [(-.355,.100,.086,0),(-.340,.131,.108,0),(-.275,.182,.128,0),(-.185,.225,.151,0),
         (-.084,.257,.178,0),(-.058,.260,.180,0),(-.047,.260,.179,0)],'Cream')
    # Open nested rings: the recess is modeled, not painted into a cube.
    case_rings('split line and front bezel',0,.321,
        [(-.057,.254,.175,0),(-.047,.262,.180,0),(.017,.266,.181,0),(.046,.258,.174,0),
         (.068,.246,.160,0),(.069,.214,.143,0),(.052,.203,.135,0)],'Ivory',cap=False)
    case_rings('shadow gasket around the tube',0,.321,
        [(.052,.205,.135,0),(.065,.205,.136,0),(.068,.197,.129,0),(.061,.191,.124,0)],'Dark',cap=False)
    case_rings('convex CRT glass',0,.321,
        [(.061,.195,.127,0),(.076,.192,.125,.005),(.091,.159,.103,.005),
         (.103,.109,.074,.003),(.109,.055,.038,.001),(.112,.001,.001,0)],'Glass',power=.57)
    for side in (-1,1):
        for n in range(10):
            y=-.188+.011*n; x=side*(.207+(y+.188)*.44); z=.387+(y+.188)*.20
            u=box('mould cooling louvre',(x,y,z),(.009,.005,.065),'Sage',.0018,segments=1)
            u.rotation_euler.y=side*.34
    box('inset controls bed',(.127,.065,.187),(.167,.007,.036),'Sage',.010)
    for i in range(3):
        box('recessed control',(.076+i*.022,.069,.189),(.013,.007,.010),'Cream',.003)
    box('standby key',(.181,.070,.189),(.021,.009,.021),'Dark',.006)
    box('standby jewel',(.157,.071,.187),(.006,.004,.005),'Bronze',.0016)
    box('maker plate',(-.140,.069,.190),(.069,.004,.015),'Steel',.003)
    for i in range(3):
        box('engraved maker mark',(-.155+i*.011,.072,.190),(.007,.001,.0035),'Dark',0)
    desk_speaker(-.358,False)
    desk_speaker(.358,True)
    case_rings('curved tower shell',.75,-.575,
        [(-.269,.090,.273,0),(-.247,.101,.281,0),(.133,.101,.281,0),(.159,.096,.276,0)],'Dark',n=32)
    case_rings('swept front plastic',.75,-.574,
        [(.148,.098,.276,0),(.175,.097,.275,0),(.203,.089,.261,.008),
         (.212,.079,.249,.007)],'Cream',n=32)
    for j in range(2):
        box('recessed drive tray',(.75,.225,-.405-j*.051),(.142,.013,.030),'Dark',.005)
        box('eject button',(.796,.233,-.412-j*.051),(.019,.003,.008),'Sage',.002)
    for j in range(9):
        x=.689+.015*j
        sweep('lower tower intake',[(x,.224,-.616),(x-.004,.224,-.674),(x+.003,.223,-.734)],.0022,'Dark',res=4,sides=1)
    box('tower power recess',(.726,.228,-.524),(.057,.014,.036),'Sage',.009)
    box('tower power',(.723,.239,-.524),(.024,.012,.023),'Dark',.005)
    for i in range(2):
        box('USB recess',(.777+i*.020,.230,-.564),(.014,.006,.009),'Dark',.0018)
    sweep('signal cable',[(.052,-.332,.235),(.068,-.366,.155),(.13,-.348,.046),(.237,-.269,.008)],.0037,'Dark')

def keyboard():
    # Low woven mat and a curved, split-line case on the same anchor.
    top('curved keyboard shell',[(-.245,-.068),(-.193,-.094),(.141,-.093),(.208,-.081),
        (.239,-.043),(.243,.056),(.221,.087),(-.210,.091),(-.240,.065)],-.036,.317,
        [(.001,.93),(.007,1),(.021,1),(.031,.965)],'Cream')
    top('recessed key well',[(-.227,-.066),(.223,-.066),(.234,-.048),(.230,.072),
        (-.225,.074),(-.238,.058)],-.036,.317,[(.028,.98),(.034,1)],'Sage')
    # Front is +Y, so a seated user's right is model-space -X.
    key_x=lambda x: -.072-x
    for row in range(4):
        for column in range(11):
            if row==0 and 2<=column<=7:continue
            x=key_x(-.238+column*.027+(row%2)*.003)
            y=.263+row*.032
            z=.043+row*.0021
            color='Ivory' if column<9 and row>0 else 'Cream'
            box('sculpted keycap',(x,y,z),(.023,.024,.016),color,.0036,segments=2)
            if row>0 and column<9:
                box('quiet key legend',(x-.002,y-.003,z+.008),(.004,.004,.001),'Dark',0)
    box('dished spacebar',(key_x(-.116),.263,.043),(.149,.024,.016),'Ivory',.0048)
    for row in range(4):
        for column in range(3):
            box('separate number block',(key_x(.107+column*.025),.263+row*.031,.043+row*.0021),(.021,.025,.016),
                'Cream' if column==2 else 'Ivory',.0038,segments=2)
    for i in range(3):
        box('lock light window',(key_x(.112+i*.022),.404,.031),(.009,.005,.0035),'Bronze',.0011)
    sweep('coiled keyboard lead',[(-.104,.227,.018),(-.114,.190,.015),(-.104,.154,.007),(-.134,.129,.006),(-.162,.109,.006)],.0029,'Dark')
    # Keep the mouse on the player's right and clear of the scorebook anchor.
    before_mouse=set(bpy.data.objects)
    top('stitched cloth mouse mat',[(-.086,-.073),(-.056,-.091),(.052,-.091),(.084,-.070),(.083,.067),
        (.052,.088),(-.061,.088),(-.088,.064)],.312,.308,[(.001,.97),(.004,1),(.006,.98)],'Blue')
    mouse=lathe('sculpted two-button mouse',(.312,.313,.006),
        [(0,0),(.031,0),(.034,.009),(.034,.016),(.031,.026),(.024,.034),(.013,.039),(0,.041)],'Cream',32)
    for v in mouse.data.vertices:
        x,y,z=v.co
        w=(y-.313)/.034
        v.co.x=.312+(x-.312)*(1-.11*w)
        v.co.y=.313+(y-.313)*1.58
    sweep('split at the mouse nose',[(.281,.306,.030),(.298,.308,.042),(.321,.307,.045),(.343,.304,.031)],.00125,'Dark')
    sweep('separation between buttons',[(.312,.271,.029),(.312,.279,.037),(.312,.308,.045)],.00118,'Dark')
    rod('rubber wheel',(.304,.285,.042),(.320,.285,.042),.006,'Sage')
    sweep('mouse cable',[(.312,.259,.023),(.341,.23,.010),(.344,.186,.007),(.389,.165,.005)],.0028,'Dark')
    for o in bpy.data.objects:
        if o not in before_mouse:
            o.location.x-=.718

def dresser_detail():
    # Bowled radio cabinet and alarm setting wheel; this sits on the existing clock anchor.
    box('rounded clock radio housing',(0,0,.046),(.235,.15,.091),'Cream',.022)
    box('black lens on radio',(-.044,.074,.052),(.12,.012,.044),'Glass',.008)
    for n in range(7):
        box('radio grille',(.068,.077,.028+n*.007),(.045,.004,.003),'Dark',.001)
    for dx in (-.065,-.047,-.019,.001):
        for zz in (.045,.056):
            box('dim LED clock segment',(dx,.081,zz),(.012,.002,.0028),'Rust',.001)
    box('snooze bar',(-.036,-.006,.095),(.064,.034,.012),'Sage',.006)
    sweep('cloth radio wire',[(.091,-.042,.024),(.127,-.078,.013),(.122,-.132,.008)],.0024,'Dark')
def books():
    book('cloth bound songbook',0,0,0,.221,.162,.042,-.13,'Blue')
    book('former school atlas',.007,-.009,.042,.191,.144,.034,.17,'Rust')
    book('dog-eared personal notes',-.031,.021,.076,.155,.112,.021,-.08,'Walnut')
def stationery():
    # Bent pages are a shallow mesh, not a closed book painted grey.
    box('scorebook faded cover',(-.025,.025,.004),(.236,.176,.008),'Dark',.006,-.12)
    verts=[];f=[]; uvs=[]; cols,rows=22,16; angle=-.12
    for row in range(rows):
        v=row/(rows-1)
        for col in range(cols):
            u=col/(cols-1);x=(u-.5)*.229;y=(v-.5)*.168
            z=.014+.009*sin(u*2*pi)**2+.003*cos(v*3*pi)+.010*(u**11+ (1-u)**11)
            verts.append((-.025+x*cos(angle)-y*sin(angle),.025+x*sin(angle)+y*cos(angle),z))
            uvs.append((u,v))
    for row in range(rows-1):
        for col in range(cols-1):
            i=row*cols+col;f.append((i,i+1,i+cols+1,i+cols))
    page=mesh('open bent paper with notes',verts,f,'Score')
    for loop in page.data.loops: page.data.uv_layers.active.data[loop.index].uv=uvs[loop.vertex_index]
    for j in range(8):
        x=-.033+sin(j*.5)*.003
        y=-.043+.018*j
        sweep('scorebook wire',[(x-.005,y,.018),(x,y,.024),(x+.005,y,.018)],.00155,'Steel')
    rod('unsharpened end',(.098,-.066,.007),(.164,.038,.007),.0042,'Edge')
    rod('pencil graphite',(.164,.038,.007),(.173,.052,.007),.0025,'Dark')
    box('rubber eraser',(-.15,-.061,.009),(.028,.014,.016),'Rust',.003,-.3)
def radiator():
    for i in range(10):
        x=(i-4.5)*.084
        box('cast iron tall rib',(x,0,.354),(.060,.191,.509),'Cream',.026)
        box('front rib', (x,.104,.354),(.046,.037,.461),'Ivory',.019)
    for z in (.139,.566):
        rod('cast manifold',(-.449,0,z),(.45,0,z),.032,'Cream')
    for x in (-.28,.28):
        rod('radiator support',(x,-.008,.01),(x,-.008,.175),.021,'Steel')
    sweep('return pipe',[(.447,0,.142),(.494,.012,.138),(.51,.003,.097),(.502,.003,.021)],.014,'Cream')
    sweep('supply and fitting',[(-.445,0,.571),(-.494,.002,.575),(-.507,.011,.64)],.013,'Cream')
    lathe('valve handwheel',(-.506,.013,.642),[(0,0),(.029,0),(.032,.011),(.026,.023),(0,.023)],'Bronze',24)
def curtains():
    # Wide enough to flank rather than hide the existing window face.
    rod('curtain rod',(-.738,-.017,.02),(.739,-.017,.02),.013,'Walnut')
    def panel(lo,hi):
        rows,cols=29,42;verts=[];faces=[]
        for iy in range(rows):
            t=iy/(rows-1)
            for ix in range(cols):
                u=ix/(cols-1);xx=lo+u*(hi-lo)
                verts.append((xx+.014*t*sin(7*u+ix*.071),-.017+.052*cos(7*math.pi*u+.42*sin(t*pi))*(1-.18*t),
                              -1.26*t+.023*t*t*sin(u*pi*5)))
        for j in range(rows-1):
            for i in range(cols-1):
                k=j*cols+i;faces.append((k,k+1,k+cols+1,k+cols))
        o=mesh('tapered woven curtain',verts,faces,'Curtain')
        bpy.context.view_layer.objects.active=o
        mod=o.modifiers.new('Hem-backed cloth','SOLIDIFY');mod.thickness=.003
        bpy.ops.object.modifier_apply(modifier=mod.name)
        for x in (lo+.04,(lo+hi)*.5,hi-.04):
            sweep('curtain ring',[(x,-.017,.003),(x,.005,.021),(x,-.015,.047),(x,-.036,.025),(x,-.017,.003)],.0035,'Bronze')
    panel(-.685,-.363);panel(.346,.681)
def runner():
    verts=[];f=[]; q=26;w=1.54;d=1.81
    for j in range(q):
        for i in range(q):
            x=i/(q-1);y=j/(q-1)
            verts.append(((x-.5)*w+.015*sin(y*2*pi),(y-.5)*d,.005+.004*sin(x*3*pi)**2+.028*(x*y)**9))
    for j in range(q-1):
        for i in range(q-1):
            k=j*q+i;f.append((k,k+1,k+q+1,k+q))
    o=mesh('woven main runner',verts,f,'Runner')
    uv_layer=o.data.uv_layers.active
    for l in o.data.loops:
        p=verts[l.vertex_index]; uv_layer.data[l.index].uv=(p[0]/w+.5,p[1]/d+.5)
    rng=random.Random(67)
    for r in (-1,1):
        for i in range(42):
            x=(i/41-.5)*w
            sweep('cotton fringe',[(x,r*d/2,.006),(x+.003,r*(d/2+.011),.005),(x+rng.uniform(-.007,.007),r*(d/2+rng.uniform(.018,.04)),.004)],.0011,'Paper')
def window_frame():
    for x in (-.596,.596):
        box('outer wooden casement upright',(x,.012,0),(.088,.101,1.188),'Cream',.011)
    for z in (-.566,.568):
        box('painted outer crossbar',(0,.012,z),(1.183,.101,.092),'Cream',.01)
    box('bottom windowsill',(0,.063,-.635),(1.326,.238,.066),'Ivory',.010)
    box('centre wooden mullion',(0,.013,0),(.076,.097,1.12),'Cream',.008)
    for side in (-1,1):
        x=side*.303
        box('smoked evening pane',(x,-.018,.006),(.548,.014,1.046),'Glass',.005)
        for j in (-1,1):
            box('pane side molding',(x+j*.266,.026,.006),(.018,.035,1.052),'Ivory',.004)
            box('pane top molding',(x,.026,.006+j*.523),(.548,.035,.018),'Ivory',.004)
        for zz in (-.375,.388):
            rod('casement hinge',(side*.564,.082,zz-.034),(side*.564,.082,zz+.034),.008,'Bronze')
    sweep('turn handle',[(.063,.055,.025),(.064,.083,.012),(.073,.092,-.041)],.009,'Bronze')
def mirror():
    for x in (-.312,.312):
        box('outer rounded solid walnut stile',(x,.008,0),(.051,.064,.837),'Walnut',.015)
        box('inner grain bead',(x*.95,.042,0),(.012,.016,.789),'Edge',.004)
    for z in (-.396,.396):
        box('walnut mitered rail',(0,.008,z),(.670,.064,.048),'Walnut',.013)
        box('inner trim rail',(0,.043,z*.95),(.605,.014,.013),'Edge',.004)
    for x in (-.315,.315):
        for z in (-.397,.397):
            box('dark peg in mitre',(x,.042,z),(.009,.004,.009),'Bronze',.002)
funcs={'WritingDesk':desk,'NightCabinet':nightstand,'VeneerWardrobe':wardrobe,'PlywoodChair':chair,'DeskLamp':lamp,
       'Workstation':work,'KeyboardAndMouse':keyboard,'ClockRadio':dresser_detail,'Books':books,'Stationery':stationery,
       'Radiator':radiator,'WindowCasement':window_frame,'CurtainPair':curtains,'WovenRunner':runner,'MirrorFrame':mirror}
# Build sources in separate collections; native file deliberately keeps parts editable.
groups={}
if model_names-funcs.keys():
    raise ValueError(f'Unrecognized bedroom props: {model_names-funcs.keys()}')
for name,fn in funcs.items():
    if model_names and name not in model_names:
        continue
    before=set(bpy.data.objects);fn();created=[o for o in bpy.data.objects if o not in before]
    c=bpy.data.collections.new(name);scene.collection.children.link(c)
    for o in created:
        for old in list(o.users_collection):old.objects.unlink(o)
        c.objects.link(o)
        if name in {'Workstation','KeyboardAndMouse'}:
            # Remove coincident cap vertices before the merged FBX is triangulated.
            weld=bmesh.new()
            weld.from_mesh(o.data)
            bmesh.ops.dissolve_degenerate(weld,dist=2e-7,edges=list(weld.edges))
            weld.to_mesh(o.data)
            weld.free()
    groups[name]=created
source_file='AdamBedroomSet.blend' if not model_names else 'AdamBedroomDesk.blend'
if not model_names:
    bpy.ops.file.pack_all()
else:
    # Use the textures already tracked by Unity instead of duplicating them.
    for image in bpy.data.images:
        if image.source=='FILE' and image.filepath:
            image.filepath=bpy.path.relpath(str(Path(image.filepath).resolve()),start=str(src.resolve()))
bpy.ops.wm.save_as_mainfile(filepath=str(src/source_file),compress=True,relative_remap=False)
for name,items in groups.items():
    # Join only the exported copy, so there is one draw group per surface on each prop.
    bpy.ops.object.select_all(action='DESELECT');ob=[]
    for mat in sorted({o.data.materials[0].name for o in items}):
        copies=[]
        for o in items:
            if o.data.materials[0].name!=mat:continue
            copy=o.copy();copy.data=o.data.copy();scene.collection.objects.link(copy);copies.append(copy)
        for o in copies:o.select_set(True)
        bpy.context.view_layer.objects.active=copies[0]
        if len(copies)>1:bpy.ops.object.join()
        got=bpy.context.view_layer.objects.active;got.name=mat+'__'+name
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        got.select_set(False);ob.append(got)
    for o in ob:o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',object_types={'MESH'},apply_unit_scale=True,
        add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE')
    for o in ob:bpy.data.objects.remove(o,do_unlink=True)
