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
            Color charge = live ? Blue : Amber;
            float intensity = live ? (1f - .54f * t) * CombatVisuals.Flash(.22f) : .42f + .40f * t;
            float reach = radius * (live ? 1f : Mathf.Lerp(.36f, .94f, Mathf.Sqrt(t)));
            float phase = Time.time * (live ? 32f : 13f);
            int forks = CombatVisuals.Details(6, 2);
            inkMesh.Begin();
            // Sparks crawl out of the short circuit. The ends reach the damage
            // radius at discharge, without outlining a targeting reticle.
            for (int k = 0; k < 6; k++)
            {
                Vector3 axis = Bearing(k * Mathf.PI / 3f + .19f * Mathf.Sin(k * 13f + phase * .32f));
                Vector3 side = Vector3.Cross(axis, Vector3.up);
                arc[0] = Bias;
                for (int i = 1; i < arc.Length; i++)
                {
                    float u = i / (arc.Length - 1f);
                    float wave = Mathf.Sin(phase + k * 5.3f + i * 2.71f);
                    float bend = Mathf.Sin(Mathf.PI * u);
                    arc[i] = Bias + axis * (u * reach) + bend * (side * (wave * .14f * reach)
                        + Vector3.up * ((.7f + .3f * wave) * (live ? .21f : .09f)));
                    float width = (live ? .065f : .037f) * (1f - .55f * u);
                    inkMesh.Line(arc[i - 1], arc[i], width, Ink(charge, intensity));
                }
                if (k >= forks) continue;
                float sign = (k & 1) == 0 ? 1f : -1f;
                Vector3 spark = arc[2] + side * (.23f * reach * sign) + Vector3.up * (live ? .26f : .08f);
                Color core = Ink(Color.Lerp(charge, Color.white, .57f), intensity);
                inkMesh.Line(arc[2], spark, .023f, core);
                inkMesh.Line(spark, Bias + (axis * .69f + side * (.41f * sign)) * reach, .015f, core);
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