"""Bake the approved workwear Adam into the stable YoungMan runtime rig."""
import argparse
from pathlib import Path
import math
import sys
import bpy
import numpy as np
from mathutils import Vector

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
sys.path.insert(0,str(HERE.parent/'AdamRebuild'))
import build_adam as old
from portrait import Portrait
from workwear import clothes
from blender_stage import setup

old.P.update({
    'skin':'b68e79','warm':'b48972','eye':'c3bdad','eyeShadow':'a7988a','iris':'51443b','teeth':'bdb19a',
    'canvas':'655247','canvasHem':'766155','canvasShadow':'53433c','canvasLining':'4d433d',
    'canvasCollar':'735d49','canvasPocket':'5a493f','button':'302b28','buttonRim':'63574e',
    'thread':'877462','thickGrey':'787470','hoodie':'888887','hoodShade':'6e6c6b','hoodLace':'aaa096',
    'denimSeam':'635d55','denimShadow':'363638','charcoalDenim':'494747','highTop':'3c3734',
    'scalp':'302720','scalpDeep':'221d1b','strandA':'34271f','strandB':'30241e','strandC':'3a2a22','strandFine':'3b2a22',
    'red':'9e3332','redLight':'b6493f','redDark':'71292a','metal':'77706c'
})
old.P_IDX={k:i for i,k in enumerate(old.P)}
assert len(old.P)<64

class Mesh(old.Mesh):
    def __init__(self):
        super().__init__()
        self.deltas={}
        self.extra={}
        self.hair_flow={}
    def atlas_face(self,ids,kind,uv,smooth):
        self.extra[len(self.f)]=(kind,uv)
        self.face(ids,'skin',smooth)
    def lock_strip(self,ids,kind,uv):
        self.hair_flow[len(self.f)]=(kind,uv)
        self.face(ids,kind,True)
    def make(self,name,mat,rig=None):
        ob=super().make(name,mat,rig)
        layer=ob.data.uv_layers.active.data
        for pol in ob.data.polygons:
            if pol.index in self.hair_flow:
                kind,uv=self.hair_flow[pol.index]
                k=old.P_IDX[kind]
                for li,(u,v) in zip(pol.loop_indices,uv):
                    layer[li].uv=((k%8+.047+.902*u)/16,(k//8+.045+.913*v)/16)
            elif pol.index in self.extra:
                kind,uv=self.extra[pol.index]
                offx,offy={'skinmap':(.5,0),'browmap':(.5,.5)}[kind]
                for li,(u,v) in zip(pol.loop_indices,uv):
                    layer[li].uv=(offx+.012+.475*float(u),offy+.012+.475*float(v))
            elif self.c[pol.index] in FABRIC:
                color=self.c[pol.index]
                i=old.P_IDX[color]
                a,b=i%8,i//8
                for li in pol.loop_indices:
                    p=self.p[ob.data.loops[li].vertex_index]
                    # Stable projection along the garment rather than per-polygon projection;
                    # fine weave, patches and fading should remain fixed while the hero moves.
                    u=.5+.36*math.sin(math.atan2(p.x-.004,-p.y+.054))+.09*math.sin(5.1*p.z)
                    v=(p.z-.01)/1.58
                    layer[li].uv=((a+.06+.88*old.sat(u))/16,(b+.06+.88*old.sat(v))/16)
        return ob

FABRIC={'canvas','canvasHem','canvasShadow','canvasLining','canvasCollar','canvasPocket','hoodie',
        'hoodShade','thickGrey','charcoalDenim','denimShadow','denimSeam','highTop'}

def atlas(out,system,portrait):
    # Packed 2k atlas: author-painted colour swatches in lower left, skin in lower right,
    # brow masks in upper right. Padding prevents bleed between blocks.
    n=2048
    art=np.ones((n,n,4),np.float32)
    art[:,:,:3]=(.26,.208,.18)
    rng=np.random.default_rng(74441)
    xp,yp=np.meshgrid(np.linspace(0,1,128,dtype=np.float32),np.linspace(0,1,128,dtype=np.float32))
    for label,idx in old.P_IDX.items():
        a,b=idx%8,idx//8
        hue=np.array([int(old.P[label][i:i+2],16)/255 for i in (0,2,4)],np.float32)
        cloth=label in FABRIC
        wobble=np.cos(xp*8.2+yp*4.6)*np.sin(xp*10.4-yp*7.7)
        fleck=np.cos(xp*26.7+yp*18)*np.sin(yp*24+xp*6)
        stain=.045*wobble+.014*fleck if cloth else .012*wobble
        weave=(np.sin(xp*128*pi2())*np.sin(yp*118*pi2()))*.029 if cloth else .003
        grain=rng.normal(0,.023 if cloth else .010,(128,128))
        pale=(.032*(.5-abs(yp-.62))*np.cos((xp-.5)*7.1)) if label in ('canvas','charcoalDenim') else 0
        data=np.clip(hue[None,None,:]+(stain+weave+grain+pale)[:,:,None],.035,.96)
        if label.startswith(('strand','scalp')):
            # Broad painted streaks and narrow grooves run along the lock.
            wavex=xp+.034*np.sin(yp*6.2)+.012*np.sin(yp*12.7)
            fibers=.040*np.cos(wavex*98)+.021*np.sin(wavex*209)+.010*np.sin(wavex*337+yp*.85)
            width=.027*np.cos((xp-.32)*9.1)-.023*yp**4
            material=grain*.30+fibers+width
            data=np.clip(hue[None,None,:]+material[:,:,None],.030,.46)
        art[b*128:(b+1)*128,a*128:(a+1)*128,:3]=data
    skin=system/'skins/young_caucasian_male2/young_lightskinned_male_diffuse2.png'
    t=972
    for name,p,x,y in [('skin',skin,1049,25),('brow',system/'eyebrows/eyebrow003/eyebrow003.png',1049,1049)]:
        im=bpy.data.images.load(str(p),check_existing=False)
        im.scale(t,t)
        raw=np.empty(t*t*4,np.float32)
        im.pixels.foreach_get(raw)
        raw=raw.reshape(t,t,4)
        if name=='skin':
            lum=raw[:,:,:3].mean(axis=2)
            raw[:,:,:3]=np.clip(raw[:,:,:3]*.71+lum[:,:,None]*.23+np.array((-.021,-.015,-.004)),.075,.94)
            raw=portrait.paint_skin(raw)
            raw[:,:,3]=1
        else:
            lum=raw[:,:,:3].mean(axis=2)
            raw[:,:,:3]=np.clip(lum[:,:,None]*np.array((.42,.34,.29))+np.array((.060,.043,.039)),.045,.48)
            raw[:,:,3]*=.87
        art[y:y+t,x:x+t]=raw
        # Bleed edge colors below the alpha cutoff for cleaner mips.
        for i in range(1,10):
            art[y-i,x:x+t]=raw[0]
            art[y+t+i-1,x:x+t]=raw[-1]
            art[y:y+t,x-i]=raw[:,0]
            art[y:y+t,x+t+i-1]=raw[:,-1]
        bpy.data.images.remove(im)
    im=bpy.data.images.new('Adam Workwear Atlas',n,n,alpha=True)
    im.pixels.foreach_set(art.ravel())
    im.filepath_raw=str(out);im.file_format='PNG';im.save();im.pack()
    mat=bpy.data.materials.new('Adam_Rebuild_Surface')
    mat.use_nodes=True
    nd=mat.node_tree.nodes
    surface=nd.get('Principled BSDF')
    surface.inputs['Roughness'].default_value=.84
    tx=nd.new('ShaderNodeTexImage'); tx.image=im
    mat.node_tree.links.new(tx.outputs['Color'],surface.inputs['Base Color'])
    cutoff=nd.new('ShaderNodeMath');cutoff.operation='GREATER_THAN';cutoff.inputs[1].default_value=.34
    mat.node_tree.links.new(tx.outputs['Alpha'],cutoff.inputs[0])
    mat.node_tree.links.new(cutoff.outputs[0],surface.inputs['Alpha'])
    return mat

def pi2():return math.pi*2

def collar_headphones():
    m=Mesh()
    chest='Chest'
    tee=[(.007+.119*math.cos(t),-.036+.130*math.sin(t),1.451+.051*math.sin(t))
         for t in (math.pi*i/24 for i in range(25))]
    m.tube(tee,[(.0074,.0188)]*len(tee),10,chest,'red',smooth=True)
    foam=[(x*.977,y,z-.007) for x,y,z in tee[2:-2]]
    m.tube(foam,[(.0050,.0165)]*len(foam),9,chest,'foam',smooth=True)
    for side in (-1,1):
        center=Vector((.008+side*.118,-.048,1.4005))
        n=Vector((side*.83,-.53,.14)).normalized()
        vert=(Vector((0,0,1))-n*n.z).normalized()
        tang=vert.cross(n).normalized()
        build=[
          (-.023,.024,.034,'foam'),(-.021,.030,.041,'foam'),(-.016,.031,.043,'foam'),
          (-.010,.030,.042,'redDark'),(-.005,.031,.042,'red'),
          (.006,.030,.041,'redLight'),(.012,.029,.039,'red'),
          (.016,.023,.032,'redDark'),(.018,.021,.029,'plastic')]
        rl=[]
        for step,rx,rz,col in build:
            rl.append([m.v(center+n*step+rx*math.cos(t)*tang+rz*math.sin(t)*vert,chest)
                       for t in (2*math.pi*j/22 for j in range(22))])
        m.loft(rl,lambda i,j:build[i][3],True)
        yz=(center+vert*.030+n*.011)
        attach=(side*.118+.007,-.035,1.461)
        m.tube([attach,(yz.x,yz.y,yz.z+.014),tuple(yz)],[(.010,.009),(.010,.012),(.011,.013)],8,chest,'plastic',smooth=True)
        for t in (-1,1):
            s=center+n*.017+vert*.009*t
            m.ell(s,(.004,.003,.004),10,5,chest,'metal',smooth=True)
    cable=[(-.103,-.063,1.364),(-.088,-.079,1.327),(-.064,-.074,1.280),
           (-.049,-.077,1.232),(-.041,-.078,1.184),(-.052,-.077,1.124),
           (-.046,-.074,1.071),(-.019,-.068,1.029),(-.007,-.064,1.021)]
    w=[old.blend('Chest','Spine',1-old.sm(1.02,1.24,z)) for x,y,z in cable]
    m.tube(cable,[(.00245,.00245)]*len(cable),8,w,'wire',smooth=True)
    return m

def main():
    p=argparse.ArgumentParser(description=__doc__)
    for name in ('rig','data','system','output'):p.add_argument('--'+name,required=True,type=Path)
    a=p.parse_args(sys.argv[sys.argv.index('--')+1:])
    a.output=a.output.resolve();a.output.mkdir(exist_ok=True,parents=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps=30
    bpy.context.scene.unit_settings.system='METRIC'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.import_scene.fbx(filepath=str(a.rig.resolve()),use_anim=True)
    rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
    for o in list(bpy.data.objects):
        if o.type=='MESH':
            d=o.data;bpy.data.objects.remove(o,do_unlink=True)
            if d.users==0:bpy.data.meshes.remove(d)
    for coll in (bpy.data.materials,bpy.data.images):
        for d in list(coll):
            if d.users==0:coll.remove(d)
    for action in bpy.data.actions:action.use_fake_user=True
    rig.animation_data_clear()
    for b in rig.pose.bones:b.matrix_basis.identity()
    bpy.context.view_layer.update()
    portrait=Portrait(a.data,a.system)
    mat=atlas(a.output/'Adam_Rebuild_Atlas.png',a.system,portrait)
    model=clothes(Mesh,old.blend,old.sm)
    portrait.append(model)
    body=model.make('Body',mat,rig)
    body.shape_key_add(name='Basis')
    for name in ('Blink','Fear','Anger','Scream','Hurt','Phone Smile','Mutation_ThroatTension',
                 'Mutation_JawDistention','Mutation_SunkenCheeks'):
        key=body.shape_key_add(name=name)
        for i,d in model.deltas[name].items(): key.data[i].co+=d
    # Keep separately authored wearing/handheld pivot; lower cup housing tilts inward around hood.
    neck=collar_headphones().make('Neck_Headphones',mat,rig)
    worn=old.headphones(True).make('Adam_Headphones_Worn',mat)
    for face in worn.data.polygons: face.use_smooth=True
    for v in worn.data.vertices:
        x,y,z=v.co
        inset=.008*(1-old.sm(-.056,.080,z))*old.sm(.065,.105,abs(x))
        v.co.x-=math.copysign(inset,x)
    old.export(a.output/'AdamMeshDonor.fbx',[rig,body,neck])
    old.export(a.output/'AdamHeadphonesWorn.fbx',[worn])
    author={}
    for i,face in enumerate(model.f):
        col=model.c[i]
        if i in model.hair_flow or col.startswith(('strand','scalp')):
            label='EDIT · Hair'
        elif i in model.extra:
            label='EDIT · Skin / hands'
        elif col in {'eye','eyeShadow','iris','black','teeth','tongue'}:
            label='EDIT · Teeth and eyes'
        else:
            label='EDIT · Clothing'
        author.setdefault(label,set()).update(face)
    setup(body,rig,neck,worn,author)
    bpy.ops.wm.save_as_mainfile(filepath=str(a.output/'AdamWorkwear.blend'),compress=True)

if __name__=='__main__':main()
