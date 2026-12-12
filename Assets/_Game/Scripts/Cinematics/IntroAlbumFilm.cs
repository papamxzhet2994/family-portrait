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
        private IntroAlbumPresentActing presentActing;
        private IntroAlbumHeroProps hero;
        public int RestagedPropCount => hero?.ModelCount ?? 0;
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
        private Transform mirror, doorPlate;
        private Renderer[] legacyHardware;
        private bool[] restoreHardware; private bool hardwareHidden;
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
        public int CueCount => script?.cues.Count(c => c.duration > 0) ?? 0;
        public bool IsCueAudible(int index) => script != null && index >= 1 && index <= script.cues.Length && script.cues[index-1].duration > 0;
        public int CurrentMemory { get; private set; }
        public string CurrentShot { get; private set; }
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
            if(cut==null || cut.cues==null || cut.cues.Length!=99 || cut.duration<140 || cut.duration>180)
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
            hero=new IntroAlbumHeroProps(transform);
            hero.AddBinding(set.transform);
            hero.AddDoorHardware();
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
            if(doorPlate)
            {
                var stage=SceneManager.GetSceneByName("Childhood");
                var gameplay=stage.isLoaded?stage.GetRootGameObjects().SelectMany(n=>n.GetComponentsInChildren<Transform>(true)):Enumerable.Empty<Transform>();
                legacyHardware=nodes.Concat(gameplay).Where(n=>n.name.StartsWith("Lever and latch height",StringComparison.Ordinal)
                    && Vector3.Distance(n.position,doorPlate.position)<.46f)
                    .SelectMany(n=>n.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                restoreHardware=legacyHardware.Select(r=>r.enabled).ToArray();
            }
            albumMark=Node("Printed table runner");
            presentActing=new IntroAlbumPresentActing(transform,adam.root,sonya.root,mother.root,father.root,hallAdam?.root,roomAdam.root,albumMark);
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
                if(cue.duration <= 0) continue;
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
        // Deliberate edit points, independent of subtitle length or actor turns.
        private const float FirstMemory=21.4f, FirstReturn=34f, Shutter=65.18f, Hall=70f,
            SecondMemory=82f, Bedroom=94f, Buzz=96.15f, Door=115.35f, Cry=145.15f;
        private float FilmEnd=>script.duration;

        private void SetupTimes()
        {
            // The old Timeline supplies short uninterrupted actions, not the pace
            // of the new film. Poses skipped beneath editorial cuts never race.
            (float film,float pose)[] marks={
                (0,0),(2.1f,5f),(9f,10.9f),(12f,14.9f),(15.2f,18.6f),
                (21.4f,22.2f),(34f,27.1f),(41.1f,32.9f),(49.3f,39.4f),(52f,54.05f),
                (56.1f,60.1f),(58.75f,64.3f),(62.2f,72f),(65.18f,76f),
                (66.15f,77.5f),(68f,79.2f),(70f,82.65f),(73f,85f),(82f,85.8f),
                (94f,87.6f),(99.5f,93.1f),(104.9f,95.8f),(109.7f,98.65f),
                (113.55f,104.4f),(115.35f,110.2f),(116.4f,111.2f),
                (124.2f,117.8f),(132.1f,124.8f),(134.3f,125.5f),(139f,130.9f),
                (144.1f,135.2f),(145.15f,136.92f),(146.38f,138.16f),
                (152f,142.8f),(157.95f,147.85f)
            };
            filmTimes=marks.Select(m=>m.film).ToArray();
            sourceTimes=marks.Select(m=>m.pose).ToArray();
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
            presentActing?.Restore();
            dinner?.Restore();
            foreach(var a in new[]{adam,roomAdam,hallAdam,sonya,mother,father}) a?.Reset();
            int i=Array.BinarySearch(filmTimes,time);
            if(i<0) i=~i-1;
            i=Mathf.Clamp(i,0,filmTimes.Length-2);
            float span=sourceTimes[i+1]-sourceTimes[i], age=time-filmTimes[i];
            float rate=span/(filmTimes[i+1]-filmTimes[i]);
            // Near-native velocity when there is motion, then a short hold.
            // A large forward jump happens only across shot changes.
            director.time=sourceTimes[i]+Mathf.Min(span,Mathf.Clamp(rate,.88f,1.42f)*age);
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
            int memory=time>=FirstMemory && time<FirstReturn?1:
                time>=SecondMemory && time<Bedroom?2:
                time>=134.35f && time<136.42f?1:
                time>=136.42f && time<138.45f?2:0;
            float age=time>=134.35f && memory!=0
                ? (memory==1?7.2f+(time-134.35f):5f+(time-136.42f))
                : memory==1?time-FirstMemory:time-SecondMemory;
            CurrentMemory=memory;
            set.ShowMemory(memory,Mathf.Max(0,age));
            bool album=time>=11.4f && time<FirstMemory;
            if(album)
            {
                Vector3 table=albumMark?albumMark.position:new Vector3(0,1.02f,.35f);
                Vector3 destination=new(table.x-.18f,table.y+.024f,table.z+.14f);
                float carry=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11.4f,12.85f,time));
                Vector3 from=albumCarrier?albumCarrier.position+Vector3.up*.03f:destination;
                set.PlaceAlbum(Vector3.Lerp(from,destination,carry),Quaternion.Euler(0,18f,0));
            }
            set.ShowAlbum(album && memory==0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(15.15f,17.05f,time)));

            Actor speaker=(cue?.who) switch { "Адам"=>time<Hall?adam:time<Bedroom && hallAdam!=null?hallAdam:roomAdam,"Соня"=>sonya,"Елена"=>mother,"Виктор"=>father,_=>null };
            if(memory==0 && time<Cry-.3f)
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

            dinner?.Set(time,8.35f,11.4f);
            SetPhone();
            StageHall(memory==0,cue,loud);
            presentActing.Apply(time,memory,hallSonya,view.transform);
            hero.Style(presentActing.EarlyPhone);
            CaptureComposition(memory,age);
            StageKey();
            Reflection(memory);
            float black=Window(time,Cry+1.14f,Cry+1.50f,Cry+3.15f,Cry+4.0f);
            blackout.color=new Color(0,0,0,black);
            floor.color=new Color(.9f,.83f,.72f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(FilmEnd-2.0f,FilmEnd-.6f,time)));
            if(playback) Mix(memory);
        }

        private void CaptureComposition(int memory,float age)
        {
            if(memory!=0)
            {
                CurrentShot=memory==1?"child-latch":"sonya-beyond-door";
                set.MemoryCamera(memory,Mathf.Max(0,age),out var pos,out var aim);
                Aim(pos,aim,38f);
                return;
            }

            // Keep the staging axis and hold shots across lines; reactions and
            // physical objects, not a subtitle's speaker, determine the cut.
            if(time<2.1f) { CurrentShot="table-establishing"; return; }
            if(time<6.14f) { TableShot("parents-across-table",father.Eye,mother.Eye,45f,.73f,.16f); return; }
            if(time<8.22f)
            {
                var device=presentActing.EarlyPhone;
                Vector3 look=device&&Mathf.Abs(sonya.Eye.y-device.position.y)<.64f
                    ? Vector3.Lerp(sonya.Eye,device.position,.11f) : sonya.Eye;
                PortraitBeat("sonya-teases-adam",look,device?43f:42f,.69f);
                return;
            }
            if(time<11.38f) { PortraitBeat("adam-almost-smiles",adam.Eye,41f,-.27f); return; }
            if(time<21.4f)
            {
                CurrentShot="school-photo-in-album";
                set.AlbumCamera(time,out var position,out var look);
                Aim(position,look,37f);
                return;
            }
            if(time<39.55f) { TableShot("adam-reacts-in-silence",adam.Eye,adam.Eye,36f,.56f,-.23f); return; }
            if(time<45.4f) { TableShot("father-wont-look-up",father.Eye,father.Eye,35f,.57f,.24f); return; }
            if(time<52f) { TableShot("adam-framed-alone",adam.Eye,adam.Eye,37f,.55f,-.32f); return; }
            if(time<58.74f) { CurrentShot="getting-up-for-portrait"; return; }
            if(time<62.15f) { CurrentShot="setting-the-phone"; return; }
            if(time<69.99f) { CurrentShot="family-portrait"; return; }
            if(time<SecondMemory)
            {
                CurrentShot="hallway-over-shoulder";
                if(hallSonya && hallSonya.gameObject.activeInHierarchy)
                {
                    var hero=hallAdam??roomAdam;
                    Vector3 eyes=hallSonya.position+Vector3.up*(hero.Eye.y-hallSonya.position.y);
                    Vector3 pair=(hero.Eye+eyes)*.5f-Vector3.up*.18f;
                    Vector3 from=view.transform.position;
                    Vector3 ray=Vector3.ProjectOnPlane(from-pair,Vector3.up);
                    if(ray.sqrMagnitude>.25f && ray.sqrMagnitude<35)
                    {
                        Vector3 screen=Vector3.Cross(Vector3.up,ray.normalized);
                        Vector3 at=from-screen*.13f+Vector3.up*.10f;
                        Aim(at,pair,43f);
                    }
                }
                return;
            }
            if(time>=Buzz-.15f && time<Buzz+8.22f && phone && phone.gameObject.activeInHierarchy)
            {
                CurrentShot="phone-unsent-request";
                Aim(phone.position-phone.forward*.33f+Vector3.up*.14f,phone.position+phone.up*.026f,41f);
                return;
            }
            if(time<Door)
            {
                CurrentShot=time<109.7f?"adam-bedroom":"headphones-coming-off";
                if(time>=104.44f && time<109.7f)
                {
                    Vector3 eyes=roomAdam.Eye;
                    Vector3 viewAt=eyes+new Vector3(-1.32f,.11f,.40f);
                    Aim(viewAt,eyes-Vector3.up*.29f,43f);
                }
                return;
            }
            if(time<Cry)
            {
                bool onDoor=time<117.35f || time>=124.25f && time<134.35f || time>=138.45f && time<141.35f;
                CurrentShot=onDoor?"door-same-height":"adam-hears-the-lock";
                if(onDoor && doorPlate)
                {
                    Vector3 latch=doorPlate.position;
                    Vector3 normal=Vector3.ProjectOnPlane(view.transform.position-latch,Vector3.up).normalized;
                    if(normal.sqrMagnitude<.1f) normal=doorPlate.forward;
                    Vector3 side=Vector3.Cross(Vector3.up,normal).normalized;
                    // Retain the illuminated hinge-side reveal rather than
                    // shooting edge-on from Adam's exact standing position.
                    Vector3 at=latch+normal*1.85f+side*.48f+Vector3.up*.16f;
                    Aim(at,latch+Vector3.up*.30f,44f);
                }
                else
                {
                    Vector3 at=view.transform.position;
                    Vector3 point=roomAdam.Eye-Vector3.up*.12f;
                    if((at-point).sqrMagnitude<45) Aim(at,point,33f);
                }
                return;
            }
            CurrentShot="mirror-and-handoff";
        }

        private void PortraitBeat(string id,Vector3 eye,float lens,float shoulder)
        {
            CurrentShot=id;
            Vector3 center=albumMark?albumMark.position:Vector3.zero;
            Vector3 direction=Vector3.ProjectOnPlane(center-eye,Vector3.up).normalized;
            if(direction.sqrMagnitude<.1f) return;
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            Vector3 at=eye+direction*1.46f+side*shoulder+Vector3.up*.11f;
            if(albumMark) at.y=Mathf.Max(at.y,albumMark.position.y+.26f);
            Aim(at,eye-Vector3.up*.15f,lens);
        }

        private void TableShot(string id,Vector3 a,Vector3 b,float lens,float distance,float shoulder)
        {
            CurrentShot=id;
            Vector3 target=(a+b)*.5f-Vector3.up*.12f;
            Vector3 center=albumMark?albumMark.position:target-Vector3.up*.45f;
            Vector3 baseRay=Vector3.ProjectOnPlane(view.transform.position-center,Vector3.up);
            if(baseRay.sqrMagnitude<.1f) return;
            Vector3 n=baseRay.normalized;
            Vector3 side=Vector3.Cross(Vector3.up,n);
            // Stable shoulder direction; a slow four-centimetre dolly is enough.
            float drift=Mathf.Sin(time*.33f)*.04f;
            Vector3 at=Vector3.Lerp(view.transform.position,center+n*1.42f,distance)
                +side*(shoulder+drift);
            at.y=Mathf.Max(center.y+.16f,target.y+.11f);
            Aim(at,target,lens);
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
            // The doorway is narrow: bring Sonya into the lit lane from
            // camera-left rather than crossing into the dark side of the jamb.
            Vector3 forward=Vector3.ProjectOnPlane(hero-view.transform.position,Vector3.up).normalized;
            if(forward.sqrMagnitude<.1f) forward=Vector3.ProjectOnPlane(actor.root.forward,Vector3.up).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,forward);
            float arrival=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Hall+.25f,StartOf(52)+1.6f,time));
            float embrace=Window(time,EndOf(61),StartOf(62)+.2f,EndOf(62),EndOf(63)+.25f);
            float leaving=Mathf.SmoothStep(0,1,Mathf.InverseLerp(EndOf(63),EndOf(63)+1.8f,time));
            Vector3 loc=hero-side*(.84f-.26f*arrival-.12f*embrace+leaving*.39f)-forward*(.92f-.41f*arrival+leaving*.45f);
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
            float age=(time-Buzz)*1.6f;
            bool show=time>=Buzz-.15f && time<Buzz+8.22f;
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

        private void ShowLegacyHardware(bool show)
        {
            if(legacyHardware==null || hardwareHidden==!show)return;
            if(!show)for(int i=0;i<legacyHardware.Length;i++)restoreHardware[i]=legacyHardware[i]&&legacyHardware[i].enabled;
            hardwareHidden=!show;
            for(int i=0;i<legacyHardware.Length;i++)
                if(legacyHardware[i])legacyHardware[i].enabled=show&&restoreHardware[i];
        }

        private void StageKey()
        {
            bool toShow=doorPlate && time>=140.98f && time<143.7f;
            hero.Lock.gameObject.SetActive(toShow);
            hero.Key.gameObject.SetActive(toShow);
            hero.Grip.gameObject.SetActive(toShow);
            ShowLegacyHardware(!toShow);
            if(!toShow) return;

            Vector3 plate=doorPlate.position;
            Vector3 direction=Vector3.ProjectOnPlane(view.transform.position-plate,Vector3.up).normalized;
            Vector3 plateNormal=Vector3.ProjectOnPlane(doorPlate.forward,Vector3.up).normalized;
            if(plateNormal.sqrMagnitude>.2f && Mathf.Abs(Vector3.Dot(direction,plateNormal))>.45f)
                direction=plateNormal*(Vector3.Dot(direction,plateNormal)>=0?1:-1);
            if(direction.sqrMagnitude<.1f) direction=Vector3.right;
            Vector3 side=Vector3.Cross(Vector3.up,direction).normalized;
            float approach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(140.98f,141.55f,time));
            float seat=Mathf.SmoothStep(0,1,Mathf.InverseLerp(141.51f,142.13f,time));
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(142.16f,142.69f,time));
            float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(143.05f,143.68f,time));
            Vector3 hole=plate-Vector3.up*.053f+direction*.108f;
            Quaternion closeYaw=Quaternion.LookRotation(direction,Vector3.up);
            hero.Lock.SetPositionAndRotation(hole+Vector3.up*.038f-direction*.005f,closeYaw);
            var position=hole + direction*(.164f-.042f*approach-.053f*seat+.065f*release)
                +side*(.14f*(1-approach)+.022f*release)
                -Vector3.up*(.05f*(1-approach)+.028f*release);
            Quaternion grip=Quaternion.LookRotation(Vector3.up,direction)*
                Quaternion.AngleAxis(20f*(1-approach)-8f*release,Vector3.forward)*
                Quaternion.AngleAxis(turn*62f,Vector3.up);
            hero.Key.SetPositionAndRotation(position,grip);
            hero.Grip.SetPositionAndRotation(position+grip*new Vector3(0,.045f,0),grip);
            CurrentShot="hand-turns-key";
            Aim(hole+direction*.40f+side*.30f+Vector3.up*.10f,
                Vector3.Lerp(hole,hero.Grip.position,.34f)+Vector3.up*.017f,35f);
        }

        private void Reflection(int memory)
        {
            bool glint=memory==0 && time>=113.8f && time<114.98f;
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
            CueEvent(0,9.12f,"cup",.58f);
            CueEvent(1,12.8f,"cloth",.55f);
            CueEvent(2,15.25f,"paper",.52f);
            CueEvent(3,28.7f,"step",.61f,footsteps);
            CueEvent(4,29.52f,"step2",.74f,footsteps);
            CueEvent(5,31.54f,"step",.44f,footsteps);
            CueEvent(25,32.31f,"step2",.29f,footsteps);
            CueEvent(6,50.75f,"tv",.32f);
            CueEvent(7,Shutter,"shutter",.79f);
            CueEvent(8,81.79f,"latch",.68f);
            CueEvent(9,Bedroom+.44f,"latch",.47f);
            CueEvent(10,Buzz,"buzz",.66f);
            CueEvent(11,104.65f,"headphones",.61f);
            CueEvent(12,105.05f,"score",.52f,score);
            CueEvent(13,112.55f,"headphones",.47f);
            CueEvent(14,113.05f,"breath",.51f);
            CueEvent(15,Door,"knock",.57f);
            CueEvent(16,123.98f,"latch",.49f);
            CueEvent(17,134.24f,"latch",.72f);
            CueEvent(18,134.89f,"step",.73f,footsteps);
            CueEvent(19,135.71f,"step2",.79f,footsteps);
            CueEvent(20,136.43f,"step",.84f,footsteps);
            CueEvent(21,137.18f,"step2",.87f,footsteps);
            CueEvent(22,138.58f,"key",.66f);
            CueEvent(23,141.86f,"key",.67f);
            CueEvent(26,142.66f,"latch",.68f);
            CueEvent(24,Cry+.51f,"break",.98f);
            if(time>=112.7f && score.isPlaying)score.Stop();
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
            presentActing?.Restore();
            dinner?.Restore();
            hero?.Dispose();
            ShowLegacyHardware(true);
            StopSound();
            if(lines!=null)foreach(var c in lines)if(c)Destroy(c);
            if(reflectionPatch)Destroy(reflectionPatch);
            if(reflected)Destroy(reflected);
            if(reflectedMaterial)Destroy(reflectedMaterial);
        }
    }
}
