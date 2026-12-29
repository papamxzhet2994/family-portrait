using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One authored hollow ceramic shell fractures into its actual component
    // meshes. Debris is purely presentation, never a collider or reward.
    internal sealed class PiggyBankCeramicBurst : MonoBehaviour
    {
        private const float Lifetime = 2.45f;
        private const float Gravity = 9.81f;
        private Piece[] pieces;
        private CharacterController player;
        private int solidMask, sweepMask;
        private float time, floorY;
        private readonly RaycastHit[] hits = new RaycastHit[32];

        private sealed class Piece
        {
            internal Transform Body;
            internal MeshRenderer Renderer;
            internal Bounds Bounds;
            internal Vector3[] Vertices;
            internal Vector3 Position, Velocity, Axis, Scale;
            internal Quaternion Rotation, Rest;
            internal float Spin, Radius, SupportY;
            internal int Bounces;
            internal bool Resting, Hidden;
        }

        internal static PiggyBankCeramicBurst Emit(Transform room, Transform bank,
            GameObject fracture, CharacterController player, int seed)
        {
            if (!room || !bank || !fracture || !room.gameObject.activeInHierarchy)
                return null;
            var source = fracture.GetComponentsInChildren<MeshFilter>(true);
            if (source.Length == 0) return null;
            var host = new GameObject("Piggy bank ceramic fragments");
            host.transform.SetParent(room, true);
            var burst = host.AddComponent<PiggyBankCeramicBurst>();
            burst.player = player;
            burst.floorY = bank.position.y;
            burst.solidMask = LayerMask.GetMask("EnvironmentSolid");
            burst.sweepMask = burst.solidMask | (player ? 1 << player.gameObject.layer : 0);
            var list = new System.Collections.Generic.List<Piece>(source.Length);
            uint hash = unchecked((uint)seed * 0x9E3779B9u);
            float phase = (hash & 1023u) * (Mathf.PI * 2f / 1024f);
            Vector3 center = bank.TransformPoint(new Vector3(-.01f, .6375f, 0f));
            foreach (var filter in source)
            {
                Mesh mesh = filter.sharedMesh;
                var original = filter.GetComponent<MeshRenderer>();
                if (!mesh || !original || !filter.name.StartsWith("Shard_", System.StringComparison.Ordinal))
                    continue;
                Matrix4x4 relative = Matrix4x4.TRS(fracture.transform.localPosition,
                    fracture.transform.localRotation, fracture.transform.localScale) *
                    fracture.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Vector3 scale = relative.lossyScale;
                Bounds bounds = mesh.bounds;
                var body = new GameObject(filter.name);
                body.transform.SetParent(host.transform, true);
                var geometry = new GameObject("Ceramic shell");
                geometry.transform.SetParent(body.transform, false);
                geometry.transform.localScale = scale;
                geometry.transform.localPosition = -Vector3.Scale(bounds.center, scale);
                geometry.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = geometry.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = original.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                Vector3 position = bank.TransformPoint(relative.MultiplyPoint3x4(bounds.center));
                int i = list.Count;
                float angle = phase + i * 2.39996323f;
                Vector3 radial = Vector3.ProjectOnPlane(position - center, Vector3.up);
                Vector3 scatter = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                radial = (radial.normalized * .72f + scatter * .28f).normalized;
                if (radial.sqrMagnitude < .01f) radial = scatter;
                Vector3[] vertices = mesh.isReadable ? mesh.vertices : null;
                float radius = Vector3.Scale(bounds.extents, new Vector3(Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y), Mathf.Abs(scale.z))).magnitude;
                if (vertices != null && vertices.Length > 0)
                {
                    radius = 0f;
                    for (int v = 0; v < vertices.Length; v++)
                    {
                        vertices[v] = Vector3.Scale(vertices[v] - bounds.center, scale);
                        radius = Mathf.Max(radius, vertices[v].magnitude);
                    }
                }
                Quaternion rotation = bank.rotation * relative.rotation;
                var piece = new Piece
                {
                    Body = body.transform, Renderer = renderer, Bounds = bounds,
                    Scale = scale, Position = position, Rotation = rotation, Radius = radius, Vertices = vertices,
                    Velocity = radial * (1.05f + .25f * (i % 5)) + Vector3.up * (.55f + .23f * (i % 4)),
                    Axis = new Vector3(Mathf.Sin(angle + .72f), .45f, Mathf.Cos(angle + .72f)).normalized,
                    Spin = 240f + 48f * (i % 5)
                };
                // The lower shell begins just above the stand. A conservative
                // sweep sphere encloses the rotating mesh so it cannot clip it.
                piece.Position.y = Mathf.Max(piece.Position.y, bank.position.y + .467f + radius + .002f);
                body.transform.SetPositionAndRotation(piece.Position, piece.Rotation);
                list.Add(piece);
            }
            burst.pieces = list.ToArray();
            if (burst.pieces.Length == 0) { Destroy(host); return null; }
            return burst;
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (Time.timeScale <= 0f || delta <= 0f || pieces == null) return;
            time += delta;
            if (time >= Lifetime) { Destroy(gameObject); return; }
            float remaining = Mathf.Min(delta, .15f);
            while (remaining > .00001f)
            {
                float step = Mathf.Min(remaining, 1f / 100f);
                foreach (var piece in pieces) Advance(piece, step);
                remaining -= step;
            }

            float shrink = 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(Lifetime - .28f, Lifetime, time));
            foreach (var piece in pieces)
            {
                if (piece.Hidden) continue;
                float restHeight = piece.Resting ? VerticalExtent(piece, piece.Rotation) : 0f;
                if (piece.Resting) piece.Position.y = piece.SupportY + restHeight + .002f;
                // Moving Adam is never blocked by or visually pierced by settled debris.
                if (player && player.enabled && player.gameObject.activeInHierarchy &&
                    player.bounds.SqrDistance(piece.Position) < (piece.Radius + .003f) * (piece.Radius + .003f))
                {
                    piece.Hidden = true;
                    piece.Renderer.enabled = false;
                    continue;
                }
                Vector3 drawPosition = piece.Position;
                if (piece.Resting)
                    drawPosition.y = piece.SupportY + restHeight * shrink + .002f;
                piece.Body.SetPositionAndRotation(drawPosition, piece.Rotation);
                piece.Body.localScale = Vector3.one * shrink;
            }
        }

        private void Advance(Piece piece, float step)
        {
            if (piece.Hidden) return;
            if (piece.Resting)
            {
                float blend = 1f - Mathf.Exp(-step * 19f);
                piece.Rotation = Quaternion.Slerp(piece.Rotation, piece.Rest, blend);
                return;
            }
            piece.Velocity += Vector3.down * (Gravity * step);
            Vector3 movement = piece.Velocity * step;
            float distance = movement.magnitude;
            if (distance > .000001f && Sweep(piece.Position, piece.Radius, movement / distance,
                distance, out var hit))
            {
                piece.Position += movement.normalized * Mathf.Max(0f, hit.distance - .002f);
                if (hit.collider == player)
                {
                    // Deflect away from Adam without damage/impulsing his controller.
                    Contact(piece, hit.normal, hit.point, false);
                }
                else Contact(piece, hit.normal, hit.point, true);
            }
            else piece.Position += movement;
            if (!piece.Resting && piece.Position.y < floorY + piece.Radius)
            {
                piece.Position.y = floorY + piece.Radius;
                Contact(piece, Vector3.up, new Vector3(piece.Position.x, floorY, piece.Position.z), true);
            }
            if (!piece.Resting)
                piece.Rotation = Quaternion.AngleAxis(piece.Spin * step, piece.Axis) * piece.Rotation;
        }

        private bool Sweep(Vector3 origin, float radius, Vector3 direction, float distance, out RaycastHit nearest)
        {
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, hits,
                distance, sweepMask, QueryTriggerInteraction.Ignore);
            nearest = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (!hit.collider || hit.distance >= best) continue;
                if ((solidMask & (1 << hit.collider.gameObject.layer)) == 0 && hit.collider != player)
                    continue;
                if (Vector3.Dot(direction, hit.normal) >= -.0001f) continue;
                nearest = hit; best = hit.distance;
            }
            return nearest.collider != null;
        }

        private void Contact(Piece piece, Vector3 normal, Vector3 surface, bool solid)
        {
            float into = Vector3.Dot(piece.Velocity, normal);
            if (into >= 0f) return;
            piece.Velocity = Vector3.ProjectOnPlane(piece.Velocity, normal) * .63f -
                normal * (into * .27f);
            piece.Spin *= .54f;
            piece.Position += normal * .002f;
            if (!solid || normal.y < .8f) return;
            piece.Bounces++;
            if (piece.Bounces < 2 && piece.Velocity.y > .40f) return;
            float support = surface.y;
            if (support > floorY + .025f)
            {
                // A sphere may graze the edge of a tabletop even while its
                // center is off the furniture. Only settle where the center
                // really has a horizontal support directly underneath it.
                if (!Physics.Raycast(piece.Position + Vector3.up * .003f, Vector3.down,
                    out var below, piece.Radius + .036f, solidMask, QueryTriggerInteraction.Ignore) ||
                    below.normal.y < .8f || Mathf.Abs(below.point.y - support) > .027f)
                {
                    Vector3 off = Vector3.ProjectOnPlane(piece.Position - surface, Vector3.up);
                    piece.Velocity += (off.sqrMagnitude > .00001f ? off.normalized : Vector3.right) * .28f;
                    return;
                }
                support = below.point.y;
            }
            piece.Resting = true;
            piece.SupportY = support;
            Vector3 size = Vector3.Scale(piece.Bounds.size, piece.Scale);
            Vector3 thin = size.x <= size.y && size.x <= size.z ? Vector3.right :
                size.y <= size.z ? Vector3.up : Vector3.forward;
            Vector3 worldAxis = piece.Rotation * thin;
            if (worldAxis.y < 0f) worldAxis = -worldAxis;
            piece.Rest = Quaternion.FromToRotation(worldAxis, Vector3.up) * piece.Rotation;
            // Keep the conservative sweep radius in XZ; only lower onto the
            // actual support as the shard rotates into its final laid-flat pose.
            piece.Position.y = piece.SupportY + VerticalExtent(piece, piece.Rotation) + .002f;
        }

        private static float VerticalExtent(Piece piece, Quaternion rotation)
        {
            if (piece.Vertices != null && piece.Vertices.Length > 0)
            {
                // Compute the real low point, not the broad rotated AABB.
                Vector3 down = Quaternion.Inverse(rotation) * Vector3.down;
                float height = float.NegativeInfinity;
                foreach (var vertex in piece.Vertices)
                    height = Mathf.Max(height, Vector3.Dot(down, vertex));
                return height;
            }
            Vector3 extents = Vector3.Scale(piece.Bounds.extents, piece.Scale);
            return Mathf.Abs((rotation * Vector3.right).y * extents.x) +
                Mathf.Abs((rotation * Vector3.up).y * extents.y) +
                Mathf.Abs((rotation * Vector3.forward).y * extents.z);
        }

        private void OnDisable()
        {
            if (pieces != null && Application.isPlaying && gameObject.scene.isLoaded)
                Destroy(gameObject);
        }
    }
}
