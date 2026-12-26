using System.Collections.Generic;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    // One room-owned mesh per defeated enemy. No Rigidbody, collision, gameplay random
    // calls or dedicated update once the short burst has settled.
    internal sealed partial class EnemyDeathBurst : MonoBehaviour
    {
        internal enum Residue { Blood, Insect, Wet, Cloth, Metal, Dust, Glass }
        private struct Fragment
        {
            internal Vector3 end, direction, landing;
            internal float radius, duration, lift, spin, seed, restHeight;
            internal int first, count;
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
        private List<Vector3> vertices = new(5000);
        private List<Color> colors = new(5000);
        private List<int> indices = new(15000);
        private Fragment[] fragments;
        private Residue kind;
        private Color dark, wet, piece;
        private float size, age, seed, height, density;
        private float[] poolRadius;
        private Vector3[] rest;
        private int solidIndices;
        private bool settled;
        private const float SettleTime = .94f;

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
            view.receiveShadows = true;
            var effect = host.AddComponent<EnemyDeathBurst>();
            float scale = Mathf.Clamp(defeated.GetComponent<CharacterController>().height * .64f, .34f, 1.12f);
            effect.Setup(type, scale, Mathf.Clamp(body.Center.y - body.DeathFloor.y, .16f, 1.2f),
                impulse, CombatVisuals.Density, alreadyBurst, body, (int)archetype);
            if (effect.Liquid && host.GetComponentInParent<RoomFootprints>() is RoomFootprints floor)
            {
                effect.retainOutline = true;
                floor.Register(effect, material);
            }
        }

        private bool Liquid => kind is Residue.Blood or Residue.Insect or Residue.Wet;
        private bool retainOutline;
        private float spread;
        internal Color Stain => Color.Lerp(dark, wet, .76f);

        // Intersect this ray with the same two neighbouring vertices as the pool fan.
        // A grazing shoe picks up less fluid. Detached spray and dry debris never transfer.
        internal float Coverage(Vector3 world)
        {
            if (poolRadius == null || !gameObject.activeInHierarchy) return 0;
            Vector3 p = world - transform.position;
            float radius = Mathf.Sqrt(p.x*p.x + p.z*p.z);
            if (radius > 1.55f * size * spread) return 0;
            float step = 2f * Mathf.PI / poolRadius.Length;
            float sector = Mathf.Repeat(Mathf.Atan2(p.z, p.x) / step, poolRadius.Length);
            int i = Mathf.FloorToInt(sector) % poolRadius.Length;
            float angle = (sector - Mathf.Floor(sector)) * step;
            float a = poolRadius[i], b = poolRadius[(i+1) % poolRadius.Length];
            float edge = spread * a * b * Mathf.Sin(step) /
                Mathf.Max(.000001f, b * Mathf.Sin(step-angle) + a * Mathf.Sin(angle));
            return Mathf.Clamp01((edge-radius) / .064f);
        }

        private void Setup(Residue type, float scale, float launchHeight, Vector3 impulse, float intensity,
            bool alreadyBurst, EnemyBody body, int variation)
        {
            kind = type; size = scale; height = launchHeight; density = intensity;
            Vector3 direction = Vector3.ProjectOnPlane(impulse, Vector3.up);
            direction = direction.sqrMagnitude > .025f ? direction.normalized : Vector3.forward;
            var rng = new System.Random(unchecked(variation * 7919 + Mathf.RoundToInt(transform.position.x * 719) +
                Mathf.RoundToInt(transform.position.z * 1597)));
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            seed = Range(0, 100);
            // Alpha controls surface gloss. Colours are linear.
            (dark, wet, piece) = kind switch
            {
                Residue.Blood => (new Color(.036f,.0004f,.002f,.8f), new Color(.34f,.003f,.006f,1), new Color(.47f,.025f,.022f,.83f)),
                Residue.Insect => (new Color(.043f,.017f,.006f,.55f), new Color(.31f,.20f,.016f,.82f), new Color(.185f,.063f,.016f,.6f)),
                Residue.Wet => (new Color(.018f,.049f,.032f,.8f), new Color(.134f,.32f,.15f,1), new Color(.42f,.56f,.21f,.86f)),
                Residue.Cloth => (new Color(.12f,.10f,.081f,0), new Color(.24f,.20f,.158f,0), new Color(.50f,.40f,.30f,.02f)),
                Residue.Metal => (new Color(.044f,.023f,.015f,.22f), new Color(.24f,.105f,.034f,.5f), new Color(.6f,.286f,.069f,.84f)),
                Residue.Glass => (new Color(.007f,.039f,.028f,.7f), new Color(.031f,.196f,.13f,.72f), new Color(.088f,.32f,.24f,.94f)),
                _ => (new Color(.12f,.108f,.085f,0), new Color(.27f,.23f,.18f,0), new Color(.42f,.37f,.29f,0))
            };
            if (Liquid) poolRadius = new float[64];
            for (int i = 0; Liquid && i < poolRadius.Length; i++)
            {
                float a = i * 2f * Mathf.PI / poolRadius.Length;
                Vector3 ray = new(Mathf.Cos(a), 0, Mathf.Sin(a));
                float r = .86f + .18f*Mathf.Sin(3*a+seed) + .11f*Mathf.Sin(5*a-seed)
                    + .08f*Mathf.Sin(9*a+seed) + Range(-.054f, .054f);
                float bias = Vector3.Dot(ray,direction);
                float reach = size * .78f * r * (1f + .29f*bias);
                poolRadius[i] = Limit(body, ray, reach);
            }
            int solid = Mathf.Max(1,Mathf.RoundToInt((Liquid ? 8 : 13) * density));
            int drops = Mathf.RoundToInt((Liquid ? (alreadyBurst ? 17 : 32) : 10) * density);
            fragments = new Fragment[solid + drops];
            for (int i = 0; i < fragments.Length; i++)
            {
                float angle = seed + i * 2.39996f + Range(-.29f,.29f);
                Vector3 ray = new(Mathf.Cos(angle),0,Mathf.Sin(angle));
                ray = (ray + direction * (alreadyBurst ? .12f : .48f)).normalized;
                bool drop = i >= solid;
                float reach = size * (i < 3 ? Range(.06f,.51f) : Range(.36f, alreadyBurst ? 1.3f : drop ? 2.24f : 1.55f));
                float r = size * (drop ? Range(.010f,.052f) : i == 0 ? .235f : Range(.067f,.155f));
                if (drop && Liquid) r *= .54f + .46f * Mathf.Abs(Mathf.Cos(angle * 2.4f));
                float lift = size * Range(.12f, drop ? .70f : .46f);
                float duration = (Mathf.Sqrt(lift)+Mathf.Sqrt(lift+height)) * .34f;
                ref Fragment f = ref fragments[i];
                f = new Fragment { direction = ray, end = ray * Limit(body, ray, reach, r * (drop ? 1.7f : 1.95f)),
                    radius = r, duration = duration, lift = lift, spin = Range(-460,460), seed = Range(0,100), droplet = drop };
                if (!drop || (!Liquid && kind != Residue.Dust)) BuildFragment(ref f, i);
            }
            rest = vertices.ToArray();
            solidIndices = indices.Count;
            mesh = new Mesh { name = "Enemy remains · " + kind };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            age = 0f;
            Draw();
        }

        private float Limit(EnemyBody body, Vector3 ray, float reach, float margin = .04f)
        {
            float clear = body.Clearance(body.DeathFloor, ray, reach + margin, .055f);
            return Mathf.Clamp(clear - margin, 0, reach);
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
            mesh.UploadMeshData(true);
            fragments = null; rest = null;
            if (!retainOutline) poolRadius = null;
            vertices = null; colors = null; indices = null;
            enabled = false;
        }

        private void Draw()
        {
            // Preserve the topology and colours of the solid prefix.
            vertices.RemoveRange(rest.Length,vertices.Count-rest.Length);
            colors.RemoveRange(rest.Length,colors.Count-rest.Length);
            indices.RemoveRange(solidIndices,indices.Count-solidIndices);
            if (Liquid)
            {
                spread = Mathf.SmoothStep(.06f,1f,age/.46f);
                Pool(Vector3.zero, Vector3.forward, size, seed, spread, true);
            }
            for (int index=0; index<fragments.Length; index++)
            {
                ref Fragment f = ref fragments[index];
                float t = Mathf.Clamp01(age / f.duration);
                float elapsed = Mathf.Max(0,age-f.duration);
                if (t >= 1f && (Liquid || f.count == 0))
                {
                    float land = Mathf.SmoothStep(.28f,1f,elapsed/.12f);
                    Pool(f.end,f.direction,f.radius*(f.droplet ? 1.65f : 1.18f),f.seed,land,false);
                    if (f.droplet)
                    {
                        if (Liquid && density > .45f) Splatter(f,land);
                        continue;
                    }
                }

                // Solve a ballistic arc with its peak relative to the release height.
                float rise = Mathf.Sqrt(f.lift), fall = Mathf.Sqrt(f.lift + height);
                float offset = rise - t*(rise+fall);
                float y = Mathf.Max(0,height+f.lift-offset*offset);
                if (f.count == 0)
                {
                    Vector3 tangent = f.end + Vector3.up*(2*offset*(rise+fall));
                    Quaternion aim = tangent.sqrMagnitude > .0001f ? Quaternion.LookRotation(tangent) : Quaternion.identity;
                    Jet(f.end*t + Vector3.up*(y+f.radius),aim,f,t);
                    continue;
                }

                float rebound = Mathf.Clamp01(elapsed/.18f);
                float elastic = kind is Residue.Metal or Residue.Glass or Residue.Insect ? 1f : .32f;
                float slide = .17f * elastic;
                float travel = t*(1-slide)+slide*rebound*(2-rebound);
                Vector3 p = f.end*travel;
                p.y = f.restHeight+y+f.radius*elastic*3.4f*rebound*(1-rebound);
                float spin = f.spin*(t-1f) + 32*elastic*Mathf.Sin(rebound*Mathf.PI);
                Quaternion rotation = Quaternion.LookRotation(f.direction) *
                    Quaternion.Euler(spin,f.seed*5,spin*.43f);
                float squash = Mathf.Sin(rebound*Mathf.PI) * (1-elastic)*.56f;
                for (int j=f.first; j<f.first+f.count; ++j)
                {
                    Vector3 v=rotation*rest[j];
                    v.y=Mathf.Max(.003f,p.y+v.y);
                    v.y*=1-squash;
                    v.x=p.x+v.x*(1+squash*.36f);
                    v.z=p.z+v.z*(1+squash*.36f);
                    vertices[j]=v;
                }
                f.landing=p;
            }
            // All translucent contact patches follow the opaque pools in index order.
            for (int i=0; i<fragments.Length; i++)
            {
                ref Fragment f = ref fragments[i];
                if (f.droplet) break;
                if (age >= f.duration) Contact(f.landing,f.radius,i);
            }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
        }

        private void Point(Vector3 p, Color c) { vertices.Add(p); colors.Add(c); }
        private void Tri(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }

        // Vertex alpha encodes a surface class in the float colour stream.
        // Negative values are soft contact, 0..1 is solid gloss, 2..3 is liquid.
        private Color Film(float value)
        {
            Color c=Color.Lerp(dark,wet,value);
            if (Liquid) c.a = 2 + value;
            return c;
        }

        private void Contact(Vector3 p, float radius, int index)
        {
            int n=vertices.Count;
            p.y=.014f+.00018f*index;
            Point(p,new Color(0,0,0,-.96f));
            for(int j=0;j<10;j++)
            {
                float a=j*Mathf.PI*.2f;
                Point(p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(radius*1.94f),new Color(0,0,0,-.001f));
                Tri(n,n+1+(j+1)%10,n+1+j);
            }
        }

        private void Pool(Vector3 center, Vector3 ray, float radius, float phase, float spread, bool core)
        {
            int n=vertices.Count, count=core ? poolRadius.Length : 10;
            center.y=.001f+.00036f*(phase%7);
            float thickness=Mathf.Min(.009f,radius*.076f);
            Point(center+Vector3.up*thickness, Film(.44f));
            Vector3 side=Vector3.Cross(Vector3.up,ray);
            float stretch = .5f + .5f * Mathf.Sin(phase * 2.83f);
            for (int j=0; j<count; j++)
            {
                float a=j*2*Mathf.PI/count, x=Mathf.Cos(a), z=Mathf.Sin(a);
                float r=core ? poolRadius[j] : radius*(1+.13f*Mathf.Sin(3*a+phase));
                Vector3 offset=core ? new Vector3(x,0,z) :
                    side*(x*(.94f-.31f*stretch+.28f*z*stretch)) + ray*(z*(.9f+.66f*stretch));
                offset*=r*spread;
                float ripple=.68f+.22f*Mathf.Sin(5*a+phase);
                if (core) Point(center+offset*.67f+Vector3.up*thickness,Film(ripple));
                Point(center+offset*.89f+Vector3.up*thickness*.76f,Film(.84f));
                Point(center+offset,Film(.025f));
                int stride=core ? 3 : 2;
                int k=n+1+stride*j, next=n+1+stride*((j+1)%count);
                Tri(n,next,k);
                for (int m=0;m<stride-1;m++,k++,next++)
                {
                    Tri(k,next,k+1); Tri(next,next+1,k+1);
                }
            }
        }

        private void Splatter(Fragment f,float spread)
        {
            Vector3 side=Vector3.Cross(Vector3.up,f.direction);
            float r=f.radius*spread;
            Vector3 p=f.end+Vector3.up*.005f;
            if (f.seed%3 < 1.2f)
            {
                int n=vertices.Count;
                Vector3 tip=p-f.direction*Mathf.Min(f.end.magnitude,r*(3.4f+f.seed%5));
                Point(p-side*r*.66f,Film(.25f)); Point(p+side*r*.66f,Film(.28f));
                Point(Vector3.Lerp(p,tip,.43f)-side*r*.19f,Film(.68f));
                Point(Vector3.Lerp(p,tip,.43f)+side*r*.19f,Film(.72f));
                Point(tip,Film(.31f));
                Tri(n,n+1,n+2); Tri(n+1,n+3,n+2); Tri(n+2,n+3,n+4);
            }
            int specks = density > .75f ? 5 : 1;
            for (int i=0; i<specks; ++i)
            {
                float phase=f.seed+i*2.39f;
                Vector3 c=p+side*(Mathf.Sin(phase)*r*(3.8f+i)) - f.direction*(r*(1.9f+i*2.35f));
                float w=r*(.12f+.33f*Mathf.Abs(Mathf.Cos(phase)));
                int n=vertices.Count;
                Point(c+Vector3.up*.001f,Film(.8f));
                for (int j=0;j<6;j++)
                {
                    float a=j*Mathf.PI/3;
                    Point(c+(side*Mathf.Cos(a)+f.direction*(1.46f*Mathf.Sin(a)))*w,Film(.2f));
                    Tri(n,n+1+j,n+1+(j+1)%6);
                }
            }
        }

        // Fast tapered droplets are solid 3D geometry with a thin tail, not disks.
        private void Jet(Vector3 p, Quaternion q, Fragment f, float age01)
        {
            int n=vertices.Count; const int sides=6, rings=5;
            float length=f.radius*Mathf.Lerp(3.9f,1.1f,age01);
            for(int i=0;i<=rings;i++)
            {
                float t=i/(float)rings, width=f.radius*Mathf.Sin(Mathf.PI*t)*(.44f+.83f*t);
                for(int j=0;j<sides;j++)
                {
                    float a=j*Mathf.PI/3;
                    Point(p+q*new Vector3(Mathf.Cos(a)*width,Mathf.Sin(a)*width,(t-.67f)*length),
                        Color.Lerp(dark,wet,.65f+.25f*t));
                    if(i==0) continue;
                    int k=n+i*sides+j,next=n+i*sides+(j+1)%sides;
                    Tri(k-sides,next,k); Tri(k-sides,next-sides,next);
                }
            }
        }

        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
