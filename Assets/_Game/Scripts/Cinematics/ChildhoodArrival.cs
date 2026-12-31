using FamilyPortrait.Environment;
using FamilyPortrait.Childhood;
using FamilyPortrait.Characters;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent]
    public sealed class ChildhoodArrival : MonoBehaviour
    {
        [SerializeField] private GameObject room;
        [SerializeField] private GameObject look;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private RoomCameraFrame frame;
        [SerializeField] private GameObject player;
        [SerializeField] private GameObject controls;
        [SerializeField] private GameObject inputUI;
        [SerializeField] private SharedBedroom bedroom;
        [SerializeField] private Stage02Run childhoodRun;

        private AudioSource[] ambience;
        private float[] arrivalVolumes;
        private CanvasGroup arrivalHud;
        private bool addedHudGroup, risingIntoPlay;
        private float arrivalAge, arrivalHudAlpha;
        private const float AlbumRevealSeconds = .62f;
        private bool stagingActor, listenerWasEnabled, motorWasEnabled, hasMatch;
        private Vector3 filmPosition;
        private Quaternion filmRotation;
        private float filmHeight;
        private Vector3 preludePosition;
        private Quaternion preludeRotation;
        private PlayerCombat combat;
        private GameplayHeroMotor motor;
        private AudioListener playerListener;
        private AlbumThresholdActing thresholdActing;


        internal BedroomDoorDressing BedroomDoor => bedroom ? bedroom.DoorPresentation : null;
        internal Light DeskLamp => bedroom ? bedroom.DeskLamp : null;

        public Camera GameplayCamera => gameplayCamera;
        public Vector3 SpawnPoint => player.transform.position;

        private void Awake()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() == gameObject.scene)
            {
                GiveControl();
                return;
            }

            ambience = room.GetComponentsInChildren<AudioSource>(true);
            foreach (AudioSource source in ambience)
                source.mute = true;

            ShowForIntro(false);
            gameplayCamera.gameObject.SetActive(false);
            player.SetActive(false);
            controls.SetActive(false);
            inputUI.SetActive(false);
        }

        public void ShowForIntro(bool visible)
        {
            room.SetActive(bedroom != null || visible);
            look.SetActive(visible);
        }

        public void BindBedroom(UnityEngine.Playables.PlayableDirector director)
        {
            if (bedroom != null)
                bedroom.Bind(director);
        }

        public void FrameBedroom(Camera view)
        {
            if (bedroom != null)
                bedroom.Frame(view);
        }

        public void MatchCamera(float aspect)
        {
            gameplayCamera.aspect = aspect;
            frame.Fit();
        }

        internal void ShowAlbumCorridor(bool visible)
        {
            if (bedroom) bedroom.ShowAlbumCorridor(visible);
        }

        internal void RememberAlbumFrame(Camera view)
        {
            hasMatch=true;
            filmPosition=view.transform.position;
            filmRotation=view.transform.rotation;
            filmHeight=frame.ViewHalfHeight;
        }

        public void GiveControl() => BeginGameplay(false);

        internal Environment.RoomLightRig LightAlbumBedroom(Environment.ApartmentLook look) =>
            look.Apply(room.transform, "bedroom", new Vector2(4.47f, 4.51f), null, player.transform);

        internal void PreviewAlbumThreshold(float doorOpening,bool seeHall,float hallLight,float depth,
            float time,float call,AlbumGazeAtlas gaze)
        {
            if (!stagingActor)
            {
                stagingActor = true;
                preludePosition = player.transform.position;
                preludeRotation = player.transform.rotation;
                combat = player.GetComponent<PlayerCombat>();
                motor = player.GetComponent<GameplayHeroMotor>();
                playerListener = player.GetComponentInChildren<AudioListener>(true);
                listenerWasEnabled = playerListener && playerListener.enabled;
                motorWasEnabled = motor && motor.enabled;
                if (playerListener) playerListener.enabled = false;
                if (motor) motor.enabled = false;
                player.SetActive(true);
                if (combat) combat.SetControlEnabled(false);
                var target = new Vector3(6.6f, preludePosition.y, .04f);
                player.transform.rotation = Quaternion.LookRotation(target-preludePosition);
                thresholdActing=new AlbumThresholdActing(player);
            }
            ShowForIntro(true);
            if (bedroom) bedroom.PreviewAlbumThreshold(doorOpening, seeHall, hallLight,depth);
            thresholdActing.Sample(time,call,gaze);
        }

        internal bool EndAlbumPreview(bool keepActor)
        {
            if (!stagingActor) return false;
            thresholdActing.Release();
            thresholdActing=null;
            stagingActor = false;
            if (!keepActor) hasMatch = false;
            if (bedroom) bedroom.RestoreAlbumThreshold();
            if (!keepActor)
            {
                player.SetActive(false);
                player.transform.SetPositionAndRotation(preludePosition, preludeRotation);
            }
            if (motor) motor.enabled = motorWasEnabled;
            if (playerListener) playerListener.enabled = listenerWasEnabled;
            if (combat) combat.SetControlEnabled(true);
            return true;
        }

        internal void BeginGameplay(bool cinematicArrival)
        {
            Quaternion facing = player.transform.rotation;
            Vector3 enteringAt = player.transform.position;
            // Skipping during the corridor shot must not keep its staged facing.
            bool matchedActor = EndAlbumPreview(cinematicArrival) && cinematicArrival;
            if (bedroom) bedroom.ReleaseAlbumThreshold();
            ShowForIntro(true);
            if (bedroom != null)
                bedroom.DressForGameplay();
            if (cinematicArrival)
                BeginAlbumHud();
            if (ambience != null)
            {
                for (int i = 0; i < ambience.Length; i++)
                {
                    var source = ambience[i];
                    if (!source) continue;
                    if (cinematicArrival)
                    {
                        arrivalVolumes[i] = source.volume;
                        source.volume = 0f;
                    }
                    source.mute = false;
                }
            }

            player.SetActive(true);
            gameplayCamera.ResetAspect();
            gameplayCamera.gameObject.SetActive(true);
            FrameBedroom(gameplayCamera);
            controls.SetActive(true);
            inputUI.SetActive(true);
            childhoodRun?.Begin();
            if (cinematicArrival && hasMatch)
            {
                frame.ContinueFromCinematic(filmPosition,filmRotation,filmHeight);
                FrameBedroom(gameplayCamera);
            }
            hasMatch = false;
            if (matchedActor && Vector3.ProjectOnPlane(player.transform.position-enteringAt,Vector3.up).sqrMagnitude<.02f)
                player.transform.rotation=facing;
        }

        private void BeginAlbumHud()
        {
            // Fade only interface and ambience; never cover the rendered room.
            foreach (var sceneRoot in gameObject.scene.GetRootGameObjects())
            {
                var hud = sceneRoot.GetComponentInChildren<Stage02Hud>(true);
                if (!hud) continue;
                arrivalHud = hud.GetComponent<CanvasGroup>();
                addedHudGroup = !arrivalHud;
                if (addedHudGroup) arrivalHud = hud.gameObject.AddComponent<CanvasGroup>();
                arrivalHudAlpha = arrivalHud.alpha;
                arrivalHud.alpha = 0f;
                break;
            }
            arrivalVolumes = ambience != null ? new float[ambience.Length] : null;
            risingIntoPlay = true;
            arrivalAge = 0f;
        }

        private void LateUpdate()
        {
            if (gameplayCamera.isActiveAndEnabled)
                FrameBedroom(gameplayCamera);
            if (!risingIntoPlay) return;
            float reveal = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(arrivalAge/AlbumRevealSeconds));
            if (arrivalHud) arrivalHud.alpha = arrivalHudAlpha * reveal;
            if (arrivalVolumes != null)
                for (int i = 0; i < arrivalVolumes.Length; i++)
                    if (ambience[i]) ambience[i].volume = arrivalVolumes[i] * reveal;
            if (arrivalAge >= AlbumRevealSeconds)
            {
                if (arrivalHud)
                {
                    arrivalHud.alpha = arrivalHudAlpha;
                    if (addedHudGroup) Destroy(arrivalHud);
                }
                risingIntoPlay = false;
                arrivalHud = null;
                arrivalVolumes = null;
            }
            else arrivalAge += Mathf.Min(.06f, Time.unscaledDeltaTime);
        }
    }
}
