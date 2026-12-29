import re, json, concurrent.futures, subprocess, pathlib, html, time
root=pathlib.Path(__file__).parent
sources='''roar colorsCrimsonTears 537883
wolf kd_jack 261464
bulldog felix.blume 134820
snarl qubodup 122183
ceramic Brsjak 623130
plate OwlStorm 209009
glass loganzsound 774250
fruit Bertsz 500912
creature Joao_Janz 483813
wetcloth Sheyvan 523247
claws dannydandanshababaloo 593198
scratch perspektywa_tn 844109
cotton khenshom 481075
towel mrickey13 515618
wood Rudmer_Rotteveel 506662
ratchet Rudmer_Rotteveel 591529
smash egomassive 536777
crton LukaCafuka 751517
crtoff LukaCafuka 751516
static grcekh 546047
hiss colorsCrimsonTears 607405
brokentv qubodup 188798'''
def one(line):
 key,user,num=line.split(); url=f'https://freesound.org/people/{user}/sounds/{num}/'; p=root/'raw'/f'{key}.mp3'; out=root/'wav'/f'{key}.wav'
 try:
  page=subprocess.check_output(["curl","-fsSL","--max-time","30",url]).decode()
  assert re.search(r'https?://creativecommons.org/publicdomain/zero/1.0/',page), 'not CC0 page'
  title=html.unescape(re.search(r'<meta property="og:title" content="([^"]+)"',page).group(1))
  preview=re.search(r'data-static-file-url="(https://cdn.freesound.org/previews/[^\"]+-hq.mp3)"',page).group(1)
  subprocess.run(["curl","-fsSL","--max-time","40",preview,"-o",str(p)],check=True)
  subprocess.run(['ffmpeg','-hide_banner','-v','error','-y','-i',str(p),'-ar','32000','-ac','1','-c:a','pcm_s16le',str(out)],check=True)
  print(key,title,flush=True)
  return key,dict(title=title,author=user,url=url,preview=preview,license='CC0 1.0',license_url='https://creativecommons.org/publicdomain/zero/1.0/')
 except Exception as e: print(key,'FAILED',repr(e),flush=True);return key,dict(error=str(e),url=url)
with concurrent.futures.ThreadPoolExecutor(8) as ex: results=dict(ex.map(one,sources.splitlines()))
(root/'sources.json').write_text(json.dumps(results,indent=2,ensure_ascii=False))
