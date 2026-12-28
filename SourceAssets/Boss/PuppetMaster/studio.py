"""An apartment puppet theatre for the portrait only. No set pieces in the FBX."""
stage=bpy.data.collections.new('Theatre | props and light')
scene.collection.children.link(stage)
def pigment(label,color,rough=.74,scale=0,stretch=(1,1,1),metal=0,luminous=0):
    m=bpy.data.materials.new(label)
    if not m.use_nodes:m.use_nodes=True
    m.diffuse_color=(*color,1)
    n=m.node_tree.nodes;link=m.node_tree.links.new
    bs=next(a for a in n if a.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=rough
    bs.inputs['Metallic'].default_value=metal
    if scale:
        co=n.new('ShaderNodeTexCoord');co.location=(-1000,0)
        mapping=n.new('ShaderNodeVectorMath');mapping.operation='MULTIPLY';mapping.location=(-800,0)
        mapping.inputs[1].default_value=stretch;link(co.outputs['Object'],mapping.inputs[0])
        noise=n.new('ShaderNodeTexNoise');noise.location=(-600,0)
        noise.inputs['Scale'].default_value=scale;noise.inputs['Detail'].default_value=5.0
        noise.inputs['Roughness'].default_value=.73;noise.inputs['Distortion'].default_value=.48
        link(mapping.outputs[0],noise.inputs[0])
        ramp=n.new('ShaderNodeValToRGB');ramp.location=(-352,200)
        for j,el in enumerate(ramp.color_ramp.elements):
            el.position=.31+.4*j
            el.color=tuple(c*(.23+1.66*j) for c in color)+(1,)
        link(noise.outputs[0],ramp.inputs[0]);link(ramp.outputs[0],bs.inputs['Base Color'])
        bump=n.new('ShaderNodeBump');bump.location=(-314,-110)
        bump.inputs['Strength'].default_value=.46;bump.inputs['Distance'].default_value=.007
        link(noise.outputs[0],bump.inputs['Height']);link(bump.outputs[0],bs.inputs['Normal'])
    if luminous:
        bs.inputs['Emission Color'].default_value=(*color,1)
        bs.inputs['Emission Strength'].default_value=luminous
    return m
def prop(name,verts,faces,mat,smooth=False):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.materials.append(mat)
    if smooth:mesh.polygons.foreach_set('use_smooth',[True]*len(faces))
    o=bpy.data.objects.new(name,mesh)
    stage.objects.link(o)
    return o
def box(at,size,mat,bevel=.004):
    x,y,z=[a*.5 for a in size]
    verts=[(i*x,j*y,k*z) for i in [-1,1] for j in [-1,1] for k in [-1,1]]
    o=prop(mat.name,verts,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat)
    o.location=at
    if bevel:
        edge=o.modifiers.new('Worn edges','BEVEL');edge.width=bevel;edge.segments=2
    return o
def revolution(at,profile,mat,n=36,ruffles=0):
    verts=[];faces=[]
    for i,(r,h) in enumerate(profile):
        for j in range(n):
            angle=tau*j/n
            radius=r*(1+ruffles*(1 if j%2 else -1))
            verts.append((radius*cos(angle),radius*sin(angle),h))
            a=i*n+j;b=i*n+(j+1)%n
            if i:faces.append((a-n,b-n,b,a))
    o=prop(mat.name,verts,faces,mat,True);o.location=at
    return o
floor= min((o.matrix_world@v.co).z for o in (objects['BootL'],objects['BootR']) for v in o.data.vertices)-.016
wood=pigment('Walnut',(.064,.037,.023),.51,3,(1,36,6))
skirt=pigment('Soot',(.017,.011,.008),.85)
green=pigment('Faded teal velvet',(.006,.016,.018),.93,6,(5,2,.8))
metal=pigment('Bronze',(.22,.098,.03),.4,11,(1,1,1),.68)
for j in range(-10,14):
    board=box((rng.uniform(-.35,.35),j*.279,floor-.053+rng.uniform(-.003,0)),(8,.277,.106),wood,.006)
    board.rotation_euler.z=rng.uniform(-.001,.001)
box((0,0,floor-.151),(8,7,.14),skirt)
box((0,3.54,2),(8,.16,6),skirt)
# Hanging velvet with a battered, scalloped lower edge.
for j,(left,right,offset) in enumerate([(-2.8,-1.62,1.5),(-1.32,1.26,1.88),(2.24,2.96,1.18)]):
    verts=[];faces=[];n=186
    for q in range(34):
        t=q/33
        for i in range(n):
            u=i/(n-1)
            x=left+(right-left)*u
            v=pi*2*(x*3.13+.28*sin(3*u+t)+.095*cos(2*t+8*u))
            h=t**.28
            bend=.15*sin(v)+.028*sin(2*v+2*t)+.081*cos(11*u+3*t)+.034*sin(v*1.7)
            verts.append((x+(.5-u)*.19*t+.032*sin(3*t+u*5),offset+bend-.59*(1-h),
                floor+t*4.86+(.066+.064*sin(v*1.51)+.036*cos(7*u))*(1-t)))
            a=q*n+i
            if i and q:faces.append((a-n-1,a-n,a,a-1))
    prop('Curtain',verts,faces,green,True)
# Cool light of a single tall casement.
glass=pigment('Winter light',(.09,.19,.28),.65,8,(2,1,3),0,.68)
box((1.82,2.31,2.63),(1.6,.044,4.0),glass)
for x in [1.035,1.61,2.15,2.58]:
    box((x,2.245,2.63),(.047,.132,4.0),skirt)
for h in [.66,1.39,2.69,3.79]:
    box((1.82,2.24,h),(1.68,.14,.061),skirt)
box((1.81,2.17,.624),(1.82,.38,.1),wood)
# The household table lamp and a small stack of cloth-bound books.
linen=pigment('Stained parchment',(.69,.235,.051),.8,11,(2,2,1),0,1.44)
cover=pigment('Cloth covers',(.074,.019,.016),.8,15)
paper=pigment('Paper',(.307,.198,.117),.9,14,(1,1,22))
box((-1.63,.88,.756),(.88,.7,.08),wood,.012)
for x in [-1.95,-1.29]:
    box((x,.68,.36),(.072,.072,.77),wood)
for j in range(3):
    for h,mat,dz in [(.028,paper,.052),(.061,cover,.01),(-.003,cover,.01)]:
        book=box((-1.41,.84,.809+j*.075+h),(.347,.287,dz),mat)
        book.rotation_euler.z=[.14,-.26,.04][j]
base=(-1.445,.824,1.019)
revolution(base,[(.001,0),(.085,0),(.093,.016),(.072,.03),(.023,.037),(.019,.104),(.047,.13),(.017,.205),(.012,.33)],metal)
revolution(base,[(.174,.24),(.174,.247),(.106,.438),(.098,.443)],linen,90,.037)
for r,z in [(.178,.24),(.109,.442)]:
    revolution(base,[(r,z),(r,z+.011)],metal)
lamp=bpy.data.lights.new('Night light','POINT')
lamp.energy=14;lamp.color=(1,.38,.12);lamp.shadow_soft_size=.17
place(lamp,(-1.41,.821,1.242),(0,0,0))
# Dust floating where the cross-light hits the stage.
motes=pigment('Dust',(.74,.59,.34),.75,0,luminous=.36)
dust=[];facets=[]
for j in range(430):
    p=V((rng.uniform(-2,2),rng.uniform(-1.68,1.63),rng.uniform(.09,3.95)))
    if abs(p.x)<.61 and p.y<0:continue
    r=rng.uniform(.0004,.0032)
    a=len(dust);dust.extend([p-X*r,p+X*r,p+Z*r*2,p+Y*r])
    facets.extend([(a,a+1,a+2),(a,a+2,a+3),(a,a+3,a+1),(a+1,a+3,a+2)])
prop('Dust in the stage light',dust,facets,motes)
key.data.energy=192;key.data.size=1.12
key.data.color=(1,.778,.62)
rim.data.energy=235;rim.data.size=1.2
fill.data.energy=18;fill.data.size=3.5
bounce.data.energy=55
light((.31,-2.16,.5),(.93,.58,.34),12,2.4,(0,0,.68))
scene.world.color=(.0025,.005,.009)
scene.camera.location=(.43,-7.12,1.29)
scene.camera.rotation_euler=(V((.019,-.18,1.677))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
cam.lens=63.6
cam.dof.use_dof=True
cam.dof.focus_distance=(V((0,-.37,2.33))-scene.camera.location).length
cam.dof.aperture_fstop=1.83
scene.render.resolution_x=1200
scene.render.resolution_y=1560
scene.cycles.samples=64 if publish else 9
scene.render.resolution_percentage=100 if publish else 65
scene.render.filepath=str(src/'Portrait.png') if publish else str(cache/'Stage.png')

# The cross-light grazes suspended dust between the silhouette and the curtain.
haze=bpy.data.materials.new('Theatre air')
if not haze.use_nodes:haze.use_nodes=True
nodes=haze.node_tree.nodes
for item in list(nodes):
    if item.type!='OUTPUT_MATERIAL':nodes.remove(item)
out=next(m for m in nodes if m.type=='OUTPUT_MATERIAL')
sc=nodes.new('ShaderNodeVolumeScatter')
sc.inputs['Density'].default_value=.021
sc.inputs['Anisotropy'].default_value=.41
sc.inputs['Color'].default_value=(.51,.64,.78,1)
haze.node_tree.links.new(sc.outputs[0],out.inputs['Volume'])
vol=box((0,.63,2.27),(7.7,3.83,5.4),haze,0);vol.display_type='WIRE'
spot=bpy.data.lights.new('Moonbeam','SPOT')
spot.energy=853;spot.color=(.52,.72,1);spot.spot_size=.92;spot.spot_blend=.77
spot.shadow_soft_size=.12
place(spot,(2.25,1.3,3.58),(-1.1,-.38,.54))
scene.cycles.volume_bounces=1
scene.cycles.max_bounces=6
if '--optix' in sys.argv:
    cycles=bpy.context.preferences.addons['cycles'].preferences
    cycles.compute_device_type='OPTIX';cycles.refresh_devices()
    if any(d.use and d.type=='OPTIX' for d in cycles.devices):
        scene.cycles.device='GPU'
