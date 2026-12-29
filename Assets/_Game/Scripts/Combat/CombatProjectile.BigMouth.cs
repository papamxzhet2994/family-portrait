using FamilyPortrait.Enemies;
using UnityEngine;
using UnityEngine.Rendering;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    public sealed partial class CombatProjectile
    {
        private static readonly int FlightId = Shader.PropertyToID("_Flight");
        private static readonly int DangerId = Shader.PropertyToID("_Danger");
        private static readonly int GlintId = Shader.PropertyToID("_Glint");
        private static readonly int SchoolShotId = Shader.PropertyToID("_SchoolShot");
        private MeshFilter mouthShape;
        private MeshRenderer mouthModel;
        private MaterialPropertyBlock mouthPose;
        private bool usesMouthArt;

        private void BindMouthProjectile()
        {
            ResetMouthProjectile();
            if (!hostile) return;
            Mesh model;
            Material finish;
            if (source.TryGetComponent<BigMouth>(out var mouth))
            {
                if (!mouth.ProjectileArt(hostileStyle, out model, out finish)) return;
            }
            else if (!source.TryGetComponent<Stage02Enemy>(out var enemy) ||
                     !enemy.ProjectileArt(hostileStyle, out model, out finish)) return;

            // Reuse a single opaque surface across enemy and boss shots in this pool slot.
            if (!mouthModel)
            {
                var socket = new GameObject("Mouthful", typeof(MeshFilter), typeof(MeshRenderer));
                socket.transform.SetParent(transform, false);
                mouthShape = socket.GetComponent<MeshFilter>();
                mouthModel = socket.GetComponent<MeshRenderer>();
                mouthModel.shadowCastingMode = ShadowCastingMode.Off;
                mouthModel.receiveShadows = false;
                mouthPose = new MaterialPropertyBlock();
            }
            usesMouthArt = true;
            mouthShape.sharedMesh = model;
            mouthModel.sharedMaterial = finish;
            mouthModel.transform.localScale = Vector3.one * size;
            mouthModel.transform.localRotation = Quaternion.identity;
            // Shader-driven break-up throws islands outside the authored rest pose.
            mouthModel.localBounds = new Bounds(Vector3.zero, Vector3.one * 11f);
        }

        private void ResetMouthProjectile()
        {
            usesMouthArt = false;
            if (mouthModel) mouthModel.enabled = false;
        }

        private void SetMouthPose(ShotInk ink, float light, float impact = -1f)
        {
            mouthModel.enabled = true;
            var glint = ink.Core;
            glint.a = CombatVisuals.DangerEdge;
            var dye = glint;
            dye.a = CombatVisuals.PaletteActive ? 1f : 0f;
            mouthPose.SetVector(FlightId, new Vector4(phase, impact, light, CombatVisuals.Density));
            mouthPose.SetVector(DangerId, dye);
            mouthPose.SetVector(GlintId, glint);
            mouthPose.SetFloat(SchoolShotId, schoolPilotShot && impact < 0f ? 1f : 0f);
            mouthModel.SetPropertyBlock(mouthPose);
        }

        private void DrawMouthFlight(ShotInk ink, float light)
        {
            bool ground = hostileStyle == HostileShot.Shockwave;
            bool eye = hostileStyle is HostileShot.Spit or HostileShot.Shard;
            float clock = phase * (ground ? 14f : eye ? 8f : 11f);
            float roll = Mathf.Sin(clock);
            mouthModel.transform.localRotation = hostileStyle switch
            {
                HostileShot.Mockery => Quaternion.Euler(12f * roll, 16f * Mathf.Cos(clock), 26f * roll),
                HostileShot.Shockwave => Quaternion.Euler(0, roll * 6f, roll * 7f),
                HostileShot.Spit or HostileShot.Shard => Quaternion.Euler(16f + 9f * roll, 0, 15f * Mathf.Cos(clock)),
                _ => Quaternion.Euler(7f * roll, 13f * Mathf.Cos(clock * .53f), 12f * roll)
            };
            SetMouthPose(ink, light);

            // The dark footprint is projected onto the collision lane, including the arced spit.
            float floor = shotHeight - castPosition.y - (ground ? size + .035f : .78f) + .064f;
            Vector3 center = Vector3.up * floor;
            int slices = 12;
            Color shadow = new(.024f, .008f, .012f, .78f);
            Vector3 Corner(float a) => center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * 1.18f) * (size * 1.72f);
            Vector3 edge = Corner(0);
            for (int i = 1; i <= slices; i++)
            {
                Vector3 next = Corner(i * 2f * Mathf.PI / slices);
                HostileTriangle(edge, next, center, Ink(shadow, 0), shadow);
                edge = next;
            }

            float length = Mathf.Min(travel, (ground ? 1.36f : eye ? 1.14f : .89f) * CombatVisuals.Density);
            if (length <= .03f) return;
            if (ground)
            {
                // Dark fissure with a hot seam and splinters lifted by the advancing root.
                Vector3 last = center;
                for (int i = 1; i <= 7; ++i)
                {
                    float f = i / 7f;
                    Vector3 next = center + new Vector3(.084f * Mathf.Sin((travel - f*length)*14f), 0, -length * f);
                    float heat = (1 - f) * light;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 ledge = last + Vector3.right * (side * size * (.97f - f * .56f));
                        Vector3 fracture = next + Vector3.up * (.15f * heat);
                        HostileTriangle(last, next, ledge, Ink(ink.Shadow, 1-f), Ink(shadow, 0));
                        HostileTriangle(last, fracture, ledge, Ink(ink.Core, heat), Ink(shadow, 1-f));
                        HostileTriangle(ledge, fracture, next, Ink(shadow, 1-f), Ink(ink.Edge, heat));
                    }
                    last = next;
                }
                for (int i = 0; i < CombatVisuals.Details(6); i++)
                {
                    float f = Mathf.Repeat(phase * 3.2f + i * .38f, 1);
                    float side = (i % 2 == 0 ? 1f : -1f) * size;
                    Vector3 chip = center + new Vector3(side * (1f + f), .33f * Mathf.Sin(Mathf.PI * f), -length * f);
                    Vector3 across = new(side * .38f, .035f, -.06f);
                    Vector3 corner = chip + Vector3.up * (.09f * (1 - f));
                    HostileTriangle(chip - across, chip + across, corner, Ink(ink.Shadow, 1-f), Ink(ink.Edge, light*(1-f)));
                    HostileTriangle(chip - across, chip + across, chip - Vector3.forward * .14f,
                        Ink(shadow, 1-f), Ink(ink.Core, .52f*(1-f)));
                }
                return;
            }

            // Follow the actual vertical arc. Grins shed a split spiral and the eye drips
            // strands of blood from the exposed nerve. The full model stays at zero density.
            float strandSize = size * (schoolPilotShot ? 1.65f : 1f);
            float shade = schoolPilotShot ? .86f : .58f;
            float highlight = schoolPilotShot ? .94f : .80f;
            int sections = schoolPilotShot ? 7 : 5;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 Point(float f)
                {
                    float a = clock - f * 5.7f;
                    Vector3 wind = eye
                        ? new Vector3(sign * .31f + .16f * Mathf.Cos(a), .21f*Mathf.Sin(a)-f*f, 0)
                        : new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (sign * (.81f - f * .48f));
                    return Behind(length * f) + wind * (size * (schoolPilotShot ? .78f : 1f));
                }
                Vector3 previous = Point(0);
                // Each strand has a lit crest and two shaded flanks. Keep a triangular
                // section as the camera crosses the flight path.
                Vector3 crest = Vector3.up * (strandSize * .31f);
                Vector3 flank = Vector3.right * (strandSize * (eye ? .29f : .23f));
                Vector3 left = -flank - crest * .48f, right = flank - crest * .48f;
                for (int i = 1; i <= sections; i++)
                {
                    float f = i / (float)sections;
                    Vector3 point = Point(f);
                    float width = 1f-f, before = width + 1f/sections;
                    if (schoolPilotShot)
                    {
                        // Keep substance along the twist, then taper both strands to a point.
                        width *= 1f + .72f * (1f - width);
                        before *= 1f + .72f * (1f - before);
                    }
                    Color lit = Ink(sign > 0 || eye ? ink.Core : ink.Edge, light * before * highlight);
                    Color dark = Ink(ink.Shadow, light * before * shade);
                    void Facet(Vector3 a, Vector3 b, Color start)
                    {
                        // Continue the crest across section boundaries without dark seams.
                        Color end = schoolPilotShot ? Ink(start, start.a * (width / before))
                            : Ink(ink.Shadow, light * width * shade);
                        HostileTriangle(previous+a*before, previous+b*before, point+b*width, start, end);
                        HostileTriangle(point+b*width, point+a*width, previous+a*before, end, start);
                    }
                    Facet(left, crest, lit);
                    Facet(crest, right, Color.Lerp(lit, dark, .48f));
                    Facet(right, left, dark);
                    previous = point;
                }
            }
            if (eye) Droplets(ink, light);
        }

        private void DrawMouthImpact(ShotInk ink, float progress, float light)
        {
            // The visible model fragments in the same pooled renderer. No damaging debris.
            if (CombatVisuals.Density > .01f && progress < .90f)
                SetMouthPose(ink, light, progress);
            else mouthModel.enabled = false;
            int pieces = CombatVisuals.Details(9, 3);
            float spread = size * (.89f + progress * 2.44f);
            for (int i = 0; i < pieces; i++)
            {
                float a = i * 2.399963f;
                Vector3 direction = new(Mathf.Cos(a), Mathf.Sin(a), .46f + .13f * (i % 4));
                Vector3 point = direction * spread - Vector3.up * (progress * progress * size * 1.73f);
                Vector3 side = Vector3.Cross(direction, Vector3.forward) * (size * .14f * (1 - progress));
                Vector3 basePoint = point - direction * (.73f * size);
                Vector3 tip = point + Vector3.Cross(direction, side);
                HostileTriangle(point + side, point - side, basePoint, Ink(ink.Core, light), Ink(ink.Shadow, 0));
                HostileTriangle(point - side, tip, basePoint, Ink(ink.Edge, light), Ink(ink.Shadow, 0));
                HostileTriangle(tip, point + side, basePoint, Ink(ink.Shadow, light), Ink(ink.Core, 0));
                HostileTriangle(point + side, tip, point - side, Ink(ink.Core, light), Ink(ink.Edge, light));
            }
        }
    }
}
