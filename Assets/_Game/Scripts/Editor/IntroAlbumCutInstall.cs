using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class IntroAlbumCutInstall
    {
        private const string Root="Assets/_Game/Audio/Intro/";
        private const string Destination="Assets/_Game/Resources/FamilyAlbumCut/";
        [MenuItem("Family Portrait/Cinematics/Validate Family Album Edit")]
        internal static void Build()
        {
            var script=AssetDatabase.LoadAssetAtPath<TextAsset>(Destination+"Cut.json");
            if(!script)throw new InvalidOperationException("Family Album cue manifest missing.");
            var cut=JsonUtility.FromJson<IntroAlbumFilm.Cut>(script.text);
            if(cut.cues.Length!=99 || Math.Abs(cut.duration-405.464f)>.001f)throw new InvalidOperationException("Incomplete script.");
            (string key,string file)[] map={
                ("table","Apartment electrical room tone.wav"),("room","Cinematic Foley/Closed bedroom air.wav"),
                ("cup","Cinematic Foley/Cup on saucer.wav"),("cloth","Album/Knit friction.wav"),
                ("paper","Cinematic Foley/Mattress and fabric.wav"),("step","Album/Parquet 1.wav"),
                ("step2","Album/Parquet 2.wav"),("latch","Album/Lever return.wav"),
                ("key","Cinematic Foley/Dry latch and close.wav"),("tv","Table talk beyond the lines.wav"),
                ("shutter","Shutter and capacitor.wav"),("buzz","Phone vibration.wav"),
                ("headphones","Cinematic Foley/Headphones grip.wav"),("score","Headphones - four passes of the same memory.wav"),
                ("breath","Held breath and lost words.wav"),("knock","Bedroom knock.wav"),
                ("break","Mirror crack and door impact.wav"),("scream","VoiceV4/door.scream.wav"),
                ("chair","Cinematic Foley/Dinner chair.wav"),
                ("keys","Album/Brass keys.wav"),
                ("slide","Album/Bolt sliding.wav"),
                ("chime","Album/Crystal lip.wav"),
                ("palm","Album/Palm on veneer.wav"),
                ("fall","Album/Shelf debris.wav"),
                ("street","Album/Street through glass.wav"),
                ("timer","Album/Timer.wav"),
                ("tap","Album/Touch glass.wav"),
                ("page","Album/Turning paper.wav"),
                ("water","Album/Water into glass.wav"),
                ("creak","Album/Wood and springs.wav"),
                ("ceramics","Cinematic Foley/Cutlery ceased.wav"),
                ("clock","Cinematic Foley/Table clock.wav"),
                ("wall","Cinematic Foley/Dining behind the wall.wav"),
                ("inhale","Album/Catch of breath.wav"),
                ("pressure","Pressure behind the table.wav"),
                ("shift","Room seams and CRT shift.wav"),
                ("step3","Album/Parquet 3.wav")
            };
            var refs=AssetDatabase.LoadAssetAtPath<IntroAlbumSoundRefs>(Destination+"SetAudio.asset");
            if(!refs){refs=ScriptableObject.CreateInstance<IntroAlbumSoundRefs>();AssetDatabase.CreateAsset(refs,Destination+"SetAudio.asset");}
            refs.bank=new IntroAlbumFilm.SoundBank {
                names=map.Select(t=>t.key).ToArray(),
                audio=map.Select(t=>AssetDatabase.LoadAssetAtPath<AudioClip>(Root+t.file)).ToArray()
            };
            if(refs.bank.audio.Any(c=>!c))throw new InvalidOperationException("Missing original intro audio in the family album.");
            float end=0;
            foreach(var c in cut.cues.Where(c=>c.duration>0))
            {
                var clip=c.take=="legacy-scream"?refs.bank.Get("scream"):AssetDatabase.LoadAssetAtPath<AudioClip>(Destination+"Voice/"+c.take+".mp3");
                if(!clip || clip.length>c.duration+.06f || c.start<end-.001f)
                    throw new InvalidOperationException($"Cue {c.id} fails length, existence or overlap check.");
                end=c.start+c.duration;
            }
            EditorUtility.SetDirty(refs);
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_ALBUM_VALIDATED {cut.cues.Count(c=>c.duration>0)} lines between New Game and CHILDHOOD; {cut.duration:F2}s.");
        }
    }
}
