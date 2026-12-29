"""Original 4-tile eight original dual tape editor material atlas tiles atlas."""
import numpy as np,sys,zlib,struct; from math import pi
from pathlib import Path
out=Path(sys.argv[1]);N=512
rng=np.random.default_rng(479134)
Y,X=np.mgrid[0:N,0:N].astype(float)
def noise(n,m=None):
    if m is None:m=n
    a=rng.uniform(-1,1,(m,n));x=np.linspace(0,n-1,N);y=np.linspace(0,m-1,N)
    mid=np.array([np.interp(x,np.arange(n),r) for r in a])
    return np.array([np.interp(y,np.arange(m),r) for r in mid.T]).T
def png(path,arr):
    arr=np.uint8(np.clip(arr,0,255));h,w,c=arr.shape
    def chunk(t,p):return struct.pack('>I',len(p))+t+p+struct.pack('>I',zlib.crc32(t+p)&0xffffffff)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if c==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in arr),6))+chunk(b'IEND',b''))
base=np.zeros((N*2,N*4,3));normal=np.zeros_like(base);metal=np.zeros((N*2,N*4,4))


spec=[([78,44,28],0,.22),([43,32,22],0,.12),([99,75,45],0,.21),
      ([38,76,33],0,.45),([37,70,30],0,.47),([59,99,39],0,.42),
      ([58,97,48],0,.48),([85,118,52],0,.41)]
for k,(tint,me,sm) in enumerate(spec):
    lo=noise(6);med=noise(24);hi=noise(128);grit=noise(255)
    tint=np.array(tint)
    wear=7*lo+4.5*med+3*hi+1.4*grit
    h=med*.006+hi*.003+grit*.003
    if k==0:
        stripes=2.2*np.sin(Y*.29)+1.2*np.sin(Y*.91)
        mineral=(lo+.4*med>.57)
        wear+=stripes+mineral*8+noise(17,5)*4
        h+=stripes*.001+mineral*.008
    elif k==1:
        wear+=hi*12+grit*9
        h+=hi*.012
    elif k==2:
        fiber=np.sin(X*.25+lo*2)+.4*np.sin(X*.91)
        wear+=fiber*7;h+=fiber*.006
    else:
        # Primary and delicate curved second-order veins, anchored to
        # the longitudinal UV centerline, same on both leaf sides.
        xx=abs(X-N/2)/(N/2); yy=Y/N
        main=np.exp(-((X-N/2)/2.4)**2)*(0.65+.35*yy)
        secondary=np.exp(-((np.sin((yy-.18*xx-.03*np.sin(xx*pi))*7*pi))/.055)**2)*xx*(1-xx)
        wear+=main*20+secondary*13 + 5*(1-xx)+3*lo
        h+=main*.016+secondary*.012
    color=tint[None,None,:]+wear[...,None]
    iy=(1-k//4)*N;ix=(k%4)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'FicusAlbedo.png',base);png(out/'FicusNormal.png',normal);png(out/'FicusMetallic.png',metal[::2,::2])
