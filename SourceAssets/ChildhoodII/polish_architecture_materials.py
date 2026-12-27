"""Second Childhood II architecture PBR finish pass.

Original seamless maps, generated at 1024 x 1024 with fixed seeds. Run from
repository root: python SourceAssets/ChildhoodII/polish_architecture_materials.py
Requires numpy, scipy, Pillow. Only existing 18 PNGs are written; materials,
texture GUIDs/import settings, tint variants, UVs and prefabs are untouched.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
from refine_architecture_surfaces import N, X, Y, MAT, SURF, noise, seams, smoothstep, rgb


def as_image(a, mode):
    return Image.fromarray(np.uint8(np.clip(a,0,255)),mode)


def linework(rng, count, length, angle, width=(1,3), angular=.38):
    # Subpixel antialiasing and repeat-safe drawing across the map boundary.
    layer = Image.new('L',(N*2,N*2)); draw=ImageDraw.Draw(layer)
    for _ in range(count):
        x,y=rng.uniform(0,N,2); steps=int(rng.integers(3,8)); path=[(x,y)]
        a=angle+rng.normal(0,angular); travel=rng.uniform(*length)/steps
        for i in range(steps):
            a+=rng.normal(0,.15);x+=math.cos(a)*travel;y+=math.sin(a)*travel
            path.append((x,y))
        opacity=int(rng.integers(45,180));w=int(rng.integers(*width))*2
        for ox in (-N,0,N):
            for oy in (-N,0,N):
                draw.line([((xx+ox)*2,(yy+oy)*2) for xx,yy in path],fill=opacity,width=w)
    return np.asarray(layer.resize((N,N),Image.Resampling.LANCZOS),np.float32)/255


def grain_field(rng):
    # Long broken fibres rather than a single, repeated sinusoidal stripe.
    warp = Y + .0018*noise(rng,7,10)+.0009*noise(rng,15,19)
    g1 = np.sin(math.tau*(warp*113 + .38*noise(rng,3,14)))
    g2 = np.sin(math.tau*(warp*214 + .23*noise(rng,5,21)))
    return g1*2.7 + g2*1.1 + noise(rng,5,145)*3.2 + noise(rng,16,280)*1.45 + noise(rng,4,43)*3.0


def parquet(seed):
    rng=np.random.default_rng(seed)
    row=np.floor(Y*8).astype(int); offsets=np.array([.06,.56,.27,.87,.41,.76,.14,.62])
    shift=offsets[row]; col=((X*2+shift)%2).astype(int)
    row_edge=seams(Y,8); end_edge=seams(X,2,shift)
    split=np.minimum(row_edge,end_edge)
    join=1-smoothstep(.0012,.0038,split)
    edge_wear=np.exp(-((split-.006)/.0038)**2)
    board=rng.uniform(-12,10,(8,2))[row,col]
    grain=grain_field(rng)
    knots=np.zeros_like(X);knot_height=np.zeros_like(X)
    # Small, inconspicuous knots. Their grain follows the timber length.
    for cx,cy,r in [(0.19,.18,.020),(.70,.788,.017),(.52,.562,.013),(.83,.332,.012),(.38,.933,.010)]:
        dx=(X-cx+.5)%1-.5;dy=(Y-cy+.5)%1-.5
        dist=np.sqrt((dx*.43)**2+(dy*1.74)**2)
        knot=np.cos(dist*520)*np.exp(-(dist/(r*1.1))**2)*6-12*np.exp(-(dist/(r*.32))**2)
        knots+=knot;knot_height+=knot*.004
    damp=smoothstep(.05,1.8,noise(rng,4,5)+noise(rng,9,13)*.28)
    worn=smoothstep(.18,1.65,noise(rng,7,11)+noise(rng,23,19)*.24)
    scratch=linework(rng,48,(6,40),0,(1,3),.15)
    # Delamination along the grooves, not large decals crossing multiple planks.
    rubbed=edge_wear*smoothstep(-.25,1.25,noise(rng,25,40))
    v=board+grain+knots+noise(rng,77)*.95+rubbed*10-join*22-damp*8+worn*7+scratch*9
    color=rgb((88,84,76),v,(1.02,1.0,.90))
    color+=worn[:,:,None]*np.array([6,3,-2])-damp[:,:,None]*np.array([3,0,-2])
    height=.61-join*.46+edge_wear*.035+grain*.009+knot_height+scratch*.038+noise(rng,92)*.004
    rough=np.clip(.76+rubbed*.09+worn*.13-damp*.14+join*.15+scratch*.08+noise(rng,28)*.027,.47,.97)
    return color,height,rough


def wallpaper(seed):
    rng=np.random.default_rng(seed)
    u=(X*4)%1; v=(Y*4)%1; dx=u-.5;dy=v-.5
    # Worn block-printed floral damask, with slender vertical lines and soft ink.
    leaf=np.zeros_like(X)
    for ox,oy,a in [(.14,-.16,.65),(-.14,.16,.65),(-.14,-.16,-.65),(.14,.16,-.65)]:
        qx=dx-ox;qy=dy-oy;z=qx*math.cos(a)+qy*math.sin(a);w=-qx*math.sin(a)+qy*math.cos(a)
        petal=np.sqrt((z/.079)**2+(w/.20)**2)
        leaf=np.maximum(leaf,1-smoothstep(.89,1.06,petal))
    stem=np.exp(-((dx-.024*np.sin(dy*math.tau))/.015)**2)*(abs(dy)<.28)
    bud=np.exp(-((dx/.046)**2+(dy/.075)**2)); ornament=np.maximum(np.maximum(leaf,stem),bud*.7)
    stripe=np.exp(-((abs(dx)-.42)/.019)**2)*.75 + np.exp(-((abs(dx)-.345)/.010)**2)*.35
    paper_join=1-smoothstep(.0008,.0030,seams(X,4)); lip=np.exp(-((seams(X,4)-.0047)/.0024)**2)
    broad=noise(rng,5,4)*2+noise(rng,13,9)*1.8
    damp=smoothstep(.05,1.7,noise(rng,7,3)*.65+noise(rng,4,5)*.64)
    faded=np.clip(.85+.16*noise(rng,6,9),.29,1)
    ragged=noise(rng,11,9)*.74+noise(rng,38,31)*.22+noise(rng,100,100)*.095
    tear=smoothstep(1.47,1.52,ragged)
    rim=smoothstep(1.34,1.43,ragged)*(1-tear)
    paper_fibres=noise(rng,180,90)*1.1+noise(rng,62,220)*.7
    scuff=smoothstep(.42,1.65,noise(rng,16,8)+noise(rng,52,21)*.24)
    value=broad+paper_fibres-damp*12-ornament*17*faded-stripe*10*faded-paper_join*11+lip*4+scuff*3
    color=rgb((139,132,119),value,(1,1,.90))
    # Warm backing paper and curled pale exposed fibres, avoiding bright torn islands.
    under=rgb((105,96,80),noise(rng,75)*3.1+noise(rng,16)*4.7+noise(rng,160)*1.6)
    color=color*(1-tear[:,:,None])+under*tear[:,:,None]+rim[:,:,None]*np.array([13,11,8])
    height=.58-paper_join*.15+lip*.055+ornament*.019+stripe*.026-tear*.27+rim*.055+paper_fibres*.007
    rough=np.clip(.87+tear*.085-damp*.10+scuff*.06+noise(rng,22)*.023,.65,.97)
    return color,height,rough


def plaster(seed):
    rng=np.random.default_rng(seed)
    wet=smoothstep(.12,1.7,noise(rng,4,7)+noise(rng,11,8)*.25)
    vertical=smoothstep(.40,1.95,noise(rng,38,3)*.67+noise(rng,14,4)*.50)
    streak=vertical*smoothstep(.18,1.45,noise(rng,5,7))
    aggregate=noise(rng,24)*2.5+noise(rng,65)*1.9+noise(rng,170)*.85
    worn=smoothstep(.22,1.7,noise(rng,12,10)+noise(rng,40)*.31)
    pitting=smoothstep(.82,1.9,noise(rng,157,117))*smoothstep(-.1,1.25,noise(rng,19))
    rough_patch=noise(rng,15,17)*.72+noise(rng,64)*.22
    chip=smoothstep(1.63,1.73,rough_patch)
    rim=smoothstep(1.47,1.56,rough_patch)*(1-chip)
    scuff=linework(rng,24,(6,35),math.pi/2,(1,3),.44)
    v=aggregate-15*wet-13*streak-11*pitting+10*worn-scuff*5-rim*3
    color=rgb((130,132,126),v,(1.05,1.0,.91))
    color+=worn[:,:,None]*np.array([3,2,0])-wet[:,:,None]*np.array([3,-1,0])
    under=rgb((103,102,90),noise(rng,72)*6+noise(rng,180)*1.7)
    color=color*(1-chip[:,:,None])+under*chip[:,:,None]+rim[:,:,None]*np.array([6,5,4])
    height=.62+aggregate*.015-pitting*.13-chip*.19+rim*.037+scuff*.016
    rough=np.clip(.90-wet*.11-streak*.07+chip*.085+worn*.04+noise(rng,24)*.021,.68,.98)
    return color,height,rough


def lino(seed):
    rng=np.random.default_rng(seed)
    row=(Y*8).astype(int);shift=(row%2)*.5;col=((X*4+shift)%4).astype(int)
    split=np.minimum(seams(X,4,shift),seams(Y,8));join=1-smoothstep(.001,.0028,split)
    lip=np.exp(-((split-.0048)/.0025)**2)
    tiles=rng.uniform(-9,8,(8,4))[row,col]
    marble=noise(rng,10,57)*3.4+noise(rng,45,177)*1.1
    mottled=noise(rng,23,32)*1.6+noise(rng,120,110)*.65
    worn=smoothstep(.15,1.6,noise(rng,10,12)+noise(rng,27)*.3)
    stains=smoothstep(.12,1.7,noise(rng,4,6)+noise(rng,12)*.3)
    cracks=linework(rng,12,(12,65),.23,(1,3),.9)
    scuffs=linework(rng,46,(6,40),-.62,(1,3),.8)
    v=tiles+marble+mottled+worn*10-stains*8-join*19+lip*4-cracks*18+scuffs*10
    color=rgb((103,113,106),v,(1,1,.93))
    color+=worn[:,:,None]*np.array([5,3,-2])-stains[:,:,None]*np.array([1,0,-1])
    height=.59-.31*join+.028*lip-.16*cracks+marble*.007+scuffs*.016
    rough=np.clip(.69-stains*.10+worn*.15+join*.13+cracks*.1+noise(rng,25)*.025,.43,.97)
    return color,height,rough


def ceramic(seed,mosaic=False):
    rng=np.random.default_rng(seed); count=8 if mosaic else 4
    ix=(X*count).astype(int);iy=(Y*count).astype(int)
    edge=np.minimum(seams(X,count),seams(Y,count))
    grout=1-smoothstep(.0019 if mosaic else .0026,.0042 if mosaic else .0055,edge)
    bevel=smoothstep(.003,.009,edge)
    tile=rng.uniform(-13,10,(count,count))[iy,ix]
    glaze=noise(rng,54)*1.9+noise(rng,137)*.75+noise(rng,18)*1.9
    old=smoothstep(.1,1.7,noise(rng,5,6)+noise(rng,22)*.27)
    eroded=smoothstep(.6,1.8,noise(rng,65,56))*np.exp(-(edge/.016)**2)*(1-grout)
    chips=smoothstep(1.19,1.72,noise(rng,92,92))*np.exp(-(edge/.0085)**2)*(1-grout)
    pinholes=smoothstep(1.5,2.1,noise(rng,166,166))*smoothstep(.0,1.2,noise(rng,21))
    cracks=linework(rng,15 if mosaic else 8,(7,29) if mosaic else (12,50),.45,(1,3),1.25)*(1-grout)
    base=(83,108,100) if mosaic else (147,153,140)
    color=rgb(base,tile+glaze-old*10-eroded*14-chips*21-pinholes*7-cracks*13)
    gr=rgb((54,66,59) if mosaic else (87,94,82),-old*8+noise(rng,160)*2.3)
    color=color*(1-grout[:,:,None])+gr*grout[:,:,None]
    height=.27+bevel*.36-chips*.13-eroded*.05-pinholes*.035-cracks*.06+glaze*.004
    rough=np.clip((.55 if mosaic else .43)+old*.23+grout*.30+eroded*.17+chips*.12+pinholes*.07+cracks*.06+noise(rng,28)*.025,.33,.98)
    return color,height,rough


def write(folder,name,record):
    color,h,rough=record
    # Toroidal central differences. Avoid violent microfacets; the geometry and
    # lighting already communicate large damage, so normal relief stays credible.
    h=gaussian_filter(h,.72,mode='wrap')
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5
    n=np.stack((-dx*6.7,dy*6.7,np.ones_like(h)),axis=2);n/=np.linalg.norm(n,axis=2,keepdims=True)
    normal=(n*.5+.5)*255
    packed=np.zeros((N,N,4));packed[:,:,3]=(1-rough)*255
    as_image(color,'RGB').save(folder/(name+'.png'),optimize=True)
    as_image(normal,'RGB').save(folder/(name+' Normal.png'),optimize=True)
    as_image(packed,'RGBA').save(folder/(name+' Smoothness.png'),optimize=True)
    print(name, 'RGB mean/std',np.round(color.mean(axis=(0,1)),2),np.round(color.std(axis=(0,1)),2),'rough range',np.round(np.percentile(rough,[5,50,95]),2),'normal z',round(float(n[:,:,2].mean()),3),flush=True)


RECORDS = [
    (MAT,'Watermarked parquet',parquet,527001),
    (MAT,'Torn silver wallpaper',wallpaper,527002),
    (SURF,'Wet hallway plaster',plaster,527003),
    (SURF,'Cracked linoleum',lino,527004),
    (SURF,'Discoloured bath tile',ceramic,527005),
    (SURF,'Soap stained mosaic',lambda s:ceramic(s,True),527006),
]
if __name__=='__main__':
    for folder,name,fn,seed in RECORDS:write(folder,name,fn(seed))
