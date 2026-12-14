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
        return o

    from mathutils import Matrix

    def sculpt(mesh, reach, pressure):
        mesh.shape_key_add(name="Basis")
        for label, fn in (("Reach", reach), ("Pressure", pressure)):
            shape=mesh.shape_key_add(name=label)
            for i,v in enumerate(mesh.data.vertices):
                local=v.co.copy()
                shape.data[i].co=mesh.matrix_world.inverted() @ fn(mesh.matrix_world @ local)

    # Narrow wrist, curved knuckle edge, and distinct thenar pad. Slight
    # asymmetry keeps the resting grip from reading as a manufactured fist.
    sweep("knuckles and wrist","Skin",[(.012,-.011,.016,.027,.009),(.020,.002,.018,.036,.014),(.021,.017,.015,.037,.018),(.021,.035,.012,.032,.019),(.021,.059,.006,.023,.014),(.024,.092,.003,.026,.016)])
    sweep("wool cuff","Cloth",[(.021,.052,.007,.026,.019),(.022,.058,.007,.029,.021),(.023,.077,.006,.027,.022),(.025,.081,.005,.033,.027),(.028,.094,.003,.035,.029),(.043,.22,0,.052,.047),(.056,.41,0,.063,.058)])
    for i in range(3):
        sweep("rib knit","Ink",[(.022,h,.007,.030,.023) for h in (.057+i*.006,.059+i*.006,.060+i*.006)])

    for i,(name,x,y) in enumerate((("index",-.006,-.031),("middle",.013,-.035),("ring",.031,-.023),("little",.047,-.013))):
        r=.0092-i*.00081
        digit=sweep(name,"Skin",[(x,.015,.022,r*.94,r*.82),(x,-.004,.022,r*1.08,r*.98),(x,y+.010,.017,r*.92,r*.92),(x-.001,y,.010,r*.89,r*.91),(x-.002,y-.001,-.004,r*.81,r*.84),(x-.005,y+.008,-.013,r*.79,r*.78),(x-.006,y+.016,-.016,r*.72,r*.57),(x-.006,y+.020,-.015,.002,.001)])
        nail=box(name+" nail","Nail",(x-.005,y+.011,-.0196),(.0095-i*.0007,.009,.0012),.00055)
        # Rotation bands exclude the parts buried in the palm. A second
        # joint rotation unfolds only the outer length, not the knuckle.
        def curve(p, weight):
            root=Vector((x,.001,.019))
            w=max(0,min(1,(.015-p.y)/.022))
            q=root+Matrix.Rotation(math.radians(-18*weight*w),3,'X')@(p-root)
            knuckle=Vector((x,y+.005,.013))
            u=max(0,min(1,(.018-p.z)/.031))
            knuckle=root+Matrix.Rotation(math.radians(-18*weight),3,'X')@(knuckle-root)
            return knuckle+Matrix.Rotation(math.radians(-33*weight*u),3,'X')@(q-knuckle)
        for part in (digit,nail):
            sculpt(part, lambda p:curve(p,.88-i*.10), lambda p:curve(p,-.13 if i==0 else -.24))

    thumb=sweep("thumb pad","Skin",[(.003,.039,.013,.016,.014),(-.012,.025,.016,.015,.013),(-.023,.011,.014,.013,.012),(-.021,-.003,.008,.010,.009),(-.012,-.010,.008,.008,.007),(-.004,-.010,.007,.003,.003)])
    nail=box("thumb nail","Nail",(-.013,-.009,.014),(.010,.010,.00135),.00055,-.25)
    for part in (thumb,nail):
        def move(p,amount):
            w=max(0,min(1,(.035-p.y)/.04))
            return p+Vector((-.014,-.001,.014))*w*amount
        sculpt(part,lambda p:move(p,1),lambda p:move(p,-.15))

    # Weld the sculpt in the open pose: remeshing a clenched hand would
    # weld the fingertips to the palm and prevent the thumb from releasing.
    # Preserve the three sculpt poses by transferring local surface motion
    # from the temporary anatomical volumes to the welded skin.
    from mathutils.kdtree import KDTree
    import bmesh

    volumes=[o for o in bpy.data.objects if o.type=="MESH" and o.name.startswith("Skin__")]
    assert len(volumes)==6, [o.name for o in volumes]
    displacements=[]
    vertices=[]; polys=[]; source_group=[]
    for group,o in enumerate(volumes):
        matrix=o.matrix_world
        keys=o.data.shape_keys.key_blocks if o.data.shape_keys else None
        offset=len(vertices)
        for i,v in enumerate(o.data.vertices):
            neutral=matrix@v.co
            open_=matrix@keys["Reach"].data[i].co if keys else neutral
            pressure=matrix@keys["Pressure"].data[i].co if keys else neutral
            vertices.append(open_)
            displacements.append((neutral-open_,pressure-open_))
            source_group.append(group)
        polys.extend(tuple(offset+i for i in f.vertices) for f in o.data.polygons)
    mesh=bpy.data.meshes.new("Continuous hand skin")
    mesh.from_pydata(vertices,[],polys);mesh.update()
    skin=bpy.data.objects.new("Continuous hand skin",mesh)
    bpy.context.collection.objects.link(skin);rename(skin,"continuous hand skin","Skin")
    select(skin)
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh);bm.free()
    mesh.remesh_voxel_size=.00135
    mesh.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    sm=skin.modifiers.new("Thumb web and knuckle smoothing","SMOOTH");sm.factor=.68;sm.iterations=5
    bpy.ops.object.modifier_apply(modifier=sm.name)
    dec=skin.modifiers.new("Cinematic skin triangle budget","DECIMATE");dec.ratio=.49
    bpy.ops.object.modifier_apply(modifier=dec.name)
    mesh=skin.data
    components={v.index:[] for v in mesh.vertices}
    for ed in mesh.edges:
        a,b=ed.vertices
        components[a].append(b);components[b].append(a)
    visited={0};pending=[0]
    while pending:
        for j in components[pending.pop()]:
            if j not in visited: visited.add(j);pending.append(j)
    assert len(visited)==len(mesh.vertices), "hand must be exactly one continuous skin surface"

    uv=mesh.uv_layers.new(name="Skin weave")
    for f in mesh.polygons:
        f.use_smooth=True
        for li in f.loop_indices:
            p=mesh.vertices[mesh.loops[li].vertex_index].co
            uv.data[li].uv=((p.x+.05)/.12,(p.y+.06)/.16)

    # Blend closely competing regions at the metacarpals and thumb web,
    # but use a narrow influence kernel so the relaxed tips stay distinct.
    candidates=KDTree(len(vertices))
    for i,v in enumerate(vertices): candidates.insert(v,i)
    candidates.balance()
    open_pose=[v.co.copy() for v in mesh.vertices]
    neutral_pose=[];pressure_pose=[]
    for p in open_pose:
        n=Vector((0,0,0));s=Vector((0,0,0));total=0
        for co,i,d in candidates.find_n(p,8):
            w=1/(.0009+d)**3
            k,l=displacements[i]
            n+=w*k;s+=w*l;total+=w
        neutral_pose.append(p+n/total)
        pressure_pose.append(p+s/total)
    for i,v in enumerate(mesh.vertices):v.co=neutral_pose[i]
    mesh.update()
    skin.shape_key_add(name="Basis")
    for name,pose in (("Reach",open_pose),("Pressure",pressure_pose)):
        key=skin.shape_key_add(name=name)
        for i,p in enumerate(pose):key.data[i].co=p
    for o in volumes:bpy.data.objects.remove(o,do_unlink=True)
