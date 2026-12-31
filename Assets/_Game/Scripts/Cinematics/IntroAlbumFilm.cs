using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    /// <summary>A separate edit of the opening. The existing director is a pose/set player,
    /// not the story clock. The release cut remains intact and runs if no Album manifest is installed.</summary>
    [DefaultExecutionOrder(105)]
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
        public const string Manifest = "FamilyAlbumCut/Cut";
        private static readonly ProfilerMarker PrepareVoice = new("FamilyPortrait.Intro.PrepareVoice");
        private const float VoiceLookahead = 12f;
        private const string Voices = "FamilyAlbumCut/Voice/";
        private readonly Dictionary<string,AudioClip> clips = new(StringComparer.Ordinal);
        private readonly Dictionary<string,float[]> envelopes = new(StringComparer.Ordinal);
        private readonly Dictionary<int,AdamSpeechShapes.Take> speechTakes = new();
        private IntroDialogueClip[] lines;
        private int warmCue;
        private bool waitingForBedroom;
        private Action restoreSetArt;
        private float? pendingSeek;
        private IntroDialogueView dialogue;
        private PlayableDirector director;
        private Camera view;
        private Cut script;
        private AlbumCutSet set;
        private AlbumEvening evening;
        private IntroAlbumDinnerProps dinner;
        private IntroAlbumPresentActing presentActing;
        private IntroAlbumHeroProps hero;
        public int RestagedPropCount => (hero?.ModelCount ?? 0) + (bedroomDoor?.ModelCount ?? 0);
        private Transform phone;
        private IntroSequence sequence;
        private Text letter, typing, sent;
        private Image blackout;
        private Text floor;
        private CanvasGroup filmTitle;
        private BedroomDoorDressing bedroomDoor;
        private bool stagedThreshold, stagedCorridor;
        private Light thresholdLight, keyBounce;
        private Light deskLamp, hallCeiling;
        private LightShadows deskShadows, hallShadows;
        private IntroPicture arrivalPicture;
        private AlbumApartmentSound apartment;
        private AudioSource score, underscore, foley, echo, television, shutter;
        private AudioClip diningScore, corridorScore;
        private float underscoreDuck;
        private float clock, time;
        private IntroPhoneCamera cameraPhone;
        private RawImage recollection;
        private Text countdown;
        private bool ready, paused;
        private long playedEvents;
        private float[] sourceTimes, filmTimes;
        private Action handoff;
        private int current = -1;
        private Transform mirror;
        private Camera reflection;
        private RenderTexture reflected;
        private GameObject reflectionPatch;
        private Material reflectedMaterial;
        private int lastReflectionFrame=-1;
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

        public float FilmTime => clock;
        public float FilmDuration => script?.duration ?? 0;
        internal bool ArrivedNaturally => clock >= FilmDuration;
        public int CurrentCue => current >= 0 ? script.cues[current].index : 0;
        public int CueCount => script?.cues.Count(c => c.duration > 0) ?? 0;
        public bool IsCueAudible(int index) => script != null && index >= 1 && index <= script.cues.Length && script.cues[index-1].duration > 0;
        public int CurrentMemory { get; private set; }
        public string CurrentShot { get; private set; }
        public void SetPaused(bool value)
        {
            if(paused==value)return;
            paused=value;
            if(underscore)
            {
                if(value)underscore.Pause();
                else underscore.UnPause();
            }
        }
        public float CueStart(int number) => StartOf(number);
        internal void WaitForHandoff()
        {
            pendingSeek=null;
            SetPaused(true);
            StopSound();
        }

        public void Seek(float seconds)
        {
            float wanted = Mathf.Clamp(seconds,0,FilmDuration-.04f);
            if (!sequence.Destination && wanted>=AlbumStory.Room)
            {
                pendingSeek=wanted;
                return;
            }
            pendingSeek=null;
            StopSound();
            clock=wanted;
            warmCue=Array.FindIndex(script.cues,c=>c.start>=clock);
            if(warmCue<0) warmCue=lines.Length;
            playedEvents=0;
            underscoreDuck=0f;
            SelectPose();
            DressAndShoot(false);
        }

        public static IntroAlbumFilm TryStart(IntroSequence sequence, PlayableDirector director, IntroPicture picture, Action onEnd)
        {
#if UNITY_EDITOR
            if(System.Environment.GetEnvironmentVariable("FP_TEST_RELEASE_OPENING")=="1") return null;
#endif
            var json=Resources.Load<TextAsset>(Manifest);
            if(!json) return null;
            var film=sequence.gameObject.AddComponent<IntroAlbumFilm>();
            film.Init(JsonUtility.FromJson<Cut>(json.text),director,picture,onEnd);
            return film;
        }

        private void Init(Cut cut,PlayableDirector d,IntroPicture picture,Action onEnd)
        {
            if(cut==null || cut.cues==null || cut.cues.Length!=99 || !Mathf.Approximately(cut.duration,AlbumStory.Length))
                throw new InvalidOperationException("Family-album cut is incomplete or out of range.");
            script=cut; director=d; view=picture.GetComponent<Camera>(); handoff=onEnd;
            arrivalPicture=picture;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var pulse in root.GetComponentsInChildren<IntroPulseCue>(true))
                    pulse.SuppressForAlbum();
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
            typing.rectTransform.sizeDelta=new Vector2(212,48);
            typing.fontSize=19;
            typing.resizeTextForBestFit=true;
            typing.resizeTextMinSize=15;
            typing.resizeTextMaxSize=18;
            typing.horizontalOverflow=HorizontalWrapMode.Wrap;
            typing.verticalOverflow=VerticalWrapMode.Overflow;
            sent=Instantiate(typing,typing.transform.parent);
            sent.name="Sent reply"; sent.alignment=TextAnchor.MiddleRight; sent.fontSize=19;
            sent.rectTransform.sizeDelta=new Vector2(214,49);
            sent.rectTransform.anchoredPosition=Vector2.zero;
            sent.gameObject.SetActive(false);

            sequence=GetComponent<IntroSequence>();
            hallCeiling=Node("Weak hallway ceiling light")?.GetComponent<Light>();
            if(hallCeiling)
            {
                hallShadows=hallCeiling.shadows;
                hallCeiling.shadows=LightShadows.None;
            }
            hero=new IntroAlbumHeroProps(transform);
            set=AlbumCutSet.Create(transform,hero);
            hero.AddBinding(set.transform);
            hero.AddDoorInsert();
            filmTitle=Node("FAMILY PORTRAIT — title").GetComponent<CanvasGroup>();
            presentActing=new IntroAlbumPresentActing(transform,nodes,hero,phone,set,script.cues);
            restoreSetArt=IntroAlbumSetArt.Cutlery(nodes);
            acceptedActing=GetComponent<IntroStoryPerformance>();
            if(acceptedActing && acceptedActing.phone)
            {
                acceptedActing.phone.gameObject.SetActive(false);
                acceptedActing.phone=null;
            }
            var bank=Resources.Load<IntroAlbumSoundRefs>("FamilyAlbumCut/SetAudio");
            sounds=bank?bank.bank:new SoundBank{names=Array.Empty<string>(),audio=Array.Empty<AudioClip>()};
            dinner=new IntroAlbumDinnerProps(Node("Birthday cake and candles"));
            if (picture.Evening) evening = new AlbumEvening(picture.Evening, transform, nodes, dinner);
            var reference=dialogue.Source;
            apartment=new AlbumApartmentSound(sounds,(label,loop,group)=>CreateAudio("Album • "+label,reference,loop,group));
            score=CreateAudio("Album • headphones score",reference,false,"Music");
            foley=CreateAudio("Album • practical sounds",reference,false,"SFX");
            echo=CreateAudio("Album • memory after headphones",reference,false);
            television=CreateAudio("Album • dining television",reference,false,"Ambience");
            shutter=CreateAudio("Album • phone shutter",reference,false,"SFX");
            echo.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=1720f;

            underscore=CreateAudio("Album underscore",reference,false,"Music");
            diningScore=sounds.Get("diningScore");
            corridorScore=sounds.Get("corridorScore");

            lines=new IntroDialogueClip[script.cues.Length];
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
            floor=suffix.GetComponent<Text>();floor.alignment=TextAnchor.MiddleCenter;floor.fontSize=32;
            floor.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");floor.text="CHILDHOOD I";floor.color=Color.clear;floor.raycastTarget=false;
            cameraPhone=nodes.Select(n=>n.GetComponent<IntroPhoneCamera>()).FirstOrDefault(c=>c);
            recollection=new GameObject("Afterimage of the print",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            recollection.rectTransform.SetParent(hud.transform,false);
            recollection.rectTransform.anchorMin=Vector2.zero;
            recollection.rectTransform.anchorMax=Vector2.one;
            recollection.rectTransform.sizeDelta=Vector2.zero;
            recollection.raycastTarget=false;
            countdown=Instantiate(floor,hud.transform);
            countdown.name="Camera timer";
            countdown.fontSize=44;
            countdown.rectTransform.anchorMin=new Vector2(.42f,.037f);
            countdown.rectTransform.anchorMax=new Vector2(.58f,.16f);
            countdown.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
            SetupTimes();
            director.timeUpdateMode=DirectorUpdateMode.Manual;
            director.extrapolationMode=DirectorWrapMode.Hold;
            director.Play();
            director.playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            ready=true;
            SelectPose();
            DressAndShoot(false);
        }

        internal void BindDestination(ChildhoodArrival arrival)
        {
            bedroomDoor = arrival.BedroomDoor;
            deskLamp = arrival.DeskLamp;
            if (deskLamp)
            {
                deskShadows = deskLamp.shadows;
                deskLamp.shadows = LightShadows.None;
            }
            if (pendingSeek is float wanted) Seek(wanted);
        }

        private void EnsureLine(Cue cue)
        {
            if (cue.duration <= 0f || lines[cue.index-1]) return;
            using (PrepareVoice.Auto())
            {
                if (!clips.TryGetValue(cue.take, out var audio))
                {
                    audio = cue.take == "legacy-scream" ? sounds.Get("scream") : Resources.Load<AudioClip>(Voices+cue.take);
                    if (!audio || audio.length > cue.duration+.06f)
                        throw new InvalidOperationException($"Missing or overlong album cue {cue.id} ({audio?.length}).");
                    clips.Add(cue.take,audio);
                    envelopes[cue.take]=Envelope(audio);
                }
                if (cue.who is "Адам" or "Елена" or "Виктор" or "Соня")
                    speechTakes.Add(cue.index,new AdamSpeechShapes.Take(cue.words,envelopes[cue.take],audio.length));
                var line=ScriptableObject.CreateInstance<IntroDialogueClip>();
                line.id=cue.id; line.speaker=cue.who; line.russian=cue.words; line.voice=audio;
                line.voiceGain=cue.who.StartsWith("Эхо",StringComparison.Ordinal)?.77f:.94f;
                line.lowPassHz=cue.who.StartsWith("Эхо",StringComparison.Ordinal)?1660f:
                    cue.scene==6 && (cue.who=="Елена" || cue.who=="Виктор")?1950f:0f;
                lines[cue.index-1]=line;
            }
        }

        private void WarmUpcomingVoice()
        {
            // At most one future take per update. A seek still resolves the active
            // cue immediately, without reading all earlier speech in one frame.
            while (warmCue<lines.Length && script.cues[warmCue].start<clock) warmCue++;
            while (warmCue<lines.Length && script.cues[warmCue].start<=clock+VoiceLookahead)
            {
                var cue=script.cues[warmCue++];
                if (cue.duration<=0f || lines[cue.index-1]) continue;
                EnsureLine(cue);
                break;
            }
        }

        private float StartOf(int n)=>script.cues[Mathf.Clamp(n-1,0,script.cues.Length-1)].start;
        // Deliberate edit points, independent of subtitle length or actor turns.
        private const float FirstMemory=21.4f, FirstReturn=34f, Hall=70f,
            SecondMemory=82f, Bedroom=94f, Buzz=96.15f, Door=115.35f, Cry=145.15f, Shatter=146.04f;
        private const float FilmEnd=158f;

        private void SetupTimes()
        {
            // The old Timeline supplies short uninterrupted actions, not the pace
            // of the new film. Poses skipped beneath editorial cuts never race.
            (float film,float pose)[] marks={
                (0,10.9f),(52f,54.05f),
                (56.1f,60.1f),(58.75f,64.3f),(62.2f,72f),(65.18f,76f),
                (67.59f,78.95f),(69.95f,79.2f),(70f,82.65f),(73f,85f),(82f,85.8f),
                (94f,87.6f),(99.5f,93.1f),(104.9f,95.8f),(109.7f,98.65f),
                (113.55f,104.4f),(115.35f,110.2f),(116.4f,111.2f),
                (124.2f,117.8f),(132.1f,124.8f),(134.3f,125.5f),(139f,130.9f),
                (144.1f,135.2f),(Cry,136.92f),(Shatter,(float)IntroStoryTime.Break),(146.79f,138.26f),
                (152f,142.8f),(157.95f,147.85f)
            };
            filmTimes=marks.Select(m=>m.film).ToArray();
            sourceTimes=marks.Select(m=>m.pose).ToArray();
        }

        private void Update()
        {
            if(!ready || paused) return;
            float next=clock+Mathf.Min(.115f,Time.deltaTime);
            // The first three sets live entirely in Intro. The switch to the
            // bedroom must wait for its actual camera set and Timeline bindings.
            if (!sequence.Destination && next>=AlbumStory.Room)
            {
                if (!waitingForBedroom) StopSound();
                waitingForBedroom=true;
                return;
            }
            waitingForBedroom=false;
            clock=next;
            WarmUpcomingVoice();
            if(clock>=FilmDuration)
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
            if(ready&&!paused&&!waitingForBedroom) DressAndShoot(true);
        }

        private void SelectPose()
        {
            time=AlbumStory.Pose(clock);
            if(clock<AlbumStory.CorridorReveal && stagedCorridor)
            {
                stagedCorridor=false;
                sequence.Destination.ShowAlbumCorridor(false);
            }
            if(clock<AlbumStory.CorridorReveal && stagedThreshold)
            {
                stagedThreshold=false;
                sequence.Destination.EndAlbumPreview(false);
                sequence.Destination.BindBedroom(director);
                if(thresholdLight)thresholdLight.enabled=false;
                presentActing.Room.Root.gameObject.SetActive(true);
            }
            presentActing?.Restore();
            int i=Array.BinarySearch(filmTimes,time);
            if(i<0) i=~i-1;
            i=Mathf.Clamp(i,0,filmTimes.Length-2);
            float span=sourceTimes[i+1]-sourceTimes[i], age=time-filmTimes[i];
            float rate=span/(filmTimes[i+1]-filmTimes[i]);
            // Stay on a seated base pose during dinner. Blocking uses its own film-time keys.
            director.time=time<52f ? 10.9f : sourceTimes[i]+rate*age;
            // Remain on the edge of the mattress until the remembered footsteps.
            if(clock>=302.24f && clock<365.5f)
            {
                // Give the planted ankle time to roll through the push off the bed.
                float seated=106.8f+4.4f*Ease(360.08f,362.81f)+14.3f*Ease(362.58f,365.5f);
                director.time=Mathf.Lerp((float)director.time,seated,Ease(302.24f,303.41f));
            }
            director.Evaluate();
        }

        private void DressAndShoot(bool playback)
        {
            int active=-1;
            for(int i=0;i<script.cues.Length;i++)
            {
                var c=script.cues[i];
                if(clock<c.start)break;
                if(clock<c.start+c.duration)active=i;
            }
            var tail=active>0?script.cues[active-1]:null;
            if(tail!=null && clock>=tail.start+tail.duration)tail=null;
            if(active>=0) EnsureLine(script.cues[active]);
            if(tail!=null) EnsureLine(tail);
            if(playback && tail!=null && current==active-1)dialogue.Overlap();
            current=active;
            Cue cue=active<0?null:script.cues[active];
            float offset=cue==null?0:clock-cue.start;
            dialogue.Show(active<0?null:lines[active],offset,playback);
            float loud=cue==null?0:Energy(cue.take,offset);
            float trailing=tail==null?0:Energy(tail.take,clock-tail.start);
            int memory=time>=FirstMemory && time<FirstReturn?1:
                time>=SecondMemory && time<Bedroom?2:
                clock>=AlbumStory.KnockbackMemory && clock<AlbumStory.KnockbackReturn?3:
                clock>=370.44f && clock<372.38f?2:0;
            float age=memory==3?clock-AlbumStory.KnockbackMemory:memory==1?clock-AlbumStory.Memory:
                clock>365?4.1f+clock-370.44f:clock-AlbumStory.Promise;
            CurrentMemory=memory;
            // A point light occupies six atlas tiles, including when a second camera
            // renders the album prints. Keep shadows local to the visible room.
            if(deskLamp)deskLamp.shadows=memory==0 && clock>=AlbumStory.Room ? deskShadows : LightShadows.None;
            if(hallCeiling)hallCeiling.shadows=clock>=AlbumStory.Hall && clock<AlbumStory.Promise ? hallShadows : LightShadows.None;
            set.ShowMemory(memory,Mathf.Max(0,age),
                cue?.who=="Маленький Адам"?loud:0,cue?.who=="Маленькая Соня"?loud:0);
            set.StageAlbum(clock,memory);
            dinner.Set(clock);
            SetPhone();
            presentActing.Apply(time,memory,cue?.who,loud,clock,offset,cue?.duration??0,
                tail?.who,trailing,SampleSpeech(cue,offset,loud),SampleSpeech(tail,clock-(tail?.start??0),trailing));
            CaptureComposition(memory,age);
            StoryInserts(memory);
            StageKey();
            Reflection(memory);
            AlbumCameraMoves.Apply(view.transform,clock);
            FocusPerformers();
            arrivalPicture.MatchAlbumArrivalLook(Ease(401.62f,404.63f));
            if(clock>=AlbumStory.CorridorReveal) StageThreshold();
            else if(sequence.Destination) sequence.Destination.FrameBedroom(view);
            evening?.Sample(clock, memory, sequence.Destination);
            // Let the room sound lead the cut into each memory.
            float bridge=.49f*Window(clock,91.47f,91.8f,91.84f,92.21f)
                +.62f*Window(clock,216.14f,216.5f,216.58f,217.04f)
                +.64f*Window(clock,248.46f,248.8f,248.86f,249.35f)
                +.71f*Window(clock,260.42f,260.8f,260.93f,261.44f)
                +Window(clock,386.62f,387.10f,387.19f,387.83f);
            blackout.color=new Color(0,0,0,bridge);
            filmTitle.alpha=Window(clock,399.32f,400.31f,402.51f,403.29f);
            floor.color=new Color(.9f,.83f,.72f,Ease(403.31f,404.12f)*(1-Ease(404.58f,405.20f)));
            if(playback) Mix(Mathf.Max(loud,trailing));
        }

        private void StageThreshold()
        {
            var arrival=sequence.Destination;
            stagedThreshold=true;
            stagedCorridor=true;
            // Keep the actual playable Adam and bedroom visible through the lift.
            // There is no model swap or room-colour cut on the first input frame.
            presentActing.Room.Root.gameObject.SetActive(false);
            float open=Mathf.Lerp(.47f,1f,Ease(387.52f,389.62f));
            float depth=AccessibilitySettings.EffectsIntensity*
                (Ease(389.84f,394.88f)-Ease(396.47f,401.28f));
            // Let the lamp recede with the camera lift before removing the preview set.
            // The bedroom and its practical light remain visible throughout.
            const float hallCutaway = 403.08f;
            float hallLight=(1-Ease(401.82f,hallCutaway))*(1-.38f*depth);
            float call=StartOf(99);
            arrival.PreviewAlbumThreshold(open,clock<hallCutaway,hallLight,depth,clock,call,presentActing.Gaze);
            if (!thresholdLight)
            {
                thresholdLight=new GameObject("Album – light from the corridor room").AddComponent<Light>();
                thresholdLight.transform.SetParent(transform,false);
                thresholdLight.transform.position=new Vector3(6.02f,1.58f,.17f);
                thresholdLight.type=LightType.Point;
                thresholdLight.range=3.45f;
                thresholdLight.color=new Color(1f,.69f,.40f);
            }
            thresholdLight.enabled=clock<403.15f;
            thresholdLight.intensity=Mathf.Lerp(1.05f,2.4f,open)*Ease(AlbumStory.CorridorReveal-.02f,AlbumStory.CorridorReveal+.85f)*(1-Ease(401.30f,403.15f));
            if(clock>=call+.11f && clock<399.21f)
            {
                CurrentShot="adam-hears-child";
                // Let the first consonant come from the distant room, then
                // stay on Adam's silent answer. Keep the same side of his eye line.
                float move=Ease(call+.11f,399.21f);
                var eye=arrival.SpawnPoint+new Vector3(.233f,1.52f,-.027f);
                var from=eye+new Vector3(-.92f,.065f,.765f)*(1-.08f*move);
                Aim(from,eye+new Vector3(-.166f,-.031f,-.018f),30);
            }
            else FrameAlbumCorridor(arrival);
            if(clock>=401.62f) MatchArrival();
            arrival.FrameBedroom(view);
        }

        private void FrameAlbumCorridor(ChildhoodArrival arrival)
        {
            // Return from the reverse shot on the same hallway axis.
            // Let the camera follow a fraction behind the leading foot.
            var from=arrival.SpawnPoint+new Vector3(1.22f,1.65f,.48f);
            var focus=new Vector3(5.57f,1.07f,.05f);
            Vector3 creep=(focus-from).normalized*(.09f*Ease(AlbumStory.CorridorReveal,401.62f)
                -.31f*(1-Ease(399.57f,401.62f)));
            Aim(from+creep,focus+creep,38f);
        }

        private void MatchArrival()
        {
            // Complete the lift on the film camera. Gameplay keeps its existing room camera.
            var arrival=sequence.Destination;
            arrival.MatchCamera(view.aspect);
            var target=arrival.GameplayCamera;
            float w=Ease(401.62f,404.63f);
            if(w<=0f)return;
            view.orthographic=false;
            if(w>=1f)
            {
                view.transform.SetPositionAndRotation(target.transform.position,target.transform.rotation);
                view.fieldOfView=target.fieldOfView;
                view.ResetProjectionMatrix();
                arrival.RememberAlbumFrame(view);
                return;
            }

            // The camera clears the doorway as it rises, then settles into the top-down frame.
            Vector3 start=view.transform.position;
            Vector3 finish=target.transform.position;
            Vector3 position=Vector3.Lerp(start,finish,w);
            position.y=Mathf.Lerp(start.y,finish.y,w+.22f*w*(1f-w));
            Vector3 actor=arrival.SpawnPoint+Vector3.up*1.1f;
            Vector3 startMarker=view.WorldToViewportPoint(actor);
            Vector3 endMarker=target.WorldToViewportPoint(actor);
            float near=Mathf.Max(.50f,startMarker.z);
            float far=Mathf.Max(1f,endMarker.z);
            Vector3 gaze=Vector3.Lerp(start+view.transform.forward*near,finish+target.transform.forward*far,w);
            Quaternion rotation=Quaternion.LookRotation(gaze-position,Vector3.up);
            float height=Mathf.Lerp(near*Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad),
                far*Mathf.Tan(target.fieldOfView*.5f*Mathf.Deg2Rad),w);
            view.transform.SetPositionAndRotation(position,rotation);
            float depth=Mathf.Max(.30f,Vector3.Dot(actor-position,view.transform.forward));
            view.fieldOfView=Mathf.Clamp(2f*Mathf.Atan(height/depth)*Mathf.Rad2Deg,1f,75f);
            view.ResetProjectionMatrix();
            Matrix4x4 projection=view.projectionMatrix;
            // Keep a valid perspective projection during the lift. Mixing two
            // projection types here also mixed their depth reconstruction in URP.

            // Move the composition off the corridor and back to Adam without letting
            // the change in lens throw him across the screen. A lens shift preserves
            // the authored horizon and vanishes at both ends of the shot.
            if(startMarker.z>view.nearClipPlane && endMarker.z>target.nearClipPlane)
            {
                Vector3 marker=Vector3.Lerp(startMarker,endMarker,w+.38f*w*(1f-w));
                Vector3 eye=view.worldToCameraMatrix.MultiplyPoint3x4(actor);
                Vector4 clip=projection*new Vector4(eye.x,eye.y,eye.z,1f);
                if(eye.z<-.30f && clip.w>.001f)
                {
                    float x=2f*marker.x-1f-clip.x/clip.w;
                    float y=2f*marker.y-1f-clip.y/clip.w;
                    Vector4 homogeneous=projection.GetRow(3);
                    projection.SetRow(0,projection.GetRow(0)+x*homogeneous);
                    projection.SetRow(1,projection.GetRow(1)+y*homogeneous);
                }
            }
            view.projectionMatrix=projection;
        }

        private void FocusPerformers()
        {
            var cast=presentActing;
            var camera=view.transform;
            float Depth(AlbumRig actor)=>Vector3.Dot(actor.Pupils-camera.position,camera.forward);
            // The master shots need the whole group. On the confession the
            // listener behind Adam gradually comes into focus as he falls silent.
            float depth=CurrentShot switch
            {
                "parents-across-table" or "chairs" or "family-portrait" =>
                    Mathf.Max(Depth(cast.Sonya),Depth(cast.Viktor))+.13f,
                "siblings" or "closer" =>
                    Mathf.Max(Depth(cast.Sonya),Depth(cast.Adam))+.065f,
                "sonya-teases-adam" => Depth(cast.Sonya)+.055f,
                "adam-almost-smiles" => Depth(cast.Adam)+.045f,
                "eight" when clock>=133.22f && clock<139.28f =>
                    Mathf.Lerp(Depth(cast.Adam),Depth(cast.Sonya),Ease(136.21f,137.92f))+ .035f,
                "eight" or "adam-reacts-in-silence" => Depth(cast.Adam)+.06f,
                "mother" or "mother-waits" => Depth(cast.Elena)+.08f,
                "father-wont-look-up" => Depth(cast.Viktor)+.08f,
                "parents-interrupt" => Mathf.Max(Depth(cast.Elena),Depth(cast.Viktor))+.06f,
                "hallway-over-shoulder" or "no-answer" or "write-tonight" => Depth(cast.Guest)+.06f,
                "adam-in-hall" or "left-behind" => Depth(cast.Hall)+.06f,
                "taxi-called" => Mathf.Lerp(Depth(cast.Hall),Depth(cast.Guest),Ease(233.72f,234.89f))+.06f,
                "birthday-embrace" => Mathf.Max(Depth(cast.Guest),Depth(cast.Hall))+.06f,
                "taxi" => Depth(cast.Guest)+.38f,
                _ => 0
            };
            if(depth>0)arrivalPicture.FocusAlbumCast(depth);
        }

        private void CaptureComposition(int memory,float age)
        {
            if(memory!=0)
            {
                CurrentShot=memory==3?"pounding":memory==1?"child-latch":"sonya-beyond-door";
                set.MemoryCamera(memory,Mathf.Max(0,age),out var pos,out var aim);
                Aim(pos,aim,set.MemoryLens);
                return;
            }

            var cast=presentActing;
            float t=time;
            void Shot(string name,Vector3 from,Vector3 at,float lens)
            {
                CurrentShot=name;
                Aim(from,at,lens);
            }
            if(t<1.92f) Shot("birthday",new(.742f,1.343f,-.155f),new(.875f,1.048f,.76f),28);
            else if(t<5.64f) Shot("parents-across-table",new(.27f,1.764f,-1.184f),new(.23f,1.039f,1.58f),38);
            else if(t<12.67f) Shot("listen-together",new(-.11f,1.44f,.459f),new(-.703f,1.102f,1.59f),32);
            else if(t<18.82f)
            {
                set.AlbumCamera(t-12.6f,out var position,out var look);
                Shot("school-photo-in-album",position,look,38);
            }
            else if(t<21.4f) Shot("put-away",new(-1.343f,1.315f,.932f),new(-.545f,1.017f,1.664f),36);
            else if(t<36.97f) Shot("adam-reacts-in-silence",new(.376f,1.306f,1.205f),new(-.485f,1.158f,1.713f),31);
            else if(t<39.65f) Shot("glass",new(.799f,1.123f,.85f),new(1.335f,.949f,1.331f),32);
            else if(t<45.4f) Shot("father-wont-look-up",new(.064f,1.271f,.721f),new(1.106f,1.04f,1.595f),33);
            else if(t<49.25f) Shot("eight",new(.182f,1.234f,.916f),new(-.573f,1.161f,1.65f),30);
            else if(t<52.63f) Shot("stop-listening",new(-1.192f,1.617f,1.038f),new(.534f,1.108f,1.775f),31);
            else if(t<57.34f) Shot("chairs",new(-2.405f,1.614f,-1.27f),new(.15f,.989f,1.73f),41);
            else if(t<59.63f) Shot("stand",new(-2.11f,1.31f,.856f),new(-.362f,1.128f,1.78f),47);
            else if(t<61.95f) Shot("collar",new(.229f,1.62f,.835f),new(-.246f,1.369f,1.669f),34);
            else if(t<67.56f)
            {
                var frame=AlbumCameraMoves.Portrait(view,clock);
                Shot("family-portrait",frame.from,frame.aim,frame.lens);
            }
            else if(t<70f) Shot("after-shutter",new(-.784f,1.58f,.78f),new(-.386f,1.504f,1.784f),31);
            else if(t<73.52f)
            {
                var frame=AlbumCameraMoves.Approach(clock);
                Shot("taxi",frame.from,frame.aim,frame.lens);
            }
            else if(t<82f) Shot("hallway-over-shoulder",new(8.96f,1.522f,-.627f),new(8.413f,1.386f,.076f),41);
            else if(t<98.82f) Shot("edge-of-bed",new(10.08f,1.492f,1.477f),new(10.85f,.955f,-.605f),51);
            else if(t<104.43f)
            {
                var axis=Quaternion.LookRotation(new(.07f,-.78f,1),Vector3.up);
                var centre=Vector3.Lerp(new(11.208f,.88f,-.565f),phone.position,.36f);
                Shot("phone-unsent-request",centre+axis*new Vector3(.044f,.006f,-.284f),centre,54);
            }
            else if(t<107.78f) Shot("adam-bedroom",new(10.389f,1.213f,.04f),new(11.218f,1.076f,-.782f),33);
            else if(t<111.28f) Shot("inside-the-music",new(11.907f,1.32f,.06f),new(11.197f,1.159f,-.794f),32);
            else if(t<115.35f) Shot("headphones-coming-off",new(10.289f,1.387f,.349f),cast.Room.Eye-Vector3.up*.148f,39);
            else if(t<117.35f || t>=124 && t<125.73f || t>=132.08f && t<134.35f)
                Shot("door-same-height",new(11.128f,1.423f,.204f),new(9.69f,1.201f,-.278f),41);
            else if(t<120 || t>=125.73f && t<132.08f)
                Shot("behind-door",new(11.997f,1.62f,.621f),new(10.742f,1.24f,-.443f),48);
            else if(clock<385.62f)
                Shot("adam-hears-the-lock",new(10.29f,1.62f,-.085f),cast.Room.Eye-Vector3.up*.089f,t<143.7f?33:29);
            else
            {
                CurrentShot="mirror-and-handoff";
                if(clock<AlbumStory.CorridorReveal)
                {
                    if(!mirror)FindBedroomMirror();
                    if(mirror)
                    {
                        var from=new Vector3(11.53f,1.63f,.44f);
                        float push=Ease(385.72f,387.20f);
                        Aim(Vector3.Lerp(from,mirror.position,.19f*push),mirror.position,37);
                    }
                }
            }
        }

        private float Ease(float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,clock));

        private void StoryInserts(int memory)
        {
            float s=clock;
            countdown.enabled=s>=AlbumStory.Photo-3f && s<AlbumStory.Photo;
            if(countdown.enabled)
            {
                countdown.text=Mathf.CeilToInt(AlbumStory.Photo-s).ToString();
                countdown.color=new Color(.97f,.88f,.72f,.91f);
            }
            recollection.enabled=s>=372.38f && s<373.43f && cameraPhone && cameraPhone.Photograph;
            if(recollection.enabled)
            {
                recollection.texture=cameraPhone.Photograph;
                recollection.color=new Color(1,.93f,.81f,.94f);
            }
            if(memory!=0)return;
            var a=presentActing;
            void Shot(string name,Vector3 from,Vector3 look,float lens)
            {
                CurrentShot=name;
                Aim(from,look,lens);
            }
            void Table()=>Shot("parents-across-table",new(.25f,1.65f,-1.34f),new(.16f,1.055f,1.57f),38);
            void Pair()
            {
                if(s>=74.54f)
                    Shot("siblings",new(-.073f,1.275f,.498f),new(-.728f,1.169f,1.613f),AlbumCameraMoves.FitWidth(view,33));
                else Shot("siblings",new(-.13f,1.38f,.46f),new(-.703f,1.115f,1.59f),AlbumCameraMoves.FitWidth(view,34));
            }
            void Elena()=>Shot("mother",new(-.42f,1.3f,.675f),
                Vector3.Lerp(new(.507f,1.209f,1.681f),a.Elena.Eye,.32f)-Vector3.up*.092f,30);
            void Father()
            {
                float evade=Window(s,110.81f,111.61f,114.3f,115.13f);
                var gaze=Vector3.Lerp(new(1.41f,1.222f,1.72f),a.Viktor.Eye,.22f);
                var glass=Vector3.Lerp(new(1.334f,.938f,1.355f),a.Cup.position+Vector3.up*.07f,.24f);
                Shot("father-wont-look-up",new(.35f,1.283f,.703f),Vector3.Lerp(gaze,glass,.31f+.24f*evade),30);
            }
            void Brother()
            {
                float reply=Window(s,135.98f,138.9f,139.28f,139.8f);
                var centre=Vector3.Lerp(new(-.565f,1.188f,1.65f),new(-.694f,1.163f,1.642f),reply);
                Shot("eight",new(.182f,1.234f,.916f),centre,AlbumCameraMoves.FitWidth(view,31));
            }
            void Album(float age)
            {
                set.AlbumCamera(age,out var position,out var look);
                Shot("school-photo-in-album",position,look,38);
            }
            if(s<3.4f)return;
            if(s<5.96f)Shot("parents-across-table",new(1.684f,1.245f,.564f),new(1.288f,1.049f,1.423f),34);
            else if(s<9.8f)Table();
            else if(s<11.87f)Elena();
            // Read the screen under Elena's voice. Both sides of the joke play
            // on faces, on the same side of the siblings' eyeline.
            else if(s<13.45f)
                Shot("phone-recording",new(-.903f,1.43f,1.561f),a.Phone.position-Vector3.up*.008f,32);
            else if(s<15.32f)
                Shot("sonya-teases-adam",new(-.421f,1.297f,.948f),new(-.858f,1.123f,1.568f),36);
            else if(s<17.16f)
                Shot("adam-almost-smiles",new(-1.063f,1.318f,1.062f),new(-.548f,1.148f,1.633f),36);
            else if(s<19.52f)
                Shot("siblings",new(-.312f,1.314f,.592f),new(-.692f,1.124f,1.607f),AlbumCameraMoves.FitWidth(view,36));
            else if(s<22.04f)
                Shot("father-wont-look-up",new(.94f,1.27f,.73f),new(1.235f,1.115f,1.6f),AlbumCameraMoves.FitWidth(view,38));
            else if(s<24.62f)
                Shot("parents-across-table",new(.25f,1.65f,-1.34f),new(.16f,1.055f,1.57f),AlbumCameraMoves.FitWidth(view,38));
            else if(s<30.7f)
            {
                float reply=Ease(24.68f,28.96f);
                var from=Vector3.Lerp(new(-.527f,1.218f,.536f),new(-.254f,1.303f,.532f),reply);
                var centre=Vector3.Lerp(new(-.683f,1.105f,1.616f),new(-.718f,1.156f,1.612f),reply);
                Shot("siblings",from,centre,AlbumCameraMoves.FitWidth(view,Mathf.Lerp(37.8f,34,reply)));
            }
            else if(s<31.32f)Shot("birthday",new(.98f,1.285f,-.085f),new(.878f,1.062f,.76f),28);
            else if(s<37.13f)Elena();
            else if(s<38.81f)Pair();
            else if(s<39.57f)Table();
            else if(s<41.79f)Shot("mother-at-sideboard",new(-.49f,1.69f,.931f),new(.843f,1.203f,2.225f),39);
            else if(s<44.67f)Shot("bringing-album",new(-.31f,1.48f,.683f),a.Elena.Shoulder+Vector3.down*.14f,43);
            else if(s<46.43f)Shot("album-arrives",new(-.43f,1.56f,.31f),new(.334f,1.018f,1.397f),45);
            else if(s<48.62f)Shot("album-arrives",new(-.276f,1.589f,1.744f),new(.233f,.997f,1.237f),46);
            else if(s<52.22f)Album(.18f*(s-47.57f));
            else if(s<56.45f)Pair();
            else if(s<61.22f)Album(.4f+s-56.45f);
            else if(s<64.62f)Elena();
            else if(s<67.67f)Father();
            else if(s<71.12f)Elena();
            else if(s<74.54f)Brother();
            else if(s<78.32f)Pair();
            else if(s<82.93f)Elena();
            else if(s<86.2f)Brother();
            else if(s<AlbumStory.Memory)Album(2.6f+s-86.2f);
            else if(s<108.15f)Shot("adam-reacts-in-silence",new(.376f,1.306f,1.205f),new(-.485f,1.158f,1.713f),31);
            else if(s<111.48f)Father();
            else if(s<114.5f)Shot("glass",new(.88f,1.118f,.935f),new(1.283f,.916f,1.334f),28);
            else if(s<117.04f)Pair();
            else if(s<120.42f)Father();
            else if(s<124.4f)Brother();
            else if(s<128.9f)Father();
            else if(s<133.22f)Elena();
            else if(s<139.28f)Brother();
            else if(s<144.84f)Elena();
            else if(s<147.47f)Pair();
            else if(s<149.9f)Table();
            else if(s<152.06f)Pair();
            else if(s<154.12f)Shot("album-shut",new(-.287f,1.571f,1.715f),new(.162f,.926f,1.207f),42);
            else if(s<157.72f)Elena();
            else if(s<162.74f)
            {
                // Keep her profile in the foreground through both halves of his line.
                float stop=Ease(157.72f,161.95f);
                var from=Vector3.Lerp(new(.378f,1.3f,.62f),new(.242f,1.269f,.695f),stop);
                var centre=Vector3.Lerp(new(1.002f,1.12f,1.682f),new(.922f,1.117f,1.702f),stop);
                Shot("parents-interrupt",from,centre,AlbumCameraMoves.FitWidth(view,34));
            }
            else if(s<166.72f)Brother();
            else if(s<172.68f)
            {
                float pull=Ease(166.72f,170.69f);
                var from=Vector3.Lerp(new(.124f,1.549f,-.968f),new(.288f,1.69f,-1.44f),pull);
                Shot("parents-across-table",from,new(.16f,1.065f,1.57f),AlbumCameraMoves.FitWidth(view,38));
            }
            else if(s<177.1f)Shot("chairs",new(-2.405f,1.614f,-1.27f),new(.15f,.989f,1.73f),41);
            else if(s>=177.1f && s<181.8f)Shot("mother-waits",new(-.39f,1.48f,.65f),a.Elena.Eye-Vector3.up*.12f,39);
            else if(s>=181.8f && s<185.2f)Brother();
            else if(s>=185.2f && s<188.16f)Shot("father-rises",new(-.596f,1.31f,.387f),a.Viktor.Eye-Vector3.up*.128f,34);
            else if(s>=188.16f && s<191.07f)Shot("stand",new(-2.11f,1.31f,.856f),new(-.362f,1.128f,1.78f),47);
            else if(s>=191.07f && s<196.32f)Shot("collar",new(.231f,1.59f,.757f),new(-.246f,1.383f,1.669f),AlbumCameraMoves.FitWidth(view,36));
            else if(s>=196.32f && s<199.7f)
            {
                float move=Ease(196.32f,199.64f);
                var from=Vector3.Lerp(new(-1.07f,1.51f,.42f),new(-.755f,1.33f,.49f),move);
                var centre=Vector3.Lerp(new(-.755f,1.37f,1.645f),new(-.701f,1.282f,1.62f),move);
                Shot("closer",from,centre,AlbumCameraMoves.FitWidth(view,43));
            }
            else if(s>=210.42f && s<214.15f)Shot("picture-verdict",new(-.762f,1.618f,.492f),new(.22f,1.421f,1.839f),37);
            else if(s>=222.43f && s<224.18f || s>=227.55f && s<230.46f || s>=239.9f && s<241.26f)
                Shot("adam-in-hall",new(8.087f,1.619f,-.49f),new(8.83f,1.493f,-.033f),35);
            else if(s>=230.46f && s<233.3f)
                Shot("no-answer",new(8.92f,1.548f,-.478f),new(8.461f,1.474f,.066f),34);
            else if(s>=233.3f && s<236.72f)
                Shot("taxi-called",new(7.46f,1.55f,-.54f),new(8.475f,1.45f,.04f),AlbumCameraMoves.FitWidth(view,37));
            else if(s>=236.72f && s<239.9f)
                Shot("write-tonight",new(8.944f,1.498f,-.53f),new(8.45f,1.451f,.052f),34);
            else if(s>=241.26f && s<246.85f)
            {
                float hold=Ease(241.37f,244.47f);
                var from=Vector3.Lerp(new(8.42f,1.498f,-.632f),new(8.282f,1.528f,-.655f),hold);
                Shot("birthday-embrace",from,new(8.579f,1.386f,.055f),Mathf.Lerp(61.5f,57,hold));
            }
            else if(s>=246.85f && s<AlbumStory.Promise)
            {
                float drift=Ease(246.85f,248.52f);
                var from=Vector3.Lerp(new(7.854f,1.51f,-.505f),new(7.965f,1.492f,-.41f),drift);
                Shot("left-behind",from,new(8.66f,1.492f,.048f),33);
            }
            else if(s>=264.75f && s<270.99f)Shot("quiet",new(10.49f,1.26f,.321f),a.Room.Eye-Vector3.up*.134f,43);
            else if(s>=AlbumStory.DeskInsert && s<AlbumStory.DeskReturn)
                Shot("adam-workstation",new(10.84f,1.66f,.55f),new(11.53f,1.04f,1.70f),45);
            else if(s>=305.37f && s<365.5f)
            {
                if(s<309.82f || s>=347.74f && s<352.28f || s>=358.3f && s<361.62f)
                    Shot("door-same-height",new(11.128f,1.423f,.204f),new(9.69f,1.201f,-.278f),41);
                else if(s<316.92f || s>=323.3f && s<327.6f || s>=333.02f && s<338.2f || s>=342.45f && s<347.74f || s>=352.28f && s<356f || s>=361.62f)
                    Shot("behind-door",new(11.92f,1.53f,.988f),new(10.468f,1.10f,-.433f),54);
                else Shot("adam-hears-the-lock",new(10.244f,1.372f,.195f),a.Room.Eye-Vector3.up*.089f,32);
            }
        }

        private void Aim(Vector3 pos,Vector3 look,float lens)
        {
            if((pos-look).sqrMagnitude<.04f)return;
            view.ResetProjectionMatrix();
            view.orthographic=false;
            view.fieldOfView=lens;
            view.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(look-pos));
        }

        private void SetPhone()
        {
            if(!phone)return;
            letter.text="Если захочешь поговорить, я на связи.";
            float age=AlbumStory.MessageAge(time);
            bool show=clock>=268.82f && clock<283.58f;
            phone.gameObject.SetActive(show);
            var priorDraft=phone.Find("Phone screen/Input line/Draft begins");
            var cursor=phone.Find("Phone screen/Input line/Cursor");
            if(priorDraft)priorDraft.gameObject.SetActive(false);
            if(cursor)cursor.gameObject.SetActive(false);
            typing.gameObject.SetActive(show && age>=.95f && clock<AlbumStory.Send);
            if(show)
            {
                string text=age<6f?AlbumStory.Draft:AlbumStory.Reply;
                typing.text=text.Substring(0,Mathf.RoundToInt(AlbumStory.Letters(age)));
                sent.text=AlbumStory.Reply;
            }
            sent.gameObject.SetActive(show && clock>=AlbumStory.Send);
        }

        private void StageKey()
        {
            bool latch=bedroomDoor!=null && (clock>=316.92f && clock<318.56f || clock>=347.74f && clock<349.32f);
            bool toShow=bedroomDoor!=null && clock>=AlbumStory.KeyShot && clock<AlbumStory.KeyReturn;
            hero.Key.gameObject.SetActive(toShow);
            hero.Grip.gameObject.SetActive(toShow);
            if(keyBounce)keyBounce.enabled=toShow;
            if(bedroomDoor==null) return;

            float press=Window(clock,317.08f,317.32f,317.54f,317.84f)
                +Window(clock,347.86f,348.06f,348.13f,348.27f)+Window(clock,348.33f,348.48f,348.62f,348.87f);
            bedroomDoor.Press(press);
            if(!toShow && !latch) return;
            // Each face exists continuously. Pick the side to photograph explicitly:
            // Adam sees the moving handle; the key enters from the corridor.
            Transform plate=latch?bedroomDoor.RoomPlate:bedroomDoor.HallPlate;
            Vector3 direction=plate.forward;
            Vector3 side=plate.right;
            // The FBX root has an importer unit scale. These offsets are room
            // metres along the escutcheon's world axes, not FBX local units.
            Vector3 hole=plate.position-plate.up*.038f+direction*.008f;
            float approach=Ease(AlbumStory.KeyShot,AlbumStory.KeyShot+.43f);
            float seat=Ease(AlbumStory.KeyShot+.44f,AlbumStory.KeySeats);
            // The audible click lands near the end of the turn, not after a frozen pose.
            float turn=.91f*Ease(AlbumStory.KeySeats+.06f,AlbumStory.KeyTurns)
                +.14f*Ease(AlbumStory.KeyTurns,AlbumStory.KeyTurns+.14f)
                -.05f*Ease(AlbumStory.KeyTurns+.14f,AlbumStory.KeySettles);
            float relax=Ease(AlbumStory.KeySettles,AlbumStory.KeyReturn-.14f);

            if(latch)
            {
                CurrentShot="bedroom-latch";
                Aim(hole+direction*.333f+side*.161f+Vector3.up*.096f,
                    hole+Vector3.up*.046f+direction*.033f+side*.034f,36f);
                return;
            }
            var position=hole + direction*(.134f-.052f*approach-.042f*seat)
                +side*(.081f*(1-approach))
                -Vector3.up*(.026f*(1-approach));
            Quaternion grip=Quaternion.LookRotation(Vector3.up,direction)*
                Quaternion.AngleAxis(20f*(1-approach),Vector3.forward)*
                Quaternion.AngleAxis(25f-turn*55f,Vector3.up);
            // The blade and wrist are two different actions: once seated the blade
            // pivots on the lock's axis; the thumb and index take pressure before
            // opening independently and leaving the key in the door.
            hero.Key.SetPositionAndRotation(position,grip);
            // The hand mesh is authored around the bow. Its wrist is offset
            // inside the mesh so that it travels through an arc with the key.
            Vector3 bow=position+grip*new Vector3(0,.045f,0);
            float release=Ease(382.23f,AlbumStory.KeyReturn-.065f);
            float thumb=Ease(382.08f,382.39f);
            float index=Ease(382.16f,382.52f);
            float reach=.55f*(1-approach)+.82f*Ease(382.17f,382.65f);
            float pressure=seat*(1-thumb)*(.24f+.76f*Mathf.Sin(Mathf.PI*.85f*Mathf.Clamp01(turn)));
            hero.PoseGrip(reach,pressure,thumb,index);
            hero.Grip.SetPositionAndRotation(bow+direction*(.093f*release)-Vector3.up*(.042f*release),
                grip*Quaternion.Euler(9f*release,24f*release,-6f*release));
            CurrentShot="hand-turns-key";
            if(!keyBounce)
            {
                keyBounce=new GameObject("Hall sconce bounce").AddComponent<Light>();
                keyBounce.transform.SetParent(transform,false);
                keyBounce.type=LightType.Point;
                keyBounce.color=new Color(1f,.823f,.717f);
                keyBounce.range=.68f;
                keyBounce.intensity=.134f;
            }
            keyBounce.transform.position=hole+direction*.235f-side*.142f+Vector3.up*.287f;
            // Lead in on the moving hand, then hold the lock in frame as the wrist turns.
            float lockFocus=Ease(AlbumStory.KeyShot+.24f,AlbumStory.KeySettles);
            var focus=Vector3.Lerp(bow,hole,.09f+.12f*lockFocus)
                -side*(.046f-.014f*relax)+Vector3.up*(-.029f+.034f*lockFocus);
            Aim(hole+direction*(.20f-.012f*lockFocus)-side*(.317f+.016f*relax)+Vector3.up*.107f,
                focus,35f);
        }

        private void FindBedroomMirror()
        {
            var child=SceneManager.GetSceneByName("Childhood");
            if(child.isLoaded)mirror=child.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t=>t.name=="Bedroom mirror");
        }

        private void Reflection(int memory)
        {
            bool last=clock>=AlbumStory.LastReflection;
            bool glint=memory==0 && (last ? clock<AlbumStory.LastReflectionEnd :
                clock>=AlbumStory.FirstReflection && clock<AlbumStory.FirstReflectionEnd);
            if(!glint)
            {
                if(reflectionPatch)reflectionPatch.SetActive(false);
                return;
            }
            if(!mirror)FindBedroomMirror();
            if(!mirror)return;
            if(!reflectionPatch)
            {
                // Match the glass (576 x 736 mm) and keep the off-set room out of the render.
                reflected=new RenderTexture(432,552,24,RenderTextureFormat.ARGB32);
                var cam=new GameObject("Album • dream reflection camera");
                cam.transform.SetParent(transform,false);
                reflection=cam.AddComponent<Camera>();reflection.enabled=false;reflection.fieldOfView=34;
                reflection.targetTexture=reflected;
                reflection.aspect=(float)reflected.width/reflected.height;
                reflection.nearClipPlane=.065f;
                reflection.farClipPlane=4f;
                reflection.clearFlags=CameraClearFlags.SolidColor;
                reflection.backgroundColor=new Color(.078f,.087f,.093f);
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
                reflectedMaterial.mainTextureScale=new Vector2(-1,1);
                reflectedMaterial.mainTextureOffset=Vector2.right;
                reflectedMaterial.color=new Color(.84f,.93f,.96f);
                reflectionPatch.GetComponent<MeshRenderer>().sharedMaterial=reflectedMaterial;
            }
            int frame=Mathf.FloorToInt(clock*24);
            if(frame!=lastReflectionFrame || !reflectionPatch.activeSelf)
            {
                float age=clock-(last?AlbumStory.LastReflection:AlbumStory.FirstReflection);
                set.RenderReflection(reflection,age,last);
                lastReflectionFrame=frame;
            }
            reflectionPatch.SetActive(true);
            CurrentShot="mirror-child";
            Aim(new Vector3(11.53f,1.63f,.44f),mirror.position,37);
        }

        private void Mix(float speech)
        {
            apartment.Mix(clock,typing.gameObject.activeInHierarchy?typing.text:null,speech);
            MixUnderscore(speech);
            CueEvent(0,20.44f,"cloth",.29f);
            CueEvent(1,44.82f,"cloth",.5f);
            CueEvent(6,164.52f,"tv",.21f,television);
            CueEvent(42,91.87f,"tv",.13f,television);
            CueEvent(43,.65f,"tv",.086f,television);
            television.volume=clock<AlbumStory.Memory?1-Ease(32,34):clock<164.52f?
                1-Ease(103,104.4f):1-Ease(214.9f,216.5f);
            if(television.volume<=0 && television.isPlaying)television.Stop();

            // One dry shutter click at the instant of the photo; no countdown tones.
            if(clock>=AlbumStory.Photo && clock<AlbumStory.Photo+.48f)
            {
                if((playedEvents&(1L<<7))==0)
                {
                    playedEvents|=1L<<7;
                    shutter.clip=sounds.Get("shutter");
                    shutter.time=0f;
                    shutter.volume=.56f;
                    shutter.Play();
                }
            }
            else if(shutter.isPlaying)shutter.Stop();
            CueEvent(8,248.39f,"latch",.68f);
            CueEvent(9,261.19f,"latch",.47f);
            CueEvent(10,268.35f,"buzz",.41f);
            CueEvent(11,284.3f,"headphones",.61f);
            CueEvent(12,284.66f,"score",.52f,score);
            CueEvent(13,300.28f,"headphones",.47f);
            CueEvent(15,305.37f,"knock",.57f);
            CueEvent(16,317.15f,"latch",.49f);
            CueEvent(17,347.94f,"latch",.72f);
            CueEvent(22,AlbumStory.KeySeats-.035f,"insertion",.43f);
            CueEvent(26,AlbumStory.KeyTurns-.025f,"key",.55f);
            // The close recording ends at 590 ms. Keep the attack and let the
            // remaining glass decay into the quiet room before the door opens.
            foley.volume=1-Ease(AlbumStory.MirrorBreak+.12f,AlbumStory.MirrorBreak+.59f);
            CueEvent(24,AlbumStory.MirrorBreak,"break",.89f);
            score.volume=(1+.29f*Ease(295.73f,296.42f))*(1-Ease(299.94f,300.41f));
            score.pitch=1-.052f*Ease(288.73f,299.6f);
            if(clock>=300.42f && score.isPlaying)score.Stop();
            CueEvent(27,99.87f,"latch",.32f);
            CueEvent(28,112.38f,"cup",.39f);
            CueEvent(29,173.64f,"chair",.52f);
            CueEvent(30,175.18f,"cloth",.36f);
            CueEvent(32,188.58f,"chair",.41f);
            CueEvent(33,192.21f,"cloth",.36f);
            CueEvent(39,251.11f,"cloth",.32f);
            CueEvent(40,265.51f,"cloth",.43f);
            CueEvent(41,300.49f,"threshold.21",.32f,echo);
            CueEvent(48,242.29f,"cloth",.28f);
            CueEvent(52,372.51f,"latch",.37f);
            CueEvent(53,348.4f,"latch",.41f);
            if(clock>386.45f && foley.isPlaying)foley.Stop();
        }

        private void MixUnderscore(float speech)
        {
            // Leave the shutter, headphones song and mirror impact in their own space.
            const float diningStart=.06f, corridorStart=AlbumStory.CorridorReveal+.10f;
            float target=Mathf.Clamp01(speech*2.7f);
            underscoreDuck=Mathf.MoveTowards(underscoreDuck,target,Time.unscaledDeltaTime*
                (target>underscoreDuck ? 7f : 2.45f));
            AudioClip clip=null;
            float start=0f, gain=0f;
            if(clock>=diningStart && clock<AlbumStory.Photo+.96f)
            {
                clip=diningScore;
                start=diningStart;
                float memory=Window(clock,90.68f,92.12f,103.21f,105.44f);
                gain=.26f*Ease(diningStart,1.52f)*(1-.68f*memory)
                    *(1-Ease(AlbumStory.Photo-1.6f,AlbumStory.Photo+.96f));
            }
            else if(clock>=corridorStart && clock<AlbumStory.Length-.10f)
            {
                clip=corridorScore;
                start=corridorStart;
                gain=.305f*Ease(corridorStart,corridorStart+2.35f)
                    *(1-Ease(AlbumStory.Length-3.1f,AlbumStory.Length-.10f));
            }
            if(!clip)
            {
                if(underscore.isPlaying)underscore.Stop();
                return;
            }

            underscore.volume=gain*(1-.58f*underscoreDuck);
            if(underscore.clip!=clip || !underscore.isPlaying)
            {
                underscore.Stop();
                underscore.clip=clip;
                // Editor previews and skipped seek windows use the matching part of the music.
                underscore.timeSamples=Mathf.Clamp(Mathf.RoundToInt((clock-start)*clip.frequency),0,clip.samples-1);
                underscore.Play();
            }
        }

        private void CueEvent(int bit,float at,string name,float gain,AudioSource source=null)
        {
            if((playedEvents&(1L<<bit))!=0 || clock<at)return;
            playedEvents|=1L<<bit;
            if(clock-at>.21f)return;
            if (!clips.TryGetValue(name,out var audio))
            {
                audio=sounds.Get(name);
                if (!audio)
                {
                    var take=Array.Find(script.cues,c=>c.duration>0f && c.take==name);
                    if(take!=null)
                    {
                        EnsureLine(take);
                        clips.TryGetValue(name,out audio);
                    }
                }
            }
            if(audio)(source?source:foley).PlayOneShot(audio,gain);
        }

        private AudioSource CreateAudio(string label,AudioSource sample,bool loop,string group=null)
        {
            var obj=new GameObject(label);obj.transform.SetParent(transform,false);
            var a=obj.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;a.loop=loop;
            if(sample)
            {
                var source=sample.outputAudioMixerGroup;
                a.outputAudioMixerGroup=group!=null && source!=null
                    ? source.audioMixer.FindMatchingGroups(group).FirstOrDefault(g=>g.name==group) ?? source
                    : source;
            }
            return a;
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
            // Prepare jaw motion once per take. Start just before the sound and
            // release across short gaps between consonants without a frame-rate filter.
            float previous=0;
            for(int i=0;i<count;i++)
            {
                float sample=envelope[i];
                float following=i+1<count ? envelope[i+1] : 0;
                envelope[i]=.24f*previous+.56f*sample+.20f*following;
                previous=sample;
            }
            return envelope;
        }

        private AdamSpeechShapes.Pose SampleSpeech(Cue cue,float offset,float level)
        {
            if(cue!=null && speechTakes.TryGetValue(cue.index,out var take))
                return take.Sample(offset,level);
            return default;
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

        private void StopSound(bool unloading=false)
        {
            if(dialogue)
            {
                if(unloading)dialogue.StopVoices();
                else dialogue.Show(null,0,false);
            }
            apartment?.Silence();
            foreach(var source in new[]{score,underscore,foley,echo,television,shutter})if(source)source.Stop();
        }

        internal void Finish()
        {
            evening?.Finish();
            RestoreShadows();
            arrivalPicture?.RestoreAlbumArrivalLook();
            ready=false;
            StopSound();
            bedroomDoor?.Press(0);
            if(hero?.Key)hero.Key.gameObject.SetActive(false);
            if(hero?.Grip)hero.Grip.gameObject.SetActive(false);
            if(keyBounce)keyBounce.enabled=false;
            if(reflectionPatch)reflectionPatch.SetActive(false);
            presentActing?.Restore();
            if(acceptedActing)acceptedActing.enabled=false;
        }

        private void RestoreShadows()
        {
            if(deskLamp)deskLamp.shadows=deskShadows;
            if(hallCeiling)hallCeiling.shadows=hallShadows;
        }

        private void OnDestroy()
        {
            restoreSetArt?.Invoke();
            RestoreShadows();
            presentActing?.Restore();
            presentActing?.Dispose();
            dinner?.Dispose();
            hero?.Dispose();
            StopSound(unloading:true);
            if(lines!=null)foreach(var c in lines)if(c)Destroy(c);
            if(reflectionPatch)Destroy(reflectionPatch);
            if(reflected)Destroy(reflected);
            if(reflectedMaterial)Destroy(reflectedMaterial);
        }
    }
}
