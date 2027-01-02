using System.Collections.Generic;
using FamilyPortrait.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // Cosmetic coins are already credited by the same bank transaction. They do
    // not create collectible objects, gameplay colliders, damage, or new rewards.
    internal sealed class PiggyBankCoinBurst : MonoBehaviour
    {
        private const float Diameter = .145f;
        private const float Thickness = .018f;
        private const float Gravity = 9.81f;
        private const float Lifetime = 1.65f;
        private static Mesh coinMesh;
        private static Material[] coinMaterials;
        private Piece[] pieces;
        private float time, floorY;
        private int solidMask;
        private int sounded;
        internal int SoundedCount => sounded;

        private sealed class Piece
        {
            internal Transform Body;
            internal Vector3 Position, Velocity, Axis;
            internal Quaternion Rotation, Rest;
            internal float Spin, Scale;
            internal Vector3 RestPosition;
            internal int Bounces;
            internal bool Resting, Sounded;
        }

        internal static PiggyBankCoinBurst Emit(Transform room, Vector3 origin, int credited, int seed)
        {
            if (credited <= 0 || !room || !room.gameObject.activeInHierarchy)
                return null;
            if (!EnsureArt())
                return null;

            // Three little coins read even when the abstract reward is one coin.
            // Their count is purely presentation; the wallet already got exactly credited.
            int count = Mathf.Clamp(credited + 2, 3, 5);
            var host = new GameObject("Piggy bank coins");
            host.transform.SetParent(room, true);
            host.transform.position = origin;
            var burst = host.AddComponent<PiggyBankCoinBurst>();
            burst.floorY = room.position.y;
            burst.solidMask = LayerMask.GetMask("EnvironmentSolid");
            burst.pieces = new Piece[count];
            uint hash = unchecked((uint)seed * 0x9E3779B9u);
            float phase = (hash & 1023u) * (Mathf.PI * 2f / 1024f);
            for (int i = 0; i < count; i++)
            {
                float angle = phase + .97f + i * 2.39996323f;
                Vector3 ray = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float scale = .90f + .065f * (i % 3);
                var token = new GameObject("Piggy bank coin " + (i + 1));
                token.transform.SetParent(host.transform, true);
                token.AddComponent<MeshFilter>().sharedMesh = coinMesh;
                var renderer = token.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = coinMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                var piece = new Piece
                {
                    Body = token.transform,
                    Position = origin + ray * (.025f + i * .014f) + Vector3.up * (.065f + .020f * i),
                    Velocity = ray * (1.90f + .21f * (i % 4)) + Vector3.up * (2.24f + .23f * (i % 4)),
                    Axis = new Vector3(Mathf.Sin(angle + .77f), .38f, Mathf.Cos(angle + .77f)).normalized,
                    Spin = 420f + i * 75f,
                    Scale = scale,
                    Rotation = Quaternion.Euler(12f + i * 23f, angle * Mathf.Rad2Deg, 15f + i * 7f)
                };
                piece.Body.SetPositionAndRotation(piece.Position, piece.Rotation);
                piece.Body.localScale = Vector3.one * scale;
                burst.pieces[i] = piece;
            }
            return burst;
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (Time.timeScale <= 0f || delta <= 0f || pieces == null)
                return;
            time += delta;
            if (time >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            // Small swept steps prevent clipping through the table and nearby
            // solids, without adding rigidbodies that would affect combat.
            float remaining = Mathf.Min(delta, .13f);
            while (remaining > .00001f)
            {
                float step = Mathf.Min(remaining, 1f / 75f);
                for (int i = 0; i < pieces.Length; i++)
                    Advance(pieces[i], i, step);
                remaining -= step;
            }

            float shrink = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Lifetime - .16f, Lifetime, time));
            foreach (Piece piece in pieces)
            {
                piece.Body.SetPositionAndRotation(piece.Position, piece.Rotation);
                piece.Body.localScale = Vector3.one * (piece.Scale * shrink);
            }
        }

        private void Advance(Piece piece, int index, float step)
        {
            if (piece.Resting)
            {
                float settle = 1f - Mathf.Exp(-step * 18f);
                piece.Position = Vector3.Lerp(piece.Position, piece.RestPosition, settle);
                piece.Rotation = Quaternion.Slerp(piece.Rotation, piece.Rest, settle);
                return;
            }
            piece.Velocity += Vector3.down * (Gravity * step);
            Vector3 movement = piece.Velocity * step;
            float radius = Diameter * .46f * piece.Scale;
            if (movement.sqrMagnitude > .0000001f &&
                Physics.SphereCast(piece.Position, radius, movement.normalized, out RaycastHit hit,
                    movement.magnitude, solidMask, QueryTriggerInteraction.Ignore))
            {
                piece.Position += movement.normalized * Mathf.Max(0f, hit.distance - .001f);
                Contact(piece, index, hit.normal, hit.point);
            }
            else
                piece.Position += movement;

            // Fallback for room floor meshes without a solid layer (the actual
            // room plane is still a valid visual landing, never a gameplay body).
            if (!piece.Resting && piece.Position.y < floorY + radius)
            {
                piece.Position.y = floorY + radius;
                Contact(piece, index, Vector3.up,
                    new Vector3(piece.Position.x, floorY, piece.Position.z));
            }
            if (!piece.Resting)
                piece.Rotation = Quaternion.AngleAxis(piece.Spin * step, piece.Axis) * piece.Rotation;
        }

        private void Contact(Piece piece, int index, Vector3 normal, Vector3 surface)
        {
            float into = Vector3.Dot(piece.Velocity, normal);
            if (into >= 0f)
                return;
            piece.Velocity = Vector3.ProjectOnPlane(piece.Velocity, normal) * .67f - normal * (into * .31f);
            piece.Spin *= .60f;
            piece.Position += normal * .0015f;
            if (normal.y < .65f)
                return;
            piece.Bounces++;
            // At most three gentle actual contact sounds per break. A busy room
            // may decline one; never interrupt a creature's attack warning.
            if (!piece.Sounded && sounded < 3)
            {
                piece.Sounded = Stage02Audio.Active?.PlayPiggyBankCoin(surface, index) == true;
                if (piece.Sounded) sounded++;
            }
            if (piece.Bounces < 2 && piece.Velocity.y > .38f)
                return;
            piece.Resting = true;
            piece.RestPosition = new Vector3(piece.Position.x, surface.y + Thickness * .55f * piece.Scale, piece.Position.z);
            piece.Rest = Quaternion.FromToRotation(Vector3.up, normal) *
                Quaternion.Euler(0f, 25f + 71f * index, 0f);
        }

        internal static bool AttachCollectibleCoin(GameObject token)
        {
            if (!EnsureArt()) return false;
            token.AddComponent<MeshFilter>().sharedMesh = coinMesh;
            token.AddComponent<MeshRenderer>().sharedMaterials = coinMaterials;
            return true;
        }

        private static bool EnsureArt()
        {
            if (coinMesh != null && coinMaterials != null && coinMaterials.Length == 3 && coinMaterials[0] && coinMaterials[1] && coinMaterials[2])
                return true;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (!shader)
                return false;
            coinMaterials = new[]
            {
                Metal(shader, "Piggy coin - milled brass rim", new Color(.86f, .60f, .15f), .43f, .44f),
                Metal(shader, "Piggy coin - golden stamped face", new Color(.97f, .84f, .30f), .28f, .40f),
                Metal(shader, "Piggy coin - dark recessed stamp", new Color(.26f, .18f, .045f), .32f, .34f)
            };
            // Revolve a proper bevel profile with two recessed faces and raised
            // milled rims. The tiny painted-bronze discs are real thickness,
            // not sprites, particles, emissive rings or standard primitives.
            const int rings = 8, segments = 28;
            float r = Diameter * .5f, h = Thickness * .5f;
            float[] radial = { .79f, .92f, .98f, 1f, 1f, .98f, .92f, .79f };
            float[] altitude = { -.70f, -1f, -.68f, -.32f, .32f, .68f, 1f, .70f };
            var verts = new List<Vector3>(rings * segments + 2);
            var edge = new List<int>(segments * (rings - 1) * 6);
            var face = new List<int>(segments * 30);
            var stamp = new List<int>(segments * 12);
            for (int ring = 0; ring < rings; ring++)
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * (Mathf.PI * 2f / segments);
                    float flute = ring is 3 or 4 && (i & 1) != 0 ? .978f : 1f;
                    verts.Add(new Vector3(Mathf.Cos(angle) * r * radial[ring] * flute,
                        h * altitude[ring], Mathf.Sin(angle) * r * radial[ring] * flute));
                }
            for (int ring = 0; ring < rings - 1; ring++)
                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    int a = ring * segments + i, b = ring * segments + next;
                    int c = (ring + 1) * segments + i, d = (ring + 1) * segments + next;
                    edge.Add(a); edge.Add(c); edge.Add(d);
                    edge.Add(a); edge.Add(d); edge.Add(b);
                }
            // Both sides carry a real recessed annular stamp framed by a broad
            // golden face and milled rim. The recessed band reads from the stock
            // elevated camera without sprites or emissive/highlight overlays.
            void Face(bool upper)
            {
                int outer = upper ? (rings - 1) * segments : 0;
                float sign = upper ? 1f : -1f;
                int inner = verts.Count;
                for (int band = 0; band < 2; band++)
                    for (int i = 0; i < segments; i++)
                    {
                        float a = i * (Mathf.PI * 2f / segments);
                        float rr = (band == 0 ? .43f : .56f) * r;
                        verts.Add(new Vector3(Mathf.Cos(a)*rr, sign*h*(band == 0 ? .75f : .61f), Mathf.Sin(a)*rr));
                    }
                int center = verts.Count;
                verts.Add(new Vector3(0f, sign*h*.75f, 0f));
                void Tri(List<int> list,int a,int b,int c)
                {
                    list.Add(a); list.Add(upper ? c : b); list.Add(upper ? b : c);
                }
                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    int a = inner+i, b = inner+next, c = inner+segments+i, d = inner+segments+next;
                    Tri(face,center,a,b);
                    Tri(stamp,a,c,d); Tri(stamp,a,d,b);
                    Tri(face,c,outer+i,outer+next); Tri(face,c,outer+next,d);
                }
            }
            Face(false);
            Face(true);
            coinMesh = new Mesh { name = "Bevel-rimmed piggy coin", hideFlags = HideFlags.HideAndDontSave };
            coinMesh.SetVertices(verts);
            coinMesh.subMeshCount = 3;
            coinMesh.SetTriangles(edge, 0);
            coinMesh.SetTriangles(face, 1);
            coinMesh.SetTriangles(stamp, 2);
            coinMesh.RecalculateNormals();
            coinMesh.RecalculateBounds();
            return true;
        }

        private static Material Metal(Shader shader, string name, Color color, float metal, float smooth)
        {
            var mat = new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            return mat;
        }

        private void OnDisable()
        {
            // Leaving/retiring a room cancels transient presentation. The
            // committed reward and broken model are owned by the checkpoint.
            if (pieces != null && Application.isPlaying && gameObject.scene.isLoaded)
                Destroy(gameObject);
        }
    }
}
