using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent]
    public sealed class SharedBedroom : MonoBehaviour
    {
        [Serializable]
        private struct Binding
        {
            public TrackAsset track;
            public UnityEngine.Object target;
        }

        [Serializable]
        private struct Pose
        {
            public Transform target;
            public Vector3 position;
            public Quaternion rotation;
        }

        [SerializeField] private Binding[] timelineBindings;
        [SerializeField] private GameObject[] ordinaryDressing;
        [SerializeField] private GameObject[] childhoodDressing;
        [SerializeField] private Transform deskTelevision;
        [SerializeField] private Vector3 deskTelevisionPosition;
        [SerializeField] private Renderer tripTelevisionScreen;
        [SerializeField] private Material tripTelevisionSignal;
        private Material normalTelevisionScreen;
        private Material activeTelevisionSignal;
        [SerializeField] private Transform door;
        [SerializeField] private Transform handle;
        [SerializeField] private Light lamp;
        [SerializeField] private float gameplayDoorAngle;
        [SerializeField] private float gameplayHandleHeight = 1.54f;
        [SerializeField] private float gameplayLampIntensity = .83f;
        [SerializeField] private Pose[] gameplayPoses = Array.Empty<Pose>();
        [SerializeField] private Renderer ceiling;
        [SerializeField] private Renderer passageCeiling;
        [SerializeField] private Material courtyardBackdrop;
        [SerializeField] private Renderer[] nearWall;
        [SerializeField] private float ceilingHeight = 2.815f;
        [SerializeField] private float nearWallPosition = -2.255f;

        [SerializeField] private BedroomDressing.Furniture[] furniture = Array.Empty<BedroomDressing.Furniture>();
        [SerializeField] private BedroomDressing.Finish[] surfaces = Array.Empty<BedroomDressing.Finish>();
        private BedroomDressing dressing;
        private BedroomWindowView viewBeyondWindow;
        internal BedroomDoorDressing DoorPresentation { get; private set; }

        private void EnsureDressing()
        {
            if (!Application.isPlaying || (furniture.Length == 0 && surfaces.Length == 0)) return;
            dressing ??= new BedroomDressing(furniture, surfaces);
            viewBeyondWindow ??= BedroomWindowView.TryCreate(transform,
                Array.Find(furniture, piece => piece.model == "WindowCasement").anchor, courtyardBackdrop);
            DoorPresentation ??= BedroomDoorDressing.TryCreate(transform, door, handle);
        }

        public void Bind(PlayableDirector director)
        {
            EnsureDressing();
            if (Application.isPlaying && tripTelevisionScreen != null && tripTelevisionSignal != null &&
                activeTelevisionSignal == null)
            {
                normalTelevisionScreen = tripTelevisionScreen.sharedMaterial;
                activeTelevisionSignal = new Material(tripTelevisionSignal);
                activeTelevisionSignal.SetFloat("_SignalStrength", AccessibilitySettings.FlashIntensity);
                tripTelevisionScreen.sharedMaterial = activeTelevisionSignal;
            }

            foreach (Binding binding in timelineBindings)
            {
                if (Application.isPlaying && binding.track is ActivationTrack activation &&
                    binding.target is GameObject prop)
                {
                    activation.postPlaybackState = Array.IndexOf(childhoodDressing, prop) >= 0
                        ? ActivationTrack.PostPlaybackState.Active
                        : ActivationTrack.PostPlaybackState.Inactive;
                }

                director.SetGenericBinding(binding.track, binding.target);
            }
        }

        public void DressForGameplay()
        {
            EnsureDressing();
            RestoreTelevision();
            foreach (GameObject prop in ordinaryDressing)
                prop.SetActive(false);
            foreach (GameObject prop in childhoodDressing)
                prop.SetActive(true);

            if (deskTelevision != null)
            {
                deskTelevision.localPosition = deskTelevisionPosition;
                deskTelevision.localScale = Vector3.one;
            }

            door.localRotation = Quaternion.Euler(0, gameplayDoorAngle, 0);
            Vector3 position = handle.localPosition;
            position.y = gameplayHandleHeight;
            handle.SetLocalPositionAndRotation(position, Quaternion.identity);
            DoorPresentation?.Press(0);
            lamp.intensity = gameplayLampIntensity;
            foreach (Pose pose in gameplayPoses)
                pose.target.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }

        public void Frame(Camera view)
        {
            Vector3 eye = transform.InverseTransformPoint(view.transform.position);
            bool above = eye.y >= ceilingHeight - .08f;
            viewBeyondWindow?.Frame(above);
            ceiling.forceRenderingOff = above;
            if (passageCeiling != null)
                passageCeiling.forceRenderingOff = above;
            bool outside = above && eye.z <= nearWallPosition + .08f;
            foreach (Renderer surface in nearWall)
            {
                if (!surface) continue;
                surface.forceRenderingOff = outside;
                dressing?.Frame(surface, outside);
            }
        }

        private void RestoreTelevision()
        {
            if (activeTelevisionSignal == null)
                return;
            if (tripTelevisionScreen != null)
                tripTelevisionScreen.sharedMaterial = normalTelevisionScreen;
            Destroy(activeTelevisionSignal);
            activeTelevisionSignal = null;
            normalTelevisionScreen = null;
        }

        private void OnDestroy()
        {
            viewBeyondWindow?.Dispose();
            DoorPresentation?.Dispose();
            dressing?.Dispose();
        }

        private void OnDisable()
        {
            RestoreTelevision();
            if (ceiling != null)
                ceiling.forceRenderingOff = false;
            if (passageCeiling != null)
                passageCeiling.forceRenderingOff = false;
            if (nearWall == null)
                return;
            foreach (Renderer surface in nearWall)
                surface.forceRenderingOff = false;
        }
    }
}
