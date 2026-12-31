using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // Geometry-only light, sharing the exit projector's premultiplied air shader.
    // It neither registers a Light nor changes the photograph's material.
    internal sealed class FamilySlideProjectorLight : MonoBehaviour
    {
        private Mesh mesh;
        private const string EffectName = "Family slide projection";
        private static readonly int Basis = Shader.PropertyToID("_ObjectToBeam");
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");

        internal static void Install(Transform environment)
        {
            if (!environment || environment.Find(EffectName)) return;
            Transform cart = null, screen = null;
            foreach (Transform item in environment.GetComponentsInChildren<Transform>(true))
            {
                if (!Selected(item, environment)) continue;
                Transform holder = item.Find(ChildhoodIFurnitureArt.VisualName);
                if (!holder) continue; // Ignore the imported inner mesh with the same name.
                if (item.name == "SlideProjectorCart") cart = holder;
                if (item.name == "FamilySlideScreen") screen = holder;
            }
            if (!cart || !screen) return;
            var material = Resources.Load<Material>("MemoryExit/MemoryExitBeam");
            if (!material) return;

            // SourceAssets/ChildhoodIFurniture/...: lens lip x=-.12, y=-.278, z=.848;
            // canvas is centered x=0, y~.03, z~1.27. Both fitted models expose
            // their original Z-up coordinate basis through the visual holder.
            Vector3 from = cart.TransformPoint(new Vector3(-.12f, -.282f, .848f));
            Vector3 to = screen.TransformPoint(new Vector3(0f, .034f, 1.275f));
            Vector3 ray = to - from;
            if (ray.sqrMagnitude < .04f || ray.sqrMagnitude > 16f) return;
            Vector3 across = screen.TransformVector(new Vector3(.66f, 0f, 0f));
            Vector3 up = screen.TransformVector(new Vector3(0f, 0f, .43f));
            var node = new GameObject(EffectName);
            node.transform.SetParent(environment, false);
            var view = node.AddComponent<FamilySlideProjectorLight>();
            view.Build(from, ray, across, up, material);
        }

        // Second floor passes its measured physical lens pose and existing blank
        // wall patch. Smaller aperture for the compact angled projector; the first
        // floor's original defaults and installation path remain unchanged.
        internal static bool InstallFadedProjection(Transform environment, string effectName,
            Vector3 from, Vector3 ray, Vector3 across, Vector3 up)
        {
            if (!environment || environment.Find(effectName)) return false;
            var material = Resources.Load<Material>("MemoryExit/MemoryExitBeam");
            if (!material || ray.sqrMagnitude < .04f || ray.sqrMagnitude > 16f ||
                across.sqrMagnitude < .04f || up.sqrMagnitude < .04f) return false;
            var node = new GameObject(effectName);
            node.transform.SetParent(environment, false);
            var view = node.AddComponent<FamilySlideProjectorLight>();
            view.Build(from, ray, across, up, material, .03f, .070f, .105f);
            return true;
        }
        private static bool Selected(Transform item, Transform root)
        {
            for (; item && item != root; item = item.parent)
                if (!item.gameObject.activeSelf) return false;
            return item == root;
        }

        private void Build(Vector3 from, Vector3 ray, Vector3 across, Vector3 up, Material material,
            float near = .06f, float halo = .102f, float glow = .16f)
        {
            Vector3[] points = new Vector3[16];
            Vector2[] uv = new Vector2[16];
            // Soft expanding frustum, only outer faces. An additional compact
            // lens halo uses the same shader's dedicated UV band.
            Vector3[] corners = { -across-up, across-up, across+up, -across+up };
            for (int i = 0; i < 4; ++i)
            {
                points[i] = from + ray * .003f + corners[i] * near;
                points[4+i] = from + ray + corners[i];
                uv[i] = uv[4+i] = new Vector2(.5f,.5f);
            }

            Vector3 forward = ray.normalized;
            Vector3 horizontal = Vector3.Cross(Vector3.up, forward).normalized * halo;
            Vector3 vertical = Vector3.Cross(forward, horizontal.normalized) * halo;
            Vector3 cameraSide = (-Vector3.ProjectOnPlane(forward,Vector3.up).normalized * .62f +
                Vector3.up * .78f).normalized;
            Vector3 glowRight = Vector3.Cross(Vector3.up,cameraSide).normalized * glow;
            Vector3 glowUp = Vector3.Cross(cameraSide,glowRight.normalized) * glow;
            for (int i = 0; i < 4; ++i)
            {
                float x = i == 0 || i == 3 ? -1f : 1f;
                float y = i < 2 ? -1f : 1f;
                points[8+i] = from + forward * .015f + horizontal * x + vertical * y;
                uv[8+i] = new Vector2(2.5f + .5f*x, .5f + .5f*y);
                // Upper camera-facing bloom remains at the glass itself. Depth
                // testing leaves the cart body visible rather than painting over it.
                points[12+i] = from + Vector3.up * .012f + glowRight*x + glowUp*y;
                uv[12+i] = new Vector2(2.5f + .5f*x, .5f + .5f*y);
            }

            var triangles = new System.Collections.Generic.List<int>(48);
            void Quad(int a, int b, int c, int d, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(points[b]-points[a],points[c]-points[a]), outward) < 0f)
                    (b,d) = (d,b);
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(a);triangles.Add(c);triangles.Add(d);
            }
            Quad(0,1,2,3,-ray);
            Quad(4,5,6,7,ray);
            for (int i = 0; i < 4; ++i)
            {
                int next = (i+1)%4;
                Quad(i,next,next+4,i+4,corners[i]+corners[next]);
            }
            Quad(8,9,10,11,forward);
            Quad(12,13,14,15,cameraSide);

            for (int i = 0; i < points.Length; ++i)
                points[i] = transform.InverseTransformPoint(points[i]);
            mesh = new Mesh { name = "Slide projector air and lens" };
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateBounds();
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Matrix4x4 basis = new Matrix4x4(across,up,ray,new Vector4(from.x,from.y,from.z,1f));
            var block = new MaterialPropertyBlock();
            block.SetMatrix(Basis,basis.inverse * transform.localToWorldMatrix);
            block.SetFloat(Intensity,.73f);
            renderer.SetPropertyBlock(block);
        }

        private void OnDestroy()
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
