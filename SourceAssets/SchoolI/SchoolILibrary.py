"""Surface topology, original architectural props and reusable School asset library."""
from functools import lru_cache
import math

# Mesh face tuples follow Unity's clockwise convention, with outward normals.
# Public triangle and quad vertices are conventional mathematical CCW.
def cross(a,b):
    return a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]

def sub(a,b):
    return tuple(x-y for x,y in zip(a,b))

def unit(a):
    s=math.sqrt(sum(v*v for v in a))
    if s < 1e-10:
        raise ValueError(f"degenerate School asset geometry: {a}")
    return tuple(v/s for v in a)

class SurfaceMesh:
    def tri(self, material, vertices, uvs=None):
        self._surface(material, vertices, uvs or ((0,0),(1,0),(0,1)))

    def quad(self, material, vertices, uvs=None):
        self._surface(material, vertices, uvs or ((0,0),(1,0),(1,1),(0,1)))

    def _surface(self, material, vertices, uvs):
        normal=unit(cross(sub(vertices[1],vertices[0]),sub(vertices[2],vertices[0])))
        face=[(*v,*normal,*uv) for v,uv in zip(vertices,uvs)]
        self.by_material.setdefault(material,[]).append([face[0],*reversed(face[1:])])

    def tube(self, material, start, end, radius, sides=8, end_radius=None, cap=True):
        axis=unit(sub(end,start))
        u=unit(cross(axis,(0,1,0) if abs(axis[1])<.96 else (0,0,1)))
        v=cross(axis,u)
        end_radius=radius if end_radius is None else end_radius
        if radius<=0 or end_radius<=0 or sides<3:
            raise ValueError("A tube requires two positive radii and at least three sides")
        def ring(o,r):
            return [tuple(o[k]+r*(u[k]*math.cos(i*math.tau/sides)+v[k]*math.sin(i*math.tau/sides))
                          for k in range(3)) for i in range(sides)]
        a,b=ring(start,radius),ring(end,end_radius)
        for i in range(sides):
            j=(i+1)%sides
            self.quad(material,(a[i],a[j],b[j],b[i]),((i/sides,0),((i+1)/sides,0),((i+1)/sides,1),(i/sides,1)))
            if cap:
                self.tri(material,(start,a[j],a[i]))
                self.tri(material,(end,b[i],b[j]))

    def prop(self,name,x,z,y=0,yaw=0,scale=1,solid=False):
        if not math.isfinite(scale) or scale<=0:
            raise ValueError(f"Bad School prop scale: {scale}")
        source=make_prop(type(self),name)
        a=math.radians(yaw)
        c,s=math.cos(a),math.sin(a)
        for material,faces in source.by_material.items():
            dest=self.by_material.setdefault(material,[])
            for face in faces:
                dest.append([(x+(c*A+s*C)*scale,y+B*scale,z+(-s*A+c*C)*scale,
                              c*U+s*W,V,-s*U+c*W,q,r) for A,B,C,U,V,W,q,r in face])
        if solid:
            bs=dimensions()[name]
            if isinstance(solid,(list,tuple)):
                bs=solid
            w,d,h=bs
            self.solid("School prop: "+name,x,y+h*scale/2,z,(abs(c)*w+abs(s)*d)*scale,h*scale,
                       (abs(s)*w+abs(c)*d)*scale)
        if hasattr(self,"placements"):
            self.placements.append(name)

ARCHITECTURE={
    "folded-curtain": (2.24,.31,2.25),
    "empty-class-frame": (.71,.09,.57),
    "wall-tube-light": (1.11,.22,.21),
    "ceiling-panel-strip": (2.78,.65,.14),
}

def architectural(name,m):
    if name=="folded-curtain":
        # Separate pleats taper toward the hem; no plane alpha or hard cutout.
        wave=(0,.08,-.09,.12,-.06,.08,-.10,.10,-.04,.04)
        points=[(-1+i*2/9,v) for i,v in enumerate(wave)]
        for i,((x,z),(q,r)) in enumerate(zip(points,points[1:])):
            u0,u1=i/9,(i+1)/9
            lo=.095+.062*abs(x)
            lr=.095+.062*abs(q)
            B=(x*1.04,lo,z*.68)
            C=(q*1.04,lr,r*.68)
            T=(x,2.05,z)
            U=(q,2.05,r)
            m.quad("fabric",(B,T,U,C),((u0,0),(u0,1),(u1,1),(u1,0)))
            m.quad("fabric",(C,U,T,B),((u1,0),(u1,1),(u0,1),(u0,0)))
        m.tube("metal",(-1.11,2.12,.025),(1.11,2.12,.025),.029,9)
        for x in (-1,-.77,-.55,-.33,0,.33,.55,.77,1):
            m.tube("chrome",(x,2.035,.025),(x,2.128,.025),.015,6)
    elif name=="empty-class-frame":
        m.box("varnish",0,.029,0,.70,.058,.075)
        m.box("varnish",0,.541,0,.70,.058,.075)
        for x in (-.33,.33):
            m.box("varnish",x,.283,0,.046,.50,.078)
        for x in (-.282,.282):
            m.box("metal",x,.426,.027,.039,.037,.014)
        m.box("paper",.075,.034,-.042,.19,.04,.011,yaw=-4)
    elif name=="wall-tube-light":
        m.box("metal",0,.104,.062,1.08,.208,.088)
        for x in (-.51,.51):
            m.box("enamel",x,.105,-.039,.08,.15,.13)
        for y in (.057,.139):
            m.tube("lamp",(-.48,y,-.074),(.48,y,-.074),.021,8)
        m.box("enamel",0,.019,-.017,1.07,.028,.141)
    elif name=="ceiling-panel-strip":
        m.box("ceiling",0,.052,0,2.76,.10,.62)
        for x in (-.918,0,.918):
            m.box("metal",x,.013,-.009,.020,.023,.60)
        m.box("enamel",0,.014,-.31,2.78,.029,.035)
    else:
        raise KeyError(name)

@lru_cache(maxsize=1)
def _catalog():
    import SchoolIClassroom as classroom
    import SchoolIEquipment as equipment
    import SchoolIFacilities as facilities
    result={}
    for info, factory in ((ARCHITECTURE,architectural),*((mod.DIMENSIONS,mod.build)
                                                        for mod in (classroom,equipment,facilities))):
        for name,size in info.items():
            if name in result:
                raise ValueError(f"Duplicate School prop: {name}")
            result[name]=(size,factory)
    return result

def dimensions():
    return {name:data[0] for name,data in _catalog().items()}

@lru_cache(maxsize=1)
def _blender_furniture():
    import gzip, json
    from pathlib import Path
    refined = {}
    for batch in ("BlenderFurnitureFaces.json.gz", "BlenderFacilitiesFaces.json.gz", "BlenderFixturesFaces.json.gz", "BlenderServiceFaces.json.gz"):
        with gzip.open(Path(__file__).with_name(batch), "rt") as source:
            models = json.load(source)
        if set(refined).intersection(models):
            raise ValueError(f"Duplicate Blender School prop in {batch}")
        refined.update(models)
    return refined

@lru_cache(maxsize=100)
def make_prop(mesh_type,name):
    _,build=_catalog()[name]
    m=mesh_type()
    # Blender furniture retains the historical material slot order and visual envelope.
    # These faces also feed the room-level static bake, not only Library prefabs.
    refined=_blender_furniture().get(name)
    if refined is None:
        build(name,m)
    else:
        m.by_material={mat:[list(map(tuple,face)) for face in faces]
                       for mat,faces in refined.items()}
    if not m.by_material or m.colliders:
        raise ValueError(f"School library prop must be visual geometry, not a collider: {name}")
    return m

def export(mesh_type, renderer, node, write, header):
    """Reusable prefabs / mesh sources are not Resources assets. Runtime rooms use one static bake."""
    for name in sorted(_catalog()):
        mesh=make_prop(mesh_type,name)
        path=f"Library/Meshes/{name}.asset"
        mesh.save(path)
        doc=header+node(name,10001,10002,components=(10005,10006),layer=9)
        doc+=renderer(10001,10005,10006,path,mesh.by_material)
        write(f"Library/Prefabs/{name}.prefab", doc, "PrefabImporter")
