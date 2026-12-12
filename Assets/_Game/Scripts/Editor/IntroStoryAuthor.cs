using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Cinematics;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    internal static partial class IntroModernActing
    {
        private const string StoryAudio = "Assets/_Game/Audio/Intro/";
        private static double Cut(double time) => IntroStoryTime.ToCut(time);

        [MenuItem("Family Portrait/Cinematics/Bake The Unheard Track")]
        internal static void BakeTheUnheardTrack()
        {
            var asset=AssetDatabase.LoadAssetAtPath<TimelineAsset>(IntroSequenceBuilder.TimelinePath);
            if (!asset || Math.Abs(asset.fixedDuration-IntroStoryTime.OriginalDuration)>.001)
                throw new InvalidOperationException("The director's cut bakes only from the accepted 100.20 s opening.");
            var scene=EditorSceneManager.OpenScene(InitialPrototypeBuilder.IntroScene);
            var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Node(string name)=>nodes.Single(n=>n.name==name);
            var director=scene.GetRootGameObjects().Select(root=>root.GetComponent<PlayableDirector>()).Single(d=>d);
            IEnumerable<TrackAsset> Walk(TrackAsset track)=>new[]{track}.Concat(track.GetChildTracks().SelectMany(Walk));
            var all=asset.GetRootTracks().SelectMany(Walk).ToArray();
            var speech=all.OfType<IntroDialogueTrack>().Single();
            var shot=all.OfType<IntroShotTrack>().Single();
            var cues=IntroEdit.LoadDialogue().OrderBy(c=>c.from).ToArray();
            var works=cues.Select(c=>(cue:c,voice:IntroAudioStage.Voice(c.id))).ToArray();
            double cursor=0;
            foreach(var (cue,voice) in works)
            {
                if(!voice || voice.channels!=1 || cue.from<cursor-.001 || voice.length>cue.duration+.001)
                    throw new InvalidOperationException("Unusable speech cue "+cue.id);
                cursor=cue.from+cue.duration;
            }
            if(cursor>=IntroStoryTime.Duration) throw new InvalidOperationException("Speech runs past cut.");
            var originally=shot.GetClips().OrderBy(s=>s.start).Select(s=>(from:s.start,end:s.end,shot:(IntroShotClip)s.asset)).ToArray();
            var animations=new HashSet<AnimationClip>();
            foreach(var track in all.Where(t=>t!=speech))
            {
                if(track is AnimationTrack animatorTrack && animatorTrack.infiniteClip && animations.Add(animatorTrack.infiniteClip))
                    RetimePerformance(animatorTrack.infiniteClip);
                foreach(var clip in track.GetClips())
                {
                    if(clip.asset is AnimationPlayableAsset animation && animation.clip && animations.Add(animation.clip))
                    {
                        if(clip.start>.001 || clip.clipIn>.001 || Math.Abs(clip.timeScale-1)>.001)
                            throw new InvalidOperationException("Unmapped animation offset on "+track.name);
                        RetimePerformance(animation.clip);
                    }
                    double from=Cut(clip.start),end=Cut(clip.end);
                    if(clip.asset is AudioPlayableAsset audio)
                    {
                        if(track.name=="Пространство" || track.name=="Телевизоры" || track.name=="Разговоры за столом" ||
                            clip.displayName=="Посуда и часы")
                        {
                            if(audio.clip && end-from+clip.clipIn>audio.clip.length)
                            {
                                audio.loop=true;
                                EditorUtility.SetDirty(audio);
                            }
                        }
                        else end=from+clip.duration;
                        const double quiet=138.40;
                        if(from<quiet && end>quiet) end=quiet;
                    }
                    if(track is ActivationTrack && track.name.StartsWith("Таймер · ",StringComparison.Ordinal) && char.IsDigit(track.name[^1]))
                    {
                        from=IntroStoryTime.Shutter-(track.name[^1]-'0');
                        end=from+1;
                    }
                    clip.start=from;
                    clip.duration=Math.Max(.025,end-from);
                }
                EditorUtility.SetDirty(track);
            }
            foreach(var clip in speech.GetClips().ToArray()) asset.DeleteClip(clip);
            foreach(var cue in cues)
            {
                var clip=speech.CreateClip<IntroDialogueClip>();
                clip.displayName=cue.id+" · "+cue.speaker;
                clip.start=cue.from;
                clip.duration=cue.duration;
                IntroEdit.BindVoice((IntroDialogueClip)clip.asset,cue);
                EditorUtility.SetDirty(clip.asset);
            }

            // Keep the accepted geometry, voices' transformations and foot planting, but
            // stage fresh reaction cuts at the actual lines of the new conversation.
            var group=new GameObject("The unheard track · camera marks").transform;
            var actors=all.OfType<AnimationTrack>().ToArray();
            (Transform root,AnimationClip clip) Take(string name)
            {
                var track=actors.Single(a=>a.name==name);
                Animator animator=null;
                for(TrackAsset binding=track;binding!=null && !animator;binding=binding.parent as TrackAsset)
                    animator=director.GetGenericBinding(binding) as Animator;
                return (animator.transform,((AnimationPlayableAsset)track.GetClips().Single().asset).clip);
            }
            Transform Joint(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
            var seated=Take("За столом · жесты и мимика");
            var bedroom=Take("Дверь · жест наушников · у кровати");
            var mother=Take("Mother");
            var father=Take("Father");
            var sister=Take("Aunt");
            var adults=new[]{mother.root.Find("Mother/Head"),father.root.Find("Father/Head"),sister.root.Find("Aunt/Head")};
            var helper=director.gameObject.AddComponent<IntroStoryPerformance>();
            helper.director=director;
            helper.adamChest=Joint(seated.root,"Chest");
            helper.adamHead=Joint(seated.root,"Head");
            helper.adamShoulder=Joint(seated.root,"UpperArm_R");
            helper.adamElbow=Joint(seated.root,"Forearm_R");
            helper.adamHand=Joint(seated.root,"Hand_R");
            helper.targetCollar=Joint(seated.root,"Clavicle_R");
            Transform right=mother.root.Find("Mother/Right shoulder");
            helper.elenaShoulder=right;
            helper.elenaElbow=right.Find("Right elbow");
            helper.elenaHand=helper.elenaElbow.Find("Right hand");
            helper.adultJaws=adults.Select(h=>h.Find("Jaw")).ToArray();
            helper.adultLips=helper.adultJaws.Select(j=>j.Find("Neutral")).ToArray();
            helper.adamFace=seated.root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body");
            CreatePhotoSmile(seated.root,helper.adamFace);

            Transform oldPhone=Node("Adam's messages");
            helper.phone=UnityEngine.Object.Instantiate(oldPhone.gameObject).transform;
            helper.phone.name="Adam's phone · dining table";
            helper.phone.SetParent(group,true);
            var canvas=helper.phone.Find("Phone screen");
            if(canvas) UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            helper.phone.gameObject.SetActive(false);

            var phone=nodes.Select(n=>n.GetComponent<IntroPhoneCamera>()).Single(p=>p);
            var phoneData=new SerializedObject(phone);
            foreach(string k in new[]{"opensAt","shutterAt","closesAt"})
            {
                var prop=phoneData.FindProperty(k);
                prop.floatValue=(float)Cut(prop.floatValue);
            }
            phoneData.FindProperty("scriptPerformance").objectReferenceValue=helper;
            phoneData.ApplyModifiedPropertiesWithoutUndo();
            {
                oldPhone.Find("Phone screen/Message from Sonya/Body").GetComponent<Text>().text="Скинь трек. Мне правда интересно.";
                oldPhone.Find("Phone screen/Input line/Draft begins").GetComponent<Text>().text="Почему ты";
                oldPhone.Find("Phone screen/Input line/Unsent draft").GetComponent<Text>().text="Почему ты всегда…";
            }
            var pulse=nodes.Select(n=>n.GetComponent<IntroPulseCue>()).Single(p=>p);
            var pulseData=new SerializedObject(pulse);
            var pulseTime=pulseData.FindProperty("startTime");
            pulseTime.floatValue=(float)Cut(pulseTime.floatValue);
            pulseData.FindProperty("aim").vector3Value=new Vector3(12.831f,1.56f,.84f);
            pulseData.ApplyModifiedPropertiesWithoutUndo();

            asset.fixedDuration=IntroStoryTime.Duration;
            director.RebuildGraph();
            // The authored marks inherit the original, collision-checked camera side,
            // then focus on the person or prop motivating each cut.
            Focus(23.95,27.98,21.5,adults[0],new Vector3(0,-.13f,0),37,"Елена · работа вместо трека");
            Focus(28.02,30.77,27.85,helper.adamHead,new Vector3(0,-.18f,0),35,"Адам · не об этом");
            Focus(30.84,35.28,11.50,adults[1],new Vector3(0,-.14f,0),39,"Виктор · ответ");
            Focus(35.30,40.32,25.20,adults[2],new Vector3(0,-.14f,0),41,"Соня · вступается");
            Focus(40.40,45.10,21.70,adults[0],new Vector3(0,-.11f,0),35,"Елена · за закрытой дверью");
            Focus(45.25,47.94,27.90,helper.adamChest,new Vector3(0,-.18f,0),42,"Адам · убирает телефон");
            Focus(63.62,65.80,44.7,helper.targetCollar,new Vector3(0,.045f,0),43,"Елена · поправляет ворот");
            Replace(137.38,139.05,"Зеркало · разлёт",new Vector3(11.50f,1.67f,.42f),new Vector3(12.831f,1.56f,.84f),39,false);

            // Author return of the wrong photograph as a readable, static hold.
            var photoHold=shot.GetClips().FirstOrDefault(c=>c.start>=IntroStoryTime.Shutter && c.start<IntroStoryTime.Shutter+.45);
            if(photoHold!=null) photoHold.displayName="Снимок · улыбка, которой не было";

            Mix();
            Face(seated,"Адам",true,false);
            Face(bedroom,"Адам",true,true);
            Face(mother,"Елена",false,false,adults[0]);
            Face(father,"Виктор",false,false,adults[1]);
            Face(sister,"Соня",false,false,adults[2]);

            director.time=0;
            director.Stop();
            EditorUtility.SetDirty(asset);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene could not be saved.");
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_UNHEARD_BAKED {cues.Length} lines; {animations.Count} retimed animation assets; {asset.fixedDuration:F2}s.");

            void Face((Transform root,AnimationClip clip) anim,string name,bool hero,bool bed,Transform head=null)
            {
                var a=new Actor{Root=anim.root,Clip=anim.clip,Name=name,Hero=hero,Bed=bed,Head=head};
                if(hero)
                    HeroMouth(a,anim.root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Body"),cues,true);
                else FamilyMouth(a,cues,true);
                EditorUtility.SetDirty(anim.clip);
            }

            void Focus(double from,double end,double template,Transform face,Vector3 offset,float lens,string title)
            {
                director.time=(from+end)*.5;
                director.Evaluate();
                var source=originally.Last(c=>c.from<=template);
                var a=source.shot.start.Resolve(director);
                if(!a || !face) throw new InvalidOperationException("Missing camera mark for "+title);
                Replace(from,end,title,a.position,face.position+offset,lens,source.shot.childhood);
            }

            void Replace(double from,double end,string title,Vector3 at,Vector3 point,float lens,bool childhood)
            {
                foreach(var current in shot.GetClips().Where(c=>c.start<end && c.end>from).ToArray())
                {
                    double left=current.start,right=current.end;
                    if(left<from && right>end)
                    {
                        var tail=shot.CreateClip<IntroShotClip>();
                        EditorUtility.CopySerialized(current.asset,tail.asset);
                        tail.start=end;
                        tail.duration=right-end;
                        tail.displayName=current.displayName;
                        current.duration=from-left;
                    }
                    else if(left<from) current.duration=from-left;
                    else if(right>end) { current.start=end; current.duration=right-end; }
                    else asset.DeleteClip(current);
                }
                var item=shot.CreateClip<IntroShotClip>();
                item.start=from; item.duration=end-from; item.displayName=title;
                var frame=(IntroShotClip)item.asset;
                var flat=Vector3.Cross(Vector3.up,point-at).normalized;
                frame.start=Mark("in",at);
                frame.end=Mark("out",at+flat*.074f);
                frame.lens=lens; frame.endLens=lens-1.6f;
                frame.childhood=childhood;
                frame.focusStart=0f;
                EditorUtility.SetDirty(frame);
                ExposedReference<Transform> Mark(string suffix,Vector3 pos)
                {
                    var mark=new GameObject(title+" · "+suffix).transform;
                    mark.SetParent(group,false);
                    mark.SetPositionAndRotation(pos,Quaternion.LookRotation(point-pos));
                    var id=new PropertyName(Guid.NewGuid().ToString("N"));
                    director.SetReferenceValue(id,mark);
                    return new ExposedReference<Transform>{exposedName=id};
                }
            }

            void Mix()
            {
                var existingVoice=(IntroDialogueView)director.GetGenericBinding(speech);
                var reference=(AudioSource)new SerializedObject(existingVoice).FindProperty("voice").objectReferenceValue;
                var bedTrack=all.OfType<AudioTrack>().FirstOrDefault(t=>t.name=="Коридор и дверь");
                var foley=director.GetGenericBinding(bedTrack) as AudioSource;
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(StoryAudio+"Bedroom knock.wav");
                if(!clip) throw new InvalidOperationException("Bedroom knock source missing");
                foreach(var (time,gain) in new[]{(110.18,.46f),(132.28,.6f),(134.15,.85f),(134.62,.92f),(135.92,.98f)})
                    Sound(NewAudio("Стук · "+time.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),foley?foley:reference,false),clip,time,Math.Min(clip.length,.44),gain);
                var first=works.Single(x=>x.cue.id=="room.echo_viktor").voice;
                var second=works.Single(x=>x.cue.id=="room.echo_comparison").voice;
                var third=works.Single(x=>x.cue.id=="room.echo_stop").voice;
                Sound(NewAudio("Эхо · первый голос",reference,true),first,133.12,Math.Min(first.length,2.1),.26f);
                Sound(NewAudio("Эхо · второй голос",reference,true),second,133.63,Math.Min(second.length,2.35),.27f);
                Sound(NewAudio("Эхо · третий голос",reference,true),third,134.31,Math.Min(third.length,2.28),.25f);

                AudioTrack NewAudio(string name,AudioSource source,bool filtered)
                {
                    var obj=new GameObject(name);
                    obj.transform.SetParent(director.transform,false);
                    var voice=obj.AddComponent<AudioSource>();
                    voice.playOnAwake=false;
                    voice.outputAudioMixerGroup=source.outputAudioMixerGroup;
                    voice.spatialBlend=0;
                    if(filtered) obj.AddComponent<AudioLowPassFilter>().cutoffFrequency=1550;
                    var track=asset.CreateTrack<AudioTrack>(null,name);
                    director.SetGenericBinding(track,voice);
                    return track;
                }
                void Sound(AudioTrack line,AudioClip src,double start,double len,float gain)
                {
                    var item=line.CreateClip<AudioPlayableAsset>();
                    item.start=start; item.duration=len; item.displayName=src.name;
                    var playable=(AudioPlayableAsset)item.asset;
                    playable.clip=src;
                    ((AudioSource)director.GetGenericBinding(line)).volume=gain;
                    EditorUtility.SetDirty(playable);
                }
            }
        }

        private static void RetimePerformance(AnimationClip clip)
        {
            var bindings=AnimationUtility.GetCurveBindings(clip);
            var curves=new AnimationCurve[bindings.Length];
            var seams=IntroStoryTime.Seams().ToArray();
            for(int i=0;i<bindings.Length;i++)
            {
                var original=AnimationUtility.GetEditorCurve(clip,bindings[i]);
                var old=original.keys;
                var keys=new List<Keyframe>(old.Length+seams.Length);
                int seam=0;
                for(int j=0;j<old.Length;j++)
                {
                    Keyframe key=old[j];
                    while(seam<seams.Length && seams[seam]<key.time-.00005)
                    {
                        float t=(float)seams[seam++];
                        if(j==0 || t<=old[j-1].time+.00005f) continue;
                        const float step=.001f;
                        float slope=float.IsInfinity(old[j-1].outTangent)||float.IsInfinity(key.inTangent)
                            ? float.PositiveInfinity : (original.Evaluate(t+step)-original.Evaluate(t-step))/(2*step);
                        keys.Add(Translate(new Keyframe(t,original.Evaluate(t),slope,slope)));
                    }
                    keys.Add(Translate(key));
                }
                curves[i]=new AnimationCurve(keys.ToArray()){preWrapMode=original.preWrapMode,postWrapMode=original.postWrapMode};
            }
            AnimationUtility.SetEditorCurves(clip,bindings,curves);
            foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                var frames=AnimationUtility.GetObjectReferenceCurve(clip,binding);
                for(int i=0;i<frames.Length;i++) frames[i].time=(float)Cut(frames[i].time);
                AnimationUtility.SetObjectReferenceCurve(clip,binding,frames);
            }
            var events=AnimationUtility.GetAnimationEvents(clip);
            foreach(var e in events) e.time=(float)Cut(e.time);
            AnimationUtility.SetAnimationEvents(clip,events);
            EditorUtility.SetDirty(clip);
            static Keyframe Translate(Keyframe key)
            {
                float old=key.time;
                key.time=(float)Cut(old);
                key.inTangent/=(float)IntroStoryTime.Speed(old,true);
                key.outTangent/=(float)IntroStoryTime.Speed(old,false);
                return key;
            }
        }

        private static void CreatePhotoSmile(Transform actor,SkinnedMeshRenderer face)
        {
            var source=face.sharedMesh;
            var hero=AssetDatabase.LoadAssetAtPath<GameObject>(YoungManHeroBuilder.PrefabPath).transform;
            var mouth=hero.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Mouth Mount");
            var head=hero.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Head Mount");
            Vector3 center=hero.InverseTransformPoint(mouth.position);
            float front=Mathf.Sign(hero.InverseTransformDirection(mouth.position-head.position).z);
            Matrix4x4 toActor=actor.worldToLocalMatrix*face.transform.localToWorldMatrix;
            using var data=MeshUtility.AcquireReadOnlyMeshData(source);
            using var vertices=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
            data[0].GetVertices(vertices);
            var change=new Vector3[source.vertexCount];
            int edited=0;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=toActor.MultiplyPoint3x4(vertices[i])-center;
                float z=p.z*front;
                if(Mathf.Abs(p.x)>.065f || Mathf.Abs(p.y)>.036f || z<-.05f) continue;
                float influence=Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x)-.017f)/.029f,2)-Mathf.Pow(p.y/.019f,2))*
                    Mathf.SmoothStep(0,1,(z+.05f)/.037f);
                if(influence<.04f) continue;
                float corner=Mathf.InverseLerp(.006f,.031f,Mathf.Abs(p.x));
                change[i]=toActor.inverse.MultiplyVector(new Vector3(p.x*.24f,corner*.015f-.001f,front*.003f)*influence);
                edited++;
            }
            if(edited<10) throw new InvalidOperationException("Adam's photograph smile has no localized mouth vertices.");
            var copy=UnityEngine.Object.Instantiate(source);
            copy.name="Adam · photograph-only expression";
            copy.AddBlendShapeFrame("Photo Smile",100,change,null,null);
            string path=IntroSequenceBuilder.AssetFolder+"/AdamPhotographExpression.asset";
            AssetDatabase.CreateAsset(copy,path);
            face.sharedMesh=copy;
            EditorUtility.SetDirty(face);
        }
    }
}
