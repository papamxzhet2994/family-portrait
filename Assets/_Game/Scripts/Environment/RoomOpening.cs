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
        internal Renderer[] JoinedDoorwayRenderers() => doorway != null
            ? doorway.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();

        // The recess is the black stop at the edge of a standalone room. The
        // actual adjacent room replaces this stop during a joined camera shot.
        internal Renderer[] PassageEndRenderers()
        {
            if (doorway != null)
                foreach (Transform child in doorway.GetComponentsInChildren<Transform>(true))
                    if (child.name == "Opaque passage end")
                        return child.GetComponentsInChildren<Renderer>(true);
            return System.Array.Empty<Renderer>();
        }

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
