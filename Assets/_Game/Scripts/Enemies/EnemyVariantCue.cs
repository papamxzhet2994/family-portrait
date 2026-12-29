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

        // This is the dangerous object itself, never a circle or a projected warning.
        // Keep the solid core at reduced effects so the collision radius remains legible.
        internal void PhysicalHazard(Vector3 center, float radius, Color color, float progress, bool live, bool cloth)
        {
            transform.SetPositionAndRotation(center + Vector3.up * .016f, Quaternion.identity);
            ink.Begin();
            float t = Mathf.Clamp01(progress);
            Color tint = CombatVisuals.Hazard(color);
            Color dark = cloth ? new Color(.26f,.13f,.10f) : new Color(.16f,.24f,.11f);
            Color rim = Color.Lerp(dark, tint, live ? .65f : .39f);
            var solids = ink.Solids(Matrix4x4.identity, .96f);
            float lift = live ? 1f : Mathf.SmoothStep(.15f,.78f,t);
            // The low tangled fabric or wet residue occupies the same patch as the hit test.
            solids.Bead(Vector3.zero, Vector3.right * (radius*.92f), Vector3.forward * (radius*.92f),
                radius*(cloth ? .075f : .11f), 1.4f, dark, rim, 24);
            int count = CombatVisuals.Details(cloth ? 11 : 9, 6);
            for (int i=0; i<count; i++)
            {
                float a = i * 2.399963f + .31f;
                Vector3 ray = new(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up,ray);
                float r = radius * (.26f + .48f * (i%4)/3f);
                Vector3 p = ray*r + Vector3.up*(radius*.046f);
                if (cloth)
                {
                    float height = radius * (.20f + .14f * (i%3)) * lift;
                    Vector3 tip = p + Vector3.up*height + ray*(radius*.068f);
                    solids.Chip(Vector3.Lerp(p,tip,.45f),side*(radius*.065f),
                        Vector3.up*(height*.49f),ray*(radius*.12f), dark, Color.Lerp(rim,tint,.50f));
                    if ((i&1)==0)
                        solids.Arc(p-ray*(radius*.19f),tip,p+side*(radius*.12f),
                            radius*.021f, dark, tint, .78f, 6);
                }
                else
                {
                    float bubble = radius * (.12f + .031f*(i%3));
                    solids.Bead(p,ray*bubble,side*bubble*.84f,radius*.14f*lift,a,dark,rim,12);
                }
            }
            ink.Upload();
        }

        // Swelling remains and their expelled fragments show the Unstable variant
        // without warning decals or adding an independent collider/damage source.
        internal void PhysicalRupture(Vector3 center, float radius, Color color, float progress, bool pending)
        {
            transform.SetPositionAndRotation(center + Vector3.up * .03f, Quaternion.identity);
            ink.Begin();
            float t = Mathf.Clamp01(progress);
            Color tint = CombatVisuals.Hazard(color);
            Color tissue = new(.31f,.13f,.08f);
            var solids = ink.Solids(Matrix4x4.identity, .93f);
            float size = pending ? Mathf.SmoothStep(.20f,.64f,t) * radius : radius*(.64f+.31f*t);
            if (pending)
            {
                solids.Bead(Vector3.zero,Vector3.right*size*.86f,Vector3.forward*size*.86f,
                    radius*(.16f+.15f*t),2.1f,tissue,Color.Lerp(tissue,tint,.54f),20);
                for (int i=0; i<CombatVisuals.Details(9,5); i++)
                {
                    float a = i*2.399963f;
                    Vector3 ray = new(Mathf.Cos(a),0,Mathf.Sin(a));
                    Vector3 p = ray*size*(.35f+.42f*(i%3)/2f) + Vector3.up*(radius*.13f);
                    solids.Chip(p,Vector3.Cross(Vector3.up,ray)*radius*.055f,
                        Vector3.up*radius*(.07f+.055f*t),ray*radius*.11f,tissue,tint);
                }
            }
            else
                solids.Debris(Vector3.up*.15f,t,size,radius*.55f,radius*.12f,2.1f,
                    CombatVisuals.Details(15,8),tissue,tint);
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
