"""Regenerate the working boy takes and the two licensed project reads used at the door.
Run from the root with a local Silero v5_cis_base.pt and ffmpeg on PATH.
"""
import argparse
from pathlib import Path
import subprocess
import numpy as np
import torch

game=Path(__file__).resolve().parents[2]/"Assets/_Game"
voice=game/"Resources/FamilyAlbumCut/Voice"
rate=48000

def convert(path,filters,pcm=None):
    command=[args.ffmpeg,'-loglevel','error','-y']
    if pcm is not None:
        command+=['-f','f32le','-ar',str(rate),'-ac','1','-i','-']
    else:
        command+=['-i',str(game/'Audio/Intro/VoiceRestage'/path)]
    return np.frombuffer(subprocess.check_output(command+['-af',filters,'-ac','1','-ar',str(rate),'-f','f32le','-'],
                    input=pcm.astype('<f4').tobytes() if pcm is not None else None),dtype='<f4').copy()

def finish(name,pcm,rms,space):
    # Small early reflections from the two walls. Leave the first consonant dry.
    for sec,gain in ((.021,.067),(.038,.046),(.062,.029),(.082,.011)):
        offset=int(sec*rate)
        pcm[offset:]+=pcm[:-offset]*(gain*space)
    pcm*=rms/(np.mean(pcm**2)**.5+1e-5)
    pcm=.91*np.tanh(pcm/.91)
    pcm[:240]*=np.linspace(0,1,240)
    pcm[-1080:]*=np.linspace(1,0,1080)
    subprocess.run([args.ffmpeg,'-loglevel','error','-y','-f','f32le','-ar',str(rate),'-ac','1','-i','-',
        '-ar','44100','-b:a','160k',str(voice/(name+'.mp3'))],input=pcm.astype('<f4').tobytes(),check=True)
    print(name,len(pcm)/rate)

def young(n,words,tempo,pitch,curve):
    with torch.inference_mode():
        pcm=model.apply_tts(text=words,speaker='ru_bogdan',sample_rate=rate).detach().numpy()
    nz=np.flatnonzero(abs(pcm)>abs(pcm).max()*.014)
    pcm=pcm[max(0,nz[0]-1400):nz[-1]+3000]
    # Preserve the onset of the question, release the last syllable more slowly.
    k=np.interp(np.linspace(0,1,len(pcm)),np.linspace(0,1,len(curve)),curve)
    u=np.cumsum(k)
    pcm=np.interp(u/u[-1]*len(pcm),np.arange(len(pcm)),pcm)
    x=convert(None,f'asetrate=60960,aresample=48000,rubberband=tempo={tempo/1.27}:pitch={pitch/1.27}:formant=preserved,highpass=f=105,lowpass=f=8000',pcm)
    finish('threshold.'+str(n),x,.115 if n in [21,90] else .094,1.35 if n in [21,90,99] else .84)

def intimate(n,formant,pitch,speed,volume):
    # The inhalations and hesitation of the original performance are retained.
    clip=voice/f"album.{n}.mp3"
    x=convert(clip,f'aresample=48000,asetrate={formant},aresample=48000,rubberband=tempo={speed}:pitch={pitch}:formant=preserved,highpass=f=128,lowpass=f=8100')
    finish('threshold.'+str(n),x,volume,1.12)

if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("model")
    parser.add_argument("--ffmpeg",default="ffmpeg")
    args=parser.parse_args()
    torch.set_num_threads(4)
    torch.manual_seed(71)
    model=torch.package.PackageImporter(str(args.model)).load_pickle("tts_models","model")
    intimate(20,56300,1.131,.879,.094)
    young(21,"П+ап!",.77,1.78,[1,1.13,.97,.94])
    intimate(64,55480,1.132,.899,.085)
    intimate(66,55560,1.124,.858,.086)
    young(90,"П+ап!",.71,1.86,[1.09,1,.96,1.01])
    young(99,"П+ап?",.61,1.54,[.93,.98,1.12,1])
    finish("threshold.84",convert('door.i_asked.wav','highpass=f=74'),.109,.56)
    final=convert('door.leave.wav','atrim=start=0.619:end=1.613,asetpts=PTS-STARTPTS,rubberband=tempo=1.045:pitch=1.14:formant=preserved,equalizer=f=1880:width_type=o:w=1.5:g=3')
    finish("threshold.98",final,.217,1.42)
