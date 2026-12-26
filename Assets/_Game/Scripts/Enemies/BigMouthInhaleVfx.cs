using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Enemies
{
    // Presentation only. All motion is a function of the boss's scaled attack clock;
    // no Rigidbody, particle collision, Update loop or private random state.
    [DisallowMultipleComponent]
    internal sealed class BigMouthInhaleVfx : MonoBehaviour
    {
        private const int SheetCount = 22;
        private const int Grid = 4;
        private const float OuterReach = 6.45f;
        private const float EdgeInset = .54f;
        private static readonly Color Ivory = new(.79f, .73f, .58f);
        private static readonly Color Letter = new(.82f, .77f, .63f);
        private static readonly Color Newspaper = new(.62f, .59f, .49f);
        private static readonly Color OldCard = new(.66f, .51f, .33f);
        private static readonly Color Air = new(.78f, .82f, .78f);
        private static readonly Color Dust = new(.71f, .61f, .45f);

        private readonly List<Vector3> vertices = new(SheetCount * (Grid + 1) * (Grid + 1));
        private readonly List<Vector4> coordinates = new(SheetCount * (Grid + 1) * (Grid + 1));
        private readonly List<Color> colors = new(SheetCount * (Grid + 1) * (Grid + 1));
        private readonly List<int> indices = new(SheetCount * Grid * Grid * 6);
        private Mesh paper;
        private Material paperMaterial;
        private MeshRenderer paperView, airView;
        private AttackEffectMesh airMesh;
        private bool initialized;

        internal bool Visible => (paperView != null && paperView.enabled) || (airView != null && airView.enabled);

        private MeshRenderer NewSurface(string title)
        {
            var host = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            var view = host.GetComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.enabled = false;
            return view;
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            paperView = NewSurface("Big Mouth · loose paper");
            paper = new Mesh { name = "Big Mouth · curled notebook scraps" };
            paper.MarkDynamic();
            paperView.GetComponent<MeshFilter>().sharedMesh = paper;
            // Under Resources, so the dedicated shader is retained in Windows builds
            // even though this is a runtime-owned material rather than a scene asset.
            var shader = Resources.Load<Shader>("BigMouthInhalePaper");
            if (shader == null) shader = Shader.Find("FamilyPortrait/Big Mouth Inhale Paper");
            if (shader != null)
            {
                paperMaterial = new Material(shader) { name = "Big Mouth · aged paper" };
                paperView.sharedMaterial = paperMaterial;
            }
            airView = NewSurface("Big Mouth · inward air");
            airMesh = new AttackEffectMesh(airView, "Big Mouth · suction wakes", 1024);
        }

        // Intensity drives density/size, not the physical attack. The optional arena
        // is the same world bound used by the boss controller; the margin leaves
        // room for the largest curling page even when the mouth hugs a wall.
        internal void Draw(Vector3 mouth, Vector3 forward, float elapsed, float strength, Bounds room = default,
            Vector3 snapOrigin = default, float snapProgress = -1f)
        {
            strength = Mathf.Clamp01(strength);
            if (strength <= .005f && snapProgress < 0f)
            {
                Hide();
                return;
            }
            Initialize();
            Vector3 axis = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (axis.sqrMagnitude < .00001f)
                axis = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (axis.sqrMagnitude < .00001f) axis = Vector3.forward;
            axis.Normalize();
            elapsed = Mathf.Max(0f, elapsed);
            float onset = Mathf.SmoothStep(0f, 1f, elapsed / .28f);
            float density = CombatVisuals.Density;
            float floor = transform.position.y + .10f;
            Vector3 sink = mouth + axis * .035f;
            float visibleSheets = Mathf.Lerp(3f, SheetCount, density) * Mathf.SmoothStep(0f, 1f, strength);
            // Once suction releases, let the last scraps shrink into the mouth;
            // the closing-jaw warning remains independent at every effect setting.
            float flow = Mathf.SmoothStep(0f, 1f, strength / .26f);
            DrawPaper(sink, axis, floor, elapsed, strength, onset * flow, visibleSheets, room);
            DrawAir(sink, axis, floor, elapsed, strength, onset, density, room, snapOrigin, snapProgress);
        }

        private void DrawPaper(Vector3 sink, Vector3 axis, float floor, float elapsed,
            float strength, float onset, float visibleSheets, Bounds room)
        {
            if (paperMaterial == null)
            {
                paperView.enabled = false;
                return;
            }

            vertices.Clear();
            coordinates.Clear();
            colors.Clear();
            indices.Clear();
            for (int i = 0; i < SheetCount; i++)
            {
                float appearing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(visibleSheets - i));
                if (appearing <= .005f) continue;
                float index = i + 1;
                float t = Mathf.Repeat(elapsed * Mathf.Lerp(.68f, .94f, Noise(i, 2)) +
                    Mathf.Repeat(index * .618034f, 1f), 1f);
                // The paper is lifted at the start, then folds and vanishes into the
                // mouth. Shrinking at both ends hides the cyclic slot's reset.
                float emerge = Mathf.SmoothStep(0f, 1f, t / .095f);
                float swallowed = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.78f, .995f, t));
                float amount = onset * appearing * emerge * swallowed * Mathf.Lerp(.65f, 1f, strength);
                if (amount < .02f) continue;

                float angle = Mathf.Lerp(-40f, 40f, Noise(i, 1));
                // Keep a few close scraps, but draw most leaves from far across
                // the room so the pull is unmistakable at gameplay-camera scale.
                float radius = i % 4 == 0 ? Mathf.Lerp(2.7f, 4.8f, Noise(i, 3)) :
                    Mathf.Lerp(4.5f, OuterReach, Mathf.Sqrt(Noise(i, 3)));
                float lift = Mathf.Lerp(.19f, .58f, Noise(i, 7));
                float roll = Mathf.Lerp(-1f, 1f, Noise(i, 8));
                float spin = Noise(i, 4) < .5f ? -1f : 1f;
                Vector3 center = Path(sink, axis, floor, angle, radius, lift, roll, t, room);
                // No source on this ray when a wall blocks the mouth immediately.
                if (t < .76f && Vector3.ProjectOnPlane(center - sink, Vector3.up).sqrMagnitude < .04f)
                    continue;
                float yaw = Mathf.Lerp(0f, 360f, Noise(i, 5)) + spin * (175f * t + elapsed * 50f);
                float pitch = 38f * Mathf.Sin(elapsed * 6.6f + index * 2.3f) + spin * t * 170f;
                float bank = 25f + 36f * Mathf.Sin(elapsed * 4.7f + index * 1.77f);
                Quaternion rotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                    Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(bank, Vector3.forward);
                float width = Mathf.Lerp(.29f, .56f, Noise(i, 6)) * amount;
                float length = width * Mathf.Lerp(1.12f, 1.45f, Noise(i, 9));
                DrawSheet(i, center, rotation, width, length, t, elapsed, floor, room);
            }

            if (indices.Count == 0)
            {
                paperView.enabled = false;
                return;
            }
            paper.Clear();
            paper.SetVertices(vertices);
            paper.SetColors(colors);
            paper.SetUVs(0, coordinates);
            paper.SetTriangles(indices, 0);
            paper.RecalculateNormals();
            paper.RecalculateBounds();
            paperView.enabled = true;
        }

        private void DrawSheet(int leaf, Vector3 center, Quaternion rotation, float width, float length,
            float t, float elapsed, float floor, Bounds room)
        {
            int style = leaf % 4;
            Color leafDye = style switch { 0 => Ivory, 1 => Letter, 2 => Newspaper, _ => OldCard };
            leafDye *= Mathf.Lerp(.82f, 1.10f, Noise(leaf, 10));
            leafDye.a = 1f;
            float bending = Mathf.Lerp(.09f, .37f, Noise(leaf, 11)) + .15f * Mathf.SmoothStep(0f, 1f, t);
            float flutter = .09f * Mathf.Sin(elapsed * 9.5f + leaf * 2.1f);
            int start = vertices.Count;
            for (int y = 0; y <= Grid; y++)
            {
                float v = y / (float)Grid;
                for (int x = 0; x <= Grid; x++)
                {
                    float u = x / (float)Grid;
                    float a = u - .5f, b = v - .5f;
                    // Uneven torn sides, real folded surface, moving creases.
                    if (x == 0 || x == Grid)
                        a -= Mathf.Sign(a) * Mathf.Lerp(.025f, .115f, Noise(leaf, 17 + y * 3 + x));
                    if (y == 0 || y == Grid)
                        b -= Mathf.Sign(b) * Mathf.Lerp(.012f, .12f, Noise(leaf, 43 + x * 3 + y));
                    float crease = bending * Mathf.Abs(a) * 1.7f;
                    float curl = .30f * b * b * Mathf.Cos(leaf * .8f + elapsed * 5.3f) + flutter * a * b * 4f;
                    float wrinkle = .023f * Mathf.Sin(a * 12f + b * 9f + leaf);
                    var point = center + rotation * new Vector3(a * width, (crease + curl + wrinkle) * width, b * length);
                    // The loosened page cannot visibly pass beneath the floor or through walls.
                    point.y = Mathf.Max(floor - .045f, point.y);
                    point = ClampRoom(point, room, .09f);
                    vertices.Add(paperView.transform.InverseTransformPoint(point));
                    coordinates.Add(new Vector4(u, v, style, Noise(leaf, 12)));
                    colors.Add(leafDye);
                }
            }

            for (int y = 0; y < Grid; y++)
                for (int x = 0; x < Grid; x++)
                {
                    int a = start + y * (Grid + 1) + x;
                    int b = a + 1;
                    int c = a + Grid + 1;
                    int d = c + 1;
                    indices.Add(a); indices.Add(c); indices.Add(b);
                    indices.Add(b); indices.Add(c); indices.Add(d);
                }
        }

        private void DrawAir(Vector3 sink, Vector3 axis, float floor, float elapsed, float strength,
            float onset, float density, Bounds room, Vector3 snapOrigin, float snapProgress)
        {
            airMesh.Begin();
            int rays = Mathf.RoundToInt(Mathf.Lerp(4f, 16f, density));
            Vector3 across = Vector3.Cross(Vector3.up, axis);
            float intensity = onset * strength * Mathf.Lerp(.75f, 1f, AccessibilitySettings.FlashIntensity);
            for (int i = 0; i < rays; i++)
            {
                float angle = Mathf.Lerp(-42f, 42f, Noise(i, 71));
                float radius = Mathf.Lerp(3.6f, OuterReach, Mathf.Sqrt(Noise(i, 72)));
                float lift = Mathf.Lerp(.05f, .43f, Noise(i, 73));
                float roll = Mathf.Lerp(-1f, 1f, Noise(i, 74));
                float t = Mathf.Repeat(elapsed * Mathf.Lerp(.88f, 1.24f, Noise(i, 75)) +
                    Mathf.Repeat(i * .38197f, 1f), 1f);
                float fade = Mathf.SmoothStep(0f, 1f, t / .12f) *
                    (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, .99f, t)));
                float opacity = intensity * fade * Mathf.Lerp(.24f, .51f, Noise(i, 76));
                if (opacity < .008f) continue;
                float trail = Mathf.Lerp(.11f, .23f, Noise(i, 77));
                Vector3 tip = Local(Path(sink, axis, floor, angle, radius, lift, roll, t, room));
                Vector3 middle = Local(Path(sink, axis, floor, angle, radius, lift, roll, Mathf.Max(0f, t - trail * .48f), room));
                Vector3 tail = Local(Path(sink, axis, floor, angle, radius, lift, roll, Mathf.Max(0f, t - trail), room));
                var normal = airView.transform.InverseTransformDirection(Vector3.up);
                float width = Mathf.Lerp(.030f, .084f, Noise(i, 78));
                Color tint = CombatVisuals.Informative(Color.Lerp(Air, Dust, Noise(i, 79) * .5f));
                // No circular rings: each taper says which way the air is moving.
                airMesh.Ribbon(tail, middle, .009f, width, Ink(tint, 0f), Ink(tint, opacity), normal);
                airMesh.Ribbon(middle, tip, width, .016f, Ink(tint, opacity), Ink(tint, opacity * .40f), normal);
                if (density > .50f && i % 3 == 0)
                {
                    Vector3 drift = Path(sink, axis, floor, angle, radius, lift, roll,
                        Mathf.Max(0f, t - .075f), room);
                    drift.y = Mathf.Max(floor + .035f, drift.y - .23f);
                    float size = Mathf.Lerp(.07f, .18f, Noise(i, 80));
                    airMesh.Stamp(Local(drift),
                        airView.transform.InverseTransformVector(across * size),
                        airView.transform.InverseTransformVector(Vector3.up * size * .82f),
                        Ink(Dust, opacity * .42f), Brush.Dust);
                }
            }
            if (snapProgress >= 0f)
                DrawSnap(snapOrigin, axis, room, Mathf.Clamp01(snapProgress));
            airMesh.Upload();
        }

        // Match the exact body-centered snap sector, not the floating mouth socket.
        // Fine angular marks stay readable with all cosmetic particles disabled.
        private void DrawSnap(Vector3 origin, Vector3 axis, Bounds room, float progress)
        {
            Vector3 center = origin + Vector3.up * .09f;
            Vector3 normal = airView.transform.InverseTransformDirection(Vector3.up);
            Color amber = CombatVisuals.Hazard(new Color(.96f, .52f, .25f));
            Color dark = CombatVisuals.Hazard(new Color(.58f, .17f, .11f));
            float alpha = Mathf.Lerp(.42f, .90f, progress);
            var zero = Local(center);
            const int sections = 12;
            const float reach = BigMouth.InhaleSnapRadius;
            const float halfAngle = BigMouth.InhaleSnapAngle;
            Vector3 Edge(float degrees, float depth) => Local(ClampRoom(center +
                Quaternion.AngleAxis(degrees, Vector3.up) * axis * depth, room, .09f));
            Vector3 previous = Edge(-halfAngle, reach);
            for (int i = 1; i <= sections; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)sections);
                Vector3 edge = Edge(angle, reach);
                airMesh.Triangle(previous, edge, zero, Ink(dark, .16f * alpha), Ink(dark, .022f));
                if (i % 3 != 0)
                    airMesh.Ribbon(previous, edge, .035f, .046f, Ink(amber, alpha), Ink(amber, alpha), normal);
                previous = edge;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var inner = Edge(side * halfAngle, .60f);
                var edge = Edge(side * halfAngle, reach);
                var corner = Edge(side * (halfAngle - 6f), reach - .16f);
                airMesh.Ribbon(inner, edge, .02f, .052f, Ink(amber, .24f * alpha), Ink(amber, alpha), normal);
                airMesh.Ribbon(edge, corner, .055f, .028f, Ink(amber, alpha), Ink(amber, alpha * .70f), normal);
            }
            // Two inward chevrons foreshadow the closing teeth without an opaque red disc.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 arm = Edge(side * 13f, reach - .15f);
                Vector3 point = Edge(side * 8f, reach - .43f);
                Vector3 back = Edge(side * 2f, reach - .16f);
                airMesh.Ribbon(arm, point, .036f, .055f, Ink(amber, alpha * .64f), Ink(amber, alpha), normal);
                airMesh.Ribbon(point, back, .055f, .036f, Ink(amber, alpha), Ink(amber, alpha * .64f), normal);
            }
        }

        private Vector3 Local(Vector3 world) => airView.transform.InverseTransformPoint(world);

        // Independent trajectories converge at the moving mouth instead of having
        // particles orbit forever around a distant center. Inward radial progress
        // accelerates modestly; sideways curl stays inside the front cone.
        internal static Vector3 Path(Vector3 mouth, Vector3 axis, float floor, float angle,
            float radius, float lift, float roll, float t, Bounds room)
        {
            t = Mathf.Clamp01(t);
            float remaining = 1f - (.58f * t + .42f * t * t);
            float swing = Mathf.Sin(t * Mathf.PI);
            float turning = Mathf.Clamp(angle + roll * 12f * swing, -45f, 45f);
            Vector3 direction = Quaternion.AngleAxis(turning, Vector3.up) * axis;
            // Clip the source radius before accelerating, rather than clipping
            // the moving center each frame (which would park leaves on a wall
            // until the funnel finally caught up with them).
            if (HasRoom(room))
            {
                float curled = Mathf.Clamp(angle + roll * 12f, -45f, 45f);
                Vector3 first = Quaternion.AngleAxis(angle, Vector3.up) * axis;
                Vector3 middle = Quaternion.AngleAxis((angle + curled) * .5f, Vector3.up) * axis;
                Vector3 last = Quaternion.AngleAxis(curled, Vector3.up) * axis;
                radius = Mathf.Min(radius, Mathf.Min(BoundDistance(mouth, first, room, EdgeInset),
                    Mathf.Min(BoundDistance(mouth, middle, room, EdgeInset),
                        BoundDistance(mouth, last, room, EdgeInset))));
            }
            float distance = radius * remaining;
            Vector3 at = mouth + direction * distance;
            at.y = Mathf.Lerp(floor + lift, mouth.y, Mathf.SmoothStep(0f, 1f, t))
                + swing * (.29f + .27f * Mathf.Abs(roll));
            return ClampRoom(at, room, .09f);
        }

        private static bool HasRoom(Bounds room) => room.size.x > 1f && room.size.z > 1f;

        private static float BoundDistance(Vector3 start, Vector3 direction, Bounds room, float inset)
        {
            return Mathf.Min(LimitAxis(start.x, direction.x, room.min.x + inset, room.max.x - inset),
                LimitAxis(start.z, direction.z, room.min.z + inset, room.max.z - inset));
        }

        private static float LimitAxis(float start, float direction, float minimum, float maximum)
            => Mathf.Abs(direction) < .0001f ? float.PositiveInfinity :
                Mathf.Max(0f, ((direction > 0f ? maximum : minimum) - start) / direction);

        private static Vector3 ClampRoom(Vector3 point, Bounds room, float inset)
        {
            if (!HasRoom(room)) return point;
            point.x = Mathf.Clamp(point.x, room.min.x + inset, room.max.x - inset);
            point.z = Mathf.Clamp(point.z, room.min.z + inset, room.max.z - inset);
            return point;
        }

        private static float Noise(int index, int salt)
        {
            unchecked
            {
                uint h = (uint)(index + 1) * 0x9E3779B9u ^ (uint)(salt + 3) * 0x85EBCA6Bu;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        internal void Hide()
        {
            if (paperView != null) paperView.enabled = false;
            airMesh?.Hide();
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (paper != null) Destroy(paper);
            if (paperMaterial != null) Destroy(paperMaterial);
            airMesh?.Release();
        }
    }
}
