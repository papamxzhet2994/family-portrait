using System;
using System.Collections;
using UnityEngine;
using FamilyPortrait.Controls;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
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

        private ChildhoodArrival destination;
        private float heldFor;
        private bool wantsToLeave;
        private bool skipArmed;
        private Text skipLabel;

        public ChildhoodArrival Destination => destination;

        private IEnumerator Start()
        {
            timeline.stopped += TimelineStopped;
            skipLabel = skipHint.GetComponentInChildren<Text>(true);
            if (skipLabel != null)
            {
                skipLabel.resizeTextForBestFit = true;
                skipLabel.resizeTextMinSize = 12;
                skipLabel.resizeTextMaxSize = skipLabel.fontSize;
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
            destination.BindBedroom(timeline);
            if (wantsToLeave)
                Handoff();
            else
                timeline.Play();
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
        }

        private void Handoff()
        {
            timeline.stopped -= TimelineStopped;
            timeline.Stop();
            picture.gameObject.SetActive(false);
            apartment.SetActive(false);
            cinematicUI.SetActive(false);
            cinematicInput.SetActive(false);
            SceneManager.SetActiveScene(destination.gameObject.scene);
            destination.GiveControl();
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }
    }
}
