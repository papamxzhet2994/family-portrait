import bpy,sys,math,json,hashlib,numpy as np
from pathlib import Path
v=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.open_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V3.blend'))
o=bpy.data.objects['Relaxed zip hoodie'];rig=bpy.data.objects['Sonya_Rig'];body=bpy.data.objects['Anatomical head, neck and hands']
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def digest(o):return hashlib.sha256(np.asarray([tuple(v.co) for v in o.data.vertices],dtype=np.float64).tobytes()).hexdigest()
original={a.name:digest(a) for a in bpy.context.scene.objects if a.type=='MESH' and a!=o};bones={b.name:[list(r) for r in b.matrix_local] for b in rig.data.bones}
# Shape the original cotton hood, not the human: lower the wing-like folded rim
# and draw it nearer to the neckline. Maintain arms/cuffs and skin clearance.
mx=0
for vert in o.data.vertices:
 p=vert.co.copy();x,y,z=p; w={o.vertex_groups[g.group].name:g.weight for g in vert.groups}
 arm=sum(val for name,val in w.items() if any(t in name for t in ('Arm','Hand','Shoulder')))
 torso=1-smooth(arm/.20)
 waist=math.exp(-((z-1.025)/.100)**2)*torso
 p.x*=1-.065*waist
 hem=smooth((.94-z)/.13)*torso;p.z+=.028*hem
 hood=smooth((z-1.32)/.10)*smooth((abs(x)-.085)/.075)*torso
 p.z-=.028*hood;p.x*=1-.13*hood
 mx=max(mx,(p-vert.co).length);vert.co=p
o.data.update()
m=o.data.materials[0];nt=m.node_tree;tex=nt.nodes.get('DiffuseTexture');src=tex.image;w,h=src.size;px=np.empty(w*h*4,dtype=np.float32);src.pixels.foreach_get(px);rgba=px.reshape(h,w,4);lum=rgba[:,:,:3]@np.array([.2126,.7152,.0722]);mask=np.clip((.46-lum)/.22,0,1);out=rgba.copy()
# Soft dusty rose-brown cotton, dark zipper preserved with the same atlas.
# Retain small local weave luminance instead of a flat solid recolor.
base=np.array([.49,.292,.285]);variation=np.clip(.76+(lum-.078)*3.2,.72,1.21);color=base[None,None,:]*variation[:,:,None]
out[:,:,:3]=color*mask[:,:,None]+rgba[:,:,:3]*(1-mask[:,:,None]);out[:,:,:3]=np.clip(out[:,:,:3],0,1)
new=bpy.data.images.new('Sonya_DustyRoseCotton',width=w,height=h,alpha=True);new.pixels.foreach_set(out.ravel());new.file_format='PNG';new.filepath_raw=str(v/'Source'/'Sonya_DustyRoseCotton.png');new.save();tex.image=new;nt.nodes.get('AlphaMapTexture').image=new
shirt=bpy.data.materials['Sonya_CottonTee'];bs=next(n for n in shirt.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.67,.57,.45,1)
assert original=={a.name:digest(a) for a in bpy.context.scene.objects if a.type=='MESH' and a!=o};assert bones=={b.name:[list(r) for r in b.matrix_local] for b in rig.data.bones}
(v/'Source'/'style_audit.json').write_text(json.dumps({'unchanged_meshes':original,'unchanged_bones':len(bones),'max_hoodie_delta_m':mx},indent=2));bpy.ops.file.pack_all();bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V4.blend'),compress=True);print('COMPLETE',mx)
