"""Curve-following hair cards for the four portraits. All control points are in mm.
Each style has a solid undercut, a combed layer and an outer silhouette layer.
UVs follow the direction of growth from scalp to tip, including on the braids.
"""
import bpy
import math
import random
from math import sin, cos, pi, tau
from mathutils import Vector, Matrix
from pathlib import Path

def atlas(path):
    import numpy as np
    # Four combs, from a dense inner layer to loose crossing strands.
    rng=np.random.default_rng(74661)
    n=256
    y,x=np.indices((768,n),dtype='float32')
    y/=767
    x/=255
    combs=[]
    for comb,count in enumerate((0,470,235,109)):
        strand=np.zeros_like(y)
        highlights=np.zeros_like(y)
        weight=np.zeros_like(y)
        for i in range(count):
            u=rng.normal(.5,.183)
            if u<.029 or u>.971:continue
            length=np.clip(rng.normal(1.02-abs(u-.5)*.49,.103),.48,.997)
            phase=rng.uniform(-pi,pi)
            curve=(u+.026*sin(26*u)*y+.014*np.sin(7*y+phase)+.013*np.sin(4*y+u*tau))
            width=rng.uniform(.0037,.0088)*np.clip((length-y)*4+.18,0,1)
            ink=np.clip(1.44-np.abs(x-curve)/(width+.0001),0,1)*np.clip((length-y)*52,0,1)
            strand=np.maximum(strand,ink)
            highlights+=ink*rng.uniform(.51,1.52)
            weight+=ink
        u=x+.008*np.sin(9*y+5*x)+.022*np.sin(5*y+12*x)
        grain=.10*np.cos(tau*53*u)+.091*np.sin(tau*23*u)+.042*np.cos(tau*97*u)
        # A soft highlight breaks up across adjacent locks.
        glow=np.exp(-((y-.53-.063*np.sin(x*tau))/.156)**2)
        color=.64+.16*glow+grain+.087*np.sin(33*u+3*y)+.16*(highlights/np.maximum(weight,.0001)-.84)
        if comb==0:
            strand=np.ones_like(y)
            color=.57+grain+.073*np.sin(35*u)
        else:
            strand*=np.clip((.995-y)*88,0,1)*np.clip(y*50,0,1)
            strand*=np.clip((.496-abs(x-.5))*70,0,1)
        tile=np.ones((len(y),n,4),dtype='float32')
        tile[:,:,:3]=color[:,:,None]*np.array([1.,.945,.905])
        tile[:,:,3]=strand
        combs.append(np.clip(tile,0,1))
    img=bpy.data.images.new("Combed fibre",width=n*4,height=len(y),alpha=True)
    img.file_format="PNG"
    img.filepath_raw=str(path)
    img.pixels.foreach_set(np.concatenate(combs,1).ravel())
    img.save()
    bpy.data.images.remove(img)

def spline(points,t):
    v=t*(len(points)-1)
    i=min(len(points)-2,int(v))
    a,b,c,d=points[max(0,i-1)],points[i],points[i+1],points[min(i+2,len(points)-1)]
    f=v-i
    return .5*(2*b+(-a+c)*f+(2*a-5*b+4*c-d)*f*f+(-a+3*b-3*c+d)*f**3)

def dress(rig,style,output):
    adult=style in ("Adam","Sonya")
    boy=style=="Schoolboy"
    girl=style=="BigSister"
    adam=style=="Adam"
    sonya=style=="Sonya"
    rng=random.Random(dict(Adam=714,Sonya=316,Schoolboy=739,BigSister=213)[style])
    rnd=rng.uniform
    origin=Vector((.014,-.006,1.647)) if adam else Vector((0,-.041,(rig.matrix_world@rig.data.bones['LeftEye'].head_local).z))
    texture=output/'CombedHair.png'
    if not texture.is_file():atlas(texture)
    image=bpy.data.images.load(str(texture),check_existing=True)
    parts={}
    def surface(name,verts,uv,polys):
        vs,uvs,fs=parts.setdefault(name,([],[],[]))
        offset=len(vs)
        vs.extend(verts)
        uvs.extend(uv)
        fs.extend([tuple(k+offset for k in f) for f in polys])
    def point(a,t,r=0):
        width=82 if adult else (80 if boy else 78)
        depth=109 if adam else 101
        z=134 if adam else (116 if adult else 110)
        return Vector(((width+r)*sin(a)*sin(t),-(depth+r)*cos(a)*sin(t),10+(z+r)*cos(t)))
    def edge(a):
        f=cos(a)
        return 1.75-.69*f-.085*cos(3*a)+.035*sin(6*a)-(.15 if boy or adam else 0)*math.exp(-((abs(a)-1.48)/.54)**2)
    def frame(p,along):
        normal=Vector((p.x*1.35,p.y,.69*(p.z-14)))
        if normal.length<1:normal=Vector((0,-1,0))
        normal.normalize()
        cross=along.cross(normal)
        if cross.length<.05:cross=along.cross(Vector((1,0,0)))
        return cross.normalized()
    def grid(n,m):
        return [(j*m+i,(j+1)*m+i,(j+1)*m+i+1,j*m+i+1) for j in range(n-1) for i in range(m-1)]
    def card(path,widths,layer=1,tone="Drift",steps=11,bow=.13,guide=None):
        path=[Vector(p) for p in path]
        pts=[spline(path,y/steps) for y in range(steps+1)]
        vs=[];uv=[]
        n=5
        flip=rnd(-1,1)>0
        old=None
        for j,p in enumerate(pts):
            along=(pts[min(j+1,steps)]-pts[max(j-1,0)]).normalized()
            right=frame(p,along) if guide is None else along.cross(Vector(guide)).normalized()
            if old is not None:
                carried=old-along*old.dot(along)
                if carried.dot(right)<0:right=-right
                right=carried.lerp(right,.49).normalized()
            old=right
            normal=right.cross(along).normalized()
            h=j/steps
            w=max(.7,spline(widths,h))
            for k in range(n):
                u=k/(n-1)
                x=2*u-1
                vs.append(p+right*(x*w)-normal*(x*x*bow*w))
                uv.append(((layer+.013+.974*(1-u if flip else u))/4,.004+.992*h))
        surface("Groom "+tone,vs,uv,[tuple(reversed(f)) for f in grid(steps+1,n)])
    # Scalp cap. Keep it well inside the overlapping combs.
    vs=[];uv=[]
    for j in range(18):
        for i in range(65):
            a=pi*(i/32-1)
            t=.005+(edge(a)+(.18*max(0,cos(a))**4 if boy or adam else 0))*j/17
            vs.append(point(a,t,-2.8))
            uv.append((.007+.23*((i%16)/16),.1+.63*j/17))
    surface("Groom Roots",vs,uv,grid(18,65))
    # Grow the crown and nape in radial courses with a slight whorl.
    for layer,count in enumerate((40,29)):
        for i in range(count):
            a=tau*(i+rnd(-.32,.32))/count-pi
            f=cos(a)
            if f>.59:continue
            e=edge(a)
            if adam or boy:
                e+=rnd(.05,.35) if adam else rnd(.01,.19)
            else:e+=.29
            t0=.05+layer*.09
            path=[]
            for j in range(6):
                h=j/5
                t=t0+(e-t0)*h
                angle=a+(.28*(1-h)+(.12 if adam else .03)*sin(h*pi*2+i))
                r=(.4 if layer==0 else 4)+sin(pi*h)*(4+layer*4)
                p=point(angle,t,r)
                p.x+=(1-h)**2*(16 if sonya or girl else -14)
                p.y+=7*(1-h)**2
                if adam or boy:
                    if j>=4 and f<.32:
                        p.z-=((j-3)/2)**2*rnd(3,27 if adam else 8)
                        p.y+=(j-3)*2
                        if adam:p.x+=math.copysign(rnd(2,11),p.x)
                    if adam and abs(p.z)<48 and abs(p.y)<52:p.x*=.93
                elif sonya:
                    # Inward curl of the graduated bob.
                    if j>=4:
                        r2=(j-3)*.5
                        p.x=sin(a)*(92-12*r2**2)
                        p.y=-cos(a)*95+5-10*r2**2
                        p.z=22-(116+5*sin(i*1.8)+14*f)*r2
                elif girl and j>=4:
                    t2=(j-3)*.5
                    p=p.lerp(Vector((math.copysign(69,sin(a)),42,-39)),.69*t2)
                path.append(p)
            widths=[10,20,23,22,17,7] if not layer else [5,14,18,14,11,3]
            card(path,widths,layer+1,"Shade" if i%3==0 else "Drift",13)
    # From the part down to individual eye-length fringes.
    if adam or boy:
        for i in range(27):
            u=(i/26-.5)*2
            s=1 if u>-.32 else -1
            q=rnd(-1,1)
            part=-19 if adam else -40
            x=84*u
            depth=111 if adam else 101
            low=(46+12*sin(i*1.53)+6*q-28*abs(u)**3) if adam else (52+8*cos(4*u)+5*q-26*abs(u)**3)
            if adam and i in (0,10,11,13,22,25):low-=14
            if boy and i in (11,14,24):low-=11
            lift=14 if adam else 0
            path=[(part+.24*x,15,122+q*3+lift),
                  (.46*x+part*.73,-32,127-16*u*u+q*4+lift),
                  (x*.73+part*.45,-81+15*u*u,109-18*u*u+q*4+lift*.6),
                  (x-4*s,-depth+31*u*u,80+q*5),
                  (x+10*s,-depth-3+43*u*u,low+12),
                  (x+17*s+q*5,-depth+40*u*u,low)]
            # A broad wave parts over the brow. Narrow locks escape it in opposite directions.
            if boy:
                asym=10-16*u+5*cos(4*u)
                path=[(a+dx,b*.977,c*.92+dz) for (a,b,c),dx,dz in zip(path,
                      [0,-5,-9,-11,-6,2],[0,2,4,asym*.43,asym*.78,asym])]
            else:
                sweep=12*sin(4*u-.5)+5*q
                asym=9*sin(6*u+.3)-4*u
                path=[(a+dx,b+dy,c+dz) for (a,b,c),dx,dy,dz in zip(path,
                      [0,6,-3,sweep-6,sweep,sweep*.46-7],[0,0,-6,-5,0,3],
                      [0,0,5,asym*.34,asym*.86,asym])]
            card(path,[8,17,17,14,9,2],1 if i%3 else 2,"Drift" if i%4 else "Sun",15)
            if i%2==0:
                loose=[(a,b-4,c+2) for a,b,c in path]
                a,b,c=path[-1]
                loose[-1]=(a+6*s,b-3,c-7)
                card(loose,[3,7,9,10,6,2],3,"Sun" if i%4 else "Drift",14)
        # One offset, curved forelock. A few finer locks cross it from the side.
        for i in range(6 if adam else 4):
            t=i/6
            x=19*t
            last=21+28*t if adam else 44+23*t
            path=[(-35+x,-12,136),(-36+2*x,-67,130),(-16+x,-106,96),
                  (-3+x,-120,65),(11+x,-119,last+10),(10+2*x,-112,last)]
            if boy:path=[(x,y*.931,z*.923) for x,y,z in path]
            card(path,[6,10,8,7,5,1.3],2 if i%4==0 else 3,"Drift" if i%3 else "Sun",15)
        # Pieces in front of the ear are swept back under the padded cups.
        for side in (-1,1):
            for i in range(8):
                r=i/7
                d=rnd(-3,4)
                card([(side*24,9,124),(side*62,-42+54*r,96),(side*81,-55+53*r,62+d),
                      (side*83,-46+44*r,31),(side*79,-35+26*r,-16+d+29*r)],
                     [8,17,17,14,3],2,"Shade" if i%3 else "Sun")
        if adam:
            for i in range(34):
                a=tau*i/34
                card([point(a,.24,1),point(a-.25,.57,9),point(a,.85,16),point(a+.25,1.21,rnd(16,26))],
                    [6,14,13,2],3,"Drift" if i%3 else "Sun",12)
    else:
        # Side part. Cover one temple, tuck the other behind the ear.
        for side in (-1,1):
            for i in range(24 if side==-1 else 14):
                r=i/(23 if side==-1 else 13)
                q=rnd(-1,1)
                part=32 if girl else 38
                a=part+(2 if side>0 else -2)
                if side<0:
                    path=[(a,21-94*r,121-25*r*r), (3-24*r,-50-45*r,117-37*r+3*q),
                          (-44-11*r,-81-20*r,90-45*r+4*q),
                          (-81,-61-20*r,50-38*r),(-92,-27-34*r,8-31*r+6*q),
                          (-84,-15-28*r,(-28 if girl else -88)-13*r+q*7)]
                    if girl:
                        path[2]=(-39-14*r,-82-11*r,88-28*r+4*q)
                        path[3]=(-77,-51-17*r,47-21*r)
                        path[4]=(-82,-18-13*r,19-10*r)
                        path[-1]=(-78,19,-37+q*6)
                else:
                    path=[(a,21-88*r,119-27*r*r),(56+9*r,-13-58*r,109-28*r+4*q),
                          (79,-22-28*r,73-20*r),(86,-9-16*r,42-16*r+q*4),
                          (83,13,16+q*4),(73,40,-43+q*5)]
                card(path,[8,17,18,16,12,4],1 if i%4 else 2,"Drift" if i%4 else "Sun",15)
                if i%3==0:
                    card([(a+side*2,b-2,c+2) for a,b,c in path],[6,9,10,9,7,3],3,"Sun",13)
        for i in range(15):
            r=i/14
            card([(35,-52+59*r,121),(24-20*r,-91+37*r,99+13*r),
                  (-29-18*r,-106+24*r,(61 if girl else 41)+35*r),
                  (-63-15*r,-89+31*r,(40 if girl else 1)+39*r),
                  (-78-11*r,-51+27*r,(9 if girl else -62)+15*r)],
                 [5,13,14,14,3],2 if i%2 else 3,"Drift" if i%3 else "Sun",15)
    if adam or boy:
        # The part has a few escaping wavy locks with staggered lengths.
        for i in range(17):
            t=i/16
            u=rnd(-1,1)
            side=-1 if i<8 else 1
            x=84*(2*t-1)
            low=23+11*u-23*abs(t*2-1)**2
            path=[(-14+.2*x,-35,148-10*abs(u)),(x*.49-19,-92+24*abs(u),123+5*u),
                  (x*.9-13*side,-117+26*(x/84)**2,89+9*u),
                  (x+7*side,-123+38*(x/84)**2,49+6*u),
                  (x+13*side,-118+35*(x/84)**2,low)]
            if boy:
                path=[(a,b*.90,z*.82+12) for a,b,z in path]
            card(path,[4,7,9,7,1.3],3,"Drift" if i%2 else "Sun",15)
        if adam:
            for i in range(33):
                a=tau*i/33+.12
                side=1 if sin(a)>0 else -1
                path=[point(a,.27,0),point(a-.2*side,.51,14),
                      point(a+.1,.87,17),point(a+side*.27,rnd(.888,1.38),rnd(20,33))]
                card(path,[3,10,10,1.2],3,"Sun" if i%3 else "Drift",12)
    if sonya:
        for i in range(12):
            t=i/11
            card([(32,-27,126),(13,-86,99),(-44-4*t,-108,52+23*t),
                  (-77-8*t,-78,9+22*t),(-87-6*t,-57,-36+18*t),
                  (-74-13*t,-43,-96+12*t)],[4,9,9,9,8,3],3,"Sun" if i%4 else "Drift",14)
    # Fine, tapered strands from the temples and across the part. Use the dense
    # comb here as the entire width falls below a pixel in the wide shots.
    if boy or adam:
        for i in range(32):
            u=(i+rnd(-.3,.3))/16-1
            r=abs(u)
            x=79*u
            wave=12*sin(5*u+.1)
            end=(32+12*sin(6*u+.1)+8*cos(i*2.7)-23*r**3) if adam else (46-14*u-26*r**3+9*sin(i*1.83))
            y0=-126 if adam else -112
            path=[(x*.58-13,-67,115-13*r),(x-13,-105+22*r*r,97-13*r),
                  (x+wave-11,y0+34*r*r,68-14*r),
                  (x+wave,y0+37*r*r,end+11),(x+wave*.5-5,y0+5+34*r*r,end)]
            if boy:path=[(a+d,b,c) for (a,b,c),d in zip(path,[-15,-16,-11,0,8])]
            k=rnd(.47,1.3)
            card(path,[3,3*k,1.8*k,k,.26],1,"Drift" if i%4 else "Sun",15)
        if adam:
            # Lift a few wavy locks out of the round silhouette at the crown.
            for side in (-1,1):
                for i in range(13):
                    t=i/12
                    x=side*rnd(69,89)
                    y=-72+t*129
                    z=rnd(45,99)
                    path=[(side*7,y*.45,134),(side*43,y*.68,133-18*t),
                          (x*.92,y,118-12*t),(x+side*3,y+5,z+14),(x+side*12,y+13,z+6)]
                    card(path,[6,13,10,5,1.1],2 if i%3 else 3,"Drift" if i%3 else "Sun",14)
    else:
        for i in range(12):
            q=rnd(-6,7)
            h=23 if girl else 0
            card([(36,-62,114),(19+q,-98,88+h*.46),(-25+q,-109,46+q+h),
                  (-68+q,-86,4+q+h),(-88,-56+q,-46+q+2*h),
                  (-80+q,-42+q,-103+q+3*h)],[2.5,2,1.5,1.3,1,.6],1,"Sun" if i%4 else "Drift",15)
    if girl:
        # Bound twin plaits, three flattened interleaved bands on each side.
        for s in (-1,1):
            def base(h):
                return Vector((s*(73+29*h+12*sin(h*pi)),36-98*h,-27-148*h))
            for lock in range(3):
                vs=[];uv=[]
                for j in range(46):
                    t=j/45
                    ang=tau*(lock/3+2.03*t)
                    r=9.8-4.1*t
                    c=base(t)+Vector((r*cos(ang),r*sin(ang),-2*sin(ang)))
                    for i in range(9):
                        a=tau*i/8
                        vs.append(c+Vector(((r+1)*cos(a),r*sin(a),-5*sin(a))))
                        uv.append((.022+.205*i/8,.04+.9*t))
                surface("Groom Drift" if lock else "Groom Sun",vs,uv,grid(46,9))
            for i in range(11):
                a=tau*i/11
                path=[base(t)+Vector((13*cos(a+t*9),14*sin(a+t*9),-6*t)) for t in (0,.23,.47,.72,1)]
                card(path,[3,7,6,6,1],3,"Sun",15)
            end=base(1)
            for i in range(6):
                a=tau*i/6
                card([end+Vector((5*cos(a),5*sin(a),8)),end+Vector((9*cos(a),8*sin(a),-14)),
                      end+Vector((9*cos(a),8*sin(a),-32))],[7,10,3],2,"Drift",7)
            def clip(p,q,w,h):
                a=Vector(p);b=Vector(q)
                along=(b-a).normalized()
                side=along.cross(Vector((0,-1,0))).normalized()
                norm=along.cross(side)
                vs=[];uv=[]
                for j in range(4):
                    for i in range(9):
                        ang=tau*i/8
                        vs.append(a.lerp(b,[0,.06,.94,1][j])+(w*cos(ang)*side+h*sin(ang)*norm)*(.5 if j in (0,3) else 1))
                        uv.append((.12,.13))
                surface("Ribbon velvet",vs,uv,grid(4,9))
            clip(end+Vector((0,0,8)),end-Vector((0,1,7)),14,14)
            for u in (-1,1):
                clip(end+Vector((0,-8,0)),end+Vector((21*u,-9,5)),6,3)
                clip(end+Vector((0,-9,0)),end+Vector((12*u,-11,-19)),4,2)
            if s==1:
                for k in range(2):
                    clip((64,-77,65+8*k),(91,-29,53+8*k),2.6,2.1)
    for name,(vs,uv,fs) in parts.items():
        data=bpy.data.meshes.new(name)
        data.from_pydata([origin+Vector(p)*.001 for p in vs],[],fs)
        data.update()
        for f in data.polygons:f.use_smooth=True
        # Blend toward one scalp normal so that diffuse light crosses the seams.
        # Keep the actual surface normal on ribbons and braids.
        if name.startswith("Groom "):
            normals=[]
            for v,p in zip(data.vertices,vs):
                scalp=Vector((1.32*p.x,p.y,.74*(p.z-14))).normalized()
                blend=.68*max(0,min(1,(p.z+35)/64))
                normals.append(v.normal.lerp(scalp,blend).normalized())
            data.normals_split_custom_set_from_vertices(normals)
        layer=data.uv_layers.new(name="Combed direction")
        for l in data.loops:layer.data[l.index].uv=uv[l.vertex_index]
        o=bpy.data.objects.new(name,data)
        bpy.context.scene.collection.objects.link(o)
        o.parent=rig
        o.matrix_world=Matrix.Identity(4)
        o.vertex_groups.new(name="Head").add(list(range(len(vs))),1.,"REPLACE")
        o.modifiers.new("Follow head","ARMATURE").object=rig
        mat=bpy.data.materials.new(name)
        data.materials.append(mat)
        mat.use_nodes=True
        shader=next(n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
        if name.startswith("Ribbon"):
            shader.inputs["Base Color"].default_value=(.51,.036,.009,1)
            continue
        tex=mat.node_tree.nodes.new('ShaderNodeTexImage')
        tex.image=image
        tint=mat.node_tree.nodes.new("ShaderNodeMixRGB")
        tint.blend_type="MULTIPLY"
        tint.inputs[0].default_value=1
        w={"Groom Roots":.57,"Groom Shade":.78,"Groom Drift":1.0,"Groom Sun":1.40}[name]
        rgb=(.165,.075,.038) if girl or sonya else (.098,.053,.034)
        tint.inputs[2].default_value=tuple(w*v for v in rgb)+(1,)
        mat.diffuse_color=tint.inputs[2].default_value
        mat.node_tree.links.new(tex.outputs['Color'],tint.inputs[1])
        mat.node_tree.links.new(tint.outputs[0],shader.inputs["Base Color"])
        mat.node_tree.links.new(tex.outputs["Alpha"],shader.inputs["Alpha"])
        shader.inputs["Roughness"].default_value=.63
