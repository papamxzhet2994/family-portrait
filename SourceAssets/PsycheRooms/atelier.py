"""Original procedural mesh tools for the Family Portrait apartment.
Space in metres: x across, y away from camera, z up. Alpha stores surface response.
"""
from math import sin, cos, pi, tau, sqrt, exp, atan2
import random
import bpy
from mathutils import Vector as V, Euler, Matrix
from mathutils.bvhtree import BVHTree

X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
ORIGIN = V((0, 0, 0))
rng = random.Random(1601)


def paint(rgb, finish=.1):
    return (*[int(rgb[i:i+2], 16) / 255 for i in (0, 2, 4)], finish)


def tone(c, value):
    return (*[min(1, n * value) for n in c[:3]], c[3])


# Soft cotton / wood & fibre / enamel / metal / frosted bulbs
indigo, sea, linen = paint('253239'), paint('446e69'), paint('deb983')
berry, sepia, saffron = paint('974939'), paint('69432e'), paint('d3873e')
coal, russet, chalk = paint('15151a', .49), paint('a8392b', .49), paint('dfc697', .49)
wood, walnut, straw = paint('915239', .30), paint('442723', .30), paint('bc8353', .30)
copper, gold, steel = paint('a4532e', .7), paint('da9852', .7), paint('878280', .7)
lamp, pilot, glass = paint('ffce76', .95), paint('ff4e28', .95), paint('76cfcb', .95)
rubber = paint('242025', .43)
edge = paint('343038', .68)


class Part:
    def __init__(self):
        self.v, self.faces, self.tints, self.smooth = [], [], [], []
        self.space = Matrix.Identity(4)

    def mesh(self, coords, faces, tint, smooth=True):
        base = len(self.v)
        self.v.extend(self.space @ V(p) for p in coords)
        self.faces.extend(tuple(i + base for i in f) for f in faces)
        self.tints.extend(tint if isinstance(tint, list) else [tint] * len(faces))
        self.smooth.extend([smooth] * len(faces))


part = Part()


class Pose:
    def __init__(self, pos=(0, 0, 0), angles=(0, 0, 0), scale=1):
        self.transform = Matrix.Translation(pos) @ Euler(angles).to_matrix().to_4x4()
        self.transform @= Matrix.Scale(scale, 4)

    def __enter__(self):
        self.previous = part.space
        part.space = self.previous @ self.transform

    def __exit__(self, *_):
        part.space = self.previous


def strip(steps, width, end=False, loop=False):
    return [(i*width+j, i*width+(j+1) % width,
             (i+1) % steps*width+(j+1) % width, (i+1) % steps*width+j)
            for i in range(steps if loop else steps-1) for j in range(width if end else width-1)]


def box(p, size, tint, r=0, angle=0, segments=2):
    x, y, z = (s / 2 for s in size)
    r = min(r, x*.96, y*.96, z*.96)
    if r > 0:
        ring = [(sx*(x-r), sy*(y-r), (k+i/segments)*pi*.5)
                for k, (sx, sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))) for i in range(segments+1)]
        coords = [(cx + radius*cos(a), cy + radius*sin(a), h)
                  for radius, h in ((r*.23,-z), (r,-z+r*.76), (r,z-r*.76), (r*.23,z))
                  for cx, cy, a in ring]
        n, m = len(ring), 4
    else:
        coords = [(u, v, h) for h in (-z, z) for u, v in ((x,y),(-x,y),(-x,-y),(x,-y))]
        n, m = 4, 2
    faces = strip(m, n, True) + [tuple(range(n-1,-1,-1)), tuple(range((m-1)*n,m*n))]
    tints = [tone(tint, .79 if i < n else 1.08 if i >= 2*n else 1) for i in range((m-1)*n)] + [tint, tint]
    rot = Matrix.Rotation(angle, 3, 'Z')
    part.mesh([V(p) + rot @ V(v) for v in coords], faces, tints, False)


def ell(p, radii, tint, angles=(0,0,0), n=14, k=8):
    center = V(p)
    rot = Euler(angles).to_matrix()
    a, b, c = radii
    vs = [center + rot @ V((a*cos(t)*sin(u), b*sin(t)*sin(u), -c*cos(u)))
          for u in [j*pi/k for j in range(1, k)] for t in [i*tau/n for i in range(n)]]
    q = len(vs)
    vs.extend((center-rot@Z*c, center+rot@Z*c))
    faces = strip(k-1, n, True)
    faces += [(i, q, (i+1) % n) for i in range(n)]
    faces += [(q-n+i, q-n+(i+1) % n, q+1) for i in range(n)]
    part.mesh(vs, faces, tint)


def tube(points, radius, tint, n=7, loop=False, flat=False):
    path = [V(p) for p in points]
    radii = [radius]*len(path) if isinstance(radius, (int, float)) else radius
    ring = [(cos(tau*i/n), sin(tau*i/n)) for i in range(n)]
    coords, right = [], None
    for i, p in enumerate(path):
        axis = (path[(i+1) % len(path)] if i+1 < len(path) or loop else p) - (path[i-1] if i or loop else p)
        axis.normalize()
        if right is None or abs(right.dot(axis)) > .994:
            right = axis.orthogonal()
        up = axis.cross(right).normalized()
        right = up.cross(axis).normalized()
        coords.extend(p+(right*a+up*b)*radii[i] for a, b in ring)
    faces = strip(len(path), n, True, loop)
    if not loop:
        faces.extend((tuple(range(n-1,-1,-1)), tuple(range(len(coords)-n, len(coords)))))
    part.mesh(coords, faces, tint, not flat)


def rod(a, b, radius, tint, n=8):
    tube([a,b], radius, tint, n)


def torus(p, radius, thickness, tint, axis=Z, steps=24, n=6):
    x = axis.orthogonal().normalized()
    y = axis.cross(x)
    tube([V(p)+radius*(cos(i*tau/steps)*x+sin(i*tau/steps)*y) for i in range(steps)], thickness, tint, n, True)


def spin(p, profile, tint, n=32, axis=Z, caps=True):
    x = axis.orthogonal().normalized()
    y = axis.cross(x)
    coords = [V(p)+axis*h + r*(cos(i*tau/n)*x+sin(i*tau/n)*y) for r,h in profile for i in range(n)]
    faces = strip(len(profile), n, True)
    if caps:
        faces.extend((tuple(range(n-1,-1,-1)), tuple(range(len(coords)-n, len(coords)))))
    part.mesh(coords, faces, tint)


def disc(p, radius, height, tint, n=22, axis=Z):
    spin(p, [(radius*.93, 0), (radius,height*.12), (radius,height*.85), (radius*.94,height)], tint, n, axis)


def path(fn, count):
    return [V(fn(i / count)) for i in range(count+1)]


def fabric(fn, cols, rows, tint):
    vs = [fn(i/cols, j/rows) for j in range(rows+1) for i in range(cols+1)]
    colors = [tint(i,j) for j in range(rows) for i in range(cols)] if callable(tint) else tint
    part.mesh(vs, strip(rows+1, cols+1), colors)


def ribbon(fn, width, tint, count=52):
    pts = path(fn, count)
    faces = strip(len(pts), 2)
    vs = []
    for i, pos in enumerate(pts):
        tangent = (pts[min(count,i+1)] - pts[max(0,i-1)]).normalized()
        normal = V((sin(i*.28)*.78, cos(i*.28)*.78, .68))
        edge = tangent.cross(normal).normalized() * width * .5
        vs.extend((pos-edge, pos+edge))
    part.mesh(vs, faces, tint)


def bake(name, samples=12):
    # Store a short-radius contact shadow in the vertices. Nearby folded cloth and
    # recessed screws need to remain legible on a small object in a dark room.
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(-p.x,-p.y,p.z) for p in part.v], [], part.faces)
    mesh.update()
    assert len(mesh.polygons) == len(part.tints)
    # Keep open cloth surfaces double-sided. Independent primitives have outward winding.
    for poly, smooth in zip(mesh.polygons, part.smooth):
        poly.use_smooth = smooth
    mesh.update()
    colors = mesh.color_attributes.new(name="Patina", type="FLOAT_COLOR", domain="CORNER")
    bvh = BVHTree.FromPolygons([v.co for v in mesh.vertices], part.faces)
    rays = [V((cos(t)*sqrt(1-z*z), sin(t)*sqrt(1-z*z), z))
            for z,t in [((i+.5)/samples, i*2.39996323) for i in range(samples)]]
    shadow = []
    for v in mesh.vertices:
        normal = v.normal
        origin = v.co + normal*.0015
        rot = normal.to_track_quat('Z','Y')
        occluded = 0
        for direction in rays:
            _, _, index, distance = bvh.ray_cast(origin, rot @ direction, .38)
            if index is not None:
                occluded += 1 - distance/.4
        shadow.append(max(.45, 1.0 - .78*occluded/samples))
    for poly, tint in zip(mesh.polygons, part.tints):
        for k in poly.loop_indices:
            factor = 1 if tint[3] > .8 else shadow[mesh.loops[k].vertex_index]
            colors.data[k].color = tuple(v*factor for v in tint[:3]) + (tint[3],)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    part.__init__()
    mesh.calc_loop_triangles()
    print(name, len(mesh.vertices), "vertices,", len(mesh.loop_triangles), "triangles", flush=True)
    return obj
