using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Enemies
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class EnemyVariantCue : MonoBehaviour
    {
        private AttackEffectMesh ink;

        private void Awake() => ink = new AttackEffectMesh(this, "Rare enemy floor marks", 224, hazard: true);
        private void OnDestroy() => ink?.Release();

        internal void Hide() => ink?.Hide();

        internal void Circle(Vector3 center, float radius, Color color, float progress, bool solid, bool burst = false)
        {
            transform.SetPositionAndRotation(center + Vector3.up * .071f, Quaternion.identity);
            ink.Begin();
            float opacity = Mathf.Lerp(.59f, .91f, AccessibilitySettings.FlashIntensity);
            float size = burst ? Mathf.Lerp(.25f, radius, Mathf.Clamp01(progress * 2f)) : radius;
            float phase = Mathf.Clamp01(progress);
            for (int i = 0; i < 32; ++i)
            {
                float a = i * (2f * Mathf.PI / 32);
                float b = a + (solid ? 1f : .69f) * (2f * Mathf.PI / 32);
                Vector3 p = Point(a) * size;
                Vector3 q = Point(b) * size;
                ink.Line(p, q, solid ? .091f : .055f,
                    Ink(color, opacity * (burst ? 1f - phase : solid ? .81f : .74f)));
                if (solid && !burst)
                    ink.Triangle(p, q, Vector3.up * -.01f, Ink(color, .26f * opacity), Ink(color, .065f * opacity));
                if (!solid && !burst && (i & 3) == 0)
                {
                    float tip = size * Mathf.Lerp(.60f, .84f, phase);
                    ink.Line(p * .87f, Point(a + .07f) * tip, .052f, Ink(color, opacity * .58f), Brush.Ink);
                }
            }
            ink.Upload();
        }

        internal void Lane(Vector3 at, Vector3 aim, float length, Color color, float progress, bool aggressive)
        {
            transform.SetPositionAndRotation(at + Vector3.up * .077f, Quaternion.LookRotation(aim, Vector3.up));
            ink.Begin();
            float light = Mathf.Lerp(.52f, .83f, AccessibilitySettings.FlashIntensity);
            float alpha = Mathf.Lerp(.55f, .94f, Mathf.Clamp01(progress)) * light;
            if (aggressive)
            {
                for (int i = 0; i < 3; i++)
                {
                    float tip = Mathf.Min(length, .42f + .38f * i + .18f * progress);
                    if (tip < .21f + .24f * i)
                        continue;
                    Vector3 middle = new(0f, 0f, tip);
                    ink.Line(new Vector3(-.26f, 0f, tip - .22f), middle, .072f, Ink(color, alpha), Brush.Ink);
                    ink.Line(middle, new Vector3(.26f, 0f, tip - .22f), .072f, Ink(color, alpha), Brush.Ink);
                }
            }
            else
            {
                for (int i = 0; i < 10; ++i)
                {
                    float from = length * i / 10f;
                    float to = from + length * .078f;
                    ink.Line(Vector3.forward * from, Vector3.forward * to, .15f, Ink(color, alpha * .57f));
                }
                for (int i = 0; i < 14; ++i)
                    ink.Line(Point(i * Mathf.PI / 7f) * .52f, Point((i + 1) * Mathf.PI / 7f) * .52f,
                        .065f, Ink(color, alpha));
            }
            ink.Upload();
        }

        internal void ThreatLane(Vector3 origin, Vector3 direction, float length, float halfWidth,
            Color color, float progress, bool dotted)
        {
            transform.SetPositionAndRotation(origin + Vector3.up * .079f,
                Quaternion.LookRotation(direction, Vector3.up));
            ink.Begin();
            float strength = Mathf.Lerp(.63f, .94f, AccessibilitySettings.FlashIntensity) *
                Mathf.Lerp(.64f, 1f, Mathf.Clamp01(progress));
            int dashCount = dotted ? 12 : 7;
            for (int i = 0; i < dashCount; i++)
            {
                float start = i * length / dashCount;
                float end = Mathf.Min(length, start + length * (dotted ? .064f : .141f));
                for (int side = -1; side <= 1; side += 2)
                    ink.Line(new Vector3(side * halfWidth, 0f, start), new Vector3(side * halfWidth, 0f, end),
                        .045f, Ink(color, strength), Brush.Ink);
            }
            float head = Mathf.Min(.34f, length * .35f);
            ink.Line(new Vector3(-halfWidth, 0f, length - head), new Vector3(0f, 0f, length), .062f, Ink(color, strength));
            ink.Line(new Vector3(halfWidth, 0f, length - head), new Vector3(0f, 0f, length), .062f, Ink(color, strength));
            ink.Upload();
        }

        private static Vector3 Point(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }
}
