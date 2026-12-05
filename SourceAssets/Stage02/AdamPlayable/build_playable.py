"""Build the standalone playable Adam from the repaired existing character and original fitted trim.

From the project directory:
blender -b -t 6 --python-exit-code 1 --python SourceAssets/Stage02/AdamPlayable/build_playable.py
"""
from itertools import pairwise
from math import cos, sin, tau, exp
from pathlib import Path
import math
import random

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

PROJECT = Path.cwd()
SOURCE = PROJECT / 'Assets/_Game/Cinematics/Intro/Young Man Opening Body.fbx'
DEST = PROJECT / 'Assets/_Game/Art/Models/AdamPlayable'
TRIM = [
    ('dark twill', (.20, .195, .178)),
    ('worn cotton seam', (.36, .34, .295)),
    ('frayed thread', (.57, .515, .40)),
    ('split seam black', (.098, .103, .106)),
    ('oxblood enamel', (.47, .114, .116)),
    ('worn red lip', (.63, .28, .235)),
    ('black foam', (.14, .125, .124)),
    ('brushed aluminium', (.52, .48, .43)),
    ('dirty trainer rubber', (.35, .331, .285)),
    ('dusty lace', (.66, .619, .53)),
    ('printed bone', (.69, .66, .56)),
    ('cracked ink', (.40, .40, .335)),
    ('faded tape', (.40, .355, .23)),
]
DARK, WELT, THREAD, BLACK, RED, LIP, FOAM, METAL, RUBBER, LACE, PRINT, INK, TAPE = range(len(TRIM))


def make_atlas():
    """Each authored strip shares this worn-finish atlas: one trim submesh/material."""
    atlas = bpy.data.images.new('Adam_Playable_Trim', width=256, height=256, alpha=False)
    rng = np.random.default_rng(108)
    pixels = np.ones((256, 256, 4), dtype=np.float32)
    for i, (_, color) in enumerate(TRIM):
        x, y = i % 4 * 64, i // 4 * 64
        grain = rng.normal(0.0, .034, (64, 64)) + .023 * np.cos(np.arange(64) * math.pi)[None, :]
        marks = rng.random((64, 64))
        grain += .18 * (marks > .994) - .16 * (marks < .017)
        # Raw palette values are authored in display colour, not radiance.
        col = np.clip(np.asarray(color)[None, None, :] + grain[:, :, None], 0, 1)
        pixels[y:y+64, x:x+64, :3] = col
    atlas.pixels.foreach_set(pixels.reshape(-1))
    atlas.filepath_raw = str(DEST / 'Adam_Playable_Trim.png')
    atlas.file_format = 'PNG'
    atlas.save()
    return atlas


def material(name, texture=None, rough=.78):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    principal = mat.node_tree.nodes.get('Principled BSDF')
    principal.inputs['Roughness'].default_value = rough
    principal.inputs['Metallic'].default_value = 0.0
    if texture:
        tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
        tex.image = texture
        mat.node_tree.links.new(tex.outputs['Color'], principal.inputs['Base Color'])
    return mat


class Fit:
    def __init__(self, mesh):
        self.body = mesh
        self.mesh = mesh.data
        self.mesh.calc_loop_triangles()
        self.tri = [tuple(t.vertices) for t in self.mesh.loop_triangles]
        self.points = [vertex.co.copy() for vertex in self.mesh.vertices]
        self.skins = [{mesh.vertex_groups[g.group].name: g.weight for g in v.groups} for v in self.mesh.vertices]
        self.tree = BVHTree.FromPolygons(self.points, self.tri, all_triangles=True)
        self.verts = []
        self.faces = []
        self.facecolors = []
        self.attachments = []

    def surface(self, x, z, back=False, offset=.003):
        sign = 1 if back else -1
        loc, normal, idx, dist = self.tree.ray_cast(Vector((x, sign, z)), Vector((0, -sign, 0)))
        if loc is None:
            return None
        return (loc + Vector((0, sign * offset, 0)), loc, idx)

    def put(self, v, skin_origin=None):
        at, idx = skin_origin if skin_origin is not None else (None, None)
        if at is None:
            at, _, idx, _ = self.tree.find_nearest(v)
        p = self.tri[idx]
        scale = barycentric_transform(at, *(self.points[i] for i in p), Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
        weights = {}
        for j, k in enumerate(p):
            for name, strength in self.skins[k].items():
                weights[name] = weights.get(name, 0.) + max(0., scale[j]) * strength
        strongest = sorted(weights.items(), key=lambda item: (-item[1], item[0]))[:4]
        total = sum(v for _, v in strongest)
        self.verts.append(v)
        self.attachments.append({k: w / total for k, w in strongest if w > 0.00001})
        return len(self.verts)-1

    def rigid_point(self, v, weights):
        self.verts.append(v)
        self.attachments.append(weights)
        return len(self.verts)-1

    def earpiece(self, center, outward, side, scale=1., weights=None):
        # Separate full-size headphones, not ornamental red discs on the skin.
        center=Vector(center)
        normal=Vector(outward).normalized()
        up=Vector((0,0,1))
        across=up.cross(normal).normalized()
        weights=weights or {'Neck':1.}
        rings=[]
        count=16
        profile=[(-.018,.63,FOAM),(-.013,.88,FOAM),(-.003,1.,FOAM),(.005,.99,BLACK),
                 (.011,1.,BLACK),(.018,.96,RED),(.023,.87,LIP),(.025,.73,RED),(.0256,.65,BLACK)]
        for depth,size,shade in profile:
            ring=[]
            for j in range(count):
                ang=tau*j/count
                loc=center+scale*(normal*depth+size*(across*(cos(ang)*.0365)+up*(sin(ang)*.045)))
                ring.append(self.rigid_point(loc,weights))
            rings.append((ring,shade))
        for (lower,_),(upper,shade) in pairwise(rings):
            for j in range(count):
                n=(j+1)%count
                self.face((lower[j],lower[n],upper[n],upper[j]),shade)
        self.face(tuple(reversed(rings[0][0])),FOAM)
        edge,_=rings[-1]
        mid=self.rigid_point(center+normal*.026*scale,weights)
        for j in range(count):
            self.face((mid,edge[j],edge[(j+1)%count]),DARK)
        for a,b,w,h,color in [(-.002,-.004,.015,.0024,PRINT),(-.002,.003,.008,.0018,RED),
                              (.006,-.013,.0035,.0035,METAL)]:
            corners=[(a-w/2,b-h/2),(a+w/2,b-h/2),(a+w/2,b+h/2),(a-w/2,b+h/2)]
            pointids=[self.rigid_point(center+scale*(normal*.0268+across*x+up*y),weights) for x,y in corners]
            self.face(tuple(pointids),color)

    def swept_band(self, path, wide, thick, shade, weights):
        rings=[]
        for i,p in enumerate(path):
            pos=Vector(p)
            t=(Vector(path[min(i+1,len(path)-1)])-Vector(path[max(0,i-1)])).normalized()
            across=t.cross(Vector((0,1,0) if abs(t.y)<.8 else (0,0,1))).normalized()
            length=across.cross(t).normalized()
            rings.append([self.rigid_point(pos+side*thick*across+lip*wide*length,weights)
                          for side,lip in ((-1,-1),(1,-1),(1,1),(-1,1))])
        for a,b in pairwise(rings):
            for i in range(4):
                j=(i+1)%4
                self.face((a[i],a[j],b[j],b[i]),shade)
        self.face(tuple(reversed(rings[0])),shade)
        self.face(tuple(rings[-1]),shade)

    def rigid_cord(self,path,weights):
        rings=[]
        for i,p in enumerate(path):
            pos=Vector(p)
            t=(Vector(path[min(i+1,len(path)-1)])-Vector(path[max(0,i-1)])).normalized()
            a=t.cross(Vector((0,1,0))).normalized()
            b=t.cross(a).normalized()
            rings.append([self.rigid_point(pos+.0017*(cos(j*tau/6)*a+sin(j*tau/6)*b),weights) for j in range(6)])
        for a,b in pairwise(rings):
            for j in range(6):
                k=(j+1)%6;self.face((a[j],a[k],b[k],b[j]),BLACK)

    def headset(self, wearing=False):
        if wearing:
            for side in (-1,1):
                self.earpiece((side*.101,0,0),(side,0,0),side)
            bridge=[(.107*cos(i*math.pi/28),.002,.021+.139*sin(i*math.pi/28)) for i in range(29)]
            pad=[(.106*cos(i*math.pi/28),.001,.010+.148*sin(i*math.pi/28)) for i in range(7,22)]
            self.swept_band(bridge,.017,.004,BLACK,{'Neck':1.})
            self.swept_band(pad,.016,.004,FOAM,{'Neck':1.})
            self.rigid_cord([(-.114,0,-.031),(-.110,-.021,-.085),(-.102,-.043,-.139),
                             (-.078,-.048,-.224),(-.075,-.020,-.292)],{'Neck':1.})
        else:
            body_skin={'Chest':.47,'Neck':.53}
            for side in (-1,1):
                self.earpiece((side*.089,-.039,1.467),(side*.46,-.89,0),side,.94,body_skin)
            bridge=[(.091*cos(i*math.pi/28),-.033+.125*sin(i*math.pi/28),
                     1.489+.057*sin(i*math.pi/28)) for i in range(29)]
            pad=[(.087*cos(i*math.pi/28),-.037+.120*sin(i*math.pi/28),
                  1.484+.057*sin(i*math.pi/28)) for i in range(7,22)]
            self.swept_band(bridge,.014,.0038,BLACK,body_skin)
            self.swept_band(pad,.0135,.004,FOAM,body_skin)
            self.line([(-.096,1.421),(-.107,1.376),(-.102,1.290),(-.111,1.188),
                       (-.088,1.095),(-.089,1.015),(-.137,.948)],.0018,BLACK,offset=.0038)

    def face(self, points, shade):
        self.faces.append(points)
        self.facecolors.append(shade)

    def cable(self, points, radius, shade, *, reverse=False):
        if len(points) < 2:
            return
        rings = []
        last_frame = Vector((0, 1, 0))
        for i, (p, hit, idx) in enumerate(points):
            tangent = (points[min(i+1, len(points)-1)][0] - points[max(i-1, 0)][0]).normalized()
            if abs(last_frame.dot(tangent)) > .90:
                last_frame = Vector((0, 0, 1))
            v = tangent.cross(last_frame).normalized()
            w = tangent.cross(v).normalized()
            rings.append([self.put(p + radius * (cos(k*tau/6)*v + sin(k*tau/6)*w), (hit, idx)) for k in range(6)])
        for a,b in pairwise(rings):
            for k in range(6):
                face = (a[k], a[(k+1)%6], b[(k+1)%6], b[k])
                self.face(face if not reverse else face[::-1], shade)
        self.face(rings[0][::-1], shade)
        self.face(rings[-1], shade)

    def line(self, coords, radius, shade, *, back=False, offset=.003, sample=.013):
        floats = []
        for (x,z), (nx,nz) in pairwise(coords):
            n=max(1, math.ceil(math.hypot(nx-x, nz-z)/sample))
            floats.extend((x+(nx-x)*t/n,z+(nz-z)*t/n) for t in range(n))
        floats.append(coords[-1])
        segment = []
        for f in floats:
            p = self.surface(*f,back=back,offset=offset)
            if p is None:
                self.cable(segment, radius, shade)
                segment = []
            else:
                segment.append(p)
        self.cable(segment, radius, shade)

    def patch(self, x, z, width, height, shade, *, back=False, offset=.004, nx=7, nz=6,
              slant=.0, oval=False):
        ids = {}
        for j in range(nz+1):
            t = j/nz-.5
            for i in range(nx+1):
                u=i/nx-.5
                narrowing=1. if not oval else math.sqrt(max(.05, 1-(2*t)**2))
                p=self.surface(x+u*width*narrowing+t*slant,z+t*height,back,offset)
                if p is not None:
                    v,hit,idx=p
                    ids[i,j]=self.put(v,(hit,idx))
        for j in range(nz):
            for i in range(nx):
                quad = [(i,j), (i+1,j), (i+1,j+1), (i,j+1)]
                if all(k in ids for k in quad):
                    face=tuple(ids[k] for k in quad)
                    self.face(face[::-1] if back else face, shade)

    def finish(self, rig, mat, name='Adam_Playable_Details'):
        mesh = bpy.data.meshes.new('Adam playable details')
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.validate(verbose=False)
        mesh.update()
        uv=mesh.uv_layers.new(name='Trim')
        rng=random.Random(67)
        assert len(mesh.polygons)==len(self.facecolors)
        for t,shade in zip(mesh.polygons,self.facecolors):
            off_x,off_y=shade%4*.25,shade//4*.25
            ox,oy=rng.uniform(.035,.13),rng.uniform(.03,.13)
            for loop,(u,v) in zip(t.loop_indices,((0,0),(.07,0),(.07,.08),(0,.08),(.03,.06),(.02,.02))):
                uv.data[loop].uv=(off_x+ox+u, off_y+oy+v)
        ob=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(ob)
        ob.parent=rig
        if rig:
            d=ob.modifiers.new('Original Young Man skin', 'ARMATURE');d.object=rig
        mesh.materials.append(mat)
        vgroups={group.name:ob.vertex_groups.new(name=group.name) for group in self.body.vertex_groups}
        for i, s in enumerate(self.attachments):
            for bn,w in s.items():
                vgroups[bn].add([i], w, 'REPLACE')
        return ob


def detail(fit):
    # Repaired old cotton shirt: pieced shoulder seam, broken crew-neck ribbing, hanging stitched hems.
    fit.line([(-.114,1.421),(-.082,1.397),(-.035,1.375),(0,1.37),(.039,1.379),(.079,1.395),(.112,1.419)], .0048, DARK, offset=.004)
    fit.line([(-.11,1.417),(-.075,1.389),(-.031,1.373),(0,1.367),(.04,1.374),(.082,1.39),(.112,1.415)], .00135, WELT)
    for sign in (-1,1):
        for back in (False,True):
            fit.line([(sign*.189,1.179),(sign*.227,1.179),(sign*.269,1.186),(sign*.296,1.202)], .0039, DARK, back=back)
            fit.line([(sign*.187,1.182),(sign*.227,1.182),(sign*.261,1.188),(sign*.287,1.201)], .00155,WELT,back=back)
            fit.line([(sign*.065,1.467),(sign*.121,1.444),(sign*.166,1.412),(sign*.204,1.374)], .003, BLACK, back=back)
            fit.line([(sign*.067,1.467),(sign*.121,1.441),(sign*.166,1.408),(sign*.202,1.373)], .00125, WELT, back=back)
            fit.line([(0,.873),(sign*.075,.873),(sign*.133,.865),(sign*.179,.857)], .0032,DARK,back=back)
        # Worn 5-pocket denim with lifted arc rivets and double-stitched welt.
        fit.line([(sign*.195,.831),(sign*.173,.801),(sign*.134,.788)], .0026,BLACK)
        fit.line([(sign*.194,.828),(sign*.169,.797),(sign*.132,.783)], .00145,THREAD)
        fit.line([(sign*.134,.784),(sign*.139,.779)], .0031, METAL,offset=.0038)
        fit.line([(sign*.168,.817),(sign*.164,.786)], .0025,WELT,back=True)
        # Soles and worn sneaker laces. Hard rubber follows existing foot skin, not the shin.
        fit.line([(sign*.06,.048),(sign*.082,.033),(sign*.147,.021),(sign*.196,.030),(sign*.238,.045)], .0035,RUBBER,offset=.0036)
        fit.line([(sign*.074,.041),(sign*.117,.026),(sign*.169,.026),(sign*.222,.038)], .0015,BLACK)
        for k in range(4):
            h=.076 + .0098*k
            fit.line([(sign*(.095 + .004*k),h),(sign*(.156 + .003*k),h+.0035)], .00175,LACE,offset=.004)

    # Original back design, visible even at the game camera: a mended field-label
    # bearing the same four-note broken waveform that appears on the old headset.
    bx,bz=-.023,1.279
    fit.patch(bx,bz,.159,.119,DARK,back=True,offset=.0040,nx=11,nz=9,slant=.008)
    frame=[(-.099,1.217),(-.099,1.338),(.059,1.342),(.054,1.219),(-.099,1.217)]
    fit.line(frame,.0018,WELT,back=True,offset=.0058)
    for n in range(12):
        x=-.091+n*.0121
        fit.line([(x,1.222),(x+.0067,1.221)], .0009, THREAD,back=True,offset=.0063)
    fit.line([(-.087,1.268),(-.067,1.268),(-.057,1.286),(-.038,1.250),(-.023,1.312),(-.009,1.273),
              (.007,1.285),(.017,1.261),(.027,1.278),(.043,1.279)], .00245,PRINT,back=True,offset=.0061)
    fit.line([(-.085,1.320),(-.039,1.321)],.00125,INK,back=True,offset=.0061)
    fit.line([(-.089,1.326),(-.056,1.326)],.00115,INK,back=True,offset=.0061)
    fit.line([(0.026,1.324),(.039,1.324)],.0024,RED,back=True,offset=.0061)
    fit.patch(.118,1.255,.031,.011,DARK,offset=.0037,nx=4,nz=3,slant=-.003)
    fit.line([(.105,1.255),(.114,1.255),(.117,1.260),(.121,1.250),(.124,1.255),(.132,1.255)],.00093,THREAD,offset=.0049)


def tailored_shape(body):
    """Sculpt drape/fringe locally; body scale and skeletal proportions are unmodified."""
    def ramp(a,b,x):
        t=max(0.,min(1.,(x-a)/(b-a)))
        return t*t*(3.-2.*t)
    keys=body.data.shape_keys.key_blocks
    for v in body.data.vertices:
        x,y,z=v.co
        sign=-1. if x<0 else 1.
        sleeve=ramp(.175,.275,abs(x))*ramp(1.11,1.177,z)*(1.-ramp(1.231,1.336,z))
        hem=ramp(.118,.182,abs(x))*ramp(.83,.86,z)*(1.-ramp(.88,.947,z))
        fringe=ramp(1.654,1.72,z)*ramp(.012,.059,-y)*(1.-ramp(.103,.134,abs(x)))
        crown=ramp(1.686,1.803,z)*ramp(.015,.070,abs(x))
        delta=Vector((sign*(.014*sleeve+.008*hem)+.012*crown-.009*fringe,
                      (.005 if y>.045 else -.004)*sleeve-.005*fringe,
                      -(.011+.012*(x>0))*sleeve-.006*hem+.008*fringe))
        if delta.length_squared<1e-14:
            continue
        v.co+=delta
        for k in keys:
            k.data[v.index].co+=delta
    body.data.update()

def mutation_example(body):
    """Optional morph left at 0; exercise the future visual-only API without shipping an item."""
    key=body.shape_key_add(name="Mutation_ThroatTension",from_mix=False)
    for vertex in body.data.vertices:
        x,y,z=vertex.co
        if not (abs(x)<.036 and y<-.035 and 1.463<z<1.538):
            continue
        envelope=pow(max(0.,1.-abs(x)/.036),2)*pow(max(0.,1.-abs(z-1.503)/.041),2)
        key.data[vertex.index].co += Vector((x*.17*envelope,-.016*envelope,.003*envelope))

def refine_scream(body):
    """Preserve the cavity and teeth. Filter the scan's jagged top lip at peak."""
    shape=body.data.shape_keys.key_blocks['Scream']
    base=body.data.shape_keys.key_blocks[0]
    points=[v.co.copy() for v in base.data]
    offsets=[a.co-b for a,b in zip(shape.data,points)]
    uv=body.data.uv_layers.active.data
    tooth=set()
    for poly in body.data.polygons:
        if all(uv[k].uv.x>.77 and uv[k].uv.y<.067 for k in poly.loop_indices):
            tooth.update(poly.vertices)
    chosen={i for i,p in enumerate(points) if i not in tooth and abs(p.x-.012)<.046
            and p.y<-.062 and 1.53<p.z<1.606}
    neighbors={i:[] for i in chosen}
    for e in body.data.edges:
        i,j=e.vertices
        if i in chosen and j not in tooth:neighbors[i].append(j)
        if j in chosen and i not in tooth:neighbors[j].append(i)
    for _ in range(5):
        delta={}
        for i,adj in neighbors.items():
            if len(adj)<2:
                continue
            p=points[i]
            w=min(1.,max(0.,(.046-abs(p.x-.012))/.018),max(0.,(p.z-1.530)/.022),max(0.,(1.606-p.z)/.013))
            avg=sum((offsets[j] for j in adj),Vector())/len(adj)
            delta[i]=offsets[i].lerp(avg,.52*w)
        for i,v in delta.items():offsets[i]=v
    for i in chosen:
        shape.data[i].co=points[i]+offsets[i]

def camera_smile(body):
    key=body.shape_key_add(name="Phone Smile",from_mix=False)
    for vertex in body.data.vertices:
        x,y,z=vertex.co
        x-=.012; z-=1.574
        if abs(x)>.066 or abs(z)>.038 or y>-.052:
            continue
        t=max(0.,min(1.,(-y-.052)/.045))
        corner=exp(-((abs(x)-.027)/.019)**2)*exp(-(z/.021)**2)*t*t*(3.-2.*t)
        if corner>.014:
            key.data[vertex.index].co += Vector((.007*corner*(1 if x>0 else -1),.002*corner,.014*corner))


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE),use_image_search=False)
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    body = next(o for o in bpy.data.objects if o.type == 'MESH')
    body.material_slots[0].material = material('Adam_Playable_Surface')
    tailored_shape(body)
    refine_scream(body)
    camera_smile(body)
    mutation_example(body)
    atlas = make_atlas()
    trim = material('Adam_Playable_Trim',atlas)
    fit = Fit(body)
    detail(fit)
    accent = fit.finish(rig,trim)
    neck=Fit(body);neck.headset();neck=neck.finish(rig,trim,'Neck_Headphones')
    print(f'Playable Adam: {len(body.data.vertices)} original body control points; {len(accent.data.vertices)} fitted details.')
    bpy.ops.object.select_all(action='DESELECT')
    for item in (rig,body,accent,neck):item.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(DEST / 'AdamPlayable.fbx'),use_selection=True,
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,use_armature_deform_only=False,
        use_mesh_modifiers=False,mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP')
    worn=Fit(body);worn.headset(wearing=True);worn=worn.finish(None,trim,'Adam_Headphones_Worn')
    bpy.ops.object.select_all(action='DESELECT')
    worn.select_set(True);bpy.context.view_layer.objects.active=worn
    bpy.ops.export_scene.fbx(filepath=str(DEST / 'AdamHeadphonesWorn.fbx'),use_selection=True,
        object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS',mesh_smooth_type='OFF',path_mode='STRIP')


if __name__ == '__main__':
    main()
