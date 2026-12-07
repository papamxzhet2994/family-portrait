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

        // The room is on the negative local-Z side of the opening. Read the
        // solid infill's authored box geometry even before the room is loaded.
        internal float WallFrontLocalZ()
        {
            if (wall == null)
                return -.18f;
            float closest = float.PositiveInfinity;
            foreach (BoxCollider solid in wall.GetComponentsInChildren<BoxCollider>(true))
            {
                if (solid.isTrigger)
                    continue;
                Vector3 p = solid.center;
                Vector3 e = solid.size * .5f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = p + new Vector3((i & 1) == 0 ? -e.x : e.x,
                        (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                    float z = transform.InverseTransformPoint(solid.transform.TransformPoint(corner)).z;
                    closest = Mathf.Min(closest, z);
                }
            }
            return float.IsPositiveInfinity(closest) ? -.18f : closest;
        }

        public void SetDoorEnabled(bool enabled)
        {
            doorway.SetActive(enabled);
            wall.SetActive(!enabled);
        }
    }
}
