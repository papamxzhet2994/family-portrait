"""Two hook modifiers per string keep both ends attached in Blender pose edits."""
strings=bpy.data.collections.new('Silk | editable hooks')
scene.collection.children.link(strings)
silk=bpy.data.materials.new('Waxed linen cord')
if not silk.use_nodes:silk.use_nodes=True
bs=next(n for n in silk.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
bs.inputs['Base Color'].default_value=(.37,.217,.078,1)
bs.inputs['Roughness'].default_value=.92
silk.diffuse_color=(.37,.217,.078,1)
def tether(lower,low,upper,high):
    a=objects[lower];b=objects[upper]
    p=a.matrix_world@world(low);q=b.matrix_world@world(high)
    curve=bpy.data.curves.new('Flax','CURVE');curve.dimensions='3D'
    curve.bevel_depth=.0051 if lower.startswith('Palm') else .0035
    curve.bevel_resolution=2;curve.use_fill_caps=True
    line=curve.splines.new('POLY');line.points.add(1)
    curve.materials.append(silk)
    thread=bpy.data.objects.new('Thread | '+lower,curve)
    strings.objects.link(thread)
    for i,(target,pt) in enumerate(((a,p),(b,q))):
        line.points[i].co=(*pt,1)
        hook=thread.modifiers.new(target.name,'HOOK')
        hook.object=target
        hook.matrix_inverse=target.matrix_world.inverted()
        hook.vertex_indices_set([i])
        hook.falloff_type='NONE'
for k,s in [('L',-1),('R',1)]:
    tether('Palm'+k,(-s*.007,-.019,-.039),'Wing'+k,(s*.898,-.13,0))
    tether('Elbow'+k,(0,0,0),'Wing'+k,(s*.465,-.13,0))
    tether('Knee'+k,(0,0,0),'Wing'+k,(s*.298,-.13,-.04))
tether('Mask',(-.052,.455,-.046),'Yoke',(0,-.014,.22))
tether('Chest',(.08,.43,-.26),'Yoke',(0,-.04,-.38))
scene.view_layers[0].update()
