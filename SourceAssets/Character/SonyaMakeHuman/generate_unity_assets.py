import sys,json,re,uuid,shutil
from pathlib import Path
v=Path(sys.argv[1]);repo=v.parent.parent;st=v/'Integration';manifest=json.loads((v/'Source'/'export_manifest.json').read_text());mats=st/'Assets/_Game/Art/Materials/SonyaMakeHuman';tex=mats/'Textures';source=repo/'Assets/_Game/Art/Materials/FamilyV42';fbx=st/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx.meta'
def stable(path):return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/sonya-makehuman-v5/'+path).hex
def save(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf8',newline='\n')
def replace_texture(s,name,guid):
 return re.sub(r'(    - '+re.escape(name)+r':\n        m_Texture: )\{[^}]*\}',lambda m:m.group(1)+('{fileID: 2800000, guid: '+guid+', type: 3}' if guid else '{fileID: 0}'),s)
def folder(p):save(p.with_name(p.name+'.meta'),'fileFormatVersion: 2\nguid: '+stable(str(p.relative_to(st)).replace('\\','/'))+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
folder(mats);folder(tex);remaps=[]
for m in manifest['materials']:
 name=m['name'];stem=m['base'];g=stable('material/'+name);texture_ids={}
 if name=='SonyaMH_Eyes':m['alpha_clip']=True
 for typ,f in m['textures'].items():
  p=tex/f;assert p.is_file();tg=stable('texture/'+f);texture_ids[typ]=tg
  template=(repo/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SisterSkin.jpg.meta').read_text()
  template=re.sub(r'guid: [0-9a-f]{32}',f'guid: {tg}',template,count=1)
  if typ=='normal':template=template.replace('sRGBTexture: 1','sRGBTexture: 0').replace('textureType: 0','textureType: 1')
  if m['alpha_clip'] and typ=='base':template=template.replace('alphaIsTransparency: 0','alphaIsTransparency: 1').replace('mipMapsPreserveCoverage: 0','mipMapsPreserveCoverage: 1').replace('alphaTestReferenceValue: 0.5','alphaTestReferenceValue: 0.42')
  save(p.with_name(p.name+'.meta'),template)
 template=(source/('Sonya_Short layered hair.mat' if m['alpha_clip'] else 'Sonya_Skin.mat')).read_text();template=re.sub(r'  m_Name: Sonya_[^\n]+','  m_Name: '+name,template,count=1);template=replace_texture(template,'_BaseMap',texture_ids.get('base'));template=replace_texture(template,'_MainTex',texture_ids.get('base'));template=replace_texture(template,'_BumpMap',texture_ids.get('normal'))
 if 'normal' in texture_ids:
  template=template.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _NORMALMAP');template=re.sub(r'    - _BumpScale: [^\n]+','    - _BumpScale: '+str(m.get('normal_strength',1)),template)
 # Preserve authored roughness and texture, shader expects smoothness not roughness.
 template=re.sub(r'    - _Smoothness: [^\n]+',f"    - _Smoothness: {1-m['roughness']:.5f}",template)
 c=m['color'];srgb=lambda x:12.92*x if x<=.0031308 else 1.055*x**(1/2.4)-.055;rgb='{{r: {:.6f}, g: {:.6f}, b: {:.6f}, a: {:.6f}}}'.format(*(srgb(x) for x in c[:3]),c[3]);template=re.sub(r'    - _BaseColor: \{[^}]*\}','    - _BaseColor: '+rgb,template);template=re.sub(r'    - _Color: \{[^}]*\}','    - _Color: '+rgb,template)
 save(mats/(name+'.mat'),template);save(mats/(name+'.mat.meta'),f'fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 2100000\n');remaps.append(f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {name}\n    second: {{fileID: 2100000, guid: {g}, type: 2}}')
old=(repo/'Assets/_Game/Resources/FamilyAlbumCut/Portrait/SonyaPortrait.fbx.meta').read_text();old=re.sub(r'  externalObjects:\n.*?(?=  materials:)', '  externalObjects:\n'+'\n'.join(remaps)+'\n',old,flags=re.S);old=old.replace('    optimizeBones: 1','    optimizeBones: 0');assert 'guid: c71db20501b049bfbf8a7fae6a1c8d60' in old;save(fbx,old)
# The main project already carries the localized credit and the attribution in the menu.
for path in ('Docs/SonyaMakeHuman.md','Assets/_Game/Scripts/UI/MainMenuController.Cover.cs'):
 destination=st/path
 destination.parent.mkdir(parents=True,exist_ok=True)
 shutil.copyfile(repo/path,destination)
print('DONE',len(remaps),len(list(tex.glob('*.png'))),'textures')
