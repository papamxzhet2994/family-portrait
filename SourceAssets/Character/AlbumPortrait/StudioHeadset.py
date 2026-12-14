"""Articulated over-ear prop in metres. Blender Z up, face towards -Y.
The four material prefixes and the part suffixes are used by AlbumPortrait.
Each yoke swivels on its own shaft. The capsule rocks between the two studs.
"""
from math import cos, sin, pi
import bpy
import bmesh
from mathutils import Vector


def build(mesh, export):
    bpy.ops.wm.read_homefile(use_empty=True)
    surfaces = {
        'Garnet': ((.61, .015, .022, 1), .37, .13),
        'Enamel': ((.98, .067, .028, 1), .29, .22),
        'Cushion': ((.016, .01, .018, 1), .77, 0),
        'Hinge': ((.18, .17, .16, 1), .34, .67)
    }
    materials = {}
    for key, (colour, rough, metal) in surfaces.items():
        mat = materials[key] = bpy.data.materials.new(key)
        mat.diffuse_color, mat.roughness, mat.metallic = colour, rough, metal
    groups = {}
    pivot = .117

    def rings(key, rows, caps=True):
        vs, fs = groups.setdefault(key, ([], []))
        count = len(rows[0])
        for j, row in enumerate(rows):
            start = len(vs)
            vs.extend(row)
            if j:
                for i in range(count):
                    a, b = start+i, start+(i+1) % count
                    fs.append((a-count, b-count, b, a))
            elif caps:
                fs.append(tuple(reversed(range(start, start+count))))
        if caps:
            fs.append(tuple(range(start, start+count)))

    def strip(key, path, axis, depth, width, n=10):
        # Squared oval sections with softly bevelled edges.
        path = [Vector(v) for v in path]
        rows = []
        for i, p in enumerate(path):
            tangent = (path[min(len(path)-1, i+1)]-path[max(0, i-1)]).normalized()
            a = tangent.cross(Vector(axis)).normalized()
            b = a.cross(tangent)
            def corner(x):
                return (-1 if x < 0 else 1)*abs(x)**.56
            rows.append([p+a*(corner(cos(t))*depth)+b*(corner(sin(t))*width)
                         for t in (2*pi*j/n for j in range(n))])
        rings(key, rows)

    # The upper shell and continuous inner pad slide as a unit on the metal rails.
    def arch(material, radius, depth, width, offset=0):
        angles = [(i-16)*pi/32 for i in range(33)]
        path = [((pivot+radius)*sin(t), offset, .078+(.084+radius)*cos(t)) for t in angles]
        strip((material, 'Band'), path, (0, 1, 0), depth, width, 16)

    arch('Garnet', 0, .004, .0155)
    arch('Cushion', -.008, .0053, .013)
    for edge in [-.013, .013]:
        arch('Enamel', .0036, .0008, .0011, edge)

    # Separate cup and fork geometry lets the pads turn toward the clavicles.
    for sign, label in [(1, 'A'), (-1, 'B')]:
        x = sign*pivot
        fork, cup = 'Fork '+label, 'Cup '+label

        def capsule(material, profile, n=40):
            rows = []
            for dist, radius in profile:
                rows.append([(sign*dist, radius*cos(t), 1.116*radius*sin(t))
                             for t in (2*pi*i/n for i in range(n))])
            rings((material, cup), rows)

        # Ear aperture with a deep, padded oval lip, inset cloth and a double shell.
        capsule('Cushion', [(.111, .024), (.093, .023), (.089, .026), (.086, .032),
                            (.086, .040), (.089, .044), (.095, .047), (.104, .047), (.109, .044)])
        capsule('Garnet', [(.109, .043), (.109, .046), (.111, .0475), (.114, .048),
                           (.124, .048), (.128, .047), (.134, .042), (.138, .034), (.139, .029)])
        capsule('Cushion', [(.108, .044), (.108, .0465), (.109, .047), (.110, .0465), (.110, .044)])
        capsule('Enamel', [(.121, .0478), (.121, .0483), (.123, .0483), (.123, .0478)])
        capsule('Cushion', [(.138, .030), (.140, .030), (.1408, .026), (.1408, .021)])
        capsule('Garnet', [(.140, .022), (.142, .021), (.1426, .019), (.1426, .017)])
        # Three small vents on the outer face.
        for slit in [-1, 0, 1]:
            half = .009-.002*abs(slit)
            strip(('Cushion', cup), [(sign*.1427, slit*.005, -half), (sign*.1427, slit*.005, half)],
                  (1, 0, 0), .0011, .0004, 8)

        strip(('Cushion', 'Band'), [(x, 0, .076), (x, 0, .078), (x, 0, .084)],
              (0, 1, 0), .0058, .0165)
        for offset in [-.0055, .0055]:
            strip(('Hinge', 'Slides'), [(x, offset, .063), (x, offset, .080)],
                  (0, 1, 0), .0025, .003)
        strip(('Cushion', fork), [(x, 0, .056), (x, 0, .065)],
              (0, 1, 0), .0075, .010)
        strip(('Garnet', fork), [(x, 0, .060), (x, 0, .063)],
              (0, 1, 0), .0078, .0104)

        # Satin metal split yoke, with two recessed hinge pins per earpiece.
        angles = [(i-14)*pi/28 for i in range(29)]
        path = [(x, .0515*sin(t), .059*cos(t)) for t in angles]
        strip(('Hinge', fork), path, (1, 0, 0), .0026, .004)
        for side in (-1, 1):
            strip(('Cushion', fork), [(x, side*.046, 0), (x, side*.0545, 0)],
                  (1, 0, 0), .006, .006, 12)
            strip(('Enamel', fork), [(x, side*.054, 0), (x, side*.055, 0)],
                  (1, 0, 0), .003, .003, 12)

    for (finish, part), (vertices, faces) in groups.items():
        obj = mesh(finish+'__'+part, vertices, faces, mat=materials[finish])
        # Each strip, including its mirrored counterpart, is a closed shell.
        data = bmesh.new()
        data.from_mesh(obj.data)
        bmesh.ops.recalc_face_normals(data, faces=list(data.faces))
        data.to_mesh(obj.data)
        data.free()
        obj.data.update()
        # Match grain size on the leather pads, painted shells and brushed pivots.
        uv = obj.data.uv_layers.new(name='Surface')
        for face in obj.data.polygons:
            if len(face.vertices) > 4:
                face.use_smooth = False
            axis = max(range(3), key=lambda k: abs(face.normal[k]))
            for corner in face.loop_indices:
                v = obj.data.vertices[obj.data.loops[corner].vertex_index].co
                uv.data[corner].uv = (v[(axis+1) % 3]*9+.5, v[(axis+2) % 3]*9+.5)
        obj.data.update()
    export('RedHeadset')
