using UnityEngine;

namespace FamilyPortrait.Environment
{
    // Own only the generated mesh; shared palette is a persistent project asset.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class RoomObjectHistoryMesh : MonoBehaviour
    {
        private Mesh generated;
        internal void Own(Mesh mesh) => generated=mesh;
        private void OnDestroy()
        {
            if (!generated) return;
            if (Application.isPlaying) Destroy(generated); else DestroyImmediate(generated);
            generated=null;
        }
    }
}
