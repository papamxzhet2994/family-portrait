using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Enemies
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed partial class BigMouthCue : MonoBehaviour
    {
        internal const int ShoutSegments = 20;
        private static readonly Color Blood = new(.83f, .22f, .16f);
        private static readonly Color Ember = new(1f, .47f, .24f);
        private static readonly Color Chalk = new(1f, .84f, .58f);
        private static readonly Color Dust = new(.69f, .44f, .29f);
        private static readonly Color Violet = new(.94f, .46f, .72f);
        private static readonly Vector3 ArchUp = new(0f, .80f, -.60f);
        private static readonly Vector3 ArchNormal = Vector3.Cross(Vector3.right, ArchUp);
        private readonly Vector3[] shoutRays = new Vector3[ShoutSegments + 1];
        private readonly float[] shoutLimits = new float[ShoutSegments + 1];
        private AttackEffectMesh inkMesh;
        private Bounds arena;
        private BigMouthAttack attack;
        private float range, width;

        private void Awake() => inkMesh = new AttackEffectMesh(this, "Big Mouth attack marks and pressure", 1800, hazard: true);

        internal void Prepare(BigMouthAttack kind, Vector3 origin, Vector3 forward,
            float distance, float radiusOrAngle, Bounds room)
        {
            attack = kind;
            range = distance;
            width = radiusOrAngle;
            arena = room;
            transform.position = origin + .075f * Vector3.up;
            if (attack == BigMouthAttack.Shout)
                for (int i = 0; i <= ShoutSegments; i++)
                    shoutRays[i] = Ray(ShoutAngle(i));
            transform.rotation = Quaternion.LookRotation(forward);
            if (attack == BigMouthAttack.Shout)
                for (int i = 0; i <= ShoutSegments; i++)
                    shoutLimits[i] = BoundDistance(shoutRays[i]);
        }

        internal float ShoutAngle(int lane) => Mathf.Lerp(-width, width, lane / (float)ShoutSegments);

        internal void LimitShout(int lane, float distance)
            => shoutLimits[lane] = Mathf.Min(shoutLimits[lane], distance);

        internal void ShowWarning(float progress, Vector3 mouth)
        {
            float light = Mathf.Lerp(.58f, 1f, AccessibilitySettings.FlashIntensity);
            Vector3 socket = ClampLocalHeight(transform.InverseTransformPoint(mouth));
            inkMesh.Begin();
            bool dentition = attack is BigMouthAttack.MilkTeeth or BigMouthAttack.Knell;
            if (dentition) fangs?.Begin();
            else fangs?.Hide();
            switch (attack)
            {
                case BigMouthAttack.MilkTeeth:
                    DrawSockets(progress, true);
                    DrawBreath(socket, .49f, progress, .84f);
                    break;
                case BigMouthAttack.Knell:
                    DrawCrest(progress, true);
                    DrawBreath(socket, .82f, progress, 1.15f);
                    break;
                case BigMouthAttack.Shout:
                    Charge(socket, .73f, progress, Ink(Ember, .86f * light), .99f);
                    break;
                case BigMouthAttack.Bite:
                    Charge(socket, .49f, progress, Ink(Bone, .78f * light), .62f);
                    break;
                case BigMouthAttack.Outburst:
                    Charge(socket, .76f, progress, Ink(Carmine, .85f * light), 1.15f);
                    break;
                case BigMouthAttack.Laughter:
                    Charge(socket, .58f, progress, Ink(Violet, .82f * light), .53f);
                    break;
                default:
                    Charge(socket, .42f, progress, Ink(Ember, .75f * light), 1.47f);
                    break;
            }
            inkMesh.Upload();
            if (dentition) fangs?.Upload();
        }

        internal void ShowRecovery(Vector3 position, Vector3 forward, float elapsed, bool followUp)
        {
            transform.SetPositionAndRotation(position + .065f * Vector3.up, Quaternion.LookRotation(forward));
            inkMesh.Begin(safe: !followUp);
            float alpha = Mathf.Lerp(.54f, .77f, AccessibilitySettings.FlashIntensity);
            Color chalk = Ink(followUp ? Ember : Chalk, alpha);
            float length = Mathf.Lerp(.85f, .06f, Mathf.Clamp01(elapsed));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 from = ClampGround(new Vector3(side * 1.12f, 0f, .35f));
                Vector3 to = ClampGround(new Vector3(side * 1.12f, 0f, .35f - length));
                inkMesh.Line(from, to, .082f, chalk, Brush.Ink);
            }
            inkMesh.Upload();
        }

        private void Charge(Vector3 socket, float scale, float progress, Color color, float spin)
        {
            DrawBreath(socket, scale, progress, spin);
            float radius = scale * Mathf.Lerp(1.09f, .48f, progress);
            float sway = .45f + progress * 2.45f;
            Vector3 center = socket + Vector3.forward * .09f;
            if (CombatVisuals.Density > .25f)
                inkMesh.Stamp(center, Vector3.right * radius, ArchUp * (radius * .72f),
                    Ink(color, color.a * .38f), Brush.Dust);
            for (int band = 0; band < CombatVisuals.Details(2, 1); band++)
            {
                float r = radius * (1f - .28f * band);
                float fromAngle = sway * spin + Mathf.PI * band;
                for (int i = 0; i < 10; i++)
                {
                    float a = fromAngle + i * .29f;
                    Vector3 from = center + (Vector3.right * Mathf.Cos(a) + ArchUp * Mathf.Sin(a)) * r;
                    Vector3 to = center + (Vector3.right * Mathf.Cos(a + .26f) + ArchUp * Mathf.Sin(a + .26f)) * r;
                    inkMesh.Ribbon(from, to, .075f, .041f, Ink(color, color.a * .56f), color, ArchNormal);
                }
            }
        }

        internal void ShowShoutFront(float depth, float age)
        {
            inkMesh.Begin();
            float light = Mathf.Lerp(.49f, 1f, AccessibilitySettings.FlashIntensity);
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .98f, depth));
            float decay = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.90f, 1f, age));
            float intensity = light * decay * fadeIn;
            for (int i = 1; i <= ShoutSegments; i++)
            {
                Vector3 a = ShoutPoint(i - 1, depth);
                Vector3 b = ShoutPoint(i, depth);
                inkMesh.Triangle(a, b, Vector3.zero, Ink(Blood, .19f * decay), Ink(Blood, .065f * decay));
                // Stop drawing the moving crest after it runs into a wall.
                if (Mathf.Max(shoutLimits[i - 1], shoutLimits[i]) < depth - .54f)
                    continue;

                // A lower, broken wake follows the real clipped crest. No wake ahead of the damage front.
                if (CombatVisuals.Density > .34f && depth > .90f && i % 3 != 0)
                {
                    float wakeDepth = depth - 1.14f;
                    if (Mathf.Min(shoutLimits[i - 1], shoutLimits[i]) >= wakeDepth)
                    {
                        Vector3 wakeA = ShoutPoint(i - 1, wakeDepth);
                        Vector3 wakeB = ShoutPoint(i, wakeDepth);
                        float roll = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.90f, 2.5f, depth));
                        Vector3 lift = Vector3.up * (.15f + .22f * roll);
                        inkMesh.Quad(wakeA, wakeB, wakeB + lift, wakeA + lift,
                            Ink(Blood, .10f * intensity), Ink(Ember, .43f * intensity * roll), Brush.Ink);
                        inkMesh.Ribbon(wakeA + lift, wakeB + lift, .058f, .043f,
                            Ink(Ember, .50f * intensity * roll), Ink(Dust, .21f * intensity), Vector3.up, Brush.Ink);
                    }
                }

                Vector3 backA = ShoutPoint(i - 1, depth - .68f);
                Vector3 backB = ShoutPoint(i, depth - .68f);
                float rise = .48f + .16f * Mathf.Cos(i * .83f + age * 10f);
                Vector3 topA = Vector3.Lerp(a, backA, .30f) + Vector3.up * rise;
                Vector3 topB = Vector3.Lerp(b, backB, .30f) + Vector3.up * (.49f + .15f * Mathf.Cos((i + 1) * .83f + age * 10f));
                inkMesh.Quad(backA, backB, topB, topA, Ink(Ember, .20f * intensity), Ink(Chalk, .91f * intensity),
                    Brush.Refraction, light * (1.05f + .43f * Mathf.Sin(i * .68f + age * 10f)));
                inkMesh.Quad(a, b, topB, topA, Ink(Blood, .76f * intensity), Ink(Ember, .39f * intensity), Brush.Ink);
                inkMesh.Ribbon(a, b, .16f, .13f, Ink(Ember, .97f * intensity), Ink(Chalk, .88f * intensity),
                    Vector3.up);
                inkMesh.Ribbon(topA, topB, .139f, .10f, Ink(Ember, .67f * intensity), Ink(Chalk, .87f * intensity),
                    Vector3.Lerp(Vector3.up, Vector3.forward, .45f), Brush.Ink);
                if (i % 2 == 0 && CombatVisuals.Density > (i % 6) * .13f)
                {
                    Vector3 along = shoutRays[i];
                    Vector3 flank = Vector3.Cross(Vector3.up, along);
                    Vector3 ash = Vector3.Lerp(backA, backB, .52f) + Vector3.up * (.22f + .14f * (i % 3));
                    inkMesh.Stamp(ash, flank * .39f, ArchUp * .32f, Ink(Dust, .53f * intensity), Brush.Dust);
                    inkMesh.Ribbon(ash - along * .23f, ash + along * .11f, .012f, .041f,
                        Ink(Blood, 0f), Ink(Chalk, .86f * intensity), Vector3.up);
                }
            }
            inkMesh.Upload();
        }

        internal void ShowBiteSweep(Vector3 position, Vector3 direction, float travelled, float progress)
        {
            transform.SetPositionAndRotation(position + .065f * Vector3.up, Quaternion.LookRotation(direction));
            float tail = Mathf.Min(1.08f, travelled);
            float appear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .32f, progress));
            float settle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.70f, .89f, progress));
            float opacity = appear * settle * CombatVisuals.Flash(.56f);
            inkMesh.Begin();
            fangs?.Begin();
            for (int side = -1; side <= 1; side += 2)
            {
                float fold = Mathf.SmoothStep(0f, .63f, Mathf.InverseLerp(.3f, .66f, progress));
                for (int i = 0; i < CombatVisuals.Details(6); i++)
                {
                    float lift = opacity * (.52f + .2f * Mathf.Cos(i * 2.67f));
                    var basePoint = ClampGround(new Vector3(side * width * .91f, -.06f, 1.22f - i * .29f));
                    fangs?.Grow(basePoint, Vector3.left * side, lift, .126f, fold * opacity, i);
                }
                Vector3 a = ClampGround(new Vector3(side * width * .77f, .11f, -tail));
                Vector3 b = ClampGround(new Vector3(side * width * .92f, .13f, -.30f));
                Vector3 c = ClampGround(new Vector3(side * width * .81f, .35f, .35f));
                inkMesh.Ribbon(a, b, .06f, .29f, Ink(Dust, 0f), Ink(Ember, opacity * .58f), Vector3.up);
                inkMesh.Ribbon(b, c, .29f, .04f, Ink(Ember, opacity * .58f), Ink(Chalk, opacity * .92f), Vector3.up);
                inkMesh.Stamp(a, Vector3.right * .44f, ArchUp * .32f, Ink(Dust, opacity * .49f), Brush.Dust);
            }
            inkMesh.Upload();
            fangs?.Upload();
        }

        internal void Hide()
        {
            inkMesh?.Hide();
            fangs?.Hide();
        }

        private Vector3 ShoutPoint(int lane, float depth)
            => shoutRays[lane] * Mathf.Clamp(depth, 0f, shoutLimits[lane]);

        private Vector3 ClampGround(Vector3 local)
        {
            Vector3 at = transform.TransformPoint(local);
            at.x = Mathf.Clamp(at.x, arena.min.x + .12f, arena.max.x - .12f);
            at.z = Mathf.Clamp(at.z, arena.min.z + .12f, arena.max.z - .12f);
            return transform.InverseTransformPoint(at);
        }

        private static Vector3 ClampLocalHeight(Vector3 point)
        {
            point.y = Mathf.Max(.18f, point.y);
            return point;
        }

        private float BoundDistance(Vector3 localDirection)
        {
            Vector3 direction = transform.TransformDirection(localDirection);
            Vector3 origin = transform.position;
            float x = LimitAxis(origin.x, direction.x, arena.min.x + .12f, arena.max.x - .12f);
            float z = LimitAxis(origin.z, direction.z, arena.min.z + .12f, arena.max.z - .12f);
            return Mathf.Min(x, z);
        }

        private static float LimitAxis(float start, float direction, float minimum, float maximum) =>
            Mathf.Abs(direction) < .001f ? float.PositiveInfinity :
                Mathf.Max(0f, ((direction > 0f ? maximum : minimum) - start) / direction);

        private static Vector3 Ray(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        }

        private void OnDestroy()
        {
            inkMesh?.Release();
            fangs?.Release();
        }
    }
}
