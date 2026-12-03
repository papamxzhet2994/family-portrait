using System;
using FamilyPortrait.Art;
using FamilyPortrait.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    internal enum ShowcaseMotion { Idle, Walk, Run, Scream, Hurt, Death }

    public sealed class CharacterShowcase : MonoBehaviour
    {
        [Serializable]
        private struct View
        {
            public Transform pose;
            public float orthographicSize;
        }

        [SerializeField] private HeroRig hero;
        [SerializeField] private Camera previewCamera;
        [SerializeField] private View[] views;
        [SerializeField] private ScreamWavePreview wave;
        [SerializeField] private Button[] viewButtons;
        [SerializeField] private Button[] motionButtons;
        [SerializeField] private Button[] expressionButtons;
        [SerializeField] private Button[] waveButtons;
        [SerializeField] private Button headphonesButton;
        [SerializeField] private Color selected = new Color(0.39f, 0.25f, 0.19f, 1f);
        [SerializeField] private Color resting = new Color(0.14f, 0.16f, 0.14f, 1f);

        private ScreamWaveStyle waveStyle;
        private bool headphones = true;

        private void OnEnable() => hero.ScreamReleased += OnScreamReleased;
        private void OnDisable() => hero.ScreamReleased -= OnScreamReleased;

        private void Start()
        {
            SelectView(3);
            SelectMotion((int)ShowcaseMotion.Idle);
            SelectExpression((int)HeroExpression.Neutral);
            SelectWave((int)ScreamWaveStyle.Arcs);
            headphonesButton.targetGraphic.color = selected;
        }

        public void SelectView(int index)
        {
            View view = views[index];
            previewCamera.transform.SetPositionAndRotation(view.pose.position, view.pose.rotation);
            previewCamera.orthographicSize = view.orthographicSize;
            Highlight(viewButtons, index);
        }

        public void SelectMotion(int index)
        {
            switch ((ShowcaseMotion)index)
            {
                case ShowcaseMotion.Idle: hero.SetLocomotion(0f); break;
                case ShowcaseMotion.Walk: hero.SetLocomotion(0.5f); break;
                case ShowcaseMotion.Run: hero.SetLocomotion(1f); break;
                case ShowcaseMotion.Scream:
                    hero.PlayScream();
                    return;
                case ShowcaseMotion.Hurt: hero.PlayHurt(); break;
                case ShowcaseMotion.Death: hero.PlayDeath(); break;
            }

            Highlight(motionButtons, index);
        }

        public void SelectExpression(int index)
        {
            hero.SetExpression((HeroExpression)index);
            Highlight(expressionButtons, index);
        }

        public void SelectWave(int index)
        {
            waveStyle = (ScreamWaveStyle)index;
            Highlight(waveButtons, index);
        }

        public void ToggleHeadphones()
        {
            headphones = !headphones;
            hero.SetHeadphonesVisible(headphones);
            headphonesButton.targetGraphic.color = headphones ? selected : resting;
        }

        private void OnScreamReleased()
        {
            if (hero.TryGetSocket(HeroSocket.Mouth, out Transform mouth))
                wave.Emit(mouth.position + mouth.forward * 0.04f, mouth.forward, waveStyle);
        }

        private void Highlight(Button[] buttons, int index)
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].targetGraphic.color = index == i ? selected : resting;
        }
    }
}
