"""An editable cutaway for comparing the two sets. Only the portable props go into the game."""
from atelier import *
import fort


def case(warm):
    # Independently worn boards, baseboards, striped wall paper and a single opening.
    floor = paint('805340' if warm else '3b4146',.3)
    plaster = paint('987054' if warm else '4c4a49',.1)
    trim = paint('61412e' if warm else '312f32',.3)
    box((0,0,-.17),(6.16,5.32,.292),tone(walnut,.47),.027)
    for j in range(19):
        x = -3.035
        while x < 3.03:
            length = min(3.035-x,rng.uniform(1.05,2.19))
            if 3.035-x-length < .29: length=3.035-x
            box((x+length*.5,-2.49+j*.277,-.024),(length-.008,.271,.045),tone(floor,rng.uniform(.78,1.08)),.006)
            x += length
    for s in (-1,1):
        for i in range(11):
            x=s*(.87+.2*i)
            box((x,2.69,1.55),(.198,.166,3.10),tone(plaster,1 if i%2 else .86),.005)
            box((x,2.59,.471),(.189,.103,.921),tone(trim,1 if i%2 else .9),.012)
            box((x,2.542,.51),(.145,.042,.624),tone(trim,.82),.019)
        for z in (.105,.96,3.101):
            box((s*1.862,2.538,z),(2.217,.155,.14),trim,.025)
        box((s*2.961,2.53,1.542),(.14,.226,3.16),walnut,.028)
    box((0,2.697,2.801),(1.691,.136,.657),plaster)
    box((0,2.807,1.266),(1.736,.07,2.612),coal)
    box((0,2.557,3.101),(1.68,.184,.146),walnut,.018)
    for s in (-1,1):
        for j in range(2):
            box((s*2.976,.012,j*.193+.096),(.135,5.139,.183),trim,.025)
    if warm:
        for s in (-1,1):
            fort.fairylights(lambda t:(s*(1.135+t*1.811),2.388,2.38-.63*sin(t*pi)+.31*t), 9)
            with Pose((s*2.004,2.492,1.62),(0,-s*.058,0)):
                box((0,0,0),(.77,.06,.601),walnut,.018)
                box((0,-.036,0),(.677,.018,.517),linen,.004)
                for i in range(3):
                    ell((-.203+i*.206,-.054,-.11),(.092,.014,.124),sea if i!=1 else berry)
                    ell((-.203+i*.206,-.061,.026),(.086,.015,.087),sepia)
    else:
        for s in (-1,1):
            for i in range(5):
                x = s*(1.012+i*.43)
                z = rng.uniform(1.3,2.12)
                with Pose((x,2.49,z),(.0,rng.uniform(-.24,.24),0)):
                    box((0,0,0),(.349,.021,.463),linen)
                    box((0,-.014,.038),(.294,.008,.304),edge)
                    ell((.022,-.019,.005),(.094,.012,.117),coal)
                    disc((0,-.022,.181),.028,.01,russet,10,-Y)
                if i < 3:
                    k = i
                    ribbon(lambda t: (s*(1.02+1.86*t),2.411+.102*sin(t*12+k), 2.419-.706*sin(t*pi)+.172*sin(9*t+i)),
                           .029,tape_tint,24)


tape_tint=paint('23191a',.67)


def light(scene,name,pos,aim,power,color,size):
    data = bpy.data.lights.new(name, 'AREA')
    data.color = color
    data.energy = power
    data.shape = 'DISK'
    data.size = size
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = pos
    obj.rotation_euler = (V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
    return obj


def align_details(parts):
    for name in ('Braid', 'Exposure'):
        parts[name].scale = (.626,.787,.707)
        parts[name].location.y = .155
    for name in ('Garland','Darkroom'):
        obj = parts[name]
        obj.scale = (.59,)*3
        obj.location = ((4.981 if name=='Garland' else -5.04),-2.332,2.77)


def stage(parts, mat):
    scene = bpy.context.scene
    align_details(parts)
    rng.seed(126)
    for warm in [True,False]:
        with Pose((-3.05 if warm else 3.05,0,0)):
            case(warm)
    scenery = bake("Apartment cutaway", 6)
    scenery.data.materials.append(mat)
    scenery['review_only'] = True
    for name in ['QuiltCanopy','QuiltRest','TapeDeck','Snarl','TapeWheel']:
        obj = parts[name]
        obj.location.x += 1.324
        obj.location.y += .035
        obj.scale = (.9,)*3
        obj.location.z *= .9
        twin = obj.copy()
        twin.location.x -= 2.648
        scene.collection.objects.link(twin)
        twin['linked_preview'] = True
    for name,x,y,z,rz in [('Rabbit',-5.01,-1.336,0,.19), ('ToyTrain',-2.328,-1.722,0,-.18),
                             ('DeepBreath',-3.407,-1.346,0,pi),('Cassette',2.405,-1.611,0,.276),
                             ('Unwound',4.314,-1.61,0,-.32)]:
        obj = parts[name]
        obj.location = (-x,-y,z)
        obj.rotation_euler.z = rz
    for name, pos, aim, power, color, size in [
        ('Kitchen lamp',(4.6,1.06,5.3),(3.86,-1.38,.26),430,(1,.62,.34),2.95),
        ('Under the covers',(1.98,-1.66,2.91),(2.6,.09,.812),167,(1,.54,.231),1.9),
        ('Landing',(-4.64,.18,4.59),(-3.276,-.53,.1),604,(.416,.686,1),2.368),
        ('Warning light',(-2.87,-1.51,2.63),(-3,.5,1.2),226,(1,.119,.052),1.65),
        ('Softbox',(.1,5.79,4.86),(0,0,.5),300,(.91,.854,.758),5.41)]:
        light(scene,name,pos,aim,power,color,size)
    camera_data = bpy.data.cameras.new('Apartment')
    camera_data.type='ORTHO'
    camera_data.ortho_scale = 13.36
    camera = bpy.data.objects.new('Apartment',camera_data)
    scene.collection.objects.link(camera)
    camera.location = (.38,13.62,10.06)
    camera.rotation_euler = (V((0,0,1.039))-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.camera = camera
    scene.world = bpy.data.worlds.new('Midnight')
    scene.world.color = (.025,.035,.065)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1920
    scene.render.resolution_y = 1080
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    bpy.context.view_layer.update()
    organize(scene)


def organize(scene):
    """Keep the original meshes, linked display copies and staging easy to isolate."""
    groups = {}
    def place(obj, title, tint):
        if title not in groups:
            group = bpy.data.collections.new(title)
            group.color_tag = tint
            scene.collection.children.link(group)
            groups[title] = group
        groups[title].objects.link(obj)
        scene.collection.objects.unlink(obj)

    for obj in list(scene.collection.objects):
        name = obj.get('fp_asset')
        if name == 'DeepBreath':
            place(obj, '03 · Глубокий вдох', 'COLOR_03')
        elif name and not obj.get('linked_preview'):
            if name.startswith('Quilt') or name in ('Rabbit', 'ToyTrain', 'Braid', 'Garland'):
                place(obj, '01 · Утешение', 'COLOR_04')
            else:
                place(obj, '02 · Срыв', 'COLOR_01')
        elif obj.get('linked_preview') or obj.get('review_only'):
            place(obj, '04 · Макет и связанные копии', 'COLOR_08')
        elif obj == scene.camera or obj.type == 'LIGHT':
            place(obj, '05 · Камера и свет', 'COLOR_05')
    bpy.context.view_layer.update()
