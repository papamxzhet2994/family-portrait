using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    // One imported mesh per pooled burst, tinted without making material instances.
    internal sealed class CombatMeshPack
    {
        private enum Shape { None, Claw, Pressure, Ring, Fragments, Fork, Sparks, Total }
        private const string Root = "FPCombatMeshPack/";
        private static readonly int InkId = Shader.PropertyToID("_Ink");
        private readonly Mesh[] meshes = new Mesh[(int)Shape.Total];
        private readonly (MeshFilter filter, MeshRenderer renderer)[] pool;
        private readonly MaterialPropertyBlock block = new();

        internal CombatMeshPack(Transform root, int slots)
        {
            Material material = Resources.Load<Material>(Root + "CombatMeshFX");
            if (material == null)
                return;
            meshes[(int)Shape.Claw] = Load("ClawArc");
            meshes[(int)Shape.Pressure] = Load("PressureCrescent");
            meshes[(int)Shape.Ring] = Load("ShockRing");
            meshes[(int)Shape.Fragments] = Load("ImpactShards");
            meshes[(int)Shape.Fork] = Load("LightningFork");
            meshes[(int)Shape.Sparks] = Load("SparkFan");
            pool = new (MeshFilter, MeshRenderer)[slots];
            for (int i = 0; i < slots; i++)
            {
                string name = "Imported attack mesh " + (i + 1);
                var existing = root.Find(name);
                var slot = existing ? existing.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                if (!existing)
                {
                    slot.layer = root.gameObject.layer;
                    slot.transform.SetParent(root, false);
                }
                var renderer = slot.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.enabled = false;
                pool[i] = (slot.GetComponent<MeshFilter>(), renderer);
            }
        }

        private static Mesh Load(string name)
        {
            GameObject model = Resources.Load<GameObject>(Root + name);
            return model != null ? model.GetComponentInChildren<MeshFilter>(true)?.sharedMesh : null;
        }

        internal void Hide(int slot)
        {
            if (pool != null)
                pool[slot].renderer.enabled = false;
        }

        internal bool Render(int slot, EnemyAttackFx kind, Vector3 world, Quaternion aim,
            float size, float time, float alpha, float variation, bool reduced)
        {
            if (pool == null)
                return false;
            Shape shape = kind switch
            {
                EnemyAttackFx.WhisperRush or EnemyAttackFx.CrawlerClaw or EnemyAttackFx.TantrumRush
                    or EnemyAttackFx.BossBite or EnemyAttackFx.CuddlesHug => Shape.Claw,
                EnemyAttackFx.BossShout or EnemyAttackFx.BossLaugh or EnemyAttackFx.SignalBroadcast => Shape.Pressure,
                EnemyAttackFx.CuddlesStomp or EnemyAttackFx.BossSlam => Shape.Ring,
                EnemyAttackFx.CuddlesLanding or EnemyAttackFx.ToyLanding or EnemyAttackFx.TantrumFrenzy
                    or EnemyAttackFx.BossPhase => Shape.Fragments,
                EnemyAttackFx.SignalStatic or EnemyAttackFx.SignalSwitch => Shape.Fork,
                EnemyAttackFx.WatcherShot or EnemyAttackFx.MockeryVolley or EnemyAttackFx.BossSpit => Shape.Sparks,
                _ => Shape.None
            };
            Mesh mesh = meshes[(int)shape];
            if (mesh == null)
            {
                Hide(slot);
                return false;
            }

            Color color = kind switch
            {
                EnemyAttackFx.SignalBroadcast or EnemyAttackFx.SignalStatic or EnemyAttackFx.SignalSwitch
                    => new Color(.44f, .79f, 1.05f),
                EnemyAttackFx.WatcherShot => new Color(.46f, .91f, .66f),
                EnemyAttackFx.MockeryVolley or EnemyAttackFx.BossLaugh => new Color(.96f, .45f, .91f),
                EnemyAttackFx.ToyLanding or EnemyAttackFx.CuddlesLanding or EnemyAttackFx.CuddlesStomp
                    or EnemyAttackFx.BossSlam or EnemyAttackFx.TantrumFrenzy => new Color(.63f, .59f, .52f),
                EnemyAttackFx.CuddlesHug => new Color(.90f, .74f, .52f),
                _ => new Color(1.05f, .68f, .37f)
            };
            float expand = 1f - (1f - time) * (1f - time);
            Vector3 bounds = mesh.bounds.size;
            // Keep apparent sizes consistent, independent of FBX units or importer scale.
            float units = 1f / Mathf.Max(.001f, Mathf.Max(bounds.x, Mathf.Max(bounds.y, bounds.z)));
            var (filter, renderer) = pool[slot];
            Vector3 p = world, scale = Vector3.one * size;
            Quaternion pose = aim;
            switch (shape)
            {
                case Shape.Claw:
                    p += aim * new Vector3(0f, .18f * size, size * (.19f + .37f * expand));
                    pose *= Quaternion.Euler(-14f, 0f, Mathf.Lerp(-31f, 25f, expand) + Mathf.Sin(variation) * 11f);
                    scale *= Mathf.Lerp(1.34f, 2.00f, expand);
                    break;
                case Shape.Pressure:
                    p += aim * Vector3.forward * (size * (.08f + .58f * expand));
                    pose *= Quaternion.Euler(-7f, 0f, Mathf.Lerp(-13f, 15f, time));
                    scale *= Mathf.Lerp(1.25f, 2.08f, expand);
                    break;
                case Shape.Ring:
                    float sweep = Mathf.Lerp(.59f, 2.49f, expand);
                    scale = new Vector3(size * sweep, size * (reduced ? .58f : 1.34f) * (1f - time * .48f), size * sweep);
                    pose *= Quaternion.Euler(0f, variation * 83f, 0f);
                    break;
                case Shape.Fragments:
                    p += Vector3.up * (size * (.13f + Mathf.Sin(Mathf.PI * time) * .44f));
                    pose *= Quaternion.Euler(time * 48f, variation * 83f + time * 120f, time * 48f);
                    scale *= Mathf.Lerp(1.03f, 1.94f, expand);
                    break;
                case Shape.Fork:
                    scale = new Vector3(size * .84f, size * (reduced ? .61f : 1.39f), size * .84f);
                    pose *= Quaternion.Euler(0f, variation * 63f, 0f);
                    break;
                case Shape.Sparks:
                    p += aim * new Vector3(0f, .05f, size * (.18f + .43f * expand));
                    pose *= Quaternion.Euler(40f, 0f, Mathf.Sin(variation) * 21f);
                    scale *= Mathf.Lerp(1.21f, 1.93f, expand);
                    break;
            }

            scale *= units;
            Vector3 pivot = shape == Shape.Ring || shape == Shape.Fork
                ? new Vector3(mesh.bounds.center.x, mesh.bounds.min.y, mesh.bounds.center.z)
                : Vector3.zero;
            filter.transform.SetPositionAndRotation(p - pose * Vector3.Scale(pivot, scale), pose);
            filter.transform.localScale = scale;
            if (filter.sharedMesh != mesh)
                filter.sharedMesh = mesh;
            color.a = alpha * (shape == Shape.Fork ? .84f : shape == Shape.Ring ? .76f : .96f);
            block.SetColor(InkId, CombatVisuals.Hazard(color));
            renderer.SetPropertyBlock(block);
            renderer.enabled = true;
            return true;
        }
    }
}
