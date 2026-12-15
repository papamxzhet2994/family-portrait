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
    import runpy
    runpy.run_path(os.path.join(source_dir,"ElenaHand.py"))["build"](globals())
