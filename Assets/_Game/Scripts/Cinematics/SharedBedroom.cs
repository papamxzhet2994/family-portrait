using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using System.Collections.Generic;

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
        [SerializeField] private Light deskLamp;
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
        private GameObject albumPeek;
        private Renderer passageEnd;
        private readonly List<Mesh> peekMeshes = new();
        private IntroAlbumHeroProps peekProps;
        private Light peekLamp;
        private const float PeekLampIntensity = 3.9f;
        internal BedroomDoorDressing DoorPresentation { get; private set; }
        internal Light DeskLamp => deskLamp;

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
                // It occupies the monitor's spot only during the intro distortion.
                // Keep the Timeline prop intact for seeks, but never stack both at the game start.
                deskTelevision.gameObject.SetActive(false);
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

        private AlbumPassage passage;
        internal void PreviewAlbumThreshold(float opening, bool seeHall, float hallLight,float depth)
        {
            DressForGameplay();
            door.localRotation = Quaternion.Euler(0,gameplayDoorAngle*opening,0);
            ShowAlbumCorridor(seeHall, hallLight);
            if(seeHall)passage?.Sample(depth);
        }

        internal void ShowAlbumCorridor(bool seeHall, float hallLight = 1f)
        {
            if (seeHall)
            {
                var hall=transform.Find("Unknown passage");
                if(hall) hall.gameObject.SetActive(true);
                if(!albumPeek) BuildAlbumPeek();
            }
            if (peekLamp) peekLamp.intensity = PeekLampIntensity * Mathf.Clamp01(hallLight);
            if (passageEnd) passageEnd.forceRenderingOff=seeHall;
            if (albumPeek && albumPeek.activeSelf!=seeHall) albumPeek.SetActive(seeHall);
        }

        internal void RestoreAlbumThreshold()
        {
            if (passageEnd) passageEnd.forceRenderingOff=false;
            if (albumPeek) albumPeek.SetActive(false);
        }

        internal void ReleaseAlbumThreshold()
        {
            RestoreAlbumThreshold();
            if (albumPeek) Destroy(albumPeek);
            albumPeek=null;
            peekLamp=null;
            passage?.Dispose();
            passage=null;
            peekProps?.Dispose();
            peekProps=null;
            foreach(var mesh in peekMeshes) if(mesh) Destroy(mesh);
            peekMeshes.Clear();
        }

        private void BuildAlbumPeek()
        {
            var hall = transform.Find("Unknown passage");
            if (!hall) return;
            passageEnd=hall.Find("Shadow at passage end")?.GetComponent<Renderer>();
            var hallWall=hall.Find("Far wall")?.GetComponent<Renderer>();
            var hallCeiling=hall.Find("Ceiling")?.GetComponent<Renderer>();
            var boards=hall.Find("Floor")?.GetComponent<Renderer>();
            var floor=transform.Find("Linoleum continuous from the corridor")?.GetComponent<Renderer>();
            if (!passageEnd || !hallWall || !hallCeiling || !boards || !floor) return;
            albumPeek=new GameObject("Album glimpse / room at the end of the hall");
            var root=albumPeek.transform;
            root.SetParent(transform,false);
            var paper=hallWall.sharedMaterial;
            var plaster=hallCeiling.sharedMaterial;
            passage=new AlbumPassage(root,paper,boards.sharedMaterial);
            // Faces use separate UVs, no gameplay colliders and no room-graph node.
            void Face(string name,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Material finish)
            {
                var node=new GameObject(name);
                node.transform.SetParent(root,false);
                var mesh=new Mesh{name="Album room panel"};
                mesh.vertices=new[]{a,b,c,d};
                mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
                mesh.triangles=new[]{0,1,2,0,2,3};
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                node.AddComponent<MeshRenderer>().sharedMaterial=finish;
                peekMeshes.Add(mesh);
            }
            // Normal vectors point inward from the old hall into the new view.
            Face("Oak into the room",new(3.13f,-.004f,-1.34f),new(3.13f,-.004f,1.34f),new(5.96f,-.004f,1.34f),new(5.96f,-.004f,-1.34f),floor.sharedMaterial);
            Face("Ceiling beyond the passage",new(3.13f,2.24f,1.34f),new(3.13f,2.24f,-1.34f),new(5.96f,2.24f,-1.34f),new(5.96f,2.24f,1.34f),plaster);
            Face("End wall",new(3.14f,0,1.34f),new(3.14f,0,-1.34f),new(3.14f,2.24f,-1.34f),new(3.14f,2.24f,1.34f),paper);
            Face("Near wall",new(3.14f,0,-1.34f),new(5.96f,0,-1.34f),new(5.96f,2.24f,-1.34f),new(3.14f,2.24f,-1.34f),paper);
            Face("Far wall",new(5.96f,0,1.34f),new(3.14f,0,1.34f),new(3.14f,2.24f,1.34f),new(5.96f,2.24f,1.34f),paper);
            peekProps=new IntroAlbumHeroProps(root);
            var moulding=peekProps.Spawn("BedroomDoorSurround");
            moulding.localPosition=new Vector3(5.97f,0,0);
            dressing?.AddAlbumProp("PlywoodChair",root,new Vector3(4.39f,0,.29f),112f);
            dressing?.AddAlbumProp("NightCabinet",root,new Vector3(4.08f,0,-.58f),74f);
            dressing?.AddAlbumProp("DeskLamp",root,new Vector3(4.12f,.60f,-.55f),75f);
            peekLamp=new GameObject("Lamp from the next room").AddComponent<Light>();
            peekLamp.transform.SetParent(root,false);
            peekLamp.transform.localPosition=new Vector3(4.47f,1.36f,-.22f);
            peekLamp.type=LightType.Point;
            peekLamp.range=3.45f;
            peekLamp.color=new Color(1f,.77f,.49f);
            peekLamp.intensity=PeekLampIntensity;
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
            ReleaseAlbumThreshold();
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
