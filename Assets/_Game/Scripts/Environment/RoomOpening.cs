using UnityEngine;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent]
    public sealed class RoomOpening : MonoBehaviour
    {
        [SerializeField] private GameObject doorway;
        [SerializeField] private GameObject wall;
        [SerializeField] private RoomDoor door;

        public bool HasDoor => doorway != null && doorway.activeSelf;
        public RoomDoor Door => door;

        public void SetDoorEnabled(bool enabled)
        {
            doorway.SetActive(enabled);
            wall.SetActive(!enabled);
        }
    }
}
