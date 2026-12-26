using System.Collections.Generic;
using FamilyPortrait.Characters;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // Sample the corrected shoe pose after HeroRig's LateUpdate, including side steps.
    [DefaultExecutionOrder(110), DisallowMultipleComponent]
    internal sealed class RoomFootprints : MonoBehaviour
    {
        private struct Sole
        {
            internal Transform bone;
            internal bool down;
            internal Vector3 last;
            internal Vector2 load;
            internal Color tint;
        }

        private GameplayHeroMotor motor;
        private CharacterController capsule;
        private Vector2 limits;
        private List<EnemyDeathBurst> pools;
        private Sole left, right;
        private Vector3 previous;
        private Material material;
        private Mesh mesh;
        private MeshRenderer view;
        private const int Capacity = 64;
        private Vector3[] positions;
        private Vector4[] tread;
        private Color[] stains;
        private int count, cursor;

        internal void Bind(GameplayHeroMotor hero, Vector2 dimensions)
        {
            motor = hero;
            limits = dimensions * .5f;
            enabled = false;
        }

        internal void Register(EnemyDeathBurst pool, Material finish)
        {
            if (!motor) return;
            if (pools == null)
            {
                var rig = motor.GetComponentInChildren<HeroRig>(true);
                if (!rig) return;
                left.bone = rig.Shoe(true);
                right.bone = rig.Shoe(false);
                if (!left.bone || !right.bone) return;
                capsule = motor.GetComponent<CharacterController>();
                material = finish;
                pools = new List<EnemyDeathBurst>(4);
                previous = motor.transform.position;
                enabled = true;
            }
            pools.Add(pool);
        }

        private void OnDisable()
        {
            ClearShoes();
        }

        private void ClearShoes()
        {
            left.down = right.down = false;
            left.load = right.load = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f || pools == null || !motor) return;
            float density = CombatVisuals.Density;
            if (view && view.enabled != (density > .01f)) view.enabled = density > .01f;
            Vector3 position = motor.transform.position;
            Vector3 delta = position - previous;
            previous = position;
            Vector3 local = transform.InverseTransformPoint(position);
            float travelLimit = .35f + Time.deltaTime * 10;
            if (density <= .01f || !motor.isActiveAndEnabled || !capsule.isGrounded ||
                Mathf.Abs(local.x) > limits.x || Mathf.Abs(local.z) > limits.y ||
                delta.sqrMagnitude > travelLimit * travelLimit)
            {
                ClearShoes();
                return;
            }
            Contact(ref left, -1, density);
            Contact(ref right, 1, density);
        }

        private void Contact(ref Sole shoe, int side, float density)
        {
            // Support points in Foot_L/R local space, matching AdamStride's sole.
            Vector3 heel = shoe.bone.TransformPoint(new Vector3(0, -.0714f, .1452f));
            Vector3 toe = shoe.bone.TransformPoint(new Vector3(0, .2414f, .0191f));
            float floor = transform.position.y;
            float low = Mathf.Min(heel.y, toe.y) - floor;
            float high = Mathf.Max(heel.y, toe.y) - floor;
            if (low > .076f || high > .145f)
            {
                shoe.down = false;
                return;
            }
            Vector3 axis = Vector3.ProjectOnPlane(toe-heel, Vector3.up).normalized;
            Vector3 middle = (heel + toe) * .5f;
            middle.y = floor;
            // Do not stamp a rolling heel twice, or lay a trail when turning in place.
            if (!shoe.down)
            {
                if (low >= .055f || high >= .101f) return;
                if (shoe.load.sqrMagnitude > .014f && (shoe.last-middle).sqrMagnitude > .04f)
                {
                    Stamp(middle, axis, side, shoe.tint, shoe.load * density);
                    shoe.load *= .61f;
                }
                shoe.last = middle;
                shoe.down = true;
            }

            // Continue to absorb while stationary, even if a pool grows under a planted foot.
            for (int i = pools.Count - 1; i >= 0; --i)
            {
                var pool = pools[i];
                if (!pool) { pools.RemoveAt(i); continue; }
                if ((middle - pool.transform.position).sqrMagnitude > 4f) continue;
                float back = heel.y-floor < .066f ? pool.Coverage(middle-axis*.106f) : 0;
                float front = toe.y-floor < .066f ? pool.Coverage(middle+axis*.105f) : 0;
                if (high < .078f)
                {
                    float bridge = pool.Coverage(middle) * .38f;
                    back = Mathf.Max(back, bridge);
                    front = Mathf.Max(front, bridge);
                }
                float pickup = Mathf.Max(back, front);
                if (pickup <= .01f) continue;
                shoe.tint = shoe.load.sqrMagnitude < .01f ? pool.Stain : Color.Lerp(shoe.tint, pool.Stain, pickup);
                shoe.load = Vector2.Max(shoe.load, new Vector2(back, front));
                break;
            }
        }

        // One bounded, room-local batch. Partial pressure and left/right mirroring are
        // encoded per quad. No temporary objects or per-frame mesh work while walking dry.
        private void Stamp(Vector3 middle, Vector3 axis, int side, Color tint, Vector2 pressure)
        {
            Vector3 p = transform.InverseTransformPoint(middle);
            if (Mathf.Abs(p.x) > limits.x-.18f || Mathf.Abs(p.z) > limits.y-.18f) return;
            if (!mesh) CreateBatch();
            p.y = .056f + cursor * .00012f;
            Vector3 front = transform.InverseTransformDirection(axis) * .266f;
            Vector3 edge = Vector3.Cross(Vector3.up, front) * .51f;
            int first = cursor * 4;
            tint.a = 4;
            for (int i = 0; i < 4; ++i)
            {
                float x = (i & 1) == 0 ? -1 : 1;
                float z = i < 2 ? -1 : 1;
                positions[first+i] = p + x*edge + z*front;
                tread[first+i] = new Vector4(x*side*1.52f, z*1.4f, pressure.x, pressure.y);
                stains[first+i] = tint;
            }
            cursor = (cursor+1) % Capacity;
            count = Mathf.Min(Capacity, count+1);
            mesh.vertices = positions;
            mesh.SetUVs(0, tread);
            mesh.colors = stains;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, count*6));
            // SetSubMesh updates the index range only. Keep the thin, coplanar
            // quads inside the renderer bounds even after centre/extent rounding.
            Bounds bounds = mesh.GetSubMesh(0).bounds;
            bounds.Expand(.02f);
            mesh.bounds = bounds;
        }

        private void CreateBatch()
        {
            var batch = new GameObject("Adam · shoe prints", typeof(MeshFilter), typeof(MeshRenderer));
            batch.transform.SetParent(transform, false);
            view = batch.GetComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.sharedMaterial = material;
            mesh = new Mesh { name = "Damp shoe prints" };
            mesh.MarkDynamic();
            positions = new Vector3[Capacity*4];
            tread = new Vector4[Capacity*4];
            stains = new Color[Capacity*4];
            var normals = new Vector3[Capacity*4];
            var triangles = new int[Capacity*6];
            for (int i=0; i<Capacity; ++i)
            {
                int n=i*4, t=i*6;
                for (int j=0; j<4; ++j) normals[n+j] = Vector3.up;
                triangles[t] = n; triangles[t+1] = n+2; triangles[t+2] = n+1;
                triangles[t+3] = n+1; triangles[t+4] = n+2; triangles[t+5] = n+3;
            }
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.triangles = triangles;
            batch.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
