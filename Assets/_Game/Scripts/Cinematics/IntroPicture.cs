using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class IntroPicture : MonoBehaviour
    {
        [SerializeField] private IntroSequence sequence;
        [SerializeField] private Volume apartmentLook;
        [SerializeField] private GameObject photoMatte;
        [SerializeField] private Image flash;

        private Camera view;
        private bool showingChildhood;

        public void GatherPreview(IPropertyCollector properties)
        {
            properties.AddFromComponent(gameObject, transform);
            properties.AddFromComponent(gameObject, GetComponent<Camera>());
            properties.AddFromName(photoMatte, "m_IsActive");
            properties.AddFromComponent(flash.gameObject, flash);
        }

        public void Apply(IntroShotClip.Shot shot, float t, float flashStrength)
        {
            if (view == null)
                view = GetComponent<Camera>();

            Transform start = shot.Start;
            Transform end = shot.End;
            bool childhood = shot.Childhood;
            bool print = shot.Photo;
            float lens = Mathf.Lerp(shot.Lens, shot.EndLens, t);
            if (Application.isPlaying && sequence.Destination != null && showingChildhood != childhood)
            {
                showingChildhood = childhood;
                sequence.Destination.ShowForIntro(childhood);
                apartmentLook.enabled = !childhood;
            }

            view.ResetProjectionMatrix();
            float portraitAspect = Mathf.Min(1f, view.aspect / (16f / 9f));
            view.fieldOfView = print ? 2f * Mathf.Atan(Mathf.Tan(lens * .5f * Mathf.Deg2Rad) /
                Mathf.Max(.1f, portraitAspect)) * Mathf.Rad2Deg : lens;
            view.orthographic = false;
            Vector3 bend = shot.PathBend * (4f * t * (1f - t));
            Vector3 position = Vector3.Lerp(start.position, end.position, t) + (shot.Gameplay ? Vector3.zero : bend);
            Quaternion rotation = Quaternion.Slerp(start.rotation, end.rotation, t);
            if (shot.Gameplay && Application.isPlaying && sequence.Destination != null)
            {
                ChildhoodArrival arrival = sequence.Destination;
                arrival.MatchCamera(view.aspect);
                Camera target = arrival.GameplayCamera;
                position = Vector3.Lerp(start.position, target.transform.position, t) + bend;

                Vector3 face = arrival.SpawnPoint + Vector3.up * 1.45f;
                float startDepth = Vector3.Dot(face - start.position, start.forward);
                float targetDepth = Vector3.Dot(face - target.transform.position, target.transform.forward);
                Vector3 focalPoint = Vector3.Lerp(start.position + start.forward * startDepth,
                    target.transform.position + target.transform.forward * targetDepth, t);
                rotation = Quaternion.LookRotation(focalPoint - position);
                float depth = Mathf.Max(.25f, Vector3.Distance(focalPoint, position));
                float height = Mathf.Lerp(startDepth * Mathf.Tan(lens * .5f * Mathf.Deg2Rad), target.orthographicSize, t);
                view.fieldOfView = 2f * Mathf.Atan(height / depth) * Mathf.Rad2Deg;
                Matrix4x4 perspective = view.projectionMatrix;
                Matrix4x4 ortho = target.projectionMatrix;
                float projectionWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.36f, 1f, t));
                for (int i = 0; i < 16; ++i)
                    perspective[i] = Mathf.Lerp(perspective[i] / depth, ortho[i], projectionWeight);
                view.projectionMatrix = perspective;
            }

            transform.SetPositionAndRotation(position, rotation);
            if (Application.isPlaying && sequence.Destination != null)
                sequence.Destination.FrameBedroom(view);
            photoMatte.SetActive(print);
            Color color = flash.color;
            color.a = flashStrength * (AudioPreferences.ReducedFlashes ? .065f : .43f);
            flash.color = color;
        }

        private void OnDisable()
        {
            if (view != null)
                view.ResetProjectionMatrix();
        }
    }
}
