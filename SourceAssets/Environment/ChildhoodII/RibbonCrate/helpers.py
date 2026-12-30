rng=np.random.default_rng(128); random.seed(128)
materials={}
def mat(name, rgb, rough, metallic, style):
    n=512
    a=rng.random((n,n)); b=rng.random((n,n)); c=rng.random((32,32))
    c=np.repeat(np.repeat(c,16,axis=0),16,axis=1)
    v=(.79+.18*a+.10*c)
    if style=='wood':
        x,y=np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,n))
        v=.77+.10*np.sin((x*94+.28*np.sin(y*12)+.14*c)*6.28)+.09*a+.08*c
    data=np.zeros((n,n,4),dtype=np.float32); data[:,:,:3]=v[:,:,None]*np.array(rgb);data[:,:,3]=1
    if style=='paint':
        chip=(a>.985)&(c>.58)
        data[chip,:3]=np.array([.22,.13,.076])*v[chip,None]
    if style=='bare':
        data[:,:,:3]*=(.83+.24*b[:,:,None])
    tex=bpy.data.images.new(name,n,n);tex.pixels.foreach_set(data.ravel());tex.filepath_raw=os.path.join(out,name+'.png');tex.file_format='PNG';tex.save();tex.pack()
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True;nt=m.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None);p=p or nt.nodes.new('ShaderNodeBsdfPrincipled');output=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None);output=output or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],output.inputs['Surface']);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metallic
    t=nt.nodes.new('ShaderNodeTexImage');t.image=tex;nt.links.new(t.outputs['Color'],p.inputs['Base Color'])
    materials[name]=m;return m
def assign(o,n,m):
    o.name=n;o.data.materials.append(m);return o
def bevel(o,b=.004):
    mo=o.modifiers.new('Worn rounded edges','BEVEL');mo.width=b;mo.segments=2
    mo=o.modifiers.new('Split face normals','WEIGHTED_NORMAL');mo.keep_sharp=True
def box(n,loc,dims,m,b=.004,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.scale=dims;o.rotation_euler.z=rot;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);assign(o,n,m);bevel(o,b);return o
def cyl(n,loc,r,h,m,axis='z',verts=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=h,location=loc);o=bpy.context.object
    if axis=='x':o.rotation_euler.y=pi/2
    elif axis=='y':o.rotation_euler.x=pi/2
    assign(o,n,m);bevel(o,.0015)
    for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
    return o
def tube(n,pts,r,m):
    d=bpy.data.curves.new(n,'CURVE');d.dimensions='3D';d.resolution_u=5;d.bevel_depth=r;d.bevel_resolution=1;d.use_fill_caps=True
    s=d.splines.new('BEZIER');s.bezier_points.add(len(pts)-1)
    for p,v in zip(s.bezier_points,pts):p.co=v;p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);o.data.materials.append(m);return o
