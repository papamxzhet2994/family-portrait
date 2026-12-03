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
