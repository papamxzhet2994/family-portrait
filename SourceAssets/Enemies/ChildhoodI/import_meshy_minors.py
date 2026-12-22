"""Blender 5.2 in background. Run with -- <downloads> <scratch> <minor enemy root> [--reuse]."""
import sys
import hashlib
from pathlib import Path
from zipfile import ZipFile
import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index('--')+1:]
if len(args)<3:
    raise SystemExit(__doc__)
downloads, work = map(Path,args[:2])
work.mkdir(parents=True,exist_ok=True)
files = dict(Mite='chitin_pest', Fly='deformed_fly', Dustling='the_dustling', WindUp='the_wind_up',
             Tick='the_tick', Spitter='the_spitter_puppet', Popper='the_popper', Splitter='two_headed_crawler')


def prepare(name,stem):
    archive=downloads/('Meshy_AI_'+stem+'_game_remesh_20261221_texture_remesh_tri_fbx.zip')
    with ZipFile(archive) as source:
        f=next(n for n in source.namelist() if n.lower().endswith('.fbx'))
        path=work/(name+'.fbx')
        path.write_bytes(source.read(f))
        for suffix in ('','.normal'):
            (work/(name+suffix+'.png')).write_bytes(source.read(f[:-4]+suffix.replace('.','_')+'.png'))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_anim=False)
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(meshes)==1
    mesh=meshes[0]
    world=mesh.matrix_world.copy()
    mesh.parent=None
    mesh.modifiers.clear()
    mesh.matrix_world.identity()
    mesh.location=(0,0,0)
    mesh.rotation_euler=(0,0,0)
    mesh.scale=(1,1,1)
    mesh.data.transform(world)
    xyz=np.array([v.co[:] for v in mesh.data.vertices])
    center=(xyz.min(0)+xyz.max(0))/2
    center[2]=xyz[:,2].min()
    points=(xyz-center)/np.ptp(xyz,axis=0).max()
    print('SHAPE',name,len(points),len(mesh.data.polygons),points.min(0),points.max(0),hashlib.sha256(archive.read_bytes()).hexdigest(),flush=True)
    mesh.data.vertices.foreach_set('co',points.astype('f').ravel())
    mesh.data.update()
    mesh.data.materials.clear()
    mesh.data.materials.append(bpy.data.materials.new('Skin'))
    mesh.name=mesh.data.name=name+'Skin'
    for obj in list(bpy.context.scene.objects):
        if obj!=mesh:
            bpy.data.objects.remove(obj,do_unlink=True)
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(work/(name+'.blend')))

# Unit coordinates in the normalized source meshes. Facing -Y, Z up.
sizes=dict(Mite=.74, Fly=.80, Dustling=.77, WindUp=.99, Tick=.92,
           Spitter=1.07, Popper=.93, Splitter=.98, SplitterWhelp=.65)


def half_child(mesh):
    # Mirror the outer half of the large head through its centre. This also
    # gives the offspring two pairs of legs and a closed underside.
    import bmesh
    bm=bmesh.new()
    bm.from_mesh(mesh.data)
    for v in bm.verts:
        v.co.x+=.151
    geom=list(bm.verts)+list(bm.edges)+list(bm.faces)
    bmesh.ops.bisect_plane(bm,geom=geom,dist=1e-6,plane_co=(0,0,0),plane_no=(1,0,0),clear_outer=True)
    for v in bm.verts:
        if abs(v.co.x)<1e-5:
            v.co.x=0.
    bm.to_mesh(mesh.data)
    bm.free()
    bpy.context.view_layer.objects.active=mesh
    mirror=mesh.modifiers.new('Twin','MIRROR')
    mirror.merge_threshold=.0002
    bpy.ops.object.modifier_apply(modifier=mirror.name)
    bpy.ops.object.shade_smooth()


def anchors(name,p):
    x,y,z=p.T
    ax=np.abs(x)
    joints={}
    def add(key,pivot,influence):
        joints[key]=(pivot,influence)
    def ramp(a,b,t):
        u=np.clip((t-a)/(b-a),0,1)
        return u*u*(3-2*u)
    def pair(key,pivot,influence,suffix=''):
        for sign,l in ((-1,'L'),(1,'R')):
            add(key+l+suffix,(sign*pivot[0],*pivot[1:]), influence*ramp(-.025,.025,sign*x))
    def feet(mask,pivots,dist):
        closest=np.argmin(np.stack([np.square(ax-a)+np.square(y-b) for a,b in dist]),axis=0)
        for i,pivot in enumerate(pivots):
            pair('Leg',pivot,mask*(closest==i),str(i))
    if name=='Mite':
        feet(ramp(.225,.335,ax)*ramp(.38,.23,z),[(.23,b,.205) for b in (-.20,0,.20)],
             [(.25,-.28),(.44,0),(.35,.25)])
        pair('Jaw',(.055,-.295,.193),ramp(-.28,-.38,y)*ramp(.19,.095,ax))
    elif name=='Fly':
        pair('Wing',(.104,.048,.604),ramp(.096,.177,ax)*ramp(.38,.50,z)*ramp(.064,.024,np.abs(y-.047)))
        add('Tail',(.05,.042,.38),ramp(.44,.275,z)*ramp(-.09,-.03,y))
        add('Head',(-.024,-.042,.51),ramp(-.055,-.12,y))
    elif name=='WindUp':
        add('Key',(.106,.06,.747),ramp(.09,.124,x)*ramp(.605,.673,z))
        add('Head',(-.068,-.025,.76),ramp(.735,.825,z)*ramp(.084,.012,x))
        pair('Leg',(.061,0,.51),ramp(.54,.46,z)*ramp(.14,.099,ax),'0')
        pair('Arm',(.113,0,.726),ramp(.089,.12,ax)*ramp(.26,.39,z)*ramp(.82,.71,z))
    elif name=='Dustling':
        feet(ramp(.235,.122,z),[(.145,-.143,.198),(.14,.27,.198)],[(.16,-.18),(.17,.28)])
        pair('Arm',(.25,-.13,.53),ramp(.194,.339,ax)*ramp(.03,-.21,y)*ramp(.62,.44,z))
        add('Head',(0,-.17,.54),ramp(-.12,-.36,y)*ramp(.33,.56,z))
    elif name=='Tick':
        feet(ramp(.121,.215,ax),[(.105,b,.237) for b in (-.09,-.04,.04,.09)],
             [(.31,-.317),(.46,-.138),(.421,.236),(.213,.29)])
        pair('Mandible',(.036,-.119,.28),ramp(-.12,-.233,y)*ramp(.127,.07,ax))
    elif name=='Spitter':
        feet(ramp(.34,.17,z)*ramp(.083,.16,ax),[(.18,-.086,.352),(.17,.309,.253)],
             [(.217,-.23),(.231,.375)])
        throat=ramp(-.236,-.38,y)*ramp(.208,.11,ax)
        upper=ramp(.282,.35,z)
        add('JawUpper',(0,-.31,.326),throat*upper)
        add('JawLower',(0,-.31,.290),throat*(1-upper))
        add('Gut',(0,.038,.397),ramp(-.23,-.04,y)*ramp(.165,.32,z)*ramp(.454,.296,y))
    elif name=='Popper':
        feet(ramp(.291,.125,z)*ramp(.106,.172,ax),[(.176,-.068,.235),(.163,.19,.218)],
             [(.22,-.16),(.186,.21)])
        add('Sack',(.048,-.11,.405),ramp(.343,.53,z)*ramp(.284,.048,y))
    else:
        feet(ramp(.201,.086,z),[(.172,-.116,.156),(.17,.132,.157)],[(.205,-.13),(.23,.18)])
        if name=='Splitter':
            a=ramp(-.066,.093,x)
            add('BudL',(-.155,0,.329),(1-a)*ramp(.109,.324,z))
            add('BudR',(.278,0,.298),a*ramp(.109,.306,z))
        else:
            add('BudL',(0,0,.329),ramp(.109,.324,z))
    return joints


def export(name,target):
    src='Splitter' if name=='SplitterWhelp' else name
    bpy.ops.wm.open_mainfile(filepath=str(work/(src+'.blend')))
    mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
    if name!=src:
        half_child(mesh)
        mesh.name=mesh.data.name=name+'Skin'
    p=np.array([v.co[:] for v in mesh.data.vertices])
    joints=anchors(name,p)
    scale=sizes[name]
    height=.233 if name=='Fly' else .012
    shift=np.array((0,0,height))
    mesh.data.vertices.foreach_set('co',(p*scale+shift).astype('f').ravel())
    mesh.data.update()
    arm=bpy.data.armatures.new('Puppet')
    rig=bpy.data.objects.new('Puppet',arm)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key,pivot in [('Body',(0,0,.31))]+[(k,v[0]) for k,v in joints.items()]:
        bone=arm.edit_bones.new(key)
        bone.head=Vector(np.array(pivot)*scale+shift)
        bone.tail=bone.head+Vector((0,0,.055))
        if key!='Body':
            bone.parent=arm.edit_bones['Body']
    bpy.ops.object.mode_set(mode='OBJECT')
    # Blend masks along mesh edges rather than across gaps between legs.
    weights=np.stack([m for _,m in joints.values()],axis=1)
    weights=np.column_stack([np.maximum(0,1-weights.sum(1)),weights])
    weights/=weights.sum(1,keepdims=True)
    edges=np.array([e.vertices[:] for e in mesh.data.edges])
    u,v=np.concatenate([edges,edges[:,::-1]]).T
    degree=np.maximum(np.bincount(u,minlength=len(p)),1)[:,None]
    for _ in range(3):
        near=np.zeros_like(weights)
        np.add.at(near,u,weights[v])
        weights=.54*weights+.46*near/degree
    mesh.vertex_groups.clear()
    groups=[mesh.vertex_groups.new(name=n) for n in ('Body',*joints)]
    for i,row in enumerate(weights):
        best=row.argsort()[-4:]
        best=best[row[best]>.002]
        total=row[best].sum()
        for j in best:
            groups[j].add([i],float(row[j]/total),'REPLACE')
    mesh.parent=rig
    mesh.modifiers.new('Skin','ARMATURE').object=rig
    dest=target/'Art'/src
    dest.mkdir(parents=True,exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False,use_mesh_modifiers=False,mesh_smooth_type='OFF',bake_anim=False)
    print('RIG',name,len(mesh.data.polygons),dict(zip(['Body',*joints],weights.sum(0).round().astype(int).tolist())),flush=True)
    if src==name:
        for suffix,filename in (('','Skin.png'),('.normal','SkinNormal.png')):
            tex=bpy.data.images.load(str(work/(name+suffix+'.png')))
            if suffix:
                tex.colorspace_settings.name='Non-Color'
            tex.scale(1024,1024)
            tex.filepath_raw=str(dest/filename)
            tex.file_format='PNG'
            tex.save()


if __name__=='__main__':
    target=Path(args[2])
    for name,stem in files.items():
        if '--reuse' not in args:
            prepare(name,stem)
        export(name,target)
    export('SplitterWhelp',target)
