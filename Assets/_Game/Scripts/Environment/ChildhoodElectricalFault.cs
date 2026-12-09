using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ChildhoodElectricalFault : MonoBehaviour
    {
        public enum Phase { Off, Rest, Warning, Discharge }

        [SerializeField, Min(.25f)] private float radius = 1.12f;
        [SerializeField, Min(1.5f)] private float firstRest = 2.4f;
        [SerializeField, Min(1.5f)] private float rest = 3.6f;
        [SerializeField, Min(.75f)] private float warning = 1.25f;
        [SerializeField, Min(.12f)] private float discharge = .36f;
        [SerializeField, Min(0f)] private float playerDamage = 1f;
        [SerializeField, Min(0f)] private float enemyDamage = 2.5f;
        [SerializeField] private AudioClip chargingCue, dischargeCue;

        private static readonly Color Amber = new(.96f, .55f, .22f);
        private static readonly Color Blue = new(.45f, .81f, .92f);
        private static readonly Vector3 Bias = new(0f, .047f, 0f);
        private readonly Vector3[] arc = new Vector3[6];
        private Stage02Enemy[] roster = Array.Empty<Stage02Enemy>();
        private Health actor;
        private AttackEffectMesh inkMesh;
        private float timeLeft;
        public Phase CurrentPhase { get; private set; }

        private void Awake() => inkMesh = new AttackEffectMesh(this, "Electrical fault area", 380, hazard: true);
        private void OnDisable() => Stop();
        private void OnDestroy() => inkMesh?.Release();

        internal void Begin(Transform player, Stage02Enemy[] enemies)
        {
            actor = player.GetComponentInParent<Health>();
            if (actor == null || actor.IsDead)
                return;
            roster = enemies;
            CurrentPhase = Phase.Rest;
            timeLeft = firstRest;
        }

        internal void Stop()
        {
            CurrentPhase = Phase.Off;
            actor = null;
            roster = Array.Empty<Stage02Enemy>();
            inkMesh?.Hide();
        }

        private void Update()
        {
            if (CurrentPhase == Phase.Off)
                return;
            if (actor == null || actor.IsDead)
            {
                Stop();
                return;
            }

            // Damage is sampled once, not applied every frame of the arc animation.
            if (Time.deltaTime <= 0f)
                return;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                switch (CurrentPhase)
                {
                    case Phase.Rest:
                        CurrentPhase = Phase.Warning;
                        timeLeft = warning;
                        Stage02Audio.Active?.PlayPropCue(chargingCue, transform.position);
                        break;
                    case Phase.Warning:
                        CurrentPhase = Phase.Discharge;
                        timeLeft = discharge;
                        Stage02Audio.Active?.PlayPropCue(dischargeCue, transform.position);
                        var targets = roster;
                        Shock(actor, playerDamage, 1.2f);
                        foreach (var target in targets)
                        {
                            if (target != null && target.isActiveAndEnabled)
                                Shock(target.EnemyHealth, enemyDamage, 1.8f);
                        }
                        break;
                    case Phase.Discharge:
                        CurrentPhase = Phase.Rest;
                        timeLeft = rest;
                        inkMesh.Hide();
                        break;
                }
            }

            if (CurrentPhase is Phase.Warning or Phase.Discharge)
                Draw();
        }

        private void Shock(Health target, float damage, float push)
        {
            if (target == null || target.IsDead)
                return;
            if (TryRadialOffset(transform.position, target.transform.position, radius, 1f, out Vector3 offset))
                target.ApplyDamage(damage, offset.normalized * push, gameObject);
        }

        // Common acceptance geometry for short, physical room pulses. Individual
        // hazards still decide when a hit lands, whether cover intervenes and how it is attributed.
        internal static bool TryRadialOffset(Vector3 origin, Vector3 position, float radius, float height, out Vector3 offset)
        {
            offset = position - origin;
            if (Mathf.Abs(offset.y) > height)
                return false;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }

        private void Draw()
        {
            bool live = CurrentPhase == Phase.Discharge;
            float t = Mathf.Clamp01(1f - timeLeft / (live ? discharge : warning));
            Color edge = Ink(live ? Blue : Amber, live ? .84f - t * .45f : Mathf.Lerp(.55f, .98f, t));
            inkMesh.Begin();
            const int segments = 36;
            for (int i = 0; i < segments; i++)
            {
                if (!live && i % 3 == 2)
                    continue;
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 start = Bias + Bearing(a) * radius;
                Vector3 end = Bias + Bearing(b) * radius;
                inkMesh.Line(start, end, live ? .055f : .039f, edge);
            }

            if (live)
            {
                // Three stylized arcs converge from the faulty strip towards the marked area.
                for (int k = 0; k < CombatVisuals.Details(3); k++)
                {
                    Vector3 direction = Bearing(.55f + k * 2.09f);
                    Vector3 side = Vector3.Cross(direction, Vector3.up);
                    for (int i = 0; i < arc.Length; i++)
                    {
                        float along = (float)i / (arc.Length - 1);
                        float serration = (i * 13 + k * 7) % 4 - 1.5f;
                        arc[i] = Bias + direction * radius * along + side * serration * .091f *
                            Mathf.Sin(Mathf.PI * along) + Vector3.up * .39f * Mathf.Sin(Mathf.PI * along);
                    }
                    Color shine = Ink(Blue, (1f - t) * (.86f * CombatVisuals.Flash(.18f)));
                    for (int i = 1; i < arc.Length; i++)
                        inkMesh.Line(arc[i - 1], arc[i], .052f, shine);
                }
            }
            else
            {
                // Filling centre mark distinguishes a charge from the cold arcs even without colour.
                Vector3 left = Bias + new Vector3(-.32f, 0f, -.26f);
                Vector3 right = Bias + new Vector3(.32f, 0f, -.26f);
                Vector3 tip = Bias + new Vector3(0f, 0f, .29f);
                inkMesh.Line(left, right, .038f, edge);
                inkMesh.Line(right, tip, .038f, edge);
                inkMesh.Line(tip, left, .038f, edge);
                inkMesh.Line(Bias + Vector3.back * .16f, Bias + Vector3.back * .16f +
                    Vector3.forward * (.04f + .29f * t), .064f, edge);
            }
            inkMesh.Upload();
        }

        private static Vector3 Bearing(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Amber;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}