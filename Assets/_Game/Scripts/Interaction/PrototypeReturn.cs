using FamilyPortrait.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Interaction
{
    public sealed class PrototypeReturn : MonoBehaviour
    {
        [SerializeField] private SceneTransition transition;
        [SerializeField] private string menuScene;

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true)
                ReturnToMenu();
        }

        public void ReturnToMenu() => transition.Load(menuScene);
    }
}
