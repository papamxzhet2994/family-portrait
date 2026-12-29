using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One ordinary wall fitting. Reuse its authored point light; no new light
    // budgets, colliders, or global exposure. The glass tracks the real source.
    internal sealed class ChildhoodWallSconce : MonoBehaviour
    {
        internal const string VisualName = "Childhood wall sconce practical";
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Warmth = Shader.PropertyToID("_Warmth");
        private static Mesh metalMesh, glassMesh, haloMesh;
        private static Material brass, opal, haloMaterial;
        private Light source;
        private MeshRenderer shade, halo;
        private MaterialPropertyBlock block;
        private bool wasOn;
        private Color oldHue;
        private float oldIntensity = -1;

        internal static bool Install(Transform fixture, Transform anchor, Light existing,
            Transform room, string template, Vector2 dimensions)
        {
            if (!fixture || !anchor || !existing || !room ||
                fixture.Find(VisualName) || existing.type != LightType.Point || !PrepareResources())
                return false;
            var old = fixture.GetComponentsInChildren<MeshRenderer>(true);
            var practical = new GameObject(VisualName);
            practical.layer = fixture.gameObject.layer;
            practical.transform.SetParent(fixture, false);
            practical.transform.rotation = anchor.rotation;
            practical.transform.position = anchor.position;

            // Keep the bracket on the visible wall panel, below the heavy
            // ceiling trim/shelves, not between the camera and a doorway.
            Vector3 p = room.InverseTransformPoint(anchor.position);
            if (template == "wardrobes")
            {
                p.x += 1.65f * dimensions.x / 16f;
                p.y = Mathf.Min(p.y, 1.02f);
            }
            else
            {
                // Keep off the hanging cables, split photos and rehearsal booth.
                float offset = template switch
                {
                    "hall-shoes" => -2.58f,
                    "lost-corner" or "curse-faded-mirror" => 1.30f,
                    "photo-event" => 1.60f,
                    "challenge-rehearsal" => 1.80f,
                    _ => 0f
                };
                p.x += offset * dimensions.x / 16f;
                p.y = Mathf.Min(p.y, template.EndsWith("-arena", System.StringComparison.Ordinal) ? 1.78f :
                    template == "hall-shoes" ? 1.48f : 1.34f);
            }
            practical.transform.position = room.TransformPoint(p);

            // Preserve ordinary proportions despite a resized room shell.
            Vector3 worldScale = practical.transform.lossyScale;
            practical.transform.localScale = new Vector3(
                worldScale.x > .001f ? 1f / worldScale.x : 1f,
                worldScale.y > .001f ? 1f / worldScale.y : 1f,
                worldScale.z > .001f ? 1f / worldScale.z : 1f);

            var component = practical.AddComponent<ChildhoodWallSconce>();
            component.source = existing;
            component.block = new MaterialPropertyBlock();
            RendererFor(practical.transform, "Aged brass mounting plate and curved arm", metalMesh, brass, true);
            component.shade = RendererFor(practical.transform, "Opal glass illuminated shade", glassMesh, opal, false);
            component.halo = RendererFor(practical.transform, "Soft sconce halo", haloMesh, haloMaterial, false);
            // The authored light keeps its name, state, range, tone and power.
            // Only its origin follows the visible glass.
            existing.transform.position = practical.transform.TransformPoint(new Vector3(0, .25f, -.34f));
            foreach (var renderer in old) renderer.enabled = false;
            component.Refresh(true);
            return true;
        }

        private void OnEnable() { if (shade) Refresh(true); }
        private void LateUpdate() { if (shade) Refresh(false); }

        private void Refresh(bool force)
        {
            bool on = source && source.isActiveAndEnabled && source.intensity > .001f;
            Color hue = source ? source.color : Color.white;
            float intensity = source ? source.intensity : 0f;
            if (!force && on == wasOn && hue == oldHue && Mathf.Abs(intensity - oldIntensity) < .001f)
                return;
            wasOn = on;
            oldHue = hue;
            oldIntensity = intensity;
            Color glow = Color.Lerp(hue, new Color(1f, .85f, .60f), .38f);
            float strength = on ? Mathf.Lerp(.75f, 1.55f, Mathf.Clamp01(intensity / 6f)) : 0f;
            block.Clear();
            block.SetColor(Emission, glow * strength);
            shade.SetPropertyBlock(block);
            block.Clear();
            block.SetColor(Warmth, new Color(glow.r, glow.g, glow.b, .64f));
            halo.SetPropertyBlock(block);
            halo.enabled = on;
        }

        private static MeshRenderer RendererFor(Transform parent, string label, Mesh mesh, Material material, bool shadows)
        {
            var node = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            node.layer = parent.gameObject.layer;
            node.transform.SetParent(parent, false);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = shadows;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        private static bool PrepareResources()
        {
            if (metalMesh && glassMesh && haloMesh && brass && opal && haloMaterial) return true;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var haloShader = Resources.Load<Shader>("ChildhoodRooms/GarlandHalo");
            if (!lit || !haloShader) return false;
            brass = new Material(lit) { name = "Sconce dark patinated brass", hideFlags = HideFlags.DontSave };
            brass.SetColor("_BaseColor", new Color(.26f, .17f, .075f));
            brass.SetFloat("_Metallic", .60f);
            brass.SetFloat("_Smoothness", .34f);
            opal = new Material(lit) { name = "Sconce warm opal glass", hideFlags = HideFlags.DontSave };
            opal.SetColor("_BaseColor", new Color(.71f, .59f, .42f));
            opal.SetFloat("_Smoothness", .28f);
            opal.SetFloat("_Metallic", 0f);
            opal.EnableKeyword("_EMISSION");
            opal.SetColor(Emission, Color.black);
            opal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            haloMaterial = new Material(haloShader) { name = "Sconce restrained warm air glow", hideFlags = HideFlags.DontSave };

            var metal = new Builder();
            metal.OvalPlate(new Vector3(0, .265f, 0), new[] {
                new Vector3(-.004f,.003f,.003f), new Vector3(-.004f,.091f,.147f),
                new Vector3(-.016f,.103f,.162f), new Vector3(-.043f,.103f,.162f),
                new Vector3(-.052f,.085f,.143f), new Vector3(-.054f,.003f,.003f) });
            metal.Tube(new[] { new Vector3(0,.275f,-.044f), new Vector3(0,.345f,-.10f),
                new Vector3(0,.398f,-.18f), new Vector3(0,.42f,-.245f), new Vector3(0,.413f,-.278f),
                new Vector3(0,.38f,-.293f), new Vector3(0,.35f,-.294f) }, .024f);
            metal.Lathe(-.294f, new[] { new Vector2(.345f,.055f), new Vector2(.35f,.078f),
                new Vector2(.377f,.071f), new Vector2(.398f,.045f) });
            metal.Lathe(-.294f, new[] { new Vector2(.132f,.164f), new Vector2(.138f,.177f),
                new Vector2(.151f,.177f), new Vector2(.155f,.166f) });
            metal.Lathe(-.294f, new[] { new Vector2(.326f,.070f), new Vector2(.332f,.079f),
                new Vector2(.345f,.079f), new Vector2(.350f,.071f) });
            foreach (float y in new[] {.15f,.38f})
                metal.OvalPlate(new Vector3(0,y,-.047f), new[] {
                    new Vector3(0,.002f,.002f),new Vector3(-.002f,.015f,.015f),
                    new Vector3(-.016f,.011f,.011f),new Vector3(-.021f,.002f,.002f) });
            metalMesh = metal.Mesh("Sconce brass plate, arm and rims");

            var glass = new Builder();
            glass.Lathe(-.294f, new[] { new Vector2(.144f,.006f), new Vector2(.144f,.168f),
                new Vector2(.171f,.163f), new Vector2(.217f,.142f),new Vector2(.265f,.113f),
                new Vector2(.311f,.082f), new Vector2(.338f,.074f), new Vector2(.338f,.006f) });
            glassMesh = glass.Mesh("Sconce curved frosted opal glass");
            // Garland shader's .245m depth-tested glow hugs the .176m shade.
            haloMesh = new Mesh { name = "Small sconce optical halo", hideFlags = HideFlags.DontSave };
            Vector3 c = new(0,.24f,-.30f);
            haloMesh.vertices = new[] { c,c,c,c };
            haloMesh.uv = new[] { new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1) };
            haloMesh.triangles = new[] { 0,1,2,0,2,3 };
            haloMesh.bounds = new Bounds(c, Vector3.one * .55f);
            return true;
        }

        private sealed class Builder
        {
            private const int Segments = 32;
            private readonly List<Vector3> vertices = new();
            private readonly List<int> triangles = new();

            private void Ring(Vector3 center, Vector3 u, Vector3 v, float ru, float rv)
            {
                for (int i = 0; i < Segments; i++)
                {
                    float angle = 2f * Mathf.PI * i / Segments;
                    vertices.Add(center + u * (ru * Mathf.Cos(angle)) + v * (rv * Mathf.Sin(angle)));
                }
            }

            private void Join(int first, int rings)
            {
                for (int r = 0; r < rings - 1; r++)
                    for (int i = 0; i < Segments; i++)
                    {
                        int a = first + r * Segments + i, b = first + r * Segments + (i + 1) % Segments;
                        triangles.Add(a); triangles.Add(b); triangles.Add(a + Segments);
                        triangles.Add(b); triangles.Add(b + Segments); triangles.Add(a + Segments);
                    }
            }

            internal void Lathe(float z, Vector2[] profile)
            {
                int first = vertices.Count;
                foreach (var p in profile)
                    Ring(new Vector3(0,p.x,z),Vector3.right,-Vector3.forward,p.y,p.y);
                Join(first, profile.Length);
            }

            internal void OvalPlate(Vector3 center, Vector3[] profile)
            {
                int first = vertices.Count;
                foreach (var p in profile)
                    Ring(center + new Vector3(0,0,p.x),Vector3.right,-Vector3.up,p.y,p.z);
                Join(first, profile.Length);
            }

            internal void Tube(Vector3[] path, float radius)
            {
                int first = vertices.Count;
                for (int i = 0; i < path.Length; i++)
                {
                    Vector3 tangent = (path[Mathf.Min(i+1,path.Length-1)] - path[Mathf.Max(i-1,0)]).normalized;
                    Ring(path[i],Vector3.right,Vector3.Cross(tangent,Vector3.right).normalized,radius,radius);
                }
                Join(first,path.Length);
            }

            internal Mesh Mesh(string name)
            {
                var result = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                result.SetVertices(vertices);
                result.SetTriangles(triangles,0);
                result.RecalculateNormals();
                result.RecalculateBounds();
                return result;
            }
        }
    }
}
