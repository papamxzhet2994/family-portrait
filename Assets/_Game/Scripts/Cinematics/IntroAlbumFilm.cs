using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    /// <summary>A separate edit of the opening. The existing director is a pose/set player,
    /// not the story clock. The release cut remains intact and runs if no Album manifest is installed.</summary>
    [DefaultExecutionOrder(75)]
    public sealed class IntroAlbumFilm : MonoBehaviour
    {
        [Serializable] public sealed class Cue
        {
            public int index, scene;
            public float start, duration;
            public string id, take, who, words;
        }
        [Serializable] public sealed class Cut
        {
            public float duration;
            public Cue[] cues;
        }
        private sealed class Actor
        {
            public Transform root, head, chest, jaw, left, right;
            public SkinnedMeshRenderer face;
            private Quaternion headBase, chestBase, headApplied, chestApplied, jawBase, jawApplied;
            private float shapeBase, shapeApplied;
            private bool applied, shapeChanged;
            public Vector3 Eye => head ? head.position : root.position+Vector3.up*1.5f;
            public void Reset()
            {
                if(!applied) return;
                if(head && Mathf.Abs(Quaternion.Dot(head.localRotation,headApplied))>.99999f) head.localRotation=headBase;
                if(chest && Mathf.Abs(Quaternion.Dot(chest.localRotation,chestApplied))>.99999f) chest.localRotation=chestBase;
                if(jaw && Mathf.Abs(Quaternion.Dot(jaw.localRotation,jawApplied))>.99999f) jaw.localRotation=jawBase;
                if(shapeChanged && face)
                {
                    int i=face.sharedMesh.GetBlendShapeIndex("Scream");
                    if(i>=0 && Mathf.Approximately(face.GetBlendShapeWeight(i),shapeApplied)) face.SetBlendShapeWeight(i,shapeBase);
                }
                applied=false; shapeChanged=false;
            }
            public void Perform(float phase,float energy,float glance,float react)
            {
                if(!root || !root.gameObject.activeInHierarchy) return;
                applied=true;
                if(head)
                {
                    headBase=head.localRotation;
                    head.localRotation*=Quaternion.Euler(Mathf.Sin(phase*.84f)*.9f+react*3.1f,glance,Mathf.Sin(phase*.67f)*.8f);
                    headApplied=head.localRotation;
                }
                if(chest)
                {
                    chestBase=chest.localRotation;
                    chest.localRotation*=Quaternion.Euler(Mathf.Sin(phase*1.7f)*.72f+react*.95f,0,Mathf.Sin(phase*.71f)*.47f);
                    chestApplied=chest.localRotation;
                }
                if(jaw)
                {
                    jawBase=jaw.localRotation;
                    jaw.localRotation*=Quaternion.Euler(-5.4f*energy,0,0);
                    jawApplied=jaw.localRotation;
                }
                else if(face && energy>.001f)
                {
                    int i=face.sharedMesh.GetBlendShapeIndex("Scream");
                    if(i>=0)
                    {
                        shapeBase=face.GetBlendShapeWeight(i);
                        shapeApplied=20*energy;
                        face.SetBlendShapeWeight(i,shapeApplied);
                        shapeChanged=true;
                    }
                }
            }
        }

        public const string Manifest = "FamilyAlbumCut/Cut";
        private const string Voices = "FamilyAlbumCut/Voice/";
        private readonly Dictionary<string,AudioClip> clips = new(StringComparer.Ordinal);
        private readonly Dictionary<string,float[]> envelopes = new(StringComparer.Ordinal);
        private IntroDialogueClip[] lines;
        private IntroDialogueView dialogue;
        private PlayableDirector director;
        private Camera view;
        private Cut script;
        private AlbumCutSet set;
        private Actor adam, sonya, mother, father, roomAdam, hallAdam;
        private IntroAlbumDinnerProps dinner;
        private Transform hallSonya;
        private SkinnedMeshRenderer smileFace;
        private Transform albumMark, phone, albumCarrier;
        private Text letter, typing, sent;
        private Image blackout;
        private Text floor;
        private AudioSource bed, score, foley, footsteps;
        private float time;
        private bool ready, paused;
        private long playedEvents;
        private float[] sourceTimes, filmTimes;
        private Action handoff;
        private int current = -1;
        private Transform mirror, doorPlate, keyProp;
        private Camera reflection;
        private RenderTexture reflected;
        private GameObject reflectionPatch;
        private Material reflectedMaterial;
        private float lastReflection;
        private IntroStoryPerformance acceptedActing;
        private SoundBank sounds;

        // Small generated config asset references the original sound material without
        // moving or duplicating the release audio files.
        [Serializable] public sealed class SoundBank
        {
            public string[] names;
            public AudioClip[] audio;
            public AudioClip Get(string key)
            {
                int i=Array.IndexOf(names,key);
                return i>=0 && i<audio.Length ? audio[i] : null;
            }
        }

        public float FilmTime => time;
        public float FilmDuration => script?.duration ?? 0;
        public int CurrentCue => current >= 0 ? script.cues[current].index : 0;
        public int CueCount => script?.cues.Length ?? 0;
        public void SetPaused(bool value) => paused=value;
        public float CueStart(int number) => StartOf(number);
        public void Seek(float seconds)
        {
            time=Mathf.Clamp(seconds,0,FilmDuration-.04f);
            playedEvents=0;
            SelectPose();
            DressAndShoot(false);
        }

        public static bool TryStart(IntroSequence sequence, PlayableDirector director, IntroPicture picture, Action onEnd)
        {
#if UNITY_EDITOR
            if(System.Environment.GetEnvironmentVariable("FP_TEST_RELEASE_OPENING")=="1") return false;
#endif
            var json=Resources.Load<TextAsset>(Manifest);
            if(!json) return false;
            var film=sequence.gameObject.AddComponent<IntroAlbumFilm>();
            film.Init(JsonUtility.FromJson<Cut>(json.text),director,picture,onEnd);
            return true;
        }

        private void Init(Cut cut,PlayableDirector d,IntroPicture picture,Action onEnd)
        {
            if(cut==null || cut.cues==null || cut.cues.Length!=99 || cut.duration<300 || cut.duration>420)
                throw new InvalidOperationException("Family-album cut is incomplete or out of range.");
            script=cut; director=d; view=picture.GetComponent<Camera>(); handoff=onEnd;
            var nodes=gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Node(string name)=>nodes.FirstOrDefault(n=>n.name==name);
            var active=(TimelineAsset)director.playableAsset;
            var speech=active.GetOutputTracks().OfType<IntroDialogueTrack>().Single();
            dialogue=(IntroDialogueView)director.GetGenericBinding(speech);
            director.ClearGenericBinding(speech);
            foreach(var t in active.GetOutputTracks().OfType<AudioTrack>())
            {
                if(director.GetGenericBinding(t) is AudioSource source) source.mute=true;
                director.ClearGenericBinding(t);
            }
            var phoneActor=Node("Adam's messages");
            phone=phoneActor;
            letter=phone.Find("Phone screen/Message from Sonya/Body").GetComponent<Text>();
            typing=phone.Find("Phone screen/Input line/Unsent draft").GetComponent<Text>();
            sent=Instantiate(typing,typing.transform.parent);
            sent.name="Sent reply"; sent.alignment=TextAnchor.MiddleRight; sent.fontSize=18;
            sent.rectTransform.sizeDelta=new Vector2(214,49);
            sent.rectTransform.anchoredPosition=new Vector2(0,49);
            sent.gameObject.SetActive(false);

            adam=Make(Node("Герой · за столом"),"Head","Chest");
            roomAdam=Make(Node("Герой · спальня"),"Head","Chest");
            hallAdam=Make(Node("Герой · коридор"),"Head","Chest");
            mother=Make(Bound("Mother").Find("Mother"),"Head","Torso");
            father=Make(Bound("Father").Find("Father"),"Head","Torso");
            sonya=Make(Bound("Aunt").Find("Aunt"),"Head","Torso");
            if(adam?.head==null || roomAdam?.head==null || mother?.head==null || father?.head==null || sonya?.head==null)
                throw new InvalidOperationException("The album cut requires the accepted four character rigs.");
            smileFace=adam.face;
            set=AlbumCutSet.Create(transform,adam.root,sonya.root);
            acceptedActing=GetComponent<IntroStoryPerformance>();
            if(acceptedActing && acceptedActing.phone)
            {
                acceptedActing.phone.gameObject.SetActive(false);
                acceptedActing.phone=null;
            }
            doorPlate=nodes.Where(n=>n.name=="Scratched latch plate")
                .OrderBy(n=>Vector3.Distance(n.position,roomAdam.Eye)).FirstOrDefault();
            if(!doorPlate)
            {
                var stage=SceneManager.GetSceneByName("Childhood");
                if(stage.isLoaded)
                    doorPlate=stage.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                        .Where(n=>n.name=="Scratched latch plate").OrderBy(n=>Vector3.Distance(n.position,roomAdam.Eye)).FirstOrDefault();
            }
            albumMark=Node("Printed table runner");
            albumCarrier=mother.left?mother.left:mother.right;
            var bank=Resources.Load<IntroAlbumSoundRefs>("FamilyAlbumCut/SetAudio");
            sounds=bank?bank.bank:new SoundBank{names=Array.Empty<string>(),audio=Array.Empty<AudioClip>()};
            dinner=new IntroAlbumDinnerProps(transform,Node("Birthday cake and candles"),new[]{father.right,mother.right,adam.right,sonya.right});
            var reference=dialogue.Source;
            bed=CreateAudio("Album • apartment",reference,true);
            score=CreateAudio("Album • headphones score",reference,false);
            foley=CreateAudio("Album • practical sounds",reference,false);
            footsteps=CreateAudio("Album • recalled footsteps",reference,false);
            ChangeBed("table",.21f);

            lines=new IntroDialogueClip[script.cues.Length];
            foreach(var cue in script.cues)
            {
                if(!clips.TryGetValue(cue.take,out var audio))
                {
                    audio=cue.take=="legacy-scream"?sounds.Get("scream"):Resources.Load<AudioClip>(Voices+cue.take);
                    if(!audio || audio.length>cue.duration+.06f)
                        throw new InvalidOperationException($"Missing or overlong album cue {cue.id} ({audio?.length}).");
                    clips.Add(cue.take,audio);
                    envelopes[cue.take]=Envelope(audio);
                }
                var line=ScriptableObject.CreateInstance<IntroDialogueClip>();
                line.id=cue.id; line.speaker=cue.who; line.russian=cue.words; line.voice=audio;
                line.voiceGain=cue.who.StartsWith("Эхо",StringComparison.Ordinal)?.77f:.94f;
                line.lowPassHz=cue.who.StartsWith("Эхо",StringComparison.Ordinal)?1660f:
                    cue.scene==6 && (cue.who=="Елена" || cue.who=="Виктор")?1950f:0f;
                lines[cue.index-1]=line;
            }
            var hud=new GameObject("Album • film frame",typeof(RectTransform),typeof(Canvas));
            hud.transform.SetParent(transform,false);
            var canvas=hud.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=210;
            var cover=new GameObject("Black after impact",typeof(RectTransform),typeof(Image));
            cover.transform.SetParent(hud.transform,false);
            var fill=cover.GetComponent<RectTransform>(); fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;
            blackout=cover.GetComponent<Image>();blackout.raycastTarget=false;blackout.color=Color.clear;
            var suffix=new GameObject("CHILDHOOD I",typeof(RectTransform),typeof(Text));
            suffix.transform.SetParent(hud.transform,false);
            var label=suffix.GetComponent<RectTransform>();label.anchorMin=new Vector2(.18f,.15f);label.anchorMax=new Vector2(.82f,.24f);
            label.offsetMin=label.offsetMax=Vector2.zero;
            floor=suffix.GetComponent<Text>();floor.alignment=TextAnchor.MiddleCenter;floor.fontSize=23;
            floor.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");floor.text="CHILDHOOD I";floor.color=Color.clear;floor.raycastTarget=false;
            SetupTimes();
            director.timeUpdateMode=DirectorUpdateMode.Manual;
            director.extrapolationMode=DirectorWrapMode.Hold;
            director.Play();
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            ready=true;SelectPose();

            Transform Bound(string name)
            {
                var t=active.GetOutputTracks().OfType<AnimationTrack>().Single(n=>n.name==name);
                return ((Animator)director.GetGenericBinding(t)).transform;
            }
        }

        private static Actor Make(Transform root,string head,string chest)
        {
            if(!root) return null;
            var t=root.GetComponentsInChildren<Transform>(true);
            Transform Find(string n)=>t.FirstOrDefault(x=>x.name==n);
            return new Actor{root=root,head=Find(head),chest=Find(chest)??Find("Chest"),jaw=Find("Jaw"),
                left=Find("Hand_L")??Find("Left hand"),right=Find("Hand_R")??Find("Right hand"),
                face=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.name=="Body")};
        }

        private float StartOf(int n)=>script.cues[Mathf.Clamp(n-1,0,script.cues.Length-1)].start;
        private float EndOf(int n)=>StartOf(n)+script.cues[n-1].duration;
        private float Shutter=>EndOf(49)+3.04f;
        private float Cry=>StartOf(98);
        private float Hall=>StartOf(52)-1.8f;
        private float Bedroom=>EndOf(67)+3.3f;
        private float Door=>StartOf(71)-1.1f;
        private float FilmEnd=>script.duration;

        private void SetupTimes()
        {
            (float film,float pose)[] marks={
                (0,0),(StartOf(1),5.0f),(EndOf(6),10.9f),(StartOf(7),14.9f),(StartOf(10),18.6f),
                (StartOf(13),22.2f),(StartOf(20),25.7f),(StartOf(22),27.1f),(StartOf(36),39.4f),
                (StartOf(41),54.05f),(StartOf(45),60.1f),(StartOf(46),64.3f),(StartOf(48),72f),
                (Shutter,76f),(StartOf(50),77.5f),(StartOf(51),79.2f),
                (Hall,82.65f),(StartOf(52)+1.2f,85.0f),(EndOf(63),85.8f),(Bedroom,87.6f),
                (Bedroom+5.0f,93.1f),(StartOf(68)-9.8f,95.8f),(StartOf(68),98.65f),
                (StartOf(70),104.4f),(Door,110.2f),(StartOf(71),111.2f),
                (StartOf(81),117.8f),(StartOf(89),124.8f),(StartOf(90),125.5f),
                (StartOf(94),130.9f),(StartOf(97),135.2f),(Cry,136.92f),
                (Cry+1.23f,138.16f),(StartOf(99)-.8f,142.8f),(FilmEnd-.05f,147.85f)
            };
            var ordered=marks.OrderBy(m=>m.film).ToArray();
            filmTimes=ordered.Select(m=>m.film).ToArray();
            sourceTimes=ordered.Select(m=>m.pose).ToArray();
            for(int i=1;i<ordered.Length;i++)
                if(!(filmTimes[i]>filmTimes[i-1]) || sourceTimes[i]<sourceTimes[i-1])
                    throw new InvalidOperationException($"Album edit map overlaps at {ordered[i]}.");
        }

        private void Update()
        {
            if(!ready || paused) return;
            time+=Mathf.Min(.115f,Time.deltaTime);
            if(time>=FilmEnd)
            {
                ready=false;
                StopSound();
                handoff();
                return;
            }
            SelectPose();
        }

        private void LateUpdate()
        {
            if(ready&&!paused) DressAndShoot(true);
        }

        private void SelectPose()
        {
            dinner?.Restore();
            foreach(var a in new[]{adam,roomAdam,hallAdam,sonya,mother,father}) a?.Reset();
            int i=Array.BinarySearch(filmTimes,time);
            if(i<0) i=~i-1;
            i=Mathf.Clamp(i,0,filmTimes.Length-2);
            director.time=Mathf.Lerp(sourceTimes[i],sourceTimes[i+1],Mathf.InverseLerp(filmTimes[i],filmTimes[i+1],time));
            director.Evaluate();
        }

        private void DressAndShoot(bool playback)
        {
            int active=-1;
            for(int i=0;i<script.cues.Length;i++)
            {
                var c=script.cues[i];
                if(time<c.start)break;
                if(time<c.start+c.duration)active=i;
            }
            current=active;
            Cue cue=active<0?null:script.cues[active];
            float offset=cue==null?0:time-cue.start;
            dialogue.Show(active<0?null:lines[active],offset,playback);
            float loud=cue==null?0:Energy(cue.take,offset);
            bool m1=time>=StartOf(20)-1.1f && time<StartOf(22)-.48f;
            bool m2=time>=StartOf(64)-.75f && time<Bedroom-.45f;
            bool revisit=time>=StartOf(90)-.32f && time<StartOf(94)-.15f;
            int memory=m1 || revisit && time<StartOf(92)?1:m2 || revisit?2:0;
            float age=m1?time-(StartOf(20)-1.1f):m2?time-(StartOf(64)-.75f):time-StartOf(90);
            set.ShowMemory(memory,Mathf.Max(0,age));
            bool album=time>=StartOf(10)-4.5f && time<StartOf(41)-1.0f;
            if(album)
            {
                Vector3 table=albumMark?albumMark.position:new Vector3(0,1.02f,.35f);
                Vector3 destination=new(table.x-.18f,table.y+.024f,table.z+.14f);
                float carry=Mathf.SmoothStep(0,1,Mathf.InverseLerp(StartOf(10)-4.5f,StartOf(10)-1.0f,time));
                Vector3 from=albumCarrier?albumCarrier.position+Vector3.up*.03f:destination;
                set.PlaceAlbum(Vector3.Lerp(from,destination,carry),Quaternion.Euler(0,18f,0));
            }
            set.ShowAlbum(album && memory==0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(StartOf(13)-1.65f,StartOf(13)-.2f,time)));

            Actor speaker=(cue?.who) switch { "Адам"=>time<Hall?adam:time<Bedroom && hallAdam!=null?hallAdam:roomAdam,"Соня"=>sonya,"Елена"=>mother,"Виктор"=>father,_=>null };
            if(!revisit && time<Cry-.3f)
            {
                int order=0;
                foreach(var a in new[]{adam,sonya,mother,father,roomAdam,hallAdam})
                {
                    if(a==null) continue;
                    float look=(cue!=null && a!=speaker && a!=roomAdam)?1.8f*Mathf.Sin(time*.95f+order):0f;
                    float tension=time>StartOf(28) && time<StartOf(40)?1f:0f;
                    a.Perform(time+order++*.81f,a==speaker?loud:0,look, a==adam?tension:0f);
                }
            }
            float grin=Window(time,Shutter-.52f,Shutter-.10f,Shutter+.10f,Shutter+.45f);
            if(smileFace)
            {
                int smile=smileFace.sharedMesh.GetBlendShapeIndex("Photo Smile");
                if(smile>=0)smileFace.SetBlendShapeWeight(smile,grin*60);
            }

            dinner?.Set(time,StartOf(5),EndOf(6));
            SetPhone();
            StageHall(memory==0,cue,loud);
            if(memory!=0)
            {
                set.MemoryCamera(memory,Mathf.Max(0,age),out var pos,out var aim);
                Aim(pos,aim,38f);
            }
            else if(album && (time<StartOf(10)+1.35f || time>=StartOf(13)-1.8f && time<StartOf(14)))
            {
                set.AlbumCamera(time,out var pos,out var aim);
                Aim(pos,aim,35f);
            }
            else if(time<Hall && cue!=null && cue.index>=7 && cue.index<=40 && speaker!=null)
                Close(speaker.Eye-new Vector3(0,.14f,0),cue.index, speaker==adam?35f:39f);
            else if(time<Hall && time>=StartOf(1) && time<=EndOf(6) && speaker!=null)
                Close(speaker.Eye-new Vector3(0,.11f,0),cue.index,40f);
            else if(time>=Hall && time<Bedroom && hallSonya && hallSonya.gameObject.activeInHierarchy)
            {
                var hero=hallAdam??roomAdam;
                Vector3 pair=(hallSonya.position+hero.Eye)*.5f;
                pair.y=hero.Eye.y-.17f;
                Close(pair,cue?.index??54,43f);
            }
            else if(time>=Door && time<Cry-.05f && cue!=null && cue.index!=90)
            {
                if(cue.index>=94 || cue.who=="Елена" || cue.who=="Виктор")
                    Close(doorPlate?doorPlate.position:new Vector3(10.73f,1.18f,-1.30f),cue.index,39f);
                else Close(roomAdam.Eye-(Vector3.up*.12f),cue.index,35f);
            }
            if(phone && phone.gameObject.activeInHierarchy && time>=StartOf(68)-20.9f && time<StartOf(68)-7.6f)
            {
                view.ResetProjectionMatrix();
                var pos=phone.position-phone.forward*.33f+Vector3.up*.14f;
                Aim(pos,phone.position+phone.up*.026f,41f);
            }
            StageKey();
            Reflection(memory);
            float black=Window(time,Cry+1.14f,Cry+1.50f,Cry+3.15f,Cry+4.0f);
            blackout.color=new Color(0,0,0,black);
            floor.color=new Color(.9f,.83f,.72f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(FilmEnd-2.0f,FilmEnd-.6f,time)));
            if(playback) Mix(memory);
        }

        private void Close(Vector3 point,int beat,float lens)
        {
            Vector3 at=view.transform.position;
            Vector3 dir=point-at;
            if(dir.sqrMagnitude<.1f || dir.sqrMagnitude>130f)return;
            Vector3 side=Vector3.Cross(Vector3.up,dir).normalized;
            at+=side*((beat%2==0?1:-1)*.18f);
            at+=dir.normalized*Mathf.Clamp((dir.magnitude-2.65f)*.22f,0,.74f);
            Aim(at,point,lens);
        }

        private void Aim(Vector3 pos,Vector3 look,float lens)
        {
            if((pos-look).sqrMagnitude<.04f)return;
            view.ResetProjectionMatrix();
            view.orthographic=false;
            view.fieldOfView=lens;
            view.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(look-pos));
        }

        private void StageHall(bool visible,Cue c,float loud)
        {
            bool inHall=visible && time>=Hall+.25f && time<EndOf(63)+2.0f;
            if(inHall && !hallSonya)
            {
                hallSonya=Instantiate(sonya.root.gameObject).transform;
                hallSonya.name="Sonya • hallway farewell";
                hallSonya.SetParent(transform,true);
                foreach(var a in hallSonya.GetComponentsInChildren<Animator>(true))a.enabled=false;
            }
            if(!hallSonya)return;
            hallSonya.gameObject.SetActive(inHall);
            if(!inHall)return;
            var actor=hallAdam??roomAdam;
            Vector3 hero=actor.head.position;
            Vector3 forward=Vector3.ProjectOnPlane(actor.head.forward,Vector3.up).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,forward);
            float arrival=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Hall+.25f,StartOf(52)+1.6f,time));
            float embrace=Window(time,EndOf(61),StartOf(62)+.2f,EndOf(62),EndOf(63)+.25f);
            float leaving=Mathf.SmoothStep(0,1,Mathf.InverseLerp(EndOf(63),EndOf(63)+1.8f,time));
            Vector3 loc=hero+side*(1.17f-.53f*arrival-.23f*embrace+leaving*.83f)+forward*(.75f-.37f*arrival);
            loc.y=.02f;
            hallSonya.SetPositionAndRotation(loc,Quaternion.LookRotation(Vector3.ProjectOnPlane(hero-loc,Vector3.up)));
            var head=hallSonya.Find("Head");
            if(head)head.localRotation=Quaternion.Euler(embrace*9f+Mathf.Sin(time*1.45f)*1.8f,leaving*21f,embrace*11f);
            var jaw=head?head.Find("Jaw"):null;
            if(jaw)jaw.localRotation=Quaternion.Euler(c?.who=="Соня"?-loud*5.2f:0,0,0);
        }

        private void SetPhone()
        {
            if(!phone)return;
            letter.text="Если захочешь поговорить, я на связи.";
            float msgStart=StartOf(68)-20.5f;
            float age=time-msgStart;
            bool show=time>=msgStart-.4f && time<msgStart+12.9f;
            string draft="Забери меня отсюда.";
            string reply="Спасибо, что приехала.";
            phone.gameObject.SetActive(show);
            var priorDraft=phone.Find("Phone screen/Input line/Draft begins");
            var cursor=phone.Find("Phone screen/Input line/Cursor");
            if(priorDraft)priorDraft.gameObject.SetActive(false);
            if(cursor)cursor.gameObject.SetActive(false);
            typing.gameObject.SetActive(show && age>=.95f && age<10.8f);
            if(show)
            {
                if(age<6f)
                {
                    int n=age<3.6f?Mathf.RoundToInt(Mathf.InverseLerp(1.0f,3.55f,age)*draft.Length):
                        Mathf.RoundToInt(draft.Length*(1-Mathf.InverseLerp(4.5f,6f,age)));
                    typing.text=draft.Substring(0,n);
                }
                else
                {
                    int n=Mathf.RoundToInt(Mathf.InverseLerp(6.6f,9.3f,age)*reply.Length);
                    typing.text=reply.Substring(0,n);
                }
                sent.text=reply;
            }
            sent.gameObject.SetActive(show && age>=10.8f);
        }

        private void StageKey()
        {
            float begin=StartOf(96)-.66f, end=EndOf(96)+.22f;
            bool show=doorPlate && time>=begin && time<end;
            if(!show){if(keyProp)keyProp.gameObject.SetActive(false);return;}
            if(!keyProp)
            {
                var o=new GameObject("Album • old brass bedroom key",typeof(MeshFilter),typeof(MeshRenderer));
                keyProp=o.transform;
                keyProp.SetParent(transform,false);
                var mesh=new Mesh{name="Brass bow and milled key"};
                var v=new List<Vector3>();var tri=new List<int>();
                for(int i=0;i<24;i++)
                {
                    float a=2*Mathf.PI*i/24f, b=2*Mathf.PI*(i+1)/24f;
                    Vector2 Pt(float angle,float r)=>new Vector2(Mathf.Sin(angle)*r,.042f+Mathf.Cos(angle)*r);
                    Quad(Pt(a,.026f),Pt(b,.026f),Pt(b,.014f),Pt(a,.014f));
                }
                Quad(new(-.007f,.028f),new(.007f,.028f),new(.007f,-.069f),new(-.007f,-.069f));
                Quad(new(.005f,-.052f),new(.023f,-.052f),new(.023f,-.064f),new(.005f,-.064f));
                Quad(new(.005f,-.036f),new(.017f,-.036f),new(.017f,-.045f),new(.005f,-.045f));
                mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
                o.GetComponent<MeshFilter>().sharedMesh=mesh;
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.58f,.39f,.17f)};
                mat.SetFloat("_Metallic",.73f);mat.SetFloat("_Smoothness",.68f);
                o.GetComponent<MeshRenderer>().sharedMaterial=mat;
                void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
                {
                    int i=v.Count;
                    for(int layer=0;layer<2;layer++)
                    {
                        float z=layer*.006f;
                        v.Add(new Vector3(a.x,a.y,z));v.Add(new Vector3(b.x,b.y,z));
                        v.Add(new Vector3(c.x,c.y,z));v.Add(new Vector3(d.x,d.y,z));
                    }
                    tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3,i+4,i+6,i+5,i+4,i+7,i+6});
                    for(int j=0;j<4;j++)
                    {
                        int n=(j+1)%4;
                        tri.AddRange(new[]{i+j,i+j+4,i+n,i+n,i+j+4,i+n+4});
                    }
                }
            }
            keyProp.gameObject.SetActive(true);
            Vector3 face=Vector3.ProjectOnPlane(view.transform.position-doorPlate.position,Vector3.up).normalized;
            if(face.sqrMagnitude<.05f)face=doorPlate.forward;
            float thrust=Mathf.SmoothStep(0,1,Mathf.InverseLerp(begin,StartOf(96)+.46f,time));
            var right=Vector3.Cross(Vector3.up,face);
            Vector3 hole=doorPlate.position-Vector3.up*.053f;
            keyProp.SetPositionAndRotation(hole+face*(.135f-thrust*.077f)+right*.014f,
                Quaternion.LookRotation(Vector3.up,face)*Quaternion.Euler(0,0,thrust*23f));
            Aim(hole+face*.72f+right*.29f+Vector3.up*.12f,hole+Vector3.up*.006f,38f);
        }

        private void Reflection(int memory)
        {
            bool glint=memory==0 && (time>=Door-2.05f && time<Door-1.42f ||
                time>=StartOf(93)-.06f && time<StartOf(94)-.45f);
            if(!glint)
            {
                if(reflectionPatch)reflectionPatch.SetActive(false);
                return;
            }
            if(!mirror)
            {
                var child=SceneManager.GetSceneByName("Childhood");
                if(child.isLoaded)mirror=child.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                    .FirstOrDefault(t=>t.name=="Bedroom mirror");
            }
            if(!mirror)return;
            if(!reflectionPatch)
            {
                reflected=new RenderTexture(384,384,16,RenderTextureFormat.ARGB32);
                var cam=new GameObject("Album • dream reflection camera");
                cam.transform.SetParent(transform,false);
                reflection=cam.AddComponent<Camera>();reflection.enabled=false;reflection.fieldOfView=34;
                reflection.targetTexture=reflected;
                reflectionPatch=GameObject.CreatePrimitive(PrimitiveType.Quad);
                reflectionPatch.name="Album • remembered reflection";
                reflectionPatch.transform.SetParent(mirror,false);
                reflectionPatch.transform.localPosition=new Vector3(0,0,-.038f);
                reflectionPatch.transform.localScale=new Vector3(.576f,.736f,1);
                var hit=reflectionPatch.GetComponent<Collider>();if(hit)Destroy(hit);
                Shader shader=Shader.Find("Universal Render Pipeline/Unlit");
                if(!shader)shader=Shader.Find("Unlit/Texture");
                reflectedMaterial=new Material(shader);
                reflectedMaterial.mainTexture=reflected;
                reflectionPatch.GetComponent<MeshRenderer>().sharedMaterial=reflectedMaterial;
            }
            if(Mathf.Abs(time-lastReflection)>.17f || !reflectionPatch.activeSelf)
            {
                set.ShowMemory(1,2.4f);
                set.MemoryCamera(1,2.4f,out var pos,out var aim);
                reflection.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(aim-pos));
                reflection.Render();
                set.ShowMemory(0,0);
                lastReflection=time;
            }
            reflectionPatch.SetActive(true);
            Aim(new Vector3(11.53f,1.63f,.44f),mirror.position,37);
        }

        private void Mix(int memory)
        {
            string layer=time<Hall && memory==0?"table":time<Cry+1.2f?"room":null;
            ChangeBed(layer,layer=="table"?.21f:.18f);
            CueEvent(0,StartOf(5)-.55f,"cup",.58f);
            CueEvent(1,StartOf(10)-.97f,"cloth",.55f);
            CueEvent(2,StartOf(13)-.83f,"paper",.52f);
            CueEvent(3,EndOf(21)+.41f,"step",.62f);
            CueEvent(4,EndOf(21)+1.13f,"step2",.55f);
            CueEvent(5,EndOf(21)+4.65f,"step",.39f);
            CueEvent(6,EndOf(40)+.5f,"tv",.32f);
            CueEvent(7,Shutter,"shutter",.79f);
            CueEvent(8,EndOf(63)+1.21f,"latch",.68f);
            CueEvent(9,Bedroom+1.6f,"latch",.47f);
            CueEvent(10,StartOf(68)-20.5f,"buzz",.66f);
            CueEvent(11,StartOf(68)-7.7f,"headphones",.61f);
            CueEvent(12,StartOf(68)-7.2f,"score",.52f,score);
            CueEvent(13,EndOf(70)+.95f,"headphones",.47f);
            CueEvent(14,EndOf(70)+1.85f,"breath",.51f);
            CueEvent(15,Door,"knock",.57f);
            CueEvent(16,EndOf(75)+.2f,"latch",.49f);
            CueEvent(17,EndOf(84)+.4f,"latch",.72f);
            CueEvent(18,EndOf(89)+.62f,"step",.72f,footsteps);
            CueEvent(19,EndOf(89)+1.18f,"step2",.73f,footsteps);
            CueEvent(20,EndOf(89)+1.77f,"step",.79f,footsteps);
            CueEvent(21,EndOf(89)+2.35f,"step2",.82f,footsteps);
            CueEvent(22,StartOf(94)-.33f,"key",.66f);
            CueEvent(23,StartOf(96)-.57f,"key",.85f);
            CueEvent(24,Cry+.51f,"break",.98f);
            if(time>EndOf(70)+.75f && score.isPlaying)score.Stop();
            if(time>Cry+1.24f){if(bed.isPlaying)bed.Stop();if(score.isPlaying)score.Stop();}
            if(time>Cry+1.66f && time<Cry+3.1f && foley.isPlaying)foley.Stop();
        }

        private void CueEvent(int bit,float at,string name,float gain,AudioSource source=null)
        {
            if((playedEvents&(1L<<bit))!=0 || time<at)return;
            playedEvents|=1L<<bit;
            if(time-at>.21f)return;
            var audio=sounds.Get(name);
            if(audio)(source?source:foley).PlayOneShot(audio,gain);
        }

        private AudioSource CreateAudio(string label,AudioSource sample,bool loop)
        {
            var obj=new GameObject(label);obj.transform.SetParent(transform,false);
            var a=obj.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;a.loop=loop;
            if(sample)a.outputAudioMixerGroup=sample.outputAudioMixerGroup;
            return a;
        }

        private void ChangeBed(string key,float level)
        {
            AudioClip next=key==null?null:sounds.Get(key);
            if(bed.clip==next)return;
            bed.Stop();bed.clip=next;bed.volume=level;
            if(next)bed.Play();
        }

        private static float[] Envelope(AudioClip clip)
        {
            int step=Mathf.Max(1,clip.frequency/30);
            var f=new float[clip.samples*clip.channels];
            int count=Mathf.Max(1,Mathf.CeilToInt(clip.samples/(float)step));
            var envelope=new float[count];
            if(!clip.GetData(f,0))return envelope;
            for(int i=0;i<count;i++)
            {
                int from=i*step*clip.channels, to=Mathf.Min(f.Length,from+step*clip.channels);
                float p=0;for(int j=from;j<to;j++)p+=f[j]*f[j];
                envelope[i]=Mathf.Clamp01((Mathf.Sqrt(p/Mathf.Max(1,to-from))-.015f)*9.4f);
            }
            return envelope;
        }

        private float Energy(string take,float offset)
        {
            if(!envelopes.TryGetValue(take,out var samples))return 0;
            float at=offset*30;int i=Mathf.Clamp((int)at,0,samples.Length-1);
            return Mathf.Lerp(samples[i],samples[Mathf.Min(i+1,samples.Length-1)],Mathf.Clamp01(at-i));
        }

        private static float Window(float t,float a,float b,float c,float d)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(c,d,t)));

        private void StopSound()
        {
            if(dialogue)dialogue.Show(null,0,false);
            foreach(var source in new[]{bed,score,foley,footsteps})if(source)source.Stop();
        }

        private void OnDestroy()
        {
            dinner?.Restore();
            StopSound();
            if(lines!=null)foreach(var c in lines)if(c)Destroy(c);
            if(reflectionPatch)Destroy(reflectionPatch);
            if(reflected)Destroy(reflected);
            if(reflectedMaterial)Destroy(reflectedMaterial);
        }
    }
}
