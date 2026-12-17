using FamilyPortrait.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Interaction
{
    public sealed class PrototypeReturn : MonoBehaviour
    {
        [SerializeField] private SceneTransition transition;
        [SerializeField] private string menuScene;
        [SerializeField] private Behaviour playerControl;

        private void Start()
        {
            var canvas = GameObject.Find("Test room UI");
            if (!canvas) return;
            foreach (var sheet in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (!sheet.name.StartsWith("Album / Prototype", System.StringComparison.Ordinal)) continue;
                sheet.sprite = UI.AlbumKit.Art.strip;
                sheet.color = Color.white;
                sheet.rectTransform.localRotation = Quaternion.Euler(0, 0, 1.5f);
            }
            if (canvas.transform.Find("Room caption")?.GetComponent<UnityEngine.UI.Text>() is { } caption)
            {
                caption.font = UI.AlbumKit.Art.hand;
                caption.color = UI.MenuPaper.Ink;
            }
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true)
                ReturnToMenu();
        }

        public void ReturnToMenu()
        {
            if (transition.Load(menuScene) && playerControl != null)
                playerControl.enabled = false;
        }
    }
}
