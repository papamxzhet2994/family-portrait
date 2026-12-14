using FamilyPortrait.Environment;
using FamilyPortrait.Childhood;
using UnityEngine;
using UnityEngine.UI;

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
        private CanvasGroup arrivalDissolve;
        private float arrivalAge;
        internal const float AlbumCover = .92f;
        private const float AlbumRevealSeconds = .64f;

        internal BedroomDoorDressing BedroomDoor => bedroom ? bedroom.DoorPresentation : null;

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

        public void GiveControl() => BeginGameplay(false);

        internal void BeginGameplay(bool dissolve)
        {
            ShowForIntro(true);
            if (bedroom != null)
                bedroom.DressForGameplay();
            if (dissolve)
                BeginAlbumDissolve();
            if (ambience != null)
            {
                for (int i = 0; i < ambience.Length; i++)
                {
                    var source = ambience[i];
                    if (!source) continue;
                    if (dissolve)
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
        }

        private void BeginAlbumDissolve()
        {
            var curtain = new GameObject("Album arrival dissolve", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasGroup));
            curtain.transform.SetParent(transform, false);
            var canvas = curtain.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            arrivalDissolve = curtain.GetComponent<CanvasGroup>();
            arrivalDissolve.alpha = AlbumCover;
            arrivalDissolve.blocksRaycasts = false;
            arrivalDissolve.interactable = false;
            var image = new GameObject("Shade", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)image.transform;
            rect.SetParent(curtain.transform,false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image shade = image.GetComponent<Image>();
            shade.color = Color.black;
            shade.raycastTarget = false;
            arrivalVolumes = ambience != null ? new float[ambience.Length] : null;
            arrivalAge = 0f;
        }

        private void LateUpdate()
        {
            if (gameplayCamera.isActiveAndEnabled)
                FrameBedroom(gameplayCamera);
            if (!arrivalDissolve) return;
            float reveal = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(arrivalAge/AlbumRevealSeconds));
            arrivalDissolve.alpha = AlbumCover * (1f - reveal);
            if (arrivalVolumes != null)
                for (int i = 0; i < arrivalVolumes.Length; i++)
                    if (ambience[i]) ambience[i].volume = arrivalVolumes[i] * reveal;
            if (arrivalAge >= AlbumRevealSeconds)
            {
                Destroy(arrivalDissolve.gameObject);
                arrivalDissolve = null;
                arrivalVolumes = null;
            }
            else arrivalAge += Mathf.Min(.06f, Time.unscaledDeltaTime);
        }
    }
}
