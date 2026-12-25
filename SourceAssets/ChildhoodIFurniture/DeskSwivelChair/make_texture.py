"""Generate original furniture fabric/hardware atlases, independent of external art."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
OUT=Path('Assets/_Game/Resources/ChildhoodIFurniture/DeskSwivelChair')
OUT.mkdir(parents=True,exist_ok=True)
N=512
rng=np.random.default_rng(411628)
y,x=np.mgrid[0:N,0:N].astype(float)/N
rgb=np.zeros((N*2,N*2,3),dtype=np.uint8)
normal=np.zeros_like(rgb)
def noise(res,sigma=1.):
    raw=Image.fromarray(np.uint8(rng.random((res,res))*255))
    raw=raw.resize((N,N),Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(radius=sigma))
    return np.asarray(raw).astype(float)/255-.5
large=noise(8,4);medium=noise(32,2);fine=noise(128,.7)
fib=(np.sin(x*2*np.pi*143+1.6*medium)*np.cos(y*2*np.pi*159+.8*fine))
for cell in range(4):
    if cell==0: # faded sage furniture upholstery, woven rather than green paint
        mottling=10*large+8*medium+4*fine
        warm=12*np.exp(-((x-.48)/.34)**2-((y-.61)/.42)**2)
        edge=7*(np.exp(-x/.045)+np.exp(-(1-x)/.045))
        val=mottling+warm-edge+2.6*fib+rng.normal(0,1.3,(N,N))
        c=np.array([101,114,92],dtype=float)[None,None,:]+val[:,:,None]*np.array([1.0,1.05,.82])
        h=.27*fib+.25*fine+.23*medium
        # Tiny doubled individual threads, occasional matted worn patches.
        for _ in range(42):
            cx,cy=rng.uniform(.06,.94,2)
            line=np.exp(-((x-cx)/rng.uniform(.001,.002))**2-((y-cy)/rng.uniform(.005,.022))**2)
            c+=line[:,:,None]*rng.uniform(-5.,7.)
            h+=line*.035
    elif cell==1: # graphite molded ABS along upholstery rims and caster forks
        val=13*large+9*medium+4*fine+rng.normal(0,1.5,(N,N))
        fade=9*np.exp(-((y-.76)/.19)**2)*(.6+medium)
        c=np.array([46,49,44],dtype=float)[None,None,:]+(val+fade)[:,:,None]
        h=.23*fine+.21*medium
    elif cell==2: # painted metal and polished rubbed edges
        val=14*large+7*medium+7*fine+rng.normal(0,1.0,(N,N))
        c=np.array([66,66,61],dtype=float)[None,None,:]+val[:,:,None]
        h=.1*fine+.18*medium
        for _ in range(27):
            cx,cy=rng.uniform(.05,.95,2)
            scratch=np.exp(-((x-cx-.033*(y-cy))/.0012)**2-((y-cy)/rng.uniform(.007,.055))**2)
            c+=scratch[:,:,None]*rng.uniform(4.,17.)
            h-=scratch*.10
    else: # wheel tyre and piping
        val=7*large+9*medium+3*fib+4*fine+rng.normal(0,1.4,(N,N))
        c=np.array([37,42,37],dtype=float)[None,None,:]+val[:,:,None]
        h=.12*fib+.17*fine+.20*medium
    # Image-space rows count downward. UV tiles are assigned bottom-up.
    dy,dx=np.gradient(h)
    strength=1.3
    nx=-dx*strength;ny=dy*strength;nz=np.ones_like(nx)
    norm=np.sqrt(nx*nx+ny*ny+nz*nz)
    n=np.stack((nx/norm,ny/norm,nz/norm),axis=2)
    row=1-cell//2;col=cell%2
    rgb[row*N:(row+1)*N,col*N:(col+1)*N]=np.uint8(np.clip(c,0,255))
    normal[row*N:(row+1)*N,col*N:(col+1)*N]=np.uint8(np.clip(n*.5+.5,0,1)*255+0.0)
Image.fromarray(rgb).save(OUT/'SwivelChairCloth.png',optimize=True)
Image.fromarray(normal).save(OUT/'SwivelChairNormal.png',optimize=True)
