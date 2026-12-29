using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    /// <summary>
    /// The original photo and bunting line meshes contain painted bulb discs.
    /// Keep the wiring, prints and clips untouched and give every authored bulb
    /// a small frosted glass envelope. Two shared pools supply real warm light
    /// instead of fourteen competing URP point lights.
    /// </summary>
    internal sealed class ChildhoodFairyLights : MonoBehaviour
    {
        internal const int BulbsPerSide = 7;
        private const float RestIntensity = 1.05f;
        private const float LeadIntensity = .65f;
        private const float LeadRange = 2.2f;
        private const float LeadEmission = 2.45f;
        private static readonly int Warmth = Shader.PropertyToID("_Warmth");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color[] Glass =
        {
            new(1f, .54f, .20f), new(1f, .64f, .29f)
        };
        private static Mesh sharedBulbs, sharedLeadBulbs;
        private static Material sharedGlass;
        private static Mesh sharedHalo, sharedLeadHalo;
        private static Mesh validatedLeadMesh;
        private static bool validatedLeadBulbs;
        private static Material sharedHaloMaterial;
        private readonly Light[] pools = new Light[2];
        private MeshRenderer bulbs, halo, originalLeadRenderer;
        private bool looseLeads;
        private MaterialPropertyBlock block;
        private float nextUpdate;

        internal static bool Supports(GameObject prefab) =>
            prefab && prefab.name is "Contact prints" or "Faded bunting" or "Loose leads";

        internal static void Install(Transform line, GameObject prefab)
        {
            if (!line || !Supports(prefab) || line.GetComponent<ChildhoodFairyLights>()) return;
            bool leads = prefab.name == "Loose leads";
            var renderer = line.GetComponent<MeshRenderer>();
            // A bare/disconnected cable is not a source. Verify the two actual
            // painted Amber glass discs, and never resurrect an authored hidden line.
            if (leads && (!line.gameObject.activeSelf || !renderer || !renderer.enabled ||
                renderer.forceRenderingOff || !HasLooseLeadBulbs(line)))
                return;
            var effect = line.gameObject.AddComponent<ChildhoodFairyLights>();
            effect.looseLeads = leads;
            effect.originalLeadRenderer = leads ? renderer : null;
            effect.Build();
        }

        // Match ChildhoodSetBuilder.Clothesline exactly. Even indices are the
        // small bulbs, odd indices are photos/flags: don't light the paper.
        private static Vector3 CordPoint(int side, float t) =>
            new(side * (.91f + 6.85f * t),
                3.84f - Mathf.Sin(Mathf.PI * t) * (side > 0 ? .81f : 1.04f),
                -.23f - .55f * Mathf.Sin(Mathf.PI * t));

        internal static Vector3 BulbCenter(int side, int index) =>
            CordPoint(side, (index * 2 + .48f) / 13f) + new Vector3(0, -.167f, -.035f);

        // Match actual Amber atlas vertices in ChildhoodInteriorMeshes.Cable:
        // two 14-sided painted glass discs centered just below gold sockets.
        internal static Vector3 LeadCenter(int side) => new(side * 3.48f, 2.16f, -.835f);

        private static bool HasLooseLeadBulbs(Transform line)
        {
            var filter = line.GetComponent<MeshFilter>();
            var mesh = filter ? filter.sharedMesh : null;
            if (!mesh || !mesh.isReadable) return false;
            if (validatedLeadMesh == mesh) return validatedLeadBulbs;
            validatedLeadMesh = mesh;
            validatedLeadBulbs = false;
            // Direct generated Mesh asset (readable); this one-time check
            // prevents same-named future wire-only variants from gaining light.
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            if (vertices.Length != uv.Length) return false;
            int[] count = new int[2];
            Bounds[] bounds = new Bounds[2];
            for (int i = 0; i < vertices.Length; i++)
            {
                if (uv[i].x <= .005f || uv[i].x >= .245f || uv[i].y <= .755f || uv[i].y >= .995f)
                    continue; // Amber tile only; not the wire or Gold socket.
                Vector3 p = vertices[i];
                int side = p.x < 0f ? 0 : 1;
                Vector3 center = new(side == 0 ? -3.48f : 3.48f, 2.16f, -.82f);
                Vector3 offset = p - center;
                if (Mathf.Abs(offset.x) > .126f || Mathf.Abs(offset.y) > .153f ||
                    Mathf.Abs(offset.z) > .003f) return false;
                if (count[side]++ == 0) bounds[side] = new Bounds(p, Vector3.zero);
                else bounds[side].Encapsulate(p);
            }
            validatedLeadBulbs = count[0] >= 14 && count[1] >= 14 &&
                bounds[0].size.x > .23f && bounds[1].size.x > .23f &&
                bounds[0].size.y > .27f && bounds[1].size.y > .27f;
            return validatedLeadBulbs;
        }

        private void Build()
        {
            if (looseLeads)
            {
                if (!sharedLeadBulbs) sharedLeadBulbs = BuildBulbs(true);
            }
            else if (!sharedBulbs) sharedBulbs = BuildBulbs(false);
            if (!sharedGlass)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) return;
                sharedGlass = new Material(shader) { name = "Warm frosted garland glass", hideFlags = HideFlags.DontSave };
                sharedGlass.SetColor("_BaseColor", new Color(.86f, .64f, .39f));
                sharedGlass.SetFloat("_Metallic", 0f);
                sharedGlass.SetFloat("_Smoothness", .36f);
                sharedGlass.EnableKeyword("_EMISSION");
                sharedGlass.SetColor(Emission, Glass[0] * 3.65f);
                sharedGlass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            var glass = new GameObject(looseLeads ? "Loose lead bulbs" : "Garland bulbs", typeof(MeshFilter), typeof(MeshRenderer));
            glass.transform.SetParent(transform, false);
            glass.GetComponent<MeshFilter>().sharedMesh = looseLeads ? sharedLeadBulbs : sharedBulbs;
            bulbs = glass.GetComponent<MeshRenderer>();
            bulbs.sharedMaterials = new[] { sharedGlass, sharedGlass };
            bulbs.shadowCastingMode = ShadowCastingMode.Off;
            bulbs.receiveShadows = false;
            bulbs.lightProbeUsage = LightProbeUsage.Off;
            bulbs.reflectionProbeUsage = ReflectionProbeUsage.Off;

            // Small additive halos make the practicals visibly luminous even
            // under the room's existing muted bloom profile.
            var haloShader = Resources.Load<Shader>("ChildhoodRooms/GarlandHalo");
            if (haloShader)
            {
                if (looseLeads)
                {
                    if (!sharedLeadHalo) sharedLeadHalo = BuildHalos(true);
                }
                else if (!sharedHalo) sharedHalo = BuildHalos(false);
                if (!sharedHaloMaterial)
                    sharedHaloMaterial = new Material(haloShader)
                    {
                        name = "Subtle warm garland air glow",
                        hideFlags = HideFlags.DontSave
                    };
                var shell = new GameObject(looseLeads ? "Loose lead soft halos" : "Garland soft halos", typeof(MeshFilter), typeof(MeshRenderer));
                shell.transform.SetParent(transform, false);
                shell.GetComponent<MeshFilter>().sharedMesh = looseLeads ? sharedLeadHalo : sharedHalo;
                halo = shell.GetComponent<MeshRenderer>();
                if (looseLeads) halo.sharedMaterials = new[] { sharedHaloMaterial, sharedHaloMaterial };
                else halo.sharedMaterial = sharedHaloMaterial;
                halo.shadowCastingMode = ShadowCastingMode.Off;
                halo.receiveShadows = false;
                halo.lightProbeUsage = LightProbeUsage.Off;
                halo.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            for (int i = 0; i < pools.Length; i++)
            {
                int side = i == 0 ? -1 : 1;
                var source = new GameObject((looseLeads ? "Loose lead warm spill " : "Garland warm spill ") + (i + 1), typeof(Light));
                source.transform.SetParent(transform, false);
                source.transform.localPosition = looseLeads
                    ? LeadCenter(side) + new Vector3(0, -.035f, -.070f)
                    : CordPoint(side, .50f) + new Vector3(0, -.18f, -.24f);
                var light = pools[i] = source.GetComponent<Light>();
                light.type = LightType.Point;
                light.color = Color.Lerp(Glass[i], Color.white, .23f);
                light.range = looseLeads ? LeadRange : 3.2f;
                light.intensity = looseLeads ? LeadIntensity : RestIntensity;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.Auto;
            }
            block = new MaterialPropertyBlock();
            Refresh();
        }

        private void OnEnable()
        {
            if (bulbs) Refresh();
        }

        private void Update()
        {
            // The very slow warmth change never extinguishes a bulb or flashes.
            if (!bulbs || Time.time < nextUpdate) return;
            Refresh();
        }

        private void Refresh()
        {
            nextUpdate = Time.time + .12f;
            if (looseLeads)
            {
                RefreshLooseLeads();
                return;
            }
            float motion = Mathf.Clamp01(Mathf.Min(AccessibilitySettings.EffectsIntensity,
                AccessibilitySettings.FlashIntensity));
            for (int i = 0; i < pools.Length; i++)
            {
                float warmth = 1f + .045f * motion * Mathf.Sin(Time.time * (.72f + i * .16f) + i * 2.1f);
                block.SetColor(Emission, Glass[i] * (3.65f * warmth));
                bulbs.SetPropertyBlock(block, i);
                // Override the general fixture boost applied at room creation;
                // these are local spill lights, not another key light.
                pools[i].intensity = RestIntensity * warmth;
            }
        }

        private void RefreshLooseLeads()
        {
            // Fixed, modest incandescence. A disabled bulb/pool or hidden source
            // has neither emission nor halo nor spill; never force-enable it.
            bool visible = originalLeadRenderer && originalLeadRenderer.enabled &&
                !originalLeadRenderer.forceRenderingOff && gameObject.activeInHierarchy;
            bulbs.enabled = visible;
            if (halo) halo.enabled = visible;
            for (int i = 0; i < pools.Length; i++)
            {
                var point = pools[i];
                bool on = visible && point && point.enabled && point.gameObject.activeInHierarchy;
                block.Clear();
                block.SetColor(Emission, on ? Glass[i] * LeadEmission : Color.black);
                bulbs.SetPropertyBlock(block, i);
                if (halo)
                {
                    block.Clear();
                    Color tint = Glass[i];
                    block.SetColor(Warmth, new Color(tint.r, tint.g, tint.b, on ? .64f : 0f));
                    halo.SetPropertyBlock(block, i);
                }
                if (point) point.intensity = on ? LeadIntensity : 0f;
            }
        }

        private static Mesh BuildHalos(bool leads)
        {
            var vertices = new List<Vector3>(leads ? 8 : 56);
            var uvs = new List<Vector2>(vertices.Capacity);
            var triangles = new[] { new List<int>(), new List<int>() };
            Vector2[] corners = { new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f) };
            for (int side = -1; side <= 1; side += 2)
            for (int bulb = 0; bulb < (leads ? 1 : BulbsPerSide); bulb++)
            {
                int first = vertices.Count;
                foreach (var corner in corners)
                {
                    vertices.Add(leads ? LeadCenter(side) : BulbCenter(side, bulb));
                    uvs.Add(corner);
                }
                triangles[leads && side > 0 ? 1 : 0].AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            var mesh = new Mesh
            {
                name = leads ? "Two depth-tested lead halos" : "Fourteen depth-tested optical halos",
                hideFlags = HideFlags.DontSave, subMeshCount = leads ? 2 : 1
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            for (int i = 0; i < mesh.subMeshCount; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(.55f);
            mesh.bounds = bounds;
            return mesh;
        }

        // Two submeshes, one shared material, fourteen little 3D envelopes.
        // Authored discs remain exactly behind the frosted glass.
        private static Mesh BuildBulbs(bool leads)
        {
            const int segments = 14, rings = 8;
            var vertices = new List<Vector3>(1500);
            var normals = new List<Vector3>(1500);
            var indices = new[] { new List<int>(2600), new List<int>(2600) };
            var radius = leads ? new Vector3(.124f, .151f, .067f) : new Vector3(.079f, .102f, .052f);
            for (int group = 0; group < 2; group++)
            for (int bulb = 0; bulb < (leads ? 1 : BulbsPerSide); bulb++)
            {
                Vector3 center = leads ? LeadCenter(group == 0 ? -1 : 1) : BulbCenter(group == 0 ? -1 : 1, bulb);
                int top = vertices.Count;
                vertices.Add(center + Vector3.up * radius.y);
                normals.Add(Vector3.up);
                for (int ring = 1; ring < rings; ring++)
                {
                    float phi = Mathf.PI * ring / rings;
                    for (int segment = 0; segment < segments; segment++)
                    {
                        float theta = 2f * Mathf.PI * segment / segments;
                        Vector3 unit = new(Mathf.Sin(phi) * Mathf.Cos(theta),
                            Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                        vertices.Add(center + Vector3.Scale(unit, radius));
                        normals.Add(new Vector3(unit.x / radius.x, unit.y / radius.y, unit.z / radius.z).normalized);
                    }
                }
                int bottom = vertices.Count;
                vertices.Add(center - Vector3.up * radius.y);
                normals.Add(Vector3.down);
                int Ring(int row, int segment) => top + 1 + row * segments + segment % segments;
                var triangles = indices[group];
                for (int s = 0; s < segments; s++)
                {
                    triangles.Add(top); triangles.Add(Ring(0, s + 1)); triangles.Add(Ring(0, s));
                    for (int row = 0; row < rings - 2; row++)
                    {
                        int a = Ring(row, s), b = Ring(row, s + 1),
                            c = Ring(row + 1, s), d = Ring(row + 1, s + 1);
                        triangles.Add(a); triangles.Add(b); triangles.Add(c);
                        triangles.Add(b); triangles.Add(d); triangles.Add(c);
                    }
                    triangles.Add(Ring(rings - 2, s)); triangles.Add(Ring(rings - 2, s + 1)); triangles.Add(bottom);
                }
            }
            var mesh = new Mesh { name = leads ? "Two warm lead bulbs" : "Fourteen warm garland bulbs", hideFlags = HideFlags.DontSave, subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            for (int i = 0; i < 2; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
