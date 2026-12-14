using FamilyPortrait.Environment;
using FamilyPortrait.Childhood;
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

        public void GiveControl()
        {
            ShowForIntro(true);
            if (bedroom != null)
                bedroom.DressForGameplay();
            if (ambience != null)
            {
                foreach (AudioSource source in ambience)
                    source.mute = false;
            }

            player.SetActive(true);
            gameplayCamera.ResetAspect();
            gameplayCamera.gameObject.SetActive(true);
            FrameBedroom(gameplayCamera);
            controls.SetActive(true);
            inputUI.SetActive(true);
            childhoodRun?.Begin();
        }

        private void LateUpdate()
        {
            if (gameplayCamera.isActiveAndEnabled)
                FrameBedroom(gameplayCamera);
        }
    }
}
