using UnityEngine;

namespace FamilyPortrait.Environment
{
    // One owner for the generated batch; rebuilding only clears the same Mesh.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class RoomWallHistoryMesh : MonoBehaviour
    {
        internal Mesh Generated;
        private void OnDestroy()
        {
            if(!Generated)return;
            if(Application.isPlaying)Destroy(Generated);
            else DestroyImmediate(Generated);
        }
    }
}
