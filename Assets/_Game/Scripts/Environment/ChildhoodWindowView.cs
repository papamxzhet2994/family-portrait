using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // A view through the existing sash, not an additional wall or a screen.
    // The shader traces the view into layered virtual scenery and reflects light
    // on the glass. It is clipped to the authored pane; no remote room cameras.
    internal static class ChildhoodWindowView
    {
        internal const string PaneName = "Window courtyard glass";
        internal const string LightName = "Window cold spill";
        internal const float Width = 4.46f, Height = 2.25f, CenterY = 1.98f;
        internal const float FaceZ = -.196f;
        private static Mesh pane;
        private static Material glass;
        internal static bool Supports(GameObject prefab) =>
            prefab && prefab.name is "Port velvet" or "Teal velvet";

        internal static void Install(Transform window, GameObject prefab, string room, int side, Texture2D backdrop)
        {
            if (!window || !Supports(prefab) || !backdrop || window.Find(PaneName)) return;
            var shader = Resources.Load<Shader>("ChildhoodRooms/CourtyardGlass");
            if (!shader) return;
            if (!glass)
                glass = new Material(shader) { name = "Blue-hour courtyard / optical glass", hideFlags = HideFlags.DontSave };
            if (!pane)
            {
                float w = Width * .5f, h = Height * .5f;
                pane = new Mesh { name = "Window glass / fitted sash", hideFlags = HideFlags.DontSave };
                pane.vertices = new[] { new Vector3(-w,CenterY-h,FaceZ), new Vector3(w,CenterY-h,FaceZ),
                    new Vector3(w,CenterY+h,FaceZ), new Vector3(-w,CenterY+h,FaceZ) };
                pane.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                pane.triangles = new[] { 0,2,1,0,3,2 };
                pane.RecalculateNormals();
                pane.RecalculateBounds();
            }
            // The authored mullions extend to z=-.2035; this lies behind their
            // face, in front of the old painted glass and branch geometry.
            var node = new GameObject(PaneName, typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(window, false);
            node.GetComponent<MeshFilter>().sharedMesh = pane;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = glass;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            int hash = 17;
            unchecked { foreach (char c in room ?? "") hash = hash * 31 + c; }
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Variation", ((hash & 1023) / 1024f) * 2f + (side < 0 ? 0f : 2.53f));
            block.SetFloat("_Side", side);
            block.SetTexture("_Backdrop", backdrop);
            renderer.SetPropertyBlock(block);

            var spill = new GameObject(LightName, typeof(Light));
            spill.transform.SetParent(window, false);
            spill.transform.localPosition = new Vector3(0, CenterY - .24f, -.55f);
            var light = spill.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(.48f, .72f, 1f);
            light.range = 4.1f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
        }
    }
}
