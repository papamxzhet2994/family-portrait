using System;
using FamilyPortrait.Core;
using UnityEngine;
using FamilyPortrait.Controls;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    public sealed class IntroDirector : MonoBehaviour
    {
        [Serializable]
        private sealed class Shot
        {
            public string name;
            [Min(0.1f)] public float duration = 8f;
            public Transform cameraFrom;
            public Transform cameraTo;
            [Range(20f, 85f)] public float fieldOfView = 46f;
            public Transform actorFrom;
            public Transform actorTo;
            public bool walking;
            [Range(0f, 1f)] public float pressure;
            [Range(0f, 1f)] public float reflectionError;
            [Range(0f, 1f)] public float doorOpening;
            public AudioClip arrivalSound;
        }

        [Serializable]
        private struct Subtitle
        {
            [Min(0f)] public float from;
            [Min(0f)] public float until;
            [TextArea] public string text;
        }

        [SerializeField] private SceneTransition transition;
        [SerializeField] private string destinationScene;
        [SerializeField] private Camera shotCamera;
        [SerializeField] private Transform actor;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private GameObject seatedActor;
        [SerializeField] private Transform reflectionHead;
        [SerializeField] private Transform doorPivot;
        [SerializeField] private Light tableLight;
        [SerializeField] private AudioSource murmurs;
        [SerializeField] private AudioLowPassFilter murmurFilter;
        [SerializeField] private AudioSource score;
        [SerializeField] private AudioSource foley;
        [SerializeField] private AudioClip footstep;
        [SerializeField] private AudioClip doorSound;
        [SerializeField] private AudioSource doorVoice;
        [SerializeField, Min(0f)] private float doorVoiceTime = 44f;
        [SerializeField] private CanvasGroup subtitleBox;
        [SerializeField] private Text subtitleLabel;
        [SerializeField] private Shot[] shots;
        [SerializeField] private Subtitle[] subtitles;
        [SerializeField] private float doorOpenAngle = 95f;
        [SerializeField] private Vector3 reflectionTilt = new Vector3(-11f, 12f, -8f);

        private Quaternion neutralHead;
        private Quaternion closedDoor;
        private float tableLightIntensity;
        private float elapsed;
        private float shotElapsed;
        private float nextFootstep;
        private float startingDoor;
        private float currentDoor;
        private int shotIndex;
        private bool finishing;
        private bool doorSoundPlayed;
        private bool doorVoicePlayed;
        private Text skipLabel;
        private SubtitlePresentation subtitlePresentation;

        private void Start()
        {
            closedDoor = doorPivot.localRotation;
            neutralHead = reflectionHead.localRotation;
            tableLightIntensity = tableLight.intensity;
            subtitleBox.alpha = 0f;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                    for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                        if (button.onClick.GetPersistentTarget(i) == this &&
                            button.onClick.GetPersistentMethodName(i) == nameof(Skip))
                            skipLabel = button.GetComponentInChildren<Text>(true);
            EnterShot();
            EvaluateShot();
        }

        private void Update()
        {
            if (finishing)
                return;

            if (skipLabel != null)
            {
                string hint = $"Пропустить · {GameControls.Prompt(ControlAction.Pause)}";
                if (skipLabel.text != hint) skipLabel.text = hint;
            }
            if (GameControls.Pressed(ControlAction.Pause))
            {
                Skip();
                return;
            }

            float delta = Time.unscaledDeltaTime;
            elapsed += delta;
            shotElapsed += delta;
            while (shotElapsed >= shots[shotIndex].duration)
            {
                shotElapsed -= shots[shotIndex].duration;
                currentDoor = shots[shotIndex].doorOpening;
                if (shotIndex + 1 == shots.Length)
                {
                    Skip();
                    return;
                }

                shotIndex++;
                EnterShot();
            }

            EvaluateShot();
            ShowSubtitle();
            if (!doorVoicePlayed && elapsed >= doorVoiceTime)
            {
                doorVoicePlayed = true;
                if (doorVoice.clip != null)
                    doorVoice.Play();
            }
        }

        public void Skip()
        {
            if (finishing || !transition.Load(destinationScene))
                return;

            finishing = true;
            subtitleBox.alpha = 0f;
        }

        private void EnterShot()
        {
            Shot shot = shots[shotIndex];
            shotCamera.fieldOfView = shot.fieldOfView;
            seatedActor.SetActive(shot.actorFrom == null);
            actor.gameObject.SetActive(shot.actorFrom != null);
            startingDoor = currentDoor;
            nextFootstep = 0.14f;
            if (shot.arrivalSound != null)
                foley.PlayOneShot(shot.arrivalSound);
        }

        private void EvaluateShot()
        {
            Shot shot = shots[shotIndex];
            float progress = Mathf.Clamp01(shotElapsed / shot.duration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            InterpolatePose(shotCamera.transform, shot.cameraFrom, shot.cameraTo, eased);
            if (shot.actorFrom != null)
            {
                InterpolatePose(actor, shot.actorFrom, shot.actorTo, eased);
                float swing = 0f;
                if (shot.walking)
                {
                    float stride = Mathf.Sin(shotElapsed * 2f * Mathf.PI / 1.12f);
                    float strength = Mathf.Min(Mathf.Clamp01(progress * 7f), Mathf.Clamp01((1f - progress) * 7f));
                    swing = 17f * stride * strength;
                    actor.position += Vector3.up * (0.031f * Mathf.Abs(stride) * strength);
                    if (shotElapsed >= nextFootstep)
                    {
                        foley.PlayOneShot(footstep, 0.7f);
                        nextFootstep = shotElapsed + 0.56f;
                    }
                }
                leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
                rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
            }

            float mirrorLag = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.34f, 0.82f, progress));
            reflectionHead.localRotation = neutralHead * Quaternion.Euler(reflectionTilt * (shot.reflectionError * mirrorLag));

            float doorMotion = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, progress));
            currentDoor = Mathf.Lerp(startingDoor, shot.doorOpening, doorMotion);
            doorPivot.localRotation = closedDoor * Quaternion.Euler(0f, currentDoor * doorOpenAngle, 0f);
            if (!doorSoundPlayed && currentDoor > 0.03f)
            {
                doorSoundPlayed = true;
                foley.PlayOneShot(doorSound);
            }

            float pressure = shot.pressure * eased;
            tableLight.intensity = tableLightIntensity * (1f - 0.24f * pressure +
                0.04f * pressure * AccessibilitySettings.FlashIntensity *
                Mathf.Sin(elapsed * 37f * Mathf.Lerp(.25f, 1f, AccessibilitySettings.FlashIntensity)));
            murmurs.volume = shotIndex < 2 ? Mathf.Lerp(0.38f, 0.24f, pressure) : 0.045f;
            murmurFilter.cutoffFrequency = shotIndex < 2 ? Mathf.Lerp(1500f, 245f, pressure) : 420f;
            score.volume = Mathf.Lerp(score.volume, 0.24f + 0.36f * shot.pressure, 1.4f * Time.unscaledDeltaTime);
        }

        private void ShowSubtitle()
        {
            if (!AccessibilitySettings.SubtitlesEnabled)
            {
                subtitleBox.alpha = 0f;
                return;
            }
            (subtitlePresentation ??= new SubtitlePresentation(subtitleBox, subtitleLabel)).Refresh();
            foreach (Subtitle line in subtitles)
            {
                if (elapsed < line.from || elapsed >= line.until)
                    continue;

                subtitleLabel.text = line.text;
                subtitleBox.alpha = Mathf.Clamp01(Mathf.Min(elapsed - line.from, line.until - elapsed) * 7f);
                return;
            }

            subtitleBox.alpha = 0f;
        }

        private static void InterpolatePose(Transform item, Transform from, Transform to, float blend)
        {
            item.SetPositionAndRotation(
                Vector3.Lerp(from.position, to.position, blend),
                Quaternion.Slerp(from.rotation, to.rotation, blend));
        }
    }
}
