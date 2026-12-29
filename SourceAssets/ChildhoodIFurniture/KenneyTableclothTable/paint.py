"""Original 4-tile varnished walnut / woven terracotta cloth / contrasting seam / dark carved wood atlas."""
import numpy as np,sys,zlib,struct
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
base=np.zeros((N*2,N*2,3));normal=np.zeros_like(base);metal=np.zeros((N*2,N*2,4))

for k in range(4):
    lo=noise(6);med=noise(24);hi=noise(128);grit=noise(255)
    if k in (0,3):
        warp=noise(10,4)*10 + 3*np.sin(Y*.014)
        grain=np.sin((X+warp)*.25)+.38*np.sin((X+warp)*.9)+.48*np.sin((X+warp)*2.1)
        pores=noise(220,13)
        tint=np.array([123,83,49] if k==0 else [85,56,35])
        wear=8*lo+5*med+3*hi+grain*(4 if k==0 else 2)+pores*3
        h=grain*.006+pores*.009+med*.007
        me=.0;sm=.29 if k==0 else .19
        # fine scratch lines and dull scuffs in the varnish.
        for i in range(30):
            cx,cy=rng.uniform(8,N-8,2);length=rng.uniform(8,28)
            mark=(abs(X-cx)<1)&(abs(Y-cy)<length)
            wear[mark]+=rng.uniform(4,10)
    elif k==1:
        tint=np.array([148,93,76])
        warp=np.sin(X*2*np.pi/4.7);weft=np.sin(Y*2*np.pi/4.5)
        weave=warp*.9+weft*.9
        # Faded low-contrast broad check, two contrasting woven borders.
        plaid=4*np.cos(X*2*np.pi/102)+3*np.cos(Y*2*np.pi/128)
        stripe=(np.exp(-((X-39)/4.5)**2)+np.exp(-((X-(N-40))/4.5)**2)+
                .60*np.exp(-((X-50)/2.0)**2)+.60*np.exp(-((X-(N-51))/2.0)**2))
        endstripe=np.exp(-((Y-22)/6.0)**2)+np.exp(-((Y-(N-23))/6.0)**2)
        wear=8*lo+5*med+weave+1.6*hi+plaid
        stain=np.clip(lo*.22+med*.1,0,.24)
        h=.003*warp+.003*weft+hi*.003+med*.003
        me=.0;sm=.13
    else:
        tint=np.array([122,73,54])
        weave=np.sin(Y*2*np.pi/5)*2
        wear=5*lo+2*med+weave+2*hi
        h=med*.004+hi*.003
        me=.0;sm=.16
    color=tint[None,None,:]+wear[...,None]
    if k==1:
        color+=stripe[...,None]*np.array([44,48,38])+endstripe[...,None]*np.array([23,24,17])
        color-=stain[...,None]*np.array([28,32,28])
    iy=(1-k//2)*N;ix=(k%2)*N
    base[iy:iy+N,ix:ix+N]=color
    dy,dx=np.gradient(h)
    n=np.stack([-dx*15,dy*15,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
    normal[iy:iy+N,ix:ix+N]=(n*.5+.5)*255
    metal[iy:iy+N,ix:ix+N,:3]=me*255
    metal[iy:iy+N,ix:ix+N,3]=np.clip(sm+.035*med+.018*grit,0,1)*255
png(out/'TableAlbedo.png',base);png(out/'TableNormal.png',normal);png(out/'TableMetallic.png',metal[::2,::2])
