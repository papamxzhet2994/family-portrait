using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    internal static class EnemyDeathBurst
    {
        private static Material material;
        private static Mesh stainMesh;

        internal static void Spawn(Transform defeated, Vector3 center, Vector3 impulse)
        {
            if (material == null)
                material = Resources.Load<Material>("Enemy Blood");
            if (material == null)
                return;

            int drops = CombatVisuals.Details(14);
            if (drops == 0)
                return;
            GameObject burst = new("Enemy death burst");
            burst.transform.SetParent(defeated.parent, true);
            burst.transform.position = center;
            Vector3 direction = Vector3.ProjectOnPlane(impulse, Vector3.up);
            direction = direction.sqrMagnitude > .025f ? direction.normalized : defeated.forward;
            burst.transform.rotation = Quaternion.LookRotation(Vector3.up + direction * .84f);

            ParticleSystem particles = burst.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.duration = .25f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .59f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.14f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.028f, .104f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.21f, .010f, .018f, .91f), new Color(.62f, .045f, .057f, .93f));
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = 14;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .57f),
                    new GradientAlphaKey(0, 1) }
            };
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)drops) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 48f;
            shape.radius = .12f;
            var renderer = burst.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = .86f;
            renderer.velocityScale = .051f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();

            if (CombatVisuals.Density < .4f)
                return;
            GameObject stain = new("Bloodstain", typeof(MeshFilter), typeof(MeshRenderer));
            stain.transform.SetParent(defeated.parent, true);
            stain.transform.SetPositionAndRotation(defeated.position + direction * .27f + Vector3.up * .068f,
                Quaternion.LookRotation(direction));
            stain.transform.localScale = new Vector3(.94f, 1f, 1.45f);
            stain.GetComponent<MeshFilter>().sharedMesh = GetStain();
            var surface = stain.GetComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        private static Mesh GetStain()
        {
            if (stainMesh != null)
                return stainMesh;

            var color = new Color(.128f, .009f, .017f, .86f);
            // The old quad left a straight translucent edge across the floor.
            // A reused, irregular fan dissolves into the texture without a decal projector.
            Vector2[] rim = { new(-.46f, .04f), new(-.30f, .33f), new(-.10f, .29f), new(.015f, .49f),
                new(.18f, .43f), new(.29f, .19f), new(.48f, .12f), new(.41f, -.07f),
                new(.21f, -.14f), new(.17f, -.27f), new(-.05f, -.395f), new(-.13f, -.23f),
                new(-.32f, -.18f), new(-.27f, -.05f) };
            int count = rim.Length;
            Vector3[] vertices = new Vector3[1 + count * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            Color[] colors = new Color[vertices.Length];
            int[] triangles = new int[count * 9];
            colors[0] = color;
            uv[0] = Vector2.one * .5f;
            for (int i = 0; i < count; i++)
            {
                int inner = 1 + i, outer = inner + count, next = 1 + (i + 1) % count;
                var point = new Vector3(rim[i].x, 0f, rim[i].y);
                vertices[inner] = .86f * point;
                vertices[outer] = point;
                uv[inner] = Vector2.one * .5f + .86f * rim[i];
                uv[outer] = Vector2.one * .5f + rim[i];
                colors[inner] = color;
                colors[outer] = new Color(color.r, color.g, color.b, 0f);
                int t = i * 9;
                triangles[t] = 0; triangles[t + 1] = inner; triangles[t + 2] = next;
                triangles[t + 3] = inner; triangles[t + 4] = outer; triangles[t + 5] = next;
                triangles[t + 6] = next; triangles[t + 7] = outer; triangles[t + 8] = next + count;
            }
            stainMesh = new Mesh
            {
                name = "Soft torn bloodstain",
                hideFlags = HideFlags.HideAndDontSave,
                vertices = vertices,
                uv = uv,
                colors = colors,
                triangles = triangles
            };
            return stainMesh;
        }
    }
}
