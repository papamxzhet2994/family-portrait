"""Original procedural 2k atlas for the Clockmaker. Run from build.py in Blender."""
import numpy as np
import struct,zlib
from math import pi

def png(path,arr):
    def chunk(tag,data):
        return struct.pack('!I',len(data))+tag+data+struct.pack('!I',zlib.crc32(tag+data))
    h,w,c=arr.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!IIBBBBB',w,h,8,2 if c==3 else 6,0,0,0))+
        chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in arr[::-1]),5))+chunk(b'IEND',b''))

def atlas(out):
    n=512
    rng=np.random.default_rng(108)
    x,y=np.meshgrid(np.arange(n)/n,np.arange(n)/n)
    def noise(s,t=0):
        t=t or s
        a=rng.standard_normal((s+1,t+1))
        i,j=(x*t).astype(int),(y*s).astype(int)
        u,v=x*t-i,y*s-j
        u=u*u*(3-2*u);v=v*v*(3-2*v)
        return (a[j,i]*(1-u)+a[j,i+1]*u)*(1-v)+(a[j+1,i]*(1-u)+a[j+1,i+1]*u)*v
    # sRGB base, metalness and smoothness
    colors=[('6d3420',0,.42),('b57a44',0,.38),('e7d4ad',0,.54),('b48646',.93,.64),
        ('77202b',0,.23),('203637',0,.26),('191619',.06,.53),('aa4233',0,.43),
        ('d3b88a',0,.19),('473026',0,.32),('c3b38b',.86,.71),('49362b',.64,.42),
        ('284c49',.48,.31),('f9edcf',0,.62),('260d13',0,.25),('c89150',0,.49)]
    maps=[np.zeros((n*4,n*4,c),np.uint8) for c in (3,3,4)]
    for k,(hexcode,m,s) in enumerate(colors):
        base=np.array(list(bytes.fromhex(hexcode)))
        cloud=noise(5)*.57+noise(17)*.32+noise(57)*.23
        grit=rng.standard_normal((n,n))
        stain=np.clip(-cloud-.4,0,1)
        tint=cloud*.097+grit*.031
        h=cloud*.44+grit*.04
        if k in (0,1,9,15):
            phase=x*255+7*noise(4)+3*noise(10,21)
            grain=np.sin(phase)+.47*np.cos(phase*3.13)+noise(5,134)
            tint+=grain*.084;h+=grain*.22
        if k in (4,5,8,14):
            cloth=np.sin(643*x+2*np.sin(360*y))*.65+np.cos(634*y+3*np.cos(418*x))*.6
            tint+=cloth*.067+grit*.033;h+=cloth*.205
        if k in (2,7,13):
            crack=np.clip(1-np.abs(noise(6)+noise(23)*.12+noise(114)*.025)*46,0,1)
            tint-=.28*crack+.05*cloud+.035*stain
            h-=crack*.59
        if m>.4:
            wear=noise(8,157)
            scratch=np.maximum(0,wear-1.6)
            tint+=scratch*.26-stain*.16
            h-=scratch*.39
        dye=base*(1+tint[...,None])
        if k in (3,10,11):
            oxide=np.clip(stain*1.52-.6,0,.81)[...,None]
            dye=dye*(1-oxide)+np.array([44,79,67])*oxide
        dy,dx=np.gradient(h)
        normal=np.stack([-dx,-dy,np.ones_like(h)],axis=-1)
        normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
        surface=np.stack([m*(1-.56*stain),1-.26*stain,np.zeros_like(x),s+.075*cloud-.06*grit],axis=-1)
        for data,pixels in zip(maps,(dye,127.5*(1+normal),surface*255)):
            u=k%4*n;v=k//4*n
            data[v:v+n,u:u+n]=np.clip(pixels,0,255).astype('uint8')
    for data,tag in zip(maps,['Color','Normal','Surface']):
        png(out/('Clockmaker'+tag+'.png'),data)

def finish(out):
    import bpy
    atlas(out)
    m=bpy.data.materials.new('Clockmaker | aged porcelain, walnut and oxblood')
    m.use_nodes=True
    nodes=m.node_tree.nodes; link=m.node_tree.links.new
    bs=next(a for a in nodes if a.type=='BSDF_PRINCIPLED')
    def node(t,x,y):
        a=nodes.new(t);a.location=(x,y);return a
    for i,tag in enumerate(['Color','Normal','Surface']):
        tex=node('ShaderNodeTexImage',-885,480-360*i)
        im=bpy.data.images.load(str(out/('Clockmaker'+tag+'.png')))
        if i: im.colorspace_settings.name='Non-Color'
        if i==2: im.alpha_mode='CHANNEL_PACKED'
        im.pack();tex.image=im
        if i==0:link(tex.outputs[0],bs.inputs['Base Color'])
        if i==1:
            normal=node('ShaderNodeNormalMap',-520,90)
            normal.inputs['Strength'].default_value=.73
            link(tex.outputs[0],normal.inputs['Color']);link(normal.outputs[0],bs.inputs['Normal'])
        if i==2:
            sep=node('ShaderNodeSeparateColor',-510,-210)
            link(tex.outputs[0],sep.inputs[0]);link(sep.outputs[0],bs.inputs['Metallic'])
            inv=node('ShaderNodeMath',-500,-400);inv.operation='SUBTRACT';inv.inputs[0].default_value=1
            link(tex.outputs['Alpha'],inv.inputs[1]);link(inv.outputs[0],bs.inputs['Roughness'])
    return m
