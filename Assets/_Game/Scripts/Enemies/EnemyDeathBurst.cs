using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    // One room-owned mesh per defeated enemy. No Rigidbody, collision, gameplay random
    // calls or dedicated update once the short burst has settled.
    internal sealed class EnemyDeathBurst : MonoBehaviour
    {
        internal enum Residue { Blood, Insect, Wet, Cloth, Metal, Dust, Glass }
        private struct Fragment
        {
            internal Vector3 end, direction;
            internal float radius, duration, lift, spin, seed;
            internal bool droplet;
        }

        internal static Residue ResidueFor(Stage02Enemy.Archetype kind) => kind switch
        {
            Stage02Enemy.Archetype.Mite or Stage02Enemy.Archetype.Fly or Stage02Enemy.Archetype.Tick or Stage02Enemy.Archetype.ButtonEye => Residue.Insect,
            Stage02Enemy.Archetype.Spitter or Stage02Enemy.Archetype.Hollow or Stage02Enemy.Archetype.Reflection => Residue.Wet,
            Stage02Enemy.Archetype.Puppet or Stage02Enemy.Archetype.SeamDoll or Stage02Enemy.Archetype.SeamScrap or Stage02Enemy.Archetype.BrokenDoll => Residue.Cloth,
            Stage02Enemy.Archetype.Toy or Stage02Enemy.Archetype.WindUp or Stage02Enemy.Archetype.TinSkate or Stage02Enemy.Archetype.JackSpring or Stage02Enemy.Archetype.PullCord => Residue.Metal,
            Stage02Enemy.Archetype.Dustling => Residue.Dust,
            Stage02Enemy.Archetype.Viewfinder or Stage02Enemy.Archetype.Watcher => Residue.Glass,
            _ => Residue.Blood
        };

        private static Material material;
        private Mesh mesh;
        private List<Vector3> vertices = new(1600);
        private List<Color> colors = new(1600);
        private List<int> indices = new(4600);
        private Fragment[] fragments;
        private Residue kind;
        private Color dark, wet, piece;
        private float size, age, seed, height, density;
        private Vector3 direction;
        private readonly float[] poolRadius = new float[20];
        private bool settled;
        private const float SettleTime = .78f;

        internal static void Spawn(Transform defeated, Stage02Enemy.Archetype archetype, EnemyBody body,
            Vector3 impulse, bool alreadyBurst)
        {
            if (body == null || defeated.parent == null || CombatVisuals.Density <= .01f)
                return;
            if (material == null) material = Resources.Load<Material>("Enemy Blood");
            if (material == null) return;

            var type = ResidueFor(archetype);
            // Keep the existing room-revisit contract and name for blood.
            var host = new GameObject(type == Residue.Blood ? "Bloodstain" : "Enemy remains · " + type,
                typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(defeated.parent, true);
            host.transform.SetPositionAndRotation(body.DeathFloor + Vector3.up * .068f, Quaternion.identity);
            var view = host.GetComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            var effect = host.AddComponent<EnemyDeathBurst>();
            float scale = Mathf.Clamp(defeated.GetComponent<CharacterController>().height * .64f, .34f, 1.12f);
            effect.Setup(type, scale, Mathf.Clamp(body.Center.y - body.DeathFloor.y, .16f, 1.2f),
                impulse, CombatVisuals.Density, alreadyBurst, body, (int)archetype);
        }

        private bool Liquid => kind is Residue.Blood or Residue.Insect or Residue.Wet;

        private void Setup(Residue type, float scale, float launchHeight, Vector3 impulse, float intensity,
            bool alreadyBurst, EnemyBody body, int variation)
        {
            kind = type; size = scale; height = launchHeight; density = intensity;
            direction = Vector3.ProjectOnPlane(impulse, Vector3.up);
            direction = direction.sqrMagnitude > .025f ? direction.normalized : Vector3.forward;
            var rng = new System.Random(unchecked(variation * 7919 + Mathf.RoundToInt(transform.position.x * 719) +
                Mathf.RoundToInt(transform.position.z * 1597)));
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            seed = Range(0, 100);
            // Alpha is surface wetness, not transparency (opaque, depth-tested geometry).
            (dark, wet, piece) = kind switch
            {
                Residue.Blood => (new Color(.075f,.007f,.012f,1), new Color(.40f,.024f,.035f,1), new Color(.56f,.085f,.087f,.95f)),
                Residue.Insect => (new Color(.065f,.050f,.021f,.7f), new Color(.34f,.27f,.080f,.88f), new Color(.18f,.095f,.046f,.4f)),
                Residue.Wet => (new Color(.055f,.071f,.058f,1), new Color(.21f,.31f,.20f,1), new Color(.36f,.42f,.27f,.9f)),
                Residue.Cloth => (new Color(.12f,.10f,.081f,0), new Color(.24f,.20f,.158f,0), new Color(.50f,.40f,.30f,.02f)),
                Residue.Metal => (new Color(.07f,.065f,.044f,.2f), new Color(.20f,.165f,.095f,.3f), new Color(.47f,.36f,.19f,.55f)),
                Residue.Glass => (new Color(.045f,.085f,.079f,.4f), new Color(.11f,.26f,.23f,.65f), new Color(.30f,.53f,.48f,.9f)),
                _ => (new Color(.12f,.108f,.085f,0), new Color(.27f,.23f,.18f,0), new Color(.42f,.37f,.29f,0))
            };
            for (int i = 0; i < poolRadius.Length; i++)
            {
                float a = i * 2f * Mathf.PI / poolRadius.Length;
                Vector3 ray = new(Mathf.Cos(a), 0, Mathf.Sin(a));
                float reach = size * (Liquid ? .60f : .32f) * Range(.80f, 1.22f);
                poolRadius[i] = Limit(body, ray, reach);
            }
            int solid = Mathf.RoundToInt(Mathf.Lerp(0f, Liquid ? 5 : 8, density));
            int drops = Liquid ? Mathf.RoundToInt(14 * density) : Mathf.RoundToInt(5 * density);
            fragments = new Fragment[solid + drops];
            for (int i = 0; i < fragments.Length; i++)
            {
                float angle = seed + i * 2.39996f + Range(-.29f,.29f);
                Vector3 ray = new(Mathf.Cos(angle),0,Mathf.Sin(angle));
                ray = (ray + direction * .22f).normalized;
                bool drop = i >= solid;
                float reach = size * Range(.30f, alreadyBurst ? .96f : 1.62f);
                float r = size * (drop ? Range(.034f,.096f) : Range(.064f,.14f));
                fragments[i] = new Fragment { direction = ray, end = ray * Limit(body, ray, reach),
                    radius = r, duration = Range(.24f, .52f), lift = size * Range(.28f,.88f),
                    spin = Range(-450,450), seed = Range(0,100), droplet = drop };
            }
            mesh = new Mesh { name = "Enemy remains · " + kind };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            age = alreadyBurst ? .20f : 0f;
            Draw();
        }

        private float Limit(EnemyBody body, Vector3 ray, float reach)
        {
            float clear = body.Clearance(body.DeathFloor, ray, reach + .10f, .06f);
            return Mathf.Clamp(clear - .10f, 0, reach);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            age = Mathf.Min(SettleTime, age + Time.deltaTime);
            Draw();
            if (age >= SettleTime) Seal();
        }

        private void OnDisable()
        {
            // If Adam leaves immediately, re-entering must show settled remains,
            // not a burst that was frozen and resumes half a room later.
            if (mesh != null && !settled)
            {
                age = SettleTime;
                Draw();
                Seal();
            }
        }

        private void Seal()
        {
            settled = true;
            mesh.UploadMeshData(false);
            fragments = null; vertices = null; colors = null; indices = null;
            enabled = false;
        }

        private void Draw()
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            float spread = Mathf.SmoothStep(.32f, 1f, age / .30f);
            Pool(Vector3.zero, size, seed, spread, true);
            foreach (var f in fragments)
            {
                float a = Mathf.Clamp01(age / f.duration);
                if (a >= 1f)
                {
                    if (Liquid || (kind == Residue.Dust && f.droplet))
                        Pool(f.end, f.radius * (f.droplet ? 1.8f : 1.25f), f.seed,
                            Mathf.SmoothStep(.45f, 1f, (age-f.duration)/.12f), false);
                    if (f.droplet && (Liquid || kind == Residue.Dust)) continue;
                }
                Vector3 p = f.end * a + Vector3.up * ((1f-a)*height + f.lift*4*a*(1-a));
                float bounce = Mathf.Clamp01((age-f.duration)/.16f);
                if (a >= 1f) p.y = f.radius * 1.6f * bounce*(1-bounce);
                p.y += f.radius * (kind == Residue.Blood && !f.droplet ? .73f : .64f);
                Quaternion rotation = Quaternion.LookRotation(f.direction) *
                    Quaternion.Euler(f.spin * Mathf.Min(age,f.duration) * (1-bounce), f.seed*5, 0);
                if (kind == Residue.Blood && !f.droplet)
                    Coil(p,rotation,f);
                else
                    Chunk(p,rotation,f);
            }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
        }

        private void Point(Vector3 p, Color c) { vertices.Add(p); colors.Add(c); }
        private void Tri(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }

        private void Pool(Vector3 center, float radius, float phase, float spread, bool core)
        {
            int n = vertices.Count, count = core ? poolRadius.Length : 9;
            center.y += .002f + .001f*(phase%5);
            Point(center + Vector3.up*.005f, wet);
            for (int j = 0; j < count; j++)
            {
                float a = j * 2 * Mathf.PI / count;
                float r = core ? poolRadius[j] : radius*(.86f+.10f*Mathf.Sin(3*a+phase));
                Vector3 offset = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) * (r*spread);
                Point(center + offset*.83f + Vector3.up*.004f, Color.Lerp(dark,wet,.72f));
                Point(center + offset,dark);
                int k=n+1+2*j, next=n+1+2*((j+1)%count);
                Tri(n,next,k); Tri(k,next,k+1); Tri(next,next+1,k+1);
            }
        }

        private void Chunk(Vector3 center, Quaternion rotation, Fragment f)
        {
            float r = f.radius;
            float elongation = f.droplet ? 1.1f : kind == Residue.Glass ? 1.8f : 1.35f;
            int n = vertices.Count;
            Point(center + rotation*new Vector3(0,r*.78f,0), Color.Lerp(wet,piece,.85f));
            for (int j=0;j<6;j++)
            {
                float a=j*Mathf.PI/3, rough=.78f+.23f*Mathf.Sin(f.seed+j*4.1f);
                Point(center+rotation*new Vector3(Mathf.Cos(a)*r*rough,0,Mathf.Sin(a)*r*elongation*rough),
                    Color.Lerp(dark,f.droplet?wet:piece,.75f+.22f*Mathf.Cos(j+f.seed)));
            }
            Point(center + rotation*new Vector3(0,-r*.55f,0),dark);
            for(int j=0;j<6;j++)
            {
                int k=n+1+j, next=n+1+(j+1)%6;
                Tri(n,next,k); Tri(n+7,k,next);
            }
        }

        // Short curled, rounded fleshy strips, rather than a pile of identical spheres.
        private void Coil(Vector3 p, Quaternion rotation, Fragment f)
        {
            int n=vertices.Count; const int rings=8, sides=6;
            for(int i=0;i<=rings;i++)
            {
                float t=i/(float)rings, a=(t-.5f)*3.9f;
                float r=f.radius*(.22f+.24f*Mathf.Sin(Mathf.PI*t));
                if(i==0||i==rings) r*=.07f;
                Vector3 c=new(Mathf.Sin(a)*f.radius*1.7f,0,(1-Mathf.Cos(a))*f.radius*1.32f);
                for(int j=0;j<sides;j++)
                {
                    float b=j*2*Mathf.PI/sides;
                    Vector3 off=new(Mathf.Sin(a)*Mathf.Cos(b)*r,Mathf.Sin(b)*r, -Mathf.Cos(a)*Mathf.Cos(b)*r);
                    Point(p+rotation*(c+off), Color.Lerp(dark,piece,.65f+.27f*Mathf.Sin(b+f.seed)));
                    if(i==0) continue;
                    int k=n+i*sides+j, next=n+i*sides+(j+1)%sides;
                    Tri(k-sides,next,k); Tri(k-sides,next-sides,next);
                }
            }
        }

        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
