import bpy, math, sys, os, re, json,subprocess
from mathutils import Vector,Matrix,Quaternion
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait';base=root+r'\Builds\FP_DotIntroLatestApproved_20261230'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)));origin=Vector((0,0,4.90))
raw=subprocess.check_output(['git','-C',base,'show','d0cac410:Assets/_Game/Floors/ChildhoodII/Rooms/ch2-static-archive.prefab'],text=True,encoding='utf-8')
blocks=re.split(r'(?m)(?=^--- !u!)',raw)
records=[];lookup={}
for b in blocks:
    if b.startswith(('--- !u!4 ','--- !u!33 ','--- !u!23 ','--- !u!65 ')):
        g=re.search(r'm_GameObject: \{fileID: (\d+)\}',b)
        if g:
            typ,fileid=re.match(r'--- !u!(\d+) &(\d+)',b).groups();lookup.setdefault(g[1],{})[typ]=(fileid,b)
names=('Bent TV trolley','Monitor casing','Clouded CRT glass','Dead scan line')
for b in blocks:
    if not b.startswith('--- !u!1 '):continue
    nm=re.search(r'(?m)^  m_Name: (.*)$',b)
    if not nm:continue
    name=nm[1]
    if name not in names and not name.startswith('Calibrated phosphor '):continue
    gid=re.match(r'--- !u!1 &(\d+)',b)[1];t=lookup[gid]['4'][1]
    assert set(lookup[gid])=={'4','33','23'}
    def read(field,n):
        values=re.search(r'm_Local'+field+r': \{x: ([^,]+), y: ([^,]+), z: ([^,}]+)'+(r', w: ([^}]+)' if n==4 else '')+r'\}',t)
        return [float(v) for v in values.groups()]
    pos=read('Position',3);rot=read('Rotation',4);scale=read('Scale',3)
    records.append(dict(name=name,id=gid,pos=pos,rot=rot,scale=scale,transform=lookup[gid]['4'][0],filter=lookup[gid]['33'][0],renderer=lookup[gid]['23'][0],collider=False))
assert [sum(x['name']==n for x in records) for n in names]==[4,4,4,12]
assert sum(x['name'].startswith('Calibrated phosphor ') for x in records)==4
ghostpath=os.path.join(base,'Assets/_Game/Floors/ChildhoodII/SetDressing/Clouded CRT test bars.png')
ghost=bpy.data.images.load(ghostpath);ghost.pack()
def srgb(v):return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def oldmat(name,rgb):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*[srgb(x) for x in rgb],1);p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=.88;return m
legacy_mats={'Bent TV trolley':oldmat('Existing Cold cast iron',(.19,.235,.252)),'Monitor casing':oldmat('Existing Tarnished black',(.128,.14,.146)),'Clouded CRT glass':oldmat('Existing Window silver',(.54,.67,.73))}
legacy_mats['Dead scan line']=legacy_mats['Bent TV trolley']
oldghost=bpy.data.materials.new('Existing Clouded CRT test bars (unlit)');oldghost.use_nodes=True;nt=oldghost.node_tree;nt.nodes.clear();q=nt.nodes.new('ShaderNodeOutputMaterial');p=nt.nodes.new('ShaderNodeEmission');im=nt.nodes.new('ShaderNodeTexImage');im.image=ghost;nt.links.new(im.outputs['Color'],p.inputs['Color']);nt.links.new(p.outputs[0],q.inputs['Surface'])
old=[]
def qU(rot):return Quaternion((rot[3],rot[0],rot[1],rot[2]))
def setup(o,pos,quat,sc):
    o.location=M@(Vector(pos)-origin);o.rotation_mode='QUATERNION';o.rotation_quaternion=(M@quat.to_matrix()@M.transposed()).to_quaternion()
    o.scale=(sc[0],sc[2],sc[1])
# Reconstruct the exact old unit-cube visual geometry and exact authored transforms.
for r in records:
    n=r['name'];p=Vector(r['pos']);q=qU(r['rot']);sc=r['scale']
    if n.startswith('Calibrated phosphor '):
        # Curled print mesh source from ChildhoodIISetDressingAuthor.Sheet, exact mesh/UV.
        verts=[(-.46,-.5,.021),(.38,-.49,0),(.5,-.44,.014),(.47,.49,.018),(-.34,.5,-.013),(-.5,.34,.012),(.03,0,-.022)]
        faces=[]
        for i in range(6):j=(i+1)%6;faces.extend([(6,i,j),(6,j,i)])
        me=bpy.data.meshes.new('Existing Curled print mesh');me.from_pydata([M@Vector(v) for v in verts],[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(oldghost);uv=me.uv_layers.new(name='ScreenFadeUV')
        for f in me.polygons:
            for li in f.loop_indices:
                v=verts[me.loops[li].vertex_index];uv.data[li].uv=(v[0]+.5,v[1]+.5)
        # Actual parent Cold wall of CRT ghosts is yaw180, local origin zero.
        turn=Quaternion((0,1,0),pi);p=turn@p;q=turn@q;setup(o,p,q,sc)
    else:
        bpy.ops.mesh.primitive_cube_add(size=1);o=bpy.context.object;o.name=n;o.data.materials.append(legacy_mats[n]);setup(o,p,q,sc)
    old.append(o)
# Import actual approved models. No new mesh detail or duplicated texture files.
crtpath=os.path.join(base,'Assets/_Game/Art/Environment/VintageCRT')
standpath=os.path.join(base,'Assets/_Game/Resources/ChildhoodIFurniture/TelevisionStand')
def texture_material(m,folder,albedo,mask=None,normal=None,rough=.7):
    m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();p=nt.nodes.new('ShaderNodeBsdfPrincipled');q=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Roughness'].default_value=rough
    im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(folder,albedo));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
    if mask:
        su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(folder,mask));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
        inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
    if normal:
        nm=nt.nodes.new('ShaderNodeTexImage');nm.image=bpy.data.images.load(os.path.join(folder,normal));nm.image.colorspace_settings.name='Non-Color';nm.image.pack();node=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(nm.outputs['Color'],node.inputs['Color']);nt.links.new(node.outputs[0],p.inputs['Normal'])
    return p
bpy.ops.import_scene.fbx(filepath=os.path.join(crtpath,'FamilyCRT.fbx'))
crt=[o for o in bpy.context.selected_objects if o.type=='MESH'];assert [o.name for o in crt]==['Cabinet','ScreenGlass'] or set(o.name for o in crt)=={'Cabinet','ScreenGlass'}
for o in crt:
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for m in o.data.materials:
        if 'ScreenGlass' in m.name:
            # Existing ghost image occupies the original full 0..1 ScreenVideoUV, so it
            # is mapped on the actual curved glass itself; no detached print/scanline geometry.
            m.name='FP_CH2_ArchiveCRT_Glass';m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();p=nt.nodes.new('ShaderNodeBsdfPrincipled');q=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Roughness'].default_value=.252
            im=nt.nodes.new('ShaderNodeTexImage');im.image=ghost;nt.links.new(im.outputs['Color'],p.inputs['Base Color']);nt.links.new(im.outputs['Color'],p.inputs['Emission Color']);p.inputs['Emission Strength'].default_value=.15
        else:texture_material(m,crtpath,'FamilyCRT_BaseColor.png','FamilyCRT_Mask.png','FamilyCRT_Normal.png',.55)
bpy.ops.import_scene.fbx(filepath=os.path.join(standpath,'Model.fbx'));stand=next(o for o in bpy.context.selected_objects if o.type=='MESH')
bpy.ops.object.select_all(action='DESELECT');stand.select_set(True);bpy.context.view_layer.objects.active=stand;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
texture_material(stand.data.materials[0],standpath,'ConsoleAlbedo.png','ConsoleSurface.png',None,.8)
def fit(parts,target,bottom):
    vertices=[v.co for o in parts for v in o.data.vertices]
    lo=[min(v[i] for v in vertices) for i in range(3)];hi=[max(v[i] for v in vertices) for i in range(3)]
    for o in parts:
        for v in o.data.vertices:
            v.co.x=(v.co.x-(hi[0]+lo[0])/2)/(hi[0]-lo[0])*target[0]
            v.co.y=(v.co.y-(hi[1]+lo[1])/2)/(hi[1]-lo[1])*target[1]
            v.co.z=(v.co.z-lo[2])/(hi[2]-lo[2])*target[2]+bottom
    return {'source_bounds':[lo,hi],'scale':[target[i]/(hi[i]-lo[i]) for i in range(3)],'bottom':bottom,'target':target}
standfit=fit([stand],(1.40,.86,.80),0)
crtfit=fit(crt,(1.20,.75,.96),.80)
after=[];mapping=[];cases=sorted([x for x in records if x['name']=='Monitor casing'],key=lambda x:x['pos'][0])
for i,r in enumerate(cases):
    # Existing casing yaw ≈180 because old glass was facing local +Z. New native FamilyCRT
    # actually faces -Z, so compensate 180° (preserving the exact OLD facing difference).
    q=qU(r['rot'])@Quaternion((0,1,0),pi)
    loc=Vector((r['pos'][0],0,r['pos'][2]))
    for o in [stand]+crt:
        if i==0:copy=o
        else:copy=o.copy();bpy.context.collection.objects.link(copy)
        copy.name=f'Archive {i+1} {o.name}'
        setup(copy,loc,q,(1,1,1));after.append(copy)
    mapping.append({'legacy_case_id':r['id'],'world_position_unity':list(loc),'legacy_quaternion':r['rot'],'fitted_quaternion':list(q)[1:]+[q.w]})
report={'rooms':['ch2-static-archive (old-save legacy only)'],'legacy_parts':records,'placements':mapping,'old_envelope':{'width':1.4,'depth':.86,'min_y':.08,'max_y':1.76},'new_envelope':{'width':1.4,'depth':.86,'min_y':0,'max_y':1.76},'stand_fit':standfit,'crt_fit':crtfit,'screen_overlay':'Existing Clouded CRT test bars.png mapped on exactly existing ScreenGlass ScreenVideoUV 0..1; original curved screen replaces floating overlay/scan lines; no texture duplication','axis':'Blender x,y,z -> target Unity x,z,-y; old casing yaw * Unity yaw180 to align actual -Z source screen with old front +Z of casing'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
# Save exact original/after geometry in one Blender scene, no Unity gameplay claim.
for o in old:o.hide_render=True
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'StaticArchiveCRTReuseCompare.blend'))
# Neutral localized studio floor. Real four positions and rotations, no invented decor.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Neutral review ground');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((p[0],0,.8))-l.location).to_track_quat('-Z','Y').to_euler()
for x in(-4.3,4.3):
    area('Key',(x-1,4,4.5),460,3,(1,.89,.73));area('Fill',(x+1,-1.5,3),220,2.7,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO'
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=12;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_percentage=100
for mode,az,el,scale,tx,ty,tz,rx,ry in [('PairThreeQuarter',72,24,3.55,4.2,.0,.83,1100,820),('AllFourGame52',86,52,12.0,0,0,.82,1600,760)]:
    a=math.radians(az);e=math.radians(el);target=Vector((tx,ty,tz));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*12;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.resolution_x=rx;sc.render.resolution_y=ry
    for label,before in [('Before',True),('After',False)]:
        for o in old:o.hide_render=not before
        for o in after:o.hide_render=before
        sc.render.filepath=os.path.join(out,'StaticArchiveCRT_'+mode+'_'+label+'.png');bpy.ops.render.render(write_still=True)
print('FP_STATIC_ARCHIVE_CRT',json.dumps({'legacy_parts':len(records),'placements':mapping,'stand_fit':standfit,'crt_fit':crtfit}))