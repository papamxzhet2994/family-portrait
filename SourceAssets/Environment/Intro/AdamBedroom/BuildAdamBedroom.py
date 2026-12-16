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
 'PcCase':((.090,.103,.119),'Enamel',.52,.14),
 'PcTrim':((.176,.199,.221),'Enamel',.38,.36),
 'PcScreen':((.044,.059,.073),'Enamel',.34,0),
 'PcFabric':((.061,.071,.081),'Cloth',.94,0),
 'PcKeys':((.120,.132,.146),'Enamel',.77,0),
 'PcMark':((.53,.54,.52),'Enamel',.76,0),
 'ClockDigits':((.57,.14,.08),'Enamel',.47,0),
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
    if name=='ClockDigits':
        p.inputs['Emission Color'].default_value=(*tint,1)
        p.inputs['Emission Strength'].default_value=.21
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

def sharp_prism(name, outline, layers, mat, origin=(0,0)):
    x,y=origin
    return shaped(name,outline,layers,mat,lambda a,b,z,k:(x+a*k,y+b*k,z),False)

def cliprect(w,d,c):
    x,y=w/2,d/2
    return [(-x+c,-y),(x-c,-y),(x,-y+c),(x,y-c),(x-c,y),(-x+c,y),(-x,y-c),(-x,-y+c)]

def desk():
    # Keep the original desktop height and reach. Straight edges and a real
    # chamfer, with a deeper writing ledge on the window side, not a round lid.
    plan=[(-.776,-.397),(-.744,-.428),(.724,-.428),(.780,-.379),
          (.780,.303),(.657,.415),(.233,.415),(.157,.382),(-.727,.382),(-.776,.338)]
    sharp_prism('oak writing top with cut corners',plan,[(.819,.990),(.825,1),(.851,1),(.858,.991)],'Beech')
    sharp_prism('inset dark edge band',plan,[(.798,.968),(.803,.989),(.825,.989)],'Edge')
    for s in (-1,1):
        sharp_prism('straight tapered leg',cliprect(.085,.079,.010),
            [(0,.75),(.035,.78),(.743,1),(.811,1)],'Walnut',(-.687,s*.329))
    box('braced rear stretcher',(-.256,-.318,.223),(.86,.060,.096),'Walnut',.005,segments=1)
    box('straight oak front rail',(-.234,.313,.765),(.972,.058,.068),'Walnut',.003,segments=1)
    bank=cliprect(.516,.624,.026)
    sharp_prism('straight painted drawer pedestal',bank,[(.083,.98),(.096,1),(.790,1)],'DeskPaint',(.438,.006))
    sharp_prism('recessed pedestal plinth',bank,[(0,.8),(.076,.8),(.094,.93)],'Edge',(.438,.006))
    for z,h in ((.675,.137),(.503,.158),(.307,.198)):
        outline=cliprect(.448,h,.008)
        shaped('inset painted drawer',outline,[(-.010,.982),(.001,1),(.022,1),(.028,.972)],'DeskPaint',
               lambda x,z0,y,k:(.441+x*k,.336+y,z+z0*k),False)
        for side in (-1,1):
            box('brass pull mounting shoe',(.441+side*.069,.373,z),(.023,.021,.022),'Bronze',.002,segments=1)
        box('flat brass pull bar',(.441,.390,z),(.159,.019,.013),'Bronze',.003,segments=1)

def nightstand():
    # Keep the room's authored envelope and 718 mm clock support.
    # A hand-fitted top, one flat drawer and a recessed open shelf.
    top_plan=[(-.321,-.254),(-.300,-.282),(.290,-.282),(.317,-.255),
              (.317,.248),(.294,.278),(-.294,.278),(-.321,.249)]
    sharp_prism('square walnut top with short corner cuts',top_plan,
                [(.680,.988),(.685,1),(.712,1),(.718,.983)],'Walnut')
    sharp_prism('beveled fine-grain lower edge',top_plan,
                [(.667,.941),(.671,.978),(.685,.978)],'Edge')
    for s in (-1,1):
        for t in (-1,1):
            sharp_prism('straight splayed block leg',cliprect(.062,.065,.006),
                        [(0,.75),(.013,.80),(.176,1),(.217,1)],'Walnut',(s*.252,t*.212))
        box('flat dusty-olive side',(s*.271,-.012,.439),(.059,.501,.490),'CabinetPaint',.005,segments=1)
        for t in (-1,1):
            box('inset exposed walnut stile',(s*.267,t*.228,.435),(.064,.032,.492),'Walnut',.003,segments=1)
    box('recessed board at rear',(0,-.249,.435),(.490,.033,.485),'Walnut',.003,segments=1)
    box('low veneered shelf',(0,-.010,.216),(.520,.493,.033),'Beech',.004,segments=1)
    box('dark contrast at shelf edge',(0,.238,.215),(.511,.019,.027),'Edge',.003,segments=1)
    box('drawer support panel',(0,-.008,.492),(.515,.479,.022),'Walnut',.002,segments=1)
    box('drawer shadow line',(0,.241,.578),(.493,.018,.155),'Walnut',.002,segments=1)
    shaped('one flat inset bedside drawer',cliprect(.488,.152,.008),
           [(0,.975),(.004,1),(.023,1),(.026,.982)],'CabinetPaint',
           lambda a,b,y,k:(a*k,.247+y,.582+b*k),False)
    for s in (-1,1):
        box('brass pull foot',(s*.052,.281,.576),(.018,.021,.022),'Bronze',.002,segments=1)
    box('short satin brass handle',(0,.296,.576),(.128,.017,.013),'Bronze',.002,segments=1)

    # A little personal clutter, safely recessed so the edge of the bed
    # and room sight lines are unchanged.
    book('worn bedside paperback',-.090,.035,.233,.178,.116,.032,-.10,'Rust')
    book('music notebook on shelf',-.080,.039,.266,.150,.109,.024,.10,'Blue')
    box('paper bookmark',(-.088,.095,.291),(.017,.046,.0016),'Paper',.0004,rot=.09,segments=1)
    box('cassette sleeve',(.096,.090,.238),(.102,.063,.010),'Dark',.002,rot=-.12,segments=1)
    box('scuffed cassette paper label',(.096,.092,.2433),(.069,.034,.001),'Paper',.001,rot=-.12,segments=1)
    for x in (.078,.111):
        box('printed tape hub',(x,.093,.244),(.006,.010,.001),'Dark',0)


def wardrobe():
    # Straight veneered carcass in the old collision envelope. Doors and rails
    # are separate meshes; only thin bevels catch the doorway light.
    plan=cliprect(1.402,.706,.019)
    sharp_prism('recessed dark cabinet plinth',cliprect(1.334,.645,.016),
                [(.020,.982),(.045,1),(.120,1),(.145,.988)],'Edge')
    for s in (-1,1):
        for t in (-1,1):
            box('short oak levelling foot',(s*.600,t*.280,.034),(.082,.070,.068),'Walnut',.004,segments=1)
        box('solid walnut outer gable',(s*.667,-.010,1.005),(.066,.672,1.756),'Walnut',.006,segments=1)
        box('dark front edge band',(s*.667,.329,1.003),(.067,.029,1.754),'Edge',.004,segments=1)
    box('recessed pine back',(0,-.331,1.004),(1.282,.031,1.749),'Formica',.004,segments=1)
    box('lower shelf and drawer support',(0,-.001,.143),(1.296,.651,.044),'Walnut',.004,segments=1)
    box('drawer rail',(0,.331,.442),(1.285,.045,.034),'Edge',.003,segments=1)

    # Stepped horizontal cornice rather than a curved crest.
    for name,layers,finish in [
            ('deep top frame',[(1.861,.980),(1.876,1),(1.944,1),(1.952,.985)],'Walnut'),
            ('fine honey veneer line',[(1.951,.965),(1.957,.994),(1.970,.994)],'Beech'),
            ('shadow beneath the crown',[(1.968,.962),(1.982,.965),(1.987,.978)],'Edge'),
            ('flat cornice cap',[(1.985,.973),(1.992,1),(2.024,1),(2.034,.982)],'Walnut')]:
        sharp_prism(name,plan,layers,finish)

    def facing(name,x,z,w,h,y,depth,finish,chamfer=.008,flip_grain=False):
        o=shaped(name,cliprect(w,h,chamfer),[(0,.990),(.004,1),(depth-.004,1),(depth,.976)],finish,
            lambda a,b,d,k:(x+a*k,y+d,z+b*k),False)
        if flip_grain:
            uv(o,True)
        return o

    for side in (-1,1):
        x=side*.324
        # Flat doors sit just ahead of the front trim, with 11 mm at the centre.
        facing('flat slab door',x,1.154,.632,1.401,.333,.032,'Walnut')
        for z,h in ((.723,.414),(1.371,.816)):
            facing('thin routed frame',x,z,.535,h,.362,.014,'Edge',.012)
            facing('inset amber veneer between stiles',x,z,.491,h-.042,.372,.012,'Formica',.006)
        for dx in (-.288,.288):
            box('straight oak door stile',(x+dx,.369,1.153),(.048,.019,1.356),'Beech',.003,segments=1)
        hx=x-side*.225
        for z in (1.004,1.118):
            box('brass pull mount',(hx,.390,z),(.031,.017,.024),'Bronze',.002,segments=1)
        box('slim brass door handle',(hx,.413,1.061),(.013,.029,.138),'Bronze',.003,segments=1)
        for z in (.601,1.684):
            box('aged square hinge leaf',(x+side*.304,.372,z),(.023,.011,.041),'Bronze',.0016,segments=1)
        facing('flat bottom drawer',x,.294,.632,.280,.337,.033,'CabinetPaint',.007,True)
        for dx in (-.054,.054):
            box('drawer pull spacer',(x+dx,.379,.297),(.020,.018,.024),'Bronze',.002,segments=1)
        box('low brass drawer pull',(x,.397,.297),(.129,.017,.013),'Bronze',.002,segments=1)

    # One swapped latch plate and the filled hole below it suggest years of use.
    box('old rectangular key plate',(.082,.386,.933),(.031,.008,.040),'Steel',.002,segments=1)
    box('shadow in the lock slot',(.082,.391,.934),(.006,.002,.013),'Dark',.001,segments=1)
    box('filled old mounting scar',(.085,.386,.889),(.0048,.0015,.009),'Edge',.0006,segments=1)


def chair():
    # Keep both the floor and seat contact marks. A simple repaired wood
    # frame, with square rails and a thin upholstered pad.
    for side in (-1,1):
        for front in (-1,1):
            foot=cliprect(.047,.054,.007)
            def leg(a,b,z,k):
                t=z/.440
                return (side*(.222-.026*t)+a*k,front*(.199-.028*t)+b*k,z)
            shaped('straight tapered hardwood leg',foot,
                   [(0,.75),(.013,.80),(.400,1),(.440,1)],'Walnut',leg,False)
            box('felt grip under the feet',(side*.222,front*.199,.002),
                (.036,.041,.004),'Dark',.001,segments=1)
        box('flat side stretcher',(side*.198,0,.389),(.041,.363,.050),'Edge',.004,segments=1)
        def rear(a,b,z,k):
            t=(z-.371)/.476
            return (side*(.198-.021*t)+a*k,-.183-.065*t+b*k,z)
        shaped('slightly raked rear upright',cliprect(.043,.051,.007),
               [(.371,1),(.559,.96),(.822,.89),(.847,.84)],'Walnut',rear,False)
    for t in (-1,1):
        box('straight front and rear cross rail',(0,t*.169,.398),(.389,.042,.053),'Walnut',.004,segments=1)
    seat=[(-.220,-.195),(0,-.214),(.207,-.196),(.233,-.164),(.237,.145),
          (.207,.192),(-.206,.192),(-.237,.148),(-.235,-.157)]
    sharp_prism('thin beveled beech seat',seat,[(.415,.943),(.420,1),(.445,1),(.453,.984)],'Beech')
    pad=[(-.205,-.164),(-.180,-.185),(.176,-.185),(.205,-.163),(.210,.134),
         (.175,.171),(-.177,.171),(-.210,.135)]
    shaped('low wine cloth seat pad',pad,[(.453,.952),(.459,1),(.479,.985),(.487,.925)],'WornRed',
           lambda a,b,z,k:(a*k,b*k,z-.007*max(0,1-(a/.211)**2)*max(0,1-(b/.186)**2)),False)
    line=[(x*.975,y*.975,.461) for x,y in pad]
    for i in range(len(line)):
        rod('upholstery edge binding',line[i],line[(i+1)%len(line)],.0018,'WoolSeam')
    crest=[(-.207,-.080),(-.187,-.102),(.183,-.102),(.205,-.081),(.189,.078),
           (.164,.099),(-.166,.099),(-.189,.079)]
    shaped('flat plywood back with cut corners',crest,[(0,.987),(.004,1),(.017,1),(.023,.982)],
           'Beech',lambda a,b,d,k:(a*k,-.232-.122*b+d,.724+b*k),False)
    shaped('thin lumbar upholstery',cliprect(.332,.141,.010),[(0,1),(.010,.979),(.017,.935)],
           'WornRed',lambda a,b,d,k:(a*k,-.211-.122*b+d,.721+b*k),False)
    for x in (-.174,.174):
        box('flush brass back rivet',(x,-.203,.711),(.009,.005,.009),'Bronze',.0015,segments=1)

    # A sweatshirt slung over one upright, not a second cushion. It runs from
    # the front shoulder, over the back rail to a long, uneven hem.
    verts=[];faces=[];rows,cols=32,25
    for j in range(rows):
        t=j/(rows-1)
        for i in range(cols):
            u=i/(cols-1)
            width=.167+.056*sin(t*pi)+.027*t
            x=.093+(u-.5)*width-.025*t
            if t<=.23:
                q=t/.23
                y=-.189-.004*q
                z=.758+.110*sin(q*pi/2)
            elif t<=.42:
                q=(t-.23)/.19
                y=-.193-.104*q
                z=.868-.005*q
            else:
                q=(t-.42)/.58
                y=-.297-.032*q
                z=.863-.346*q**1.21
            y+=.007*sin(u*6*pi+1.5*t)*sin(t*pi*.82)
            z+=.011*sin(u*3*pi)*t**3
            verts.append((x,y,z))
    for j in range(rows-1):
        for i in range(cols-1):
            k=j*cols+i;faces.append((k,k+1,k+cols+1,k+cols))
    cloth=mesh('draped sweatshirt torso',verts,faces,'Wool')
    bpy.context.view_layer.objects.active=cloth
    mod=cloth.modifiers.new('Thin cloth lining','SOLIDIFY');mod.thickness=.0025
    bpy.ops.object.modifier_apply(modifier=mod.name)
    sweep('turned sweatshirt hem',verts[-cols::4],.0025,'WoolSeam',res=5,sides=1)
    tube=[];faces=[];steps=17;sides=14
    for j in range(steps):
        t=j/(steps-1)
        for i in range(sides):
            a=2*pi*i/sides
            radius=(.041-.014*t)*(1+.12*cos(t*17)*sin(t*pi))
            tube.append((.153+.038*t+radius*cos(a),-.310-.018*t+radius*.62*sin(a),
                         .805-.358*t+.017*t*t))
    for j in range(steps-1):
        for i in range(sides):
            a=j*sides+i;b=j*sides+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    sleeve=mesh('one loosely hanging sweatshirt sleeve',tube,faces,'Wool')
    bpy.context.view_layer.objects.active=sleeve
    mod=sleeve.modifiers.new('Folded sleeve lining','SOLIDIFY');mod.thickness=.002
    bpy.ops.object.modifier_apply(modifier=mod.name)
    cuff=[tube[-sides+i] for i in range(sides)]
    sweep('ribbed sleeve cuff',cuff+[cuff[0]],.0033,'WoolSeam',res=3,sides=1)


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

def desk_speaker(x, active):
    sharp_prism('straight speaker cabinet',cliprect(.082,.086,.005),
        [(.003,.96),(.009,1),(.137,1),(.143,.97)],'PcCase',(x,-.078))
    box('inset fabric speaker grille',(x,-.032,.087),(.061,.007,.084),'PcFabric',.004,segments=1)
    box('small speaker badge',(x,-.028,.034),(.022,.002,.006),'PcTrim',.001,segments=1)
    if active:
        box('recessed speaker volume rocker',(x,-.028,.022),(.028,.003,.006),'PcTrim',.001,segments=1)


def studio_corner():
    # An interface close to the right speaker, with two inputs and a monitor dial.
    # x is reversed for the seated player; visible cabling stays behind the gear.
    x,y=-.254,.147
    for s in (-1,1):
        for t in (-1,1):
            box('interface isolation foot',(x+s*.057,y+t*.032,.004),(.015,.016,.008),'PcCase',.001,segments=1)
    sharp_prism('wine anodized recording interface',cliprect(.155,.099,.006),
                [(.007,.97),(.013,1),(.043,1),(.048,.96)],'Maroon',(x,y))
    box('inset audio face',(x,.197,.028),(.144,.006,.034),'PcCase',.002,segments=1)
    for dx in (.015,.049):
        shell=lathe('input collar',(0,0,0),[(.0062,0),(.0095,0),(.0095,.003),(.0062,.003),(.0062,0)],'PcTrim',20)
        shell.location=(x+dx,.2005,.028);shell.rotation_euler.x=-pi/2
        socket=lathe('deep input well',(0,0,0),[(.0001,0),(.0063,0),(.0063,.001),(.0001,.001)],'Dark',20)
        socket.location=(x+dx,.2000,.028);socket.rotation_euler.x=-pi/2
        box('input channel tick',(x+dx,.2009,.040),(.009,.0015,.0018),'PcMark',0)
    dial=lathe('ridged monitor level knob',(0,0,0),[(.001,0),(.012,0),(.013,.003),(.013,.008),
        (.0118,.011),(.0001,.011)],'PcTrim',24)
    dial.location=(x-.049,.201,.028);dial.rotation_euler.x=-pi/2
    box('dial white position line',(x-.049,.2123,.034),(.003,.001,.005),'PcMark',0)
    for i,mat in enumerate(('Sage','Sage','Rust')):
        box('signal meter window',(x-.019,.201,.035-i*.006),(.008,.002,.003),mat,.0007,segments=1)
    box('interface label on top',(x+.042,.146,.0484),(.033,.010,.001),'PcMark',.0003,segments=1)
    for i in range(3):
        box('etched interface mark',(x+.031+i*.010,.146,.0492),(.006,.004,.00035),'PcTrim',0)
    sweep('right monitor audio cable',[(x-.044,.097,.025),(-.313,.064,.008),
          (-.315,-.013,.007),(-.292,-.114,.008),(-.331,-.151,.008),(-.346,-.120,.031)],
          .0026,'PcCase',res=4,sides=1)
    sweep('left monitor audio cable',[(x+.011,.097,.025),(-.202,.042,.008),
          (-.198,-.095,.008),(-.119,-.140,.006),(.094,-.158,.006),(.297,-.165,.008),
          (.346,-.120,.031)],.0026,'PcCase',res=4,sides=1)
    sweep('interface USB lead',[(x+.035,.097,.018),(-.193,.071,.008),
          (-.169,-.103,.006),(-.091,-.141,.007),(.169,-.185,.007)],.0021,'PcCase',res=4,sides=1)

    # A compact 4 x 4 pad surface. These are tinted rubber, not emissive LEDs.
    x,y=.241,.166
    outline=cliprect(.169,.117,.007)
    def slope(a,b,z,k): return (x+a*k,y+b*k,z-.060*b*k)
    shaped('beveled sampler chassis',outline,[(.007,.970),(.012,1),(.030,1),(.035,.973)],
           'PcCase',slope,False)
    box('inset pad deck',(x+.023,y,.033),(.111,.087,.003),'PcTrim',.002,segments=1).rotation_euler.x=-.060
    swatches=('PcFabric','Sage','WornRed','PcKeys')
    for row in range(4):
        for col in range(4):
            px=x-.016+col*.024
            py=y-.031+row*.020
            # One subdued strip of rose and olive pads makes the instrument read
            # from above without competing with the hero or the lamp.
            mat=swatches[(col//2+2*(row//2))%4]
            pad=box('pressure pad',(px,py,.043-.060*(py-y)),(.020,.016,.013),mat,.002,segments=1)
            pad.rotation_euler.x=-.060
    for row in range(4):
        py=y-.031+row*.019
        box('transport button',(x-.052,py,.038-.060*(py-y)),(.017,.011,.008),
            'WornRed' if row==3 else 'PcKeys',.0014,segments=1).rotation_euler.x=-.060
    box('small unlit tempo display',(x-.053,y+.042,.0325),(.035,.010,.004),'PcScreen',.001,segments=1)
    for a in (-1,1):
        for b in (-1,1):
            box('sampler anti-slip foot',(x+a*.062,y+b*.040,.005),(.015,.018,.010),'PcCase',.001,segments=1)
    sweep('sampler USB cable',[(x+.026,.108,.024),(x+.030,.082,.009),
          (x+.016,-.024,.007),(x+.018,-.133,.008),(.168,-.185,.007)],
          .0024,'PcCase',res=4,sides=1)


def work():
    # Modern 16:9 panel on a metal fork. The display is off, with only a tiny
    # standby marker. None of the animated story-television resources are used.
    for side in (-1,1):
        o=box('splayed metal stand foot',(side*.086,-.035,.010),(.206,.032,.019),'PcTrim',.003,rot=side*.51,segments=1)
        box('rubber foot pad',(side*.151,.010,.003),(.031,.024,.004),'PcCase',.001,segments=1)
    box('square riser',(0,-.071,.103),(.048,.051,.172),'PcTrim',.003,segments=1)
    box('flat hinge plate',(0,-.043,.239),(.115,.033,.108),'PcCase',.004,segments=1)
    box('faceted rear electronics bay',(0,-.030,.291),(.294,.042,.163),'PcCase',.008,segments=1)
    box('thin display chassis',(0,-.003,.329),(.542,.032,.315),'PcCase',.004,segments=1)
    box('flat anti-glare display',(0,.0145,.332),(.530,.004,.297),'PcScreen',.0015,segments=1)
    box('thin brushed lower bezel',(0,.016,.178),(.537,.006,.010),'PcTrim',.001,segments=1)
    box('warm standby indicator',(-.246,.0198,.178),(.006,.0016,.0023),'Bronze',.0006,segments=1)
    for i in range(13):
        box('back heat slot',(-.096+.016*i,-.053,.348),(.008,.002,.012),'PcTrim',.001,segments=1)
    sweep('display cable',[(.052,-.057,.234),(.058,-.118,.130),
          (.115,-.135,.013),(.169,-.187,.007)],.0028,'PcCase',res=4,sides=1)
    sweep('sleeved common harness',[(.168,-.183,.008),(.174,-.215,.008),
          (.217,-.265,.008),(.222,-.320,.008),(.247,-.360,.008)],
          .006,'PcCase',res=4,sides=2)
    for x,y in ((.172,-.204),(.221,-.296)):
        box('low cable management clip',(x,y,.006),(.027,.013,.012),'PcTrim',.001,segments=1)
    desk_speaker(-.346,True)
    desk_speaker(.346,False)
    studio_corner()
    # Matte steel mesh-front case. Quiet hardware, without RGB or a glass box.
    before_tower=set(bpy.data.objects)
    box('powder-coated tower shell',(.750,-.030,-.572),(.203,.430,.535),'PcCase',.005,segments=1)
    box('pressed removable side panel',(.853,-.032,-.572),(.004,.386,.470),'PcTrim',.003,segments=1)
    box('inset side accent',(.855,.121,-.573),(.0018,.005,.435),'PcCase',.001,segments=1)
    box('front intake backing',(.750,.190,-.584),(.171,.012,.444),'PcFabric',.003,segments=1)
    for i in range(26):
        box('metal intake slat',(.750,.199,-.788+i*.0158),(.167,.005,.006),'PcTrim',.0008,segments=1)
    for side in (-1,1):
        box('angular front rails',(.750+side*.092,.199,-.578),(.014,.028,.496),'PcCase',.003,segments=1)
        for y in (-.166,.126):
            box('tower vibration foot',(.750+side*.063,y,-.849),(.045,.054,.022),'PcCase',.004,segments=1)
    box('front I O ledge',(.750,.199,-.337),(.184,.027,.039),'PcCase',.003,segments=1)
    for i in range(2):
        box('flush USB socket',(.780+.022*i,.215,-.337),(.015,.003,.006),'PcFabric',.001,segments=1)
    box('square power key',(.692,.215,-.336),(.018,.006,.014),'PcTrim',.002,segments=1)
    box('small power indicator',(.712,.215,-.337),(.005,.003,.003),'Bronze',.0007,segments=1)
    # Beside the drawer cabinet, not intersecting its outer side.
    for obj in bpy.data.objects:
        if obj not in before_tower:
            obj.location.x+=.086

def keyboard():
    # A quiet, low-profile compact board with dark PBT caps and one wine escape key.
    sharp_prism('flat anodized keyboard chassis',cliprect(.403,.157,.005),
                [(.001,.98),(.005,1),(.018,1),(.022,.988)],'PcCase',(-.026,.317))
    box('keyboard inset plate',(-.026,.317,.022),(.390,.144,.003),'PcTrim',.002,segments=1)
    # +Y is the chair edge, -Y is the monitor. From the chair screen-right is -X.
    # Model actual key families instead of rotating the whole board (arrows must stay right).
    key_top=.0385
    def mark(label,x,y,w):
        data=bpy.data.curves.new('screenprint '+label,'FONT')
        data.body=label; data.align_x='CENTER'; data.align_y='CENTER'
        data.size=min(.0072,(w-.004)/max(1.,.62*len(label)))
        data.resolution_u=3
        glyph=bpy.data.objects.new('legend '+label,data)
        scene.collection.objects.link(glyph)
        glyph.location=(x,y-.0018,key_top+.00023)
        glyph.rotation_euler.z=pi
        bpy.ops.object.select_all(action='DESELECT')
        glyph.select_set(True);bpy.context.view_layer.objects.active=glyph
        bpy.ops.object.convert(target='MESH')
        take(glyph,'legend '+label,'PcMark');uv(glyph)

    def key(name,x,y,width,mat='PcKeys',label=None):
        box('key '+name,(x,y,.032),(width,.018,.013),mat,.0018,segments=1)
        if label:
            mark(label,x,y,width)

    unit=.02055
    def row(y, layout):
        edge=.172
        for name,slots in layout:
            width=unit*slots
            if name is not None:
                key(name,edge-width*.5,y,width-.0021,
                    mat='WornRed' if name=='ESC' else 'PcKeys',label=None if name=='SPACE' else name)
            edge-=width

    row(.249,[('ESC',1),(None,.38)]+[(f'F{i}',1) for i in range(1,5)]+
        [(None,.30)]+[(f'F{i}',1) for i in range(5,9)]+
        [(None,.30)]+[(f'F{i}',1) for i in range(9,13)])
    row(.273,[(c,1) for c in '`1234567890-=']+[('BKSP',2)])
    row(.297,[('TAB',1.5)]+[(c,1) for c in 'QWERTYUIOP[]']+[('\\',1.5)])
    row(.321,[('CAPS',1.75)]+[(c,1) for c in "ASDFGHJKL;'"]+[('ENTER',2.25)])
    row(.345,[('SHIFT',2.25)]+[(c,1) for c in 'ZXCVBNM,./']+[('SHIFT',2.75)])
    row(.370,[('CTRL',1.25),('WIN',1.25),('ALT',1.25),('SPACE',6.25),('ALT',1.25),
        ('FN',1.25),('MENU',1.25),('CTRL',1.25)])

    # Proper inverted-T arrow cluster. A triangle printed on each cap points
    # to the matching direction as seen from the seated side.
    for name,x,y,dx,dy in (('UP',-.182,.346,0,-1),('LEFT',-.160,.370,1,0),
                            ('DOWN',-.182,.370,0,1),('RIGHT',-.204,.370,-1,0)):
        key(name,x,y,.019,mat='PcTrim')
        v=(dx*.0033,dy*.0033)
        p=(-dy*.0027,dx*.0027)
        z=key_top+.00023
        marks=[(x+v[0],y+v[1],z),(x-v[0]+p[0],y-v[1]+p[1],z),(x-v[0]-p[0],y-v[1]-p[1],z)]
        mesh('arrow '+name,marks,[(0,1,2)],'PcMark',False)
    for name,x,y in (('DEL',-.182,.273),('PGUP',-.204,.297),('PGDN',-.204,.321)):
        key(name,x,y,.019,mat='PcTrim',label=name)
    sweep('keyboard lead gathered behind the screen',[(.076,.238,.012),(.087,.205,.007),
          (.109,.143,.006),(.123,.091,.005),(.197,.006,.007),(.195,-.113,.006),
          (.169,-.186,.007)],.0023,'PcCase',res=4,sides=1)
    sharp_prism('thin square mouse mat',cliprect(.152,.163,.006),
                [(.001,1),(.005,1),(.007,.980)],'PcFabric',(-.400,.287))
    # Faceted ergonomic shape with two separate button surfaces, not a ball.
    outline=[(-.033,-.048),(.022,-.050),(.033,-.025),(.032,.025),(.020,.050),
             (-.020,.052),(-.032,.031),(-.035,-.005)]
    sharp_prism('sculpted mouse sidewall',outline,[(.007,.87),(.011,1),(.022,1)],'PcTrim',(-.397,.294))
    shaped('sloped mouse top',outline,[(.018,1),(.027,.98),(.036,.83),(.041,.61)],'PcCase',
           lambda a,b,z,k:(-.397+a*k,.294+b*k,z+.006*b/.052),False)
    for side in (-1,1):
        shaped('split mouse button',cliprect(.025,.034,.004),[(.027,1),(.031,.99)],'PcKeys',
            lambda a,b,z,k:(-.397+side*.015+a*k,.266+b*k,z+.10*b),False)
    rod('rubber scroll wheel',(-.404,.281,.035),(-.390,.281,.035),.006,'PcTrim')
    sweep('mouse lead around the right speaker',[(-.397,.243,.023),(-.396,.214,.008),
          (-.409,.119,.005),(-.410,-.013,.006),(-.407,-.148,.005),
          (-.292,-.176,.007),(-.108,-.188,.005),(.169,-.185,.007)],
          .0023,'PcCase',res=4,sides=1)



def dresser_detail():
    # Slim rectangular alarm on the same authored clock anchor.
    sharp_prism('matte angular clock case',cliprect(.234,.150,.010),
                [(.004,.965),(.011,1),(.087,1),(.094,.954)],'PcCase')
    for s in (-1,1):
        for t in (-1,1):
            box('non-slip clock foot',(s*.082,t*.052,.003),(.023,.026,.006),'Dark',.001,segments=1)
    box('recessed clock lens',(-.028,.075,.052),(.146,.008,.047),'PcScreen',.004,segments=1)
    box('speaker grille inset',(.079,.075,.052),(.044,.007,.047),'Dark',.003,segments=1)
    for i in range(7):
        box('engraved radio slot',(.079,.079,.036+i*.0054),(.032,.002,.0016),'PcTrim',0)
    # Segment positions relative to each digit: upper/lower verticals and
    # three horizontals. Drawn with mesh strips so the clock does not need UI.
    segments={'a':(0,.0137,.010,.0019),'g':(0,0,.010,.0019),'d':(0,-.0137,.010,.0019),
              'f':(-.006,.0074,.0019,.010),'b':(.006,.0074,.0019,.010),
              'e':(-.006,-.0074,.0019,.010),'c':(.006,-.0074,.0019,.010)}
    glyphs={'2':'abged','4':'fgbc','7':'abc'}
    for x,digit in zip((.008,-.014,-.052,-.074),'2247'):
        for code in glyphs[digit]:
            ox,oz,w,h=segments[code]
            box('red seven-segment digit '+digit+' '+code,(x-ox,.0792,.052+oz),(w,.0012,h),'ClockDigits',.00035,segments=1)
    for z in (.047,.056):
        box('clock colon',(-.033,.0792,z),(.0024,.0012,.0024),'ClockDigits',.00035,segments=1)
    box('snooze rocker',(-.009,.008,.095),(.086,.033,.006),'PcTrim',.0014,segments=1)
    for i in range(3):
        box('clock top setting key',(-.057+i*.029,-.035,.095),(.017,.012,.005),'PcKeys',.0012,segments=1)
    sweep('clock lead tucked behind the bedside',[(.070,-.075,.027),(.084,-.093,.011),
          (.079,-.123,.006),(.126,-.142,.006)],.0024,'PcCase',res=5,sides=1)


def books():
    book('cloth bound songbook',0,0,0,.221,.162,.042,-.13,'Blue')
    book('former school atlas',.007,-.009,.042,.191,.144,.034,.17,'Rust')
    book('dog-eared personal notes',-.031,.021,.076,.155,.112,.021,-.08,'Walnut')
def stationery():
    before=set(bpy.data.objects)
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
    # A5 rather than a full folio; keep the keyboard and mouse clear.
    for prop in set(bpy.data.objects)-before:
        prop.location *= .76
        prop.scale *= .76

def desk_archive():
    # A mix CD with a real center hole, sitting in an open, hinged jewel case.
    # Kept smaller than a notebook so it can sit at the edge of the work zone.
    w,d=.133,.139
    shell=cliprect(w,d,.004)
    sharp_prism('graphite jewel-case shell',shell,[(.001,.97),(.004,1),(.010,1),(.013,.98)],'Dark')
    box('spine hinge',(0,-.066,.014),(.126,.009,.012),'PcTrim',.0014,segments=1)
    for x in (-.052,.052):
        box('lid hinge knuckle',(x,-.065,.017),(.016,.006,.010),'PcCase',.0015,segments=1)
    for x in (-.059,.059):
        box('recessed tray lip',(x,.004,.014),(.006,.111,.007),'PcCase',.001,segments=1)
    # Hinged lid propped at 105 degrees from the closed position.
    tilt=105*pi/180
    def lid(x,y,z):
        o=box('lid molding',(x,-.065+y*cos(tilt)-z*sin(tilt),.017+y*sin(tilt)+z*cos(tilt)),
              (.007,.122,.004) if abs(x)>.01 else (.125,.007,.004),'PcTrim',.001,segments=1)
        o.rotation_euler.x=tilt
    for x in (-.062,.062): lid(x,.060,0)
    lid(0,.121,0)
    lid(0,.009,0)
    # A paper insert inside the lid with a loose red stripe, not branded art.
    for y,h,material,z in ((.054,.083,'Paper',-.0011),(.080,.011,'WornRed',-.0024),(.057,.003,'Dark',-.0024),(.047,.003,'Dark',-.0024)):
        o=box('home-burned CD liner',(0,-.065+y*cos(tilt)-z*sin(tilt),.017+y*sin(tilt)+z*cos(tilt)),
              (.100 if material=='Paper' else .073,h,.0015 if material=='Paper' else .0007),material,.0004,segments=1)
        o.rotation_euler.x=tilt
    lathe('polycarbonate disc with center opening',(0,.006,.013),
          [(.008,0),(.059,0),(.059,.002),(.008,.002),(.008,0)],'Steel',64)
    lathe('matte writable disc label',(0,.006,.0152),
          [(.017,0),(.053,0),(.053,.0005),(.017,.0005)],'Ivory',64)
    # Thin marker lines on the printable label are geometry.
    for i,ln in enumerate((.036,.025,.018)):
        box('marker on CD',(-.006,.032+i*.003,.0159),(ln,.0012,.00035),'Dark',0,rot=-.13)
    for j in range(6):
        a=2*pi*j/6
        box('flexible hub finger',(.009*cos(a),.006+.009*sin(a),.016),(.006,.0035,.005),'PcCase',.0006,a,1)

def radiator():
    # Ten double-column cast sections, with daylight between the columns.
    # The valve and pipe ends stay inside the existing radiator envelope.
    for i in range(10):
        x=(i-4.5)*.084
        for y,material in ((-.058,'Cream'),(.059,'Ivory')):
            v=[]; f=[]; sides=12
            rings=[(.108,.025,.035),(.138,.035,.050),(.178,.033,.055),
                   (.232,.027,.039),(.306,.025,.034),(.396,.025,.034),
                   (.475,.028,.041),(.523,.034,.054),(.563,.035,.050),(.608,.025,.032)]
            for z,rx,ry in rings:
                for j in range(sides):
                    a=2*pi*j/sides
                    v.append((x+rx*cos(a),y+ry*sin(a),z))
            f.append(tuple(reversed(range(sides))))
            for k in range(len(rings)-1):
                for j in range(sides):
                    a=k*sides+j; b=k*sides+(j+1)%sides
                    f.append((a,b,b+sides,a+sides))
            f.append(tuple(range(len(v)-sides,len(v))))
            mesh('cast section %02d'%i,v,f,material)
        for z in (.148,.564):
            rod('section waterway',(x,-.058,z),(x,.059,z),.039,'Cream')
    for z in (.146,.561):
        rod('cast manifold',(-.438,-.058,z),(.439,-.058,z),.028,'Cream')
        rod('right union',(.400,-.058,z),(.445,-.058,z),.034,'Steel')
        rod('left union',(-.446,-.058,z),(-.401,-.058,z),.034,'Steel')
    for x in (-.248,.248):
        sweep('wall bracket',[(x,-.134,.233),(x,-.101,.233),(x,-.077,.205),(x,-.019,.202)],.012,'Steel')
        box('wall fixing plate',(x,-.133,.239),(.074,.012,.071),'Cream',.003,segments=1)
    sweep('painted return',[(.432,-.058,.146),(.473,-.058,.146),(.502,-.058,.118),(.502,-.058,.018)],.014,'Cream')
    sweep('painted supply',[(-.433,-.058,.561),(-.484,-.058,.561),(-.497,-.058,.581),(-.497,-.058,.600)],.014,'Cream')
    lathe('valve body',(-.496,-.058,.562),[(.023,0),(.026,.013),(.023,.026),(.017,.041),(.017,.056)],'Bronze',8)
    rod('valve spindle',(-.496,-.058,.600),(-.496,-.058,.639),.009,'Steel')
    # Cast handwheel, not a solid round button.
    coords=[(-.496+.023*cos(2*pi*j/20),-.058+.023*sin(2*pi*j/20),.638) for j in range(20)]
    for j in range(20):
        rod('handwheel rim',coords[j],coords[(j+1)%20],.0045,'Bronze')
    for j in (0,5,10,15):
        rod('handwheel spoke',(-.496,-.058,.638),coords[j],.004,'Bronze')
    lathe('small spindle boss',(-.496,-.058,.634),[(0,0),(.008,0),(.008,.010),(0,.010)],'Steel',12)
def curtains():
    # Keep the original anchor and the hem near the sill. Pull the curtains
    # towards opposite jambs, leaving the central courtyard view unbroken.
    rod('stained straight curtain pole',(-.767,-.006,.021),(.767,-.006,.021),.012,'Walnut')
    for s in (-1,1):
        rod('short brass finial neck',(s*.758,-.006,.021),(s*.783,-.006,.021),.013,'Bronze')
        rod('carved end cap',(s*.778,-.006,.021),(s*.807,-.006,.021),.020,'Walnut')
        box('wall angled rod bracket',(s*.688,-.054,-.008),(.050,.065,.022),'Bronze',.004,segments=1)
    def panel(side):
        rows,cols=32,30; verts=[]; faces=[]; uvs=[]
        def drape(u,t):
            waist=math.exp(-((t-.53)/.155)**2)
            inside=.438+.113*waist+.026*t
            outside=.753-.031*t+.007*sin(pi*t)
            x=inside+(outside-inside)*u
            z=-1.174*t-.009*sin(pi*u)*t**3+.013*cos(4*pi*u+side*.37)*t**2
            y=.019+(.036-.013*waist)*cos((u*5.2+.22*sin(t*pi))*2*pi)
            y+=.043*(1-waist)*sin(t*pi)+.007*sin(u*9*pi+side*t*1.6)
            return (side*x,y,z)
        for j in range(rows):
            t=j/(rows-1)
            for i in range(cols):
                u=i/(cols-1)
                verts.append(drape(u,t))
                uvs.append((u,1-t))
        for j in range(rows-1):
            for i in range(cols-1):
                k=j*cols+i
                face=(k,k+1,k+cols+1,k+cols)
                faces.append(face if side>0 else tuple(reversed(face)))
        cloth=mesh('lined cotton drawn to jamb',verts,faces,'Curtain')
        for loop in cloth.data.loops:
            cloth.data.uv_layers.active.data[loop.index].uv=uvs[loop.vertex_index]
        bpy.context.view_layer.objects.active=cloth
        mod=cloth.modifiers.new('Thin folded cloth lining','SOLIDIFY');mod.thickness=.003
        bpy.ops.object.modifier_apply(modifier=mod.name)
        for u in (0,1):
            sweep('stitched curtain selvage',[drape(u,t/16) for t in range(17)],.0019,'ShadeBinding',res=3,sides=1)
        sweep('double-turned curtain hem',[drape(i/19,1) for i in range(20)],.003,'ShadeBinding',res=3,sides=1)
        for i in range(6):
            x=side*lerp_cloth(.454,.744,i/5)
            sweep('split brass curtain ring',[(x,-.013,.003),(x,.016,.018),(x,-.005,.041),
                        (x,-.027,.023),(x,-.015,.007)],.0025,'Bronze',res=4,sides=1)
        t=.53+side*.019
        gathers=[drape(i/15,t) for i in range(16)]
        front=max(v[1] for v in gathers)+.004
        tie=[(x,front-.023*abs(2*i/15-1)**6,z) for i,(x,y,z) in enumerate(gathers)]
        sweep('woven curtain tie',tie,.005,'WoolSeam',res=4,sides=1)
        x,y,z=tie[7]
        sweep('tie and tassel cord',[(x,y+.008,z),(x+side*.018,y+.021,z-.038),
               (x+side*.019,y+.025,z-.092)],.004,'ShadeBinding',res=4,sides=1)
        lathe('weighted thread tassel',(x+side*.019,y+.025,z-.125),
              [(.009,0),(.011,.013),(.007,.028),(.004,.035)],'ShadeBinding',16)
    def lerp_cloth(a,b,t): return a+(b-a)*t
    panel(-1)
    panel(1)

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
    # Keep the opening and the Glass material slot used by BedroomWindowView.
    # Three shallow steps give the window its seal, painted sash and wood depth.
    for sign in (-1,1):
        x=sign*.596
        box('painted outer pine jamb',(x,.013,0),(.092,.116,1.187),'Cream',.007,segments=2)
        box('recessed seal behind outer jamb',(sign*.554,-.019,0),(.016,.038,1.095),'Sage',.002,segments=1)
        box('worn inner jamb bead',(sign*.563,.064,.002),(.024,.024,1.135),'Ivory',.004,segments=1)
    for z in (-.566,.568):
        box('joined outer casement crossbar',(0,.010,z),(1.185,.113,.094),'Cream',.006,segments=2)
        inner=z-(.033 if z>0 else -.033)
        box('pressed inner rail bead',(0,.060,inner),(1.115,.027,.023),'Ivory',.003,segments=1)
    # Front sill edge shaped in plan with short corner cuts and an underside drip.
    sharp_prism('cut corner worn-paint sill',cliprect(1.326,.234,.016),
                [(-.677,.973),(-.669,1),(-.624,1),(-.615,.981)],'Ivory',(0,.063))
    box('shadow groove under sill lip',(0,.153,-.665),(1.266,.019,.013),'Sage',.002,segments=1)
    box('tall joined center mullion',(0,.020,0),(.074,.109,1.119),'Cream',.005,segments=2)
    box('narrow meeting edge',(0,.081,.005),(.037,.013,1.109),'Ivory',.003,segments=1)
    for side in (-1,1):
        x=side*.303
        box('tinted fallback pane',(x,-.018,.006),(.548,.014,1.046),'Glass',.005)
        for j in (-1,1):
            box('rebated pine sash stile',(x+j*.249,.036,.006),(.029,.032,1.050),'Cream',.003,segments=1)
            box('slim glazing bead',(x+j*.238,.052,.006),(.009,.010,1.009),'Ivory',.0016,segments=1)
        for j in (-1,1):
            box('lower and upper sash rail',(x,.033,.006+j*.515),(.516,.036,.027),'Cream',.003,segments=1)
        for z in (-.376,.388):
            box('rectangular hinge leaf',(side*.558,.078,z),(.028,.009,.067),'Bronze',.0023,segments=1)
            rod('hinge knuckle',(side*.572,.084,z-.025),(side*.572,.084,z+.025),.006,'Steel')
    box('rectangular casement backplate',(.073,.080,.019),(.028,.016,.085),'Bronze',.003,segments=1)
    sweep('single stepped metal lever',[(.073,.089,.027),(.073,.109,.024),
          (.084,.120,.014),(.079,.120,-.039)],.0064,'Bronze',res=5,sides=1)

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
       'DeskArchive':desk_archive,'Radiator':radiator,'WindowCasement':window_frame,'CurtainPair':curtains,'WovenRunner':runner,'MirrorFrame':mirror}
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
        if name in {'Workstation','KeyboardAndMouse','NightCabinet','ClockRadio','VeneerWardrobe','PlywoodChair','WindowCasement','CurtainPair','Radiator','DeskArchive','Stationery'}:
            # Remove coincident cap vertices before the merged FBX is triangulated.
            weld=bmesh.new()
            weld.from_mesh(o.data)
            bmesh.ops.dissolve_degenerate(weld,dist=2e-7,edges=list(weld.edges))
            empty=[f for f in weld.faces if f.calc_area()<1e-12]
            if empty:
                bmesh.ops.delete(weld,geom=empty,context='FACES_ONLY')
            weld.to_mesh(o.data)
            weld.free()
    groups[name]=created
source_file=('AdamBedroomSet.blend' if not model_names else
             'AdamBedroomBedside.blend' if model_names <= {'NightCabinet','ClockRadio'} else
             'AdamBedroomWardrobe.blend' if model_names == {'VeneerWardrobe'} else
             'AdamBedroomChair.blend' if model_names == {'PlywoodChair'} else
             'AdamBedroomWindow.blend' if model_names <= {'WindowCasement','CurtainPair'} else
             'AdamBedroomRadiator.blend' if model_names == {'Radiator'} else
             'AdamBedroomDeskProps.blend' if model_names <= {'DeskArchive','Stationery'} else
             'AdamBedroomDesk.blend')
if not model_names:
    bpy.ops.file.pack_all()
else:
    # Use the textures already tracked by Unity instead of duplicating them.
    for image in bpy.data.images:
        if image.source=='FILE' and image.filepath:
            image.filepath=bpy.path.relpath(str(Path(image.filepath).resolve()),start=str(src.resolve()))
bpy.ops.wm.save_as_mainfile(filepath=str(src/source_file),compress=True,relative_remap=False)
for name,items in groups.items():
    # Keep the supplied models installed by ImportOwnerProps.py, even when
    # rebuilding the full original authored furniture set.
    if name in {'DeskLamp','VeneerWardrobe','Radiator'} and (out/'OwnerMaterials'/('Owner'+name+'.mat')).is_file():
        print('Keeping the supplied model:',name)
        continue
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
