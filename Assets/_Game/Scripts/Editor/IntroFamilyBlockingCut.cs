using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    /// <summary>Open the family scene up spatially while leaving the dialogue and portrait intact.</summary>
    public static class IntroFamilyBlockingCut
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string TakeFolder = "Assets/_Game/Cinematics/Intro/Acting/";
        // A whole planted-foot performance (chair, rise, pivots, steps and settle) moves together.
        // Leave the original seated pose and return to the exact original marks before the photo.
        private static readonly Warp Sonya = new(17.82f, 18.48f, 25.20f, 37.69f, 42.15466f);
        private static readonly Warp Elena = new(30.70f, 31.42f, 36.77f, 38.32f, 43.67f);
        private const float Join = 45.08f;
        private const string MarkGroup = "Dinner blocking camera marks";

        private readonly struct Warp
        {
            public readonly float Seam, Begin, End, From, Until;
            public Warp(float seam,float begin,float end,float from,float until)
            {
                Seam = Mathf.Min(seam,begin-.66f);
                Begin=begin; End=end; From=from; Until=until;
            }

            public float Previous(float time) => time < Begin ? From : time < End
                ? Mathf.Lerp(From,Until,(time-Begin)/(End-Begin)) : Mathf.Max(Until,time);

            public float Weight(float time) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(Seam,Begin,time))
                * (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(Join-.30f,Join,time)));
        }

        [MenuItem("Family Portrait/Cinematics/Author dinner blocking")]
        public static void Apply()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var roots=scene.GetRootGameObjects();
            var director=roots.Select(node=>node.GetComponent<PlayableDirector>()).Single(node=>node!=null);
            var timeline=(TimelineAsset)director.playableAsset;
            if(Math.Abs(timeline.fixedDuration-100.2)>.001 || roots.Any(root=>root.name==MarkGroup))
                throw new InvalidOperationException("Apply the dinner blocking to the unmodified director cut.");
            var tracks=timeline.GetOutputTracks().ToArray();
            AnimationTrack Find(string name)=>tracks.OfType<AnimationTrack>().Single(t=>t.name==name);
            var sonya=Find("Aunt");
            var elena=Find("Mother");
            var chairs=Find("Отодвинутые стулья");
            Body(sonya,Sonya,"Aunt");
            Body(elena,Elena,"Mother");
            var chairTake=Copy(chairs,"Dinner Moving Chairs");
            foreach(var binding in AnimationUtility.GetCurveBindings(chairTake))
            {
                if(binding.path.EndsWith(" · 4",StringComparison.Ordinal)) Retime(chairTake,binding,Sonya);
                if(binding.path.EndsWith(" · 2",StringComparison.Ordinal)) Retime(chairTake,binding,Elena);
            }
            EditorUtility.SetDirty(chairTake);

            // Match camera direction to the move. Keep all existing line and editorial boundaries.
            var shots=tracks.OfType<IntroShotTrack>().Single().GetClips().ToArray();
            var marks=new GameObject(MarkGroup).transform;
            var edit=new IntroTimelineAuthoring(timeline,director,true);
            Shot(19.40,"08 · Соня отодвигает стул и встаёт",
                new(2.15f,1.27f,-1.31f),new(2.49f,.85f,.63f),
                new(2.31f,1.38f,-1.36f),new(2.82f,.91f,.65f),50,50);
            Shot(22.10,"09 · Соня обходит стол, Елена отвечает",
                new(3.42f,1.78f,-.35f),new(1.48f,1.13f,1.53f),
                new(3.51f,1.83f,-.19f),new(1.48f,1.08f,1.87f),49,53);
            Shot(24.60,"10 · Соня останавливается по другую сторону стола",
                new(1.42f,1.55f,.52f),new(2.37f,1.27f,1.80f),
                new(1.50f,1.53f,.68f),new(2.35f,1.24f,1.92f),50,50);
            Shot(30.25,"12 · Елена прерывает паузу и встаёт",
                new(-2.39f,1.58f,.08f),new(.39f,1.04f,1.96f),
                new(-2.26f,1.57f,.36f),new(.45f,1.02f,2.16f),51,52);
            Shot(32.80,"13 · Елена уходит от стола, предлагает снимок",
                new(-2.52f,1.56f,.59f),new(-.26f,1.08f,2.36f),
                new(-2.36f,1.58f,.77f),new(-.93f,1.08f,2.43f),53,51);
            // Adam's refusal reads in the foreground; after it, hold the father's rise in a wide.
            var refusal=shots.Single(s=>Math.Abs(s.start-35.30)<.01);
            var lineup=shots.Single(s=>Math.Abs(s.start-40.15)<.01);
            double lineupEnd=lineup.end;
            const double refusalEnd=41.06;
            lineup.start=refusalEnd;
            lineup.duration=lineupEnd-refusalEnd;
            refusal.duration=38.98-refusal.start;
            var shotTrack=tracks.OfType<IntroShotTrack>().Single();
            var rise=shotTrack.CreateClip<IntroShotClip>();
            IntroTimelineAuthoring.Place(rise,"14b · Два стула, два разных подъёма",38.98,refusalEnd);
            Frame(rise,rise.displayName,new(-1.91f,1.76f,-1.26f),new(.42f,1.02f,2.01f),
                new(-1.83f,1.80f,-1.15f),new(.54f,1.09f,2.14f),54,55);
            if(shotTrack.GetClips().OrderBy(c=>c.start).Zip(shotTrack.GetClips().OrderBy(c=>c.start).Skip(1),
                (a,b)=>Math.Abs(a.end-b.start)).Any(g=>g>.001)) throw new InvalidOperationException("Camera coverage has a gap.");

            var rhythm=tracks.OfType<AudioTrack>().Single(t=>t.name=="Посуда, стулья и дыхание");
            Cue("Dinner chair",18.90,.57f,.43f);
            Cue("Wood heel 2",21.98,.27f,.20f);
            Cue("Wood heel 1",22.64,.32f,.21f);
            Cue("Wood heel 4",23.44,.27f,.20f);
            Cue("Wood heel 3",24.39,.27f,.21f);
            Cue("Dinner chair",31.68,.56f,.49f);
            Cue("Wood heel 1",34.18,.27f,.21f);
            Cue("Wood heel 2",34.97,.29f,.22f);
            Cue("Wood heel 3",35.59,.23f,.22f);
            EditorUtility.SetDirty(rhythm);
            EditorUtility.SetDirty(timeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save dinner blocking.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_FAMILY_BLOCKING authored separate animation takes, camera coverage and dinner foley.");

            void Shot(double start,string title,Vector3 position,Vector3 target,Vector3 end,Vector3 endTarget,
                float lens,float endLens)=>Frame(shots.Single(s=>Math.Abs(s.start-start)<.01),title,position,target,end,endTarget,lens,endLens);

            void Frame(TimelineClip c,string title,Vector3 position,Vector3 target,Vector3 end,Vector3 endTarget,
                float lens,float endLens)
            {
                c.displayName=title;
                var shot=(IntroShotClip)c.asset;
                var group=new GameObject(title).transform;
                group.SetParent(marks,false);
                Transform Anchor(string name,Vector3 point,Vector3 aim)
                {
                    var anchor=new GameObject(name).transform;
                    anchor.SetParent(group,false);
                    anchor.SetPositionAndRotation(point,Quaternion.LookRotation(aim-point));
                    return anchor;
                }
                shot.start=edit.Reference(Anchor("Start",position,target));
                shot.end=edit.Reference(Anchor("End",end,endTarget));
                shot.lens=lens; shot.endLens=endLens;
                shot.focusStart=shot.endFocusStart=0;
                shot.pathBend=Vector3.zero;
                shot.exposure=shot.endExposure=.24f;
                EditorUtility.SetDirty(shot);
            }

            void Cue(string name,double time,float level,float length)
            {
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Intro/Cinematic Foley/"+name+".wav");
                if(clip==null) throw new InvalidOperationException(name);
                var cue=rhythm.CreateClip(clip);
                cue.displayName="Dinner blocking · "+name;
                cue.start=time; cue.duration=Math.Min(clip.length,length); cue.easeOutDuration=.05;
                var asset=(AudioPlayableAsset)cue.asset;
                var data=new SerializedObject(asset);
                data.FindProperty("m_ClipProperties.volume").floatValue=level;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        private static AnimationClip Copy(AnimationTrack track,string name)
        {
            var asset=(AnimationPlayableAsset)track.GetClips().Single().asset;
            var clone=UnityEngine.Object.Instantiate(asset.clip);
            clone.name=name;
            AssetDatabase.CreateAsset(clone,TakeFolder+name+".anim");
            asset.clip=clone;
            EditorUtility.SetDirty(asset);
            return clone;
        }

        private static void Body(AnimationTrack track,Warp move,string role)
        {
            var take=Copy(track,role+" Dinner Blocking");
            foreach(var binding in AnimationUtility.GetCurveBindings(take))
            {
                if(binding.type!=typeof(Transform)) continue;
                if(binding.path==role || binding.path.StartsWith(role+"/Left hip",StringComparison.Ordinal) ||
                   binding.path.StartsWith(role+"/Right hip",StringComparison.Ordinal) ||
                   binding.path.StartsWith(role+"/Left shoulder",StringComparison.Ordinal) ||
                   binding.path.StartsWith(role+"/Right shoulder",StringComparison.Ordinal))
                    Retime(take,binding,move);
            }
            EditorUtility.SetDirty(take);
        }

        private static void Retime(AnimationClip clip,EditorCurveBinding binding,Warp move)
        {
            var original=AnimationUtility.GetEditorCurve(clip,binding);
            if(original==null||original.length<2) return;
            var times=new SortedSet<float>(original.keys.Select(k=>k.time).Where(t=>t<move.Seam || t>Join));
            times.Add(move.Seam); times.Add(Join);
            for(int i=1;move.Seam+i/48f<Join;i++) times.Add(move.Seam+i/48f);
            var keys=new List<Keyframe>(times.Count);
            foreach(float t in times)
            {
                bool inside=t>move.Seam && t<Join;
                if(!inside)
                {
                    var existing=Array.FindIndex(original.keys,k=>k.time==t);
                    if(existing>=0){keys.Add(original.keys[existing]);continue;}
                }
                float result=Evaluate(t);
                const float h=.001f;
                float inTangent=(result-Evaluate(t-h))/h;
                float outTangent=(Evaluate(t+h)-result)/h;
                keys.Add(new Keyframe(t,result,inTangent,outTangent));
            }
            var output=new AnimationCurve(Compact(keys,move.Seam,Join,binding.propertyName).ToArray())
                { preWrapMode=original.preWrapMode, postWrapMode=original.postWrapMode };
            AnimationUtility.SetEditorCurve(clip,binding,output);
            float Evaluate(float t)=>Mathf.Lerp(original.Evaluate(t),original.Evaluate(move.Previous(t)),move.Weight(t));
        }

        // Preserve the original outer curves and discard redundant dense bake samples in held poses.
        // Compare interpolated Hermite values, not just keyframe values.
        private static IEnumerable<Keyframe> Compact(List<Keyframe> keys,float begin,float end,string property)
        {
            int first=keys.FindIndex(k=>k.time>=begin), last=keys.FindLastIndex(k=>k.time<=end);
            var keep=new bool[keys.Count];
            for(int i=0;i<keys.Count;i++) keep[i]=i<=first || i>=last;
            float tolerance=property.Contains("Euler") ? .10f : .0006f;
            Divide(first,last);
            for(int i=0;i<keys.Count;i++) if(keep[i]) yield return keys[i];

            void Divide(int a,int b)
            {
                if(b-a<2) return;
                var k0=keys[a]; var k1=keys[b];
                float length=k1.time-k0.time;
                int split=-1; float worst=tolerance;
                for(int i=a+1;i<b;i++)
                {
                    float t=(keys[i].time-k0.time)/length, t2=t*t, t3=t2*t;
                    float fit=(2*t3-3*t2+1)*k0.value+(-2*t3+3*t2)*k1.value+
                        (t3-2*t2+t)*length*k0.outTangent+(t3-t2)*length*k1.inTangent;
                    float error=Mathf.Abs(fit-keys[i].value);
                    if(error>worst){split=i;worst=error;}
                }
                if(split<0)return;
                keep[split]=true;
                Divide(a,split); Divide(split,b);
            }
        }
    }
}