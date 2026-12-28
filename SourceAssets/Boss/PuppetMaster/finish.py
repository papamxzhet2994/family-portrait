"""PBR / second edition. Original procedural 2k atlas for the Clockmaker. Run from build.py in Blender."""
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
    # Each tile corresponds to one physical finish. Tile 2 is the unrolled mask.
    colors=[('64341d',.02,.46), ('381b16',.02,.5), ('e6ccaa',0,.52), ('956235',.77,.505),
        ('4b161c',0,.16),('202327',0,.24),('101010',.18,.87),('842f26',.01,.44),
        ('c2a179',0,.15),('391f14',0,.4),('b8ad96',.92,.74),('4c3021',.62,.37),
        ('160d10',0,.14),('dec5a1',0,.48),('390f18',0,.21),('b78d59',.54,.58)]
    maps=[np.zeros((n*4,n*4,c),np.uint8) for c in (3,3,4)]
    for k,(hexcode,m,s) in enumerate(colors):
        base=np.array(list(bytes.fromhex(hexcode)))
        cloud=noise(4)*.58+noise(17)*.4+noise(45)*.26+noise(98)*.16+noise(160)*.09
        grit=rng.standard_normal((n,n))
        stain=np.clip(-cloud-.22,0,1)
        tint=cloud*.225+grit*.075
        h=cloud*.57+grit*.075
        oxide=np.zeros_like(x)
        if k in (0,1,9):
            phase=x*262+9*noise(4)+4*noise(16,6)
            grain=np.sin(phase)+.47*np.cos(phase*3.13)+noise(5,134)
            tint+=grain*.12;h+=grain*.36
        if k in (4,5,8,14):
            cloth=np.sin(643*x+2*np.sin(360*y))*.65+np.cos(634*y+3*np.cos(418*x))*.6
            tint+=cloth*.112+grit*.086;h+=cloth*.37+grit*.16
            # A worn woven lozenge with four leaves in the cut velvet.
            u=(x*9+.1*cloud)%1-.5;v=(y*11+.07*cloud)%1-.5
            edge=np.abs(u)+np.abs(v)
            damask=np.exp(-((edge-.43)*29)**2)+.55*np.exp(-((np.hypot(abs(u)-.095,abs(v)-.095)-.089)*42)**2)
            if k in (4,5,14):
                tint+=damask*.24;h+=damask*.32
                tint-=.37*stain**2
            if k==8:
                holes=np.exp(-((np.hypot(u,v)-.34)*12)**2)
                tint-=.37*holes;h-=.19*holes
        if k in (2,7,13):
            # Fine network of firing cracks under the clear glaze.
            a=x*12+noise(18)*.14+noise(64)*.061+grit*.008
            b=y*10+noise(20)*.17+noise(66)*.051+grit*.008
            ix=np.floor(a).astype(int);iy=np.floor(b).astype(int)
            ux=rng.random((24,24));uy=rng.random((24,24))
            d1=np.full_like(x,20);d2=d1.copy()
            for dx in [-1,0,1]:
                for dy in [-1,0,1]:
                    i=ix+dx;j=iy+dy
                    dd=(a-i-ux[i,j])**2+(b-j-uy[i,j])**2
                    d2=np.minimum(d2,np.maximum(dd,d1));d1=np.minimum(dd,d1)
            cracks=np.exp(-43*(d2-d1))*(.47+.53*stain)
            tint=tint*.62-.43*cracks-.29*stain**2;h-=cracks*.87
            if k==2:
                theta=(x-.5)*2*pi/.93
                xx=np.sin(theta)*.39;yy=(y-.035)/.93*.714-.311
                front=np.maximum(0,np.cos(theta))
                socket=np.exp(-((abs(xx)-.159)/.138)**2-((yy-.029)/.118)**2)
                mouth=np.exp(-((yy+.14-.07*(xx/.246)**2)/.048)**2)*(abs(xx)<.28)
                streak=np.exp(-((abs(xx)-.19+noise(9)*.004)/.028)**2-((yy+.05)/.1)**2)
                tint-=front*(.76*socket+.24*streak+.57*mouth)
        if k==6:
            tint*=.05;h*=.025
        if m>.4:
            wear=noise(7,149)
            scratch=np.maximum(0,wear-1.6)
            tint+=scratch*.26-stain*.29
            h-=scratch*.39
            oxide=np.clip(stain*1.18-.31,0,.78)
        dye=base*(1+tint[...,None])
        if k in (3,10,11,15):
            dye=dye*(1-oxide[...,None])+np.array([41,68,59])*oxide[...,None]
        dy,dx=np.gradient(h)
        normal=np.stack([-dx,-dy,np.ones_like(h)],axis=-1)
        normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
        surface=np.stack([m*(1-.83*oxide),1-.26*stain,np.zeros_like(x),s+(.066*cloud-.05*grit)*(.12 if k==6 else 1)],axis=-1)
        for data,pixels in zip(maps,(dye,127.5*(1+normal),surface*255)):
            u=k%4*n;v=k//4*n
            data[v:v+n,u:u+n]=np.clip(pixels,0,255).astype('uint8')
    for data,tag in zip(maps,['Color','Normal','Surface']):
        png(out/('Clockmaker'+tag+'.png'),data)

def finish(out):
    import bpy
    if publish or not all((out/('Clockmaker'+tag+'.png')).exists() for tag in ('Color','Normal','Surface')):atlas(out)
    m=bpy.data.materials.new('Clockmaker | Craquelure, velvet and oxidised brass')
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
        im.filepath="//Clockmaker"+tag+".png"
        if i==0:link(tex.outputs[0],bs.inputs['Base Color'])
        if i==1:
            normal=node('ShaderNodeNormalMap',-520,90)
            normal.inputs['Strength'].default_value=.9
            link(tex.outputs[0],normal.inputs['Color']);link(normal.outputs[0],bs.inputs['Normal'])
        if i==2:
            sep=node('ShaderNodeSeparateColor',-510,-210)
            link(tex.outputs[0],sep.inputs[0]);link(sep.outputs[0],bs.inputs['Metallic'])
            inv=node('ShaderNodeMath',-500,-400);inv.operation='SUBTRACT';inv.inputs[0].default_value=1
            link(tex.outputs['Alpha'],inv.inputs[1]);link(inv.outputs[0],bs.inputs['Roughness'])
    return m
