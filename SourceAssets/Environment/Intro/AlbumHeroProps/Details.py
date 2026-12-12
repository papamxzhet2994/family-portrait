# Additional props in the same XY drawing plane as the original album hardware.
def bag():
    box("soft gusset","Leather",(0,0,0),(.275,.194,.089),.035)
    box("front flap","Edge",(0,.021,.038),(.267,.139,.032),.015)
    for s in (-1,1):
        wire("rolled piping","Edge",[(s*.125,-.072,-.027),(s*.134,-.036,0),(s*.127,.072,.022)],.004)
        box("loop tab","Leather",(s*.109,.096,.007),(.029,.054,.012),.005)
        ellipse("strap buckle","Brass",(s*.109,.123,.009),.018,.017,.0026)
        for i in range(13):
            wire("saddle stitch","Paper",[(s*(.01+i*.009),-.038,.055),(s*(.015+i*.009),-.038,.055)],.00062)
    for z in (-.011,.010):
        wire("padded handle","Leather",[(-.107,.127,z),(-.097,.189,z),(-.069,.222,z),(0,.232,z),(.069,.222,z),(.097,.189,z),(.107,.127,z)],.010)
    box("weathered clasp","BrassDark",(0,-.045,.055),(.045,.044,.009),.004)
    ellipse("gilt edging","Brass",(0,-.045,.06),.016,.016,.001)
    box("turn catch","Brass",(0,-.045,.063),(.021,.006,.007),.002)

def mirror():
    for s in (-1,1):
        for h,z,d,w,m in ((0,0,.033,.039,"Leather"),(-.014,.016,.008,.006,"Brass"),(.016,.012,.014,.013,"Edge")):
            box("rebated stile",m,(s*(.312+h),0,z),(w,.824,d),.003)
            box("rebated rail",m,(0,s*(.393+h),z),(.61,w,d),.003)
        for k in (-1,1):
            box("mitre","BrassDark",(s*.307,k*.389,.024),(.036,.036,.004),.002,pi/4)
            disk("corner pin","Brass",(s*.307,k*.389,.027),.005,.004,12)
        for j in range(11):
            x=(j-5)*.043
            wire("carved crown","Edge",[(x-.02,s*.391,.017),(x,s*.401,.021),(x+.02,s*.391,.017)],.0026)

def tumbler():
    def revolve(name,mat,profile):
        verts=[]; faces=[]; n=48
        for row,(h,r,cut) in enumerate(profile):
            for i in range(n):
                a=2*pi*i/n
                radius=r+cut*cos(a*16)
                verts.append((radius*cos(a),h,radius*sin(a)))
                if row:
                    j=(row-1)*n+i;k=(row-1)*n+(i+1)%n
                    faces.append((j,j+n,k+n,k))
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces)
        mesh.update()
        o=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(o)
        rename(o,name,mat)
    revolve("faceted tea glass","Crystal",[(0,0,0),(0,.031,0),(.004,.033,0),(.012,.033,.0015),(.074,.037,.0015),(.077,.0375,0),(.095,.038,0),(.096,.037,0),(.095,.035,0),(.011,.030,0),(.009,0,0)])
    revolve("meniscus","Tea",[(.010,0,0),(.011,.030,0),(.057,.033,0),(.056,.031,0),(.056,0,0)])

def closed_hand():
    # Key axis runs through the grip. Rings follow the tangent of each curled finger.
    def sweep(label,material,path):
        points=[Vector(p[:3]) for p in path]
        side=Vector((1,0,0))
        v=[]; f=[]; sides=12
        for j,(p,(_,_,_,a,b)) in enumerate(zip(points,path)):
            tangent=(points[min(j+1,len(path)-1)]-points[max(0,j-1)]).normalized()
            across=tangent.cross(side).normalized()
            side=across.cross(tangent).normalized()
            for k in range(sides):
                v.append(p+a*side*cos(k*pi/6)+b*across*sin(k*pi/6))
                if j:
                    i=(j-1)*sides+k; n=(j-1)*sides+(k+1)%sides
                    f.append((i,n,n+sides,i+sides))
        f.extend([tuple(reversed(range(sides))),tuple(range(len(v)-sides,len(v)))])
        mesh=bpy.data.meshes.new(label)
        mesh.from_pydata(v,[],f)
        mesh.update()
        o=bpy.data.objects.new(label,mesh)
        bpy.context.collection.objects.link(o)
        rename(o,label,material)
        for poly in mesh.polygons:poly.use_smooth=True
        select(o)
        mod=o.modifiers.new("Smoothed folds","SUBSURF")
        mod.levels=1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    sweep("knuckles and wrist","Skin",[(.015,-.009,.015,.029,.012),(.021,.006,.018,.041,.018),(.021,.028,.015,.037,.021),(.021,.057,.007,.026,.016),(.025,.093,.003,.029,.019)])
    sweep("wool cuff","Cloth",[(.021,.049,.008,.031,.023),(.022,.050,.007,.035,.026),(.024,.062,.007,.032,.026),(.025,.075,.005,.033,.025),(.024,.078,.006,.041,.034),(.028,.086,.004,.046,.039),(.031,.094,.003,.040,.032),(.043,.22,0,.060,.055),(.056,.41,0,.067,.071)])
    for i in range(3):
        sweep("rib knit","Ink",[(.021,h,.007,.035,.028) for h in (.051+i*.006,.053+i*.006,.054+i*.006)])
    for i in range(4):
        x=-.009+i*.018
        r=.010-i*.00066
        y=-.03+.003*i
        sweep("bent digit","Skin",[(x,.021,.021,r,r),(x,-.004,.022,r*1.12,r),(x,y+.01,.015,r,r),(x,y,.010,r,r),(x-.002,y-.002,-.004,r*.94,r),(x-.005,y+.009,-.013,r*.84,r*.85),(x-.006,y+.016,-.016,r*.76,r*.6),(x-.006,y+.018,-.015,.002,.001)])
        box("fingernail","Nail",(x-.005,y+.011,-.021),(.010,.009,.0015),.00065)
    sweep("thumb pad","Skin",[(.002,.039,.014,.017,.013),(-.014,.024,.016,.015,.014),(-.023,.009,.013,.012,.012),(-.021,-.004,.008,.011,.010),(-.011,-.009,.006,.009,.007),(-.004,-.009,.006,.004,.003)])
    box("thumb nail","Nail",(-.013,-.009,.014),(.011,.011,.0015),.0006,-.25)
