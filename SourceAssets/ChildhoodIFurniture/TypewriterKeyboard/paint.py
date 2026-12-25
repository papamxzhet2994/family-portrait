"""Original bilingual, worn ABS key legends and plastic material atlas."""
from PIL import Image,ImageDraw,ImageFont
import numpy as np
from pathlib import Path
import sys
n=sys.argv[1]; out=Path('Assets/_Game/Resources/ChildhoodIFurniture')/n
# 16x8 cells, each key receives a separate 64px texture square
rng=np.random.default_rng(411)
im=Image.new('RGB',(1024,512))
labels=['Esc']+[f'F{i}' for i in range(1,13)]+['PrtSc','ScrLk','Pause',
'Ё','1 !','2 " ','3 №','4 ;','5 %','6 :','7 ?','8 *','9 (','0 )','- _','= +','Back',
'Tab','Q Й','W Ц','E У','R К','T Е','Y Н','U Г','I Ш','O Щ','P З','[ Х','] Ъ','\\ |',
'Caps','A Ф','S Ы','D В','F А','G П','H Р','J О','K Л','L Д','; Ж',"' Э",'Enter',
'Shift','Z Я','X Ч','C С','V М','B И','N Т','M Ь',', Б','. Ю','/ .','Shift',
'Ctrl','Win','Alt','','AltGr','Win','Menu','Ctrl','Ins','Home','PgUp','Del','End','PgDn','↑','←','↓','→',
'Num','/','*','-','7','8','9','+','4','5','6','1','2','3','Enter','0','.']
# tile 112: ivory shell; 113: darker lower skirt; 114: deck; 115: dark key walls;
# 116: nonslip rubber; 117: light label; 118/119/120 indicator green.
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',14)
for i in range(128):
 base=(201,196,180) if i==112 else (151,144,130) if i==113 else (180,176,160) if i==114 else (77,80,74) if i==115 else (48,49,46) if i==116 else (215,208,182) if i==117 else (71,105,86) if i in (118,119,120) else (92,94,85)
 if i<len(labels) and labels[i] in ('Esc','Back','Tab','Caps','Enter','Shift','Ctrl','Win','Alt','AltGr','Menu','Ins','Home','PgUp','Del','End','PgDn','↑','←','↓','→','Num','PrtSc','ScrLk','Pause'):base=(76,80,73)
 if n=='BallMouse' and i==115:base=(79,84,79)
 a=np.zeros((64,64,3),float);a[:]=base
 y,x=np.mgrid[:64,:64];wear=4*np.sin((x+y)*.09)+rng.normal(0,1.8,(64,64))+rng.normal(0,.6,(64,64))
 a+=wear[:,:,None]
 if i==112 or i==113:
  # nonuniform age and fine edge discoloration, no heavy decorative noise
  t=5*np.exp(-((x-8)**2+(y-55)**2)/220)+3*np.exp(-((x-50)**2+(y-8)**2)/140);a-=t[:,:,None]
 tile=Image.fromarray(np.uint8(np.clip(a,0,255)));d=ImageDraw.Draw(tile)
 if i<len(labels) and n=='TypewriterKeyboard':
  l=labels[i]; d.text((13,14),l[:6], fill=(219,216,197),font=font,stroke_width=0)
 elif i==117:
  d.text((5,8),'PC-104' if n=='TypewriterKeyboard' else 'BALL',fill=(62,67,61),font=font)
 im.paste(tile,((i%16)*64,(7-i//16)*64))
im.save(out/'ABSAtlas.png')
