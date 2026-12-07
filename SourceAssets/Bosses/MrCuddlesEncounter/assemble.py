"""Generate the editable nursery boss room using the apartment shell and shared reward/exit."""
from pathlib import Path
import re
root=Path('Assets/_Game')
p=root/'Floors/ChildhoodI'
src=(p/'Rooms/no-signal-arena.prefab').read_text()
model='b7114c39ae7f5e9992253091679c6636'
old='b3354709e35f440bb6f56cde410005'
new='b3354709e35f440bb6f56cde410006'
for suffix in ['09','0a','0b']:
    src=src.replace(old+suffix,new+suffix)
src=src.replace(old+'05',model)
src=src.replace('NoSignalEncounter','MrCuddlesEncounter').replace('NoSignalBoss','MrCuddlesBoss').replace('NoSignalCue','MrCuddlesCue')
src=src.replace('value: no-signal-arena','value: mr-cuddles-arena').replace('Transmission Room Interior','Nursery Arena Interior')
src=src.replace('NO SIGNAL','MR CUDDLES').replace('Static tiles and cable warnings','Plush attack warnings')
src=src.replace('  introDuration: 2.45','  introDuration: 2.55').replace('  introPitch: 34','  introPitch: 37')
src=src.replace('  maximum: 208','  maximum: 192')
src=re.sub(r'^  (tuning|staticCharge|broadcast|cable|powerOff|dimmedPracticalLight|cableWidth): .*\n','',src,flags=re.M)
src=src.replace('  hitPoints: 208','  hitPoints: 192\n  visualYaw: 180')
src=src.replace('m_Color: {r: 0.68, g: 0.79, b: 0.87, a: 1}', 'm_Color: {r: 0.9, g: 0.72, b: 0.59, a: 1}')
src=src.replace('m_Color: {r: 0.63, g: 0.73, b: 1, a: 1}', 'm_Color: {r: 0.68, g: 0.75, b: 0.82, a: 1}')
(p/'Rooms/mr-cuddles-arena.prefab').write_text(src)
layout=(p/'Layout/no-signal-arena.asset').read_text().replace('no-signal-arena','mr-cuddles-arena').replace(old+'02',new+'02')
layout=layout.replace('  title: Комната без сигнала','  title: Комната за заплатой').replace('  weight: 5','  weight: 5')
layout=layout.replace('r: 0.61, g: 0.72, b: 0.73','r: 0.78, g: 0.58, b: 0.51')
(p/'Layout/mr-cuddles-arena.asset').write_text(layout)
def meta(p,g,tail=''):
    assert len(g)==32
    Path(str(p)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {g}\n'+tail)
meta(p/'Rooms/mr-cuddles-arena.prefab',new+'02','PrefabImporter:\n  externalObjects: {}\n')
meta(p/'Layout/mr-cuddles-arena.asset',new+'03','NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n')
meta(root/'Scripts/Childhood/MrCuddlesEncounter.cs',new+'09')
meta(root/'Scripts/Enemies/MrCuddles',new+'07','folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
meta(root/'Scripts/Enemies/MrCuddles/MrCuddlesBoss.cs',new+'0a')
meta(root/'Scripts/Enemies/MrCuddles/MrCuddlesCue.cs',new+'0b')
