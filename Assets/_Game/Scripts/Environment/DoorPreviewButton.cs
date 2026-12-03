using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class DoorPreviewButton : MonoBehaviour
    {
        [SerializeField] private RoomOpening opening;
        [SerializeField] private Text caption;
        [SerializeField] private string direction;

        private Button control;

        private void OnEnable()
        {
            control = GetComponent<Button>();
            Refresh();
        }

        public void Cycle()
        {
            if (!opening.HasDoor)
                return;

            opening.Door.SetState(opening.Door.State switch
            {
                DoorState.Closed => DoorState.Open,
                DoorState.Open => DoorState.Blocked,
                _ => DoorState.Closed
            });
            Refresh();
        }

        private void Refresh()
        {
            control.interactable = opening.HasDoor;
            string status = opening.HasDoor ? opening.Door.State switch
            {
                DoorState.Closed => "закрыта",
                DoorState.Open => "открыта",
                _ => "заперта"
            } : "стена";
            caption.text = $"{direction} · {status}";
        }
    }
}
