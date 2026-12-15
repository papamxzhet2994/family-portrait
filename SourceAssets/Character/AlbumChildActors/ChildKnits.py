"""Fitted knits for the two door memories. Coordinates are Blender metres."""
from math import sin, cos, pi, exp
import bpy
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform


def build(rig, shirt, girl):
    bpy.context.view_layer.update()
    world = shirt.matrix_world.copy()
    local = world.inverted()
    neck = rig.matrix_world @ rig.data.bones['Neck'].head_local
    scale = 1.112 if girl else 1.0
    data = shirt.data
    names = [g.name for g in shirt.vertex_groups]
    weights = [{names[g.group]: g.weight for g in v.groups if g.weight > .0001} for v in data.vertices]

    def smooth(k):
        k = min(1., max(0., k))
        return k*k*(3-2*k)

    # Replace the tailored waist and darts of the adult source with a short,
    # loose, nearly straight cut. Preserve the shoulders and sleeve weights.
    for i, v in enumerate(data.vertices):
        point = world @ v.co
        x, y, z = (point-neck)/scale
        blend = smooth((-z-.044)/.064)*smooth((z+.358)/.105)
        blend *= smooth((.145-abs(x))/.032)
        if blend <= 0:
            continue
        fold = .003*sin(145*z+14*x)*exp(-((z+.251)/.052)**2)
        depth = .081 + .018*smooth((-z-.096)/.202)
        front = -depth + .035*(abs(x)/.103)**2.4 + fold
        front_weight = smooth((-y-.014)/.041)
        y += (front-y)*front_weight*blend*.95
        x *= 1 + (.077 if girl else .112)*blend*exp(-((z+.21)/.091)**2)
        y += .012*blend*smooth((y-.002)/.020)
        v.co = local @ (neck + Vector((x, y, z))*scale)
    data.update()
    data.calc_loop_triangles()
    vertices = [world @ v.co for v in data.vertices]
    coords = [(v-neck)/scale for v in vertices]
    normals = [(world.to_3x3() @ v.normal).normalized() for v in data.vertices]
    faces = [tuple(t.vertices) for t in data.loop_triangles]
    shell = BVHTree.FromPolygons(vertices, faces, all_triangles=True)
    groups = {}
    colours = {
        'Brick': (.198, .018, .019, 1),
        'Honey': (.40, .148, .021, 1),
        'Oat': (.75, .61, .398, 1),
        'Ink': (.104, .046, .013, 1),
        'Buttons': (.39, .061, .031, 1)
    }

    def add(key, samples, polygons):
        points, indices = groups.setdefault(key, ([], []))
        start = len(points)
        points.extend(samples)
        indices.extend(tuple(start+i for i in f) for f in polygons)

    def mix_weights(indices, factors):
        result = {}
        for i, f in zip(indices, factors):
            for name, value in weights[i].items():
                result[name] = result.get(name, 0) + f*value
        pairs = sorted(result.items(), key=lambda p: -p[1])[:4]
        total = sum(v for _, v in pairs)
        return {name: v/total for name, v in pairs}

    axes = tuple(Vector(v) for v in ((1,0,0), (0,1,0), (0,0,1)))

    def weighted_sum(values, face, factors):
        return sum((values[i]*w for i, w in zip(face, factors)), Vector())

    # Cut a yarn-colour panel against the actual knit triangles. Keeping the
    # source barycentric coordinates also carries shoulder and spine weights.
    def panel(key, limits, relief):
        fields = [[fn(*v) for v in coords] for fn in limits]
        for face in faces:
            poly = list(axes)
            for field in fields:
                line = Vector(tuple(field[i] for i in face))
                clipped = []
                for a, b in zip(poly, poly[1:]+poly[:1]):
                    da, db = line.dot(a), line.dot(b)
                    if da >= 0:
                        clipped.append(a)
                    if da*db < 0:
                        clipped.append(a.lerp(b, da/(da-db)))
                poly = clipped
                if len(poly) < 3:
                    break
            if len(poly) < 3:
                continue
            result = []
            for v in poly:
                pos = weighted_sum(vertices, face, v)
                normal = weighted_sum(normals, face, v).normalized()
                result.append((pos+normal*relief, mix_weights(face, v), normal))
            add(key, result, [tuple(range(len(result)))])

    # A ribbed crew neck is already part of the sweater. Use its low band
    # directly, letting the real neck opening flex with all existing bones.
    def rib(x, y, z):
        return min(.063-abs(x), z+.006-.273*y)
    panel('Honey' if girl else 'Brick', [rib], .001)
    if not girl:
        def raglan(x, y, z):
            return abs(x)-.059+.48*max(z,-.135)
        panel('Brick', [raglan], .0009)
        panel('Oat', [raglan, lambda *p: .0038-raglan(*p),
                      lambda x,y,z: z+.129, lambda x,y,z: -.009-z], .0018)
        # Body and sleeve stripes run perpendicular to the corresponding bones.
        def chest(x, y, z):
            return z+.095
        def sleeve(x, y, z):
            return .09 - .677*(abs(x)-.118) + .736*(z+.066)
        for key, start, end in [('Brick', -.024, -.019), ('Oat', -.018, -.012),
                                ('Oat', -.006, .010), ('Brick', .010, .015)]:
            panel(key, [lambda *p: chest(*p)-start, lambda *p: end-chest(*p),
                        lambda *p: -raglan(*p)], .0017)
            if key=='Oat':
                panel(key, [lambda *p: sleeve(*p)-start, lambda *p: end-sleeve(*p),
                            lambda x,y,z: abs(x)-.131], .0022)
    else:
        def front(x, z, depth):
            point = neck+Vector((x, -.26, z))*scale
            pos, normal, index, _ = shell.ray_cast(point, Vector((0, 1, 0)))
            if pos is None:
                raise ValueError(f'No cloth under pattern at {x},{z}')
            face = faces[index]
            factors = barycentric_transform(pos, *[vertices[i] for i in face], *axes)
            return pos+Vector((0,-depth,0)), mix_weights(face, factors), normal

        # A central knitted button band with separate shirting underneath.
        panel('Honey', [lambda x,y,z: .012-x, lambda x,y,z: .012+x, lambda x,y,z: -y-.01,
                        lambda x,y,z: z+.34, lambda x,y,z: -.019-z], .0016)
        for sign in (-1, 1):
            panel('Ink', [lambda x,y,z: .0118-sign*x, lambda x,y,z: sign*x-.0104,
                          lambda x,y,z: -y-.022, lambda x,y,z: z+.34, lambda x,y,z: -.019-z], .0024)
        # Soft rounded halves of a Peter Pan collar. The sewn edge rises at
        # the shoulder, and the turned hem projects slightly farther forward.
        for sign in (-1, 1):
            rows = []
            for i in range(33):
                t = i/32
                angle = t*pi*.5
                x = .002+.057*sin(angle)
                z = -.019+.016*(1-cos(angle))
                u = .06+.94*(1-abs(2*t-1)**3)**.5
                outer_x = x + .018*u*sin(angle)
                outer_z = z - .048*u*(1-.37*t)
                rows.append([(sign*(x+(outer_x-x)*v), z+(outer_z-z)*v) for v in [0,.28,.62,.92,1]])
            samples, polygons = [], []
            for row in rows:
                for j, (x,z) in enumerate(row):
                    samples.append(front(x,z,[.0034,.005,.006,.007,.0065][j]))
                base = len(samples)-5
                if base:
                    for j in range(4):
                        k = base+j
                        f = (k-5,k-4,k+1,k)
                        polygons.append(f if sign>0 else f[::-1])
            add('Oat', samples, polygons)

        def disc(key, x, z, profile):
            count = 16
            samples, polygons = [], []
            for j,(radius, height) in enumerate(profile):
                for i in range(count):
                    angle = i*2*pi/count
                    samples.append(front(x+radius*cos(angle),z+radius*sin(angle),height))
                    if j:
                        a = (j-1)*count+i
                        b = (j-1)*count+(i+1)%count
                        polygons.append((a,b,b+count,a+count))
            polygons.append(tuple(range(len(samples)-count, len(samples))))
            add(key, samples, polygons)
        for i in range(7):
            z = -.049-i*.045
            disc('Buttons',0,z,[(.007,.002),(.0078,.004),(.0074,.0065),(.0061,.0075),(.0048,.0066)])
            for dx in [-.002,.002]:
                disc('Ink',dx,z,[(.0013,.0064),(.0011,.0072)])

    for key, (samples, polygons) in groups.items():
        name = "Knit "+key
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([p for p, _, _ in samples], [], polygons)
        mesh.update()
        for f in mesh.polygons:
            f.use_smooth = True
        uv = mesh.uv_layers.new(name='Yarn')
        for loop in mesh.loops:
            p = samples[loop.vertex_index][0]
            uv.data[loop.index].uv = (p.x*9+p.y*5+.42, p.z*9)
        if key in ['Brick', 'Honey'] or (not girl and key=='Oat'):
            mesh.normals_split_custom_set_from_vertices([n for _, _, n in samples])
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent = rig
        obj.matrix_world = Matrix.Identity(4)
        material = bpy.data.materials.new(name)
        material.diffuse_color = colours[key]
        material.roughness = .42 if key=='Buttons' else .87
        mesh.materials.append(material)
        by_name = {}
        for i, (_, values, _) in enumerate(samples):
            for joint, weight in values.items():
                if joint not in by_name:
                    by_name[joint] = obj.vertex_groups.new(name=joint)
                by_name[joint].add([i], weight, 'REPLACE')
        obj.modifiers.new('Garment armature', 'ARMATURE').object = rig
