using System;
using System.Collections;
using UnityEngine;
using FamilyPortrait.Controls;
using FamilyPortrait.Core;
using Unity.Profiling;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    // FamilyAppearance.Start creates and binds the visible actors. Sample the
    // opening only after that, not against the authored proxy in its rest pose.
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public sealed class IntroSequence : MonoBehaviour
    {
        [SerializeField] private PlayableDirector timeline;
        [SerializeField] private IntroPicture picture;
        [SerializeField] private string destinationPath;
        [SerializeField] private GameObject cinematicUI;
        [SerializeField] private GameObject cinematicInput;
        [SerializeField] private GameObject apartment;
        [SerializeField] private CanvasGroup skipHint;
        [SerializeField] private Image holdFill;
        [SerializeField, Min(.15f)] private float holdSeconds = 1.15f;

        private static readonly ProfilerMarker StartOpening = new("FamilyPortrait.Intro.PrepareFirstFrame");
        private static readonly ProfilerMarker BindArrival = new("FamilyPortrait.Intro.BindDestination");
        private Camera introCamera;
        private bool revealCamera;
        private ChildhoodArrival destination;
        private float heldFor;
        private bool wantsToLeave;
        private bool skipArmed;
        private Text skipLabel;
        private AdamStillness seatedAdam, bedroomAdam;
        internal bool UsesStoryCut => timeline != null && timeline.duration > IntroStoryTime.OriginalDuration + .5;

        public ChildhoodArrival Destination => destination;

        private void Awake()
        {
            // Own the graph before the first rendered frame, including when entering
            // this scene directly from the editor with a live Timeline preview.
            timeline.playOnAwake = false;
            if (timeline.playableGraph.IsValid())
                timeline.Stop();
            introCamera = picture.GetComponent<Camera>();
            revealCamera = introCamera.enabled;
            introCamera.enabled = false;
        }

        private IEnumerator Start()
        {
            skipLabel = skipHint.GetComponentInChildren<Text>(true);
            holdFill.sprite = UI.AlbumKit.Art.brush;
            if (holdFill.transform.parent.TryGetComponent(out Image rail)) rail.sprite = UI.AlbumKit.Art.scratch;
            if (skipLabel != null)
            {
                skipLabel.resizeTextForBestFit = true;
                skipLabel.resizeTextMinSize = 12;
                skipLabel.resizeTextMaxSize = skipLabel.fontSize;
            }
            IntroAlbumFilm album;
            using (StartOpening.Auto())
                album = IntroAlbumFilm.TryStart(this, timeline, picture, RequestHandoff);
            timeline.stopped += TimelineStopped;
            if (album)
            {
                RevealPreparedCamera();
                // The apartment is entirely in Intro. Let its first posed frame
                // render before an additive scene competes for Unity's loading budget.
                yield return null;
            }

            Scene preload = SceneManager.GetSceneByPath(destinationPath);
            if (!preload.isLoaded)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(destinationPath, LoadSceneMode.Additive);
                if (load == null)
                    throw new InvalidOperationException($"Missing Childhood scene in Build Profiles: {destinationPath}");
                yield return load;
                preload = SceneManager.GetSceneByPath(destinationPath);
            }

            foreach (GameObject root in preload.GetRootGameObjects())
            {
                if (root.TryGetComponent(out ChildhoodArrival arrival))
                {
                    destination = arrival;
                    break;
                }
            }

            if (destination == null)
                throw new InvalidOperationException($"Missing ChildhoodArrival in {destinationPath}.");
            if (wantsToLeave)
            {
                Handoff();
                yield break;
            }

            using (BindArrival.Auto())
            {
                destination.BindBedroom(timeline);
                if (album)
                {
                    timeline.RebindPlayableGraphOutputs();
                    album.BindDestination(destination);
                }
                else
                {
                    seatedAdam = FindAdamStillness("Герой · за столом");
                    bedroomAdam = FindAdamStillness("Герой · спальня");
                    // Evaluate the legacy cast and camera before showing either.
                    timeline.time = 0d;
                    timeline.Play();
                    timeline.Evaluate();
                    RevealPreparedCamera();
                }
            }
        }

        private void RevealPreparedCamera()
        {
            introCamera.enabled = revealCamera;
            // Keep the frame covered until the Timeline has applied bones and camera.
            IntroLoadingOverlay.FirstFrameReady(gameObject.scene);
        }

        private void Update()
        {
            if (wantsToLeave)
                return;

            if (skipLabel != null)
            {
                string hint = $"Удерживайте [{GameControls.Prompt(ControlAction.Pause)}] для пропуска";
                if (skipLabel.text != hint) skipLabel.text = hint;
            }
            bool held = GameControls.Held(ControlAction.Pause);
            if (!held)
                skipArmed = true;

            heldFor = skipArmed && held ? heldFor + Time.unscaledDeltaTime : 0f;
            holdFill.fillAmount = Mathf.Clamp01(heldFor / holdSeconds);
            skipHint.alpha = heldFor > 0f ? 1f : .52f;

            if (heldFor >= holdSeconds)
                RequestHandoff();
        }

        private AdamStillness FindAdamStillness(string name)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name != name)
                    continue;
                Transform chest = item.Find("Motion/YoungMan/Hero_Rig/Root/Pelvis/Spine/Chest");
                Transform head = chest != null ? chest.Find("Neck/Head") : null;
                if (chest != null && head != null)
                    return new AdamStillness(item, chest, head);
            }
            return null;
        }

        private void LateUpdate()
        {
            if (wantsToLeave)
                return;
            float time = (float)(UsesStoryCut ? IntroStoryTime.ToOriginal(timeline.time) : timeline.time);
            // Small acting beats only in the held poses. Leave prop contacts, walking,
            // the shutter pose, the knock and the scream to their authored animation.
            if (seatedAdam != null)
            {
                float listen = Gesture(time, 9.70f, 10.83f, 12.26f);
                float hesitate = Gesture(time, 30.12f, 30.87f, 31.77f);
                float hold = Gesture(time, 45.02f, 45.63f, 46.14f);
                seatedAdam.Pose(-1.3f * listen + 1.6f * hesitate - 1.1f * hold,
                    new Vector3(3.1f * hesitate + 1.2f * hold, -4.1f * listen + 2.4f * hesitate, .8f * listen));
            }
            if (bedroomAdam != null)
            {
                float breathe = Gesture(time, 59.62f, 60.68f, 61.89f);
                float listen = Gesture(time, 74.62f, 75.43f, 76.50f);
                float brace = Gesture(time, 81.10f, 81.78f, 82.40f);
                bedroomAdam.Pose(-1.7f * breathe - 1.35f * listen + 1.15f * brace,
                    new Vector3(2f * breathe + 2.4f * listen, 4.7f * listen - 2.2f * brace, -.9f * brace));
            }
        }

        private static float Gesture(float time, float start, float apex, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, apex, time)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(apex, end, time));

        // Timeline usually replaces the previous rotations each frame. In a paused
        // or manually scrubbed graph, remove only our last addition before reapplying.
        private sealed class AdamStillness
        {
            private readonly Transform actor, chest, head;
            private Quaternion chestBase, headBase, lastChest, lastHead;
            private bool applied;

            public AdamStillness(Transform actor, Transform chest, Transform head)
            {
                this.actor = actor;
                this.chest = chest;
                this.head = head;
            }

            public void Pose(float breath, Vector3 glance)
            {
                Clear();
                if (!actor || !actor.gameObject.activeInHierarchy ||
                    (breath == 0f && glance.sqrMagnitude == 0f))
                    return;

                chestBase = chest.localRotation;
                headBase = head.localRotation;
                chest.rotation = Quaternion.AngleAxis(breath, actor.right) * chest.rotation;
                head.rotation = Quaternion.AngleAxis(glance.y, actor.up) *
                    Quaternion.AngleAxis(glance.x, actor.right) *
                    Quaternion.AngleAxis(glance.z, actor.forward) * head.rotation;
                lastChest = chest.localRotation;
                lastHead = head.localRotation;
                applied = true;
            }

            public void Clear()
            {
                if (!applied) return;
                if (chest && chest.localRotation.Equals(lastChest)) chest.localRotation = chestBase;
                if (head && head.localRotation.Equals(lastHead)) head.localRotation = headBase;
                applied = false;
            }
        }

        private void OnDisable()
        {
            if (timeline != null)
                timeline.stopped -= TimelineStopped;
        }

        private void TimelineStopped(PlayableDirector source)
        {
            // Destroying the scene also stops Timeline. That is not a request to
            // take over the additive destination (for example during a menu return).
            if (isActiveAndEnabled && picture != null && gameObject.scene.isLoaded)
                RequestHandoff();
        }

        private void RequestHandoff()
        {
            if (wantsToLeave)
                return;

            wantsToLeave = true;
            if (destination != null)
                Handoff();
            else if (TryGetComponent(out IntroAlbumFilm album))
                album.WaitForHandoff();
        }

        private void Handoff()
        {
            timeline.stopped -= TimelineStopped;
            seatedAdam?.Clear();
            bedroomAdam?.Clear();
            var album=GetComponent<IntroAlbumFilm>();
            bool matchedArrival = album && album.ArrivedNaturally;
            if(album)album.Finish();
            timeline.Stop();
            picture.gameObject.SetActive(false);
            apartment.SetActive(false);
            cinematicUI.SetActive(false);
            cinematicInput.SetActive(false);
            if(album)gameObject.SetActive(false);
            IntroLoadingOverlay.FirstFrameReady(gameObject.scene);
            SceneManager.SetActiveScene(destination.gameObject.scene);
            destination.BeginGameplay(matchedArrival);
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }
    }
}
