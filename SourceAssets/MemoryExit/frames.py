"""Reproduce the silent stills from the project's original eight GIF-to-video clips."""
from pathlib import Path
import json,subprocess
root=Path(__file__).resolve().parents[2]
src=root/'Assets/_Game/Floors/ChildhoodII/Resources/FloorTransitions'
out=root/'Assets/_Game/Resources/MemoryExit/Frames'
out.mkdir(parents=True,exist_ok=True)
for entry in json.loads((src/'Catalog.json').read_text(encoding='utf-8-sig'))['entries']:
 clip=src/(entry['video'].split('/')[-1]+'.mp4')
 dest=out/(entry['id']+'.png')
 subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-i',str(clip),
     '-map','0:v:0','-an','-frames:v','1','-vf',f"format=rgb24,crop={entry['artworkWidth']}:{entry['artworkHeight']}:0:0:exact=1",str(dest)],check=True)
