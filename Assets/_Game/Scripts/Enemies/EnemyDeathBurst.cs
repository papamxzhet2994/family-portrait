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

            int drops = CombatVisuals.Details(29);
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
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.35f, 4.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(.038f, .13f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.21f, .010f, .018f, .91f), new Color(.62f, .045f, .057f, .93f));
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = 30;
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
            shape.angle = 62f;
            shape.radius = .12f;
            var renderer = burst.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.15f;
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
            stainMesh = new Mesh
            {
                name = "Flat bloodstain",
                hideFlags = HideFlags.HideAndDontSave,
                vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f),
                    new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                colors = new[] { color, color, color, color },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            return stainMesh;
        }
    }
}
