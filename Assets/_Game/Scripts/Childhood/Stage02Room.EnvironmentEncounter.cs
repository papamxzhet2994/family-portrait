using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Room
    {
        private const float EnvironmentAmbushWait = 4.2f;
        private const float EnvironmentAmbushTell = .78f;
        private bool environmentAmbushConfigured, environmentAmbushArmed;
        private float environmentAmbushShownAt = -1f;
        private AttackEffectMesh environmentAmbushMarker;

        internal bool EnvironmentAmbushArmed => environmentAmbushArmed && State == Progress.Active;
        internal Stage02Enemy[] ActiveCombatEnemies => enemies;
        internal event System.Action EnvironmentAmbushTelegraphed;

        internal void ConfigureEnvironmentAmbush(bool interactionAvailable)
        {
            // Call after ConfigureEncounter. A missing/truncated roster or placement falls
            // back to the existing automatic ambush, not a closed empty arena.
            environmentAmbushConfigured = interactionAvailable && StyleOfEncounter == EncounterStyle.Ambush;
        }

        internal bool NotifyEnvironmentInteraction()
        {
            if (!EnvironmentAmbushArmed || challenger == null || challenger.IsDead || Time.deltaTime <= 0f)
                return false;
            environmentAmbushArmed = false;
            environmentAmbushShownAt = Time.time;
            nextWaveAt = Time.time + EnvironmentAmbushTell;
            if (environmentAmbushMarker == null)
            {
                var notice = new GameObject("Ambush · chalk notice");
                notice.transform.SetParent(transform, false);
                notice.transform.localPosition = focusOffset + Vector3.up * .32f;
                MeshFilter filter = notice.AddComponent<MeshFilter>();
                notice.AddComponent<MeshRenderer>();
                environmentAmbushMarker = new AttackEffectMesh(filter, "Ambush · chalk notice", 128);
            }

            DrawEnvironmentAmbushWarning();
            Stage02Audio.Active?.PlayEnemyTell(CameraBounds.center, 2);
            EnvironmentAmbushTelegraphed?.Invoke();
            return true;
        }

        private void DrawEnvironmentAmbushWarning()
        {
            if (environmentAmbushShownAt < 0f || environmentAmbushMarker == null)
                return;

            float age = Mathf.Clamp01((Time.time - environmentAmbushShownAt) / EnvironmentAmbushTell);
            float converge = Mathf.SmoothStep(0f, 1f, age);
            Color shadow = new(.10f, .08f, .06f, .84f);
            Color chalk = CombatVisuals.Informative(new Color(1f, .82f, .52f, .96f));
            var mesh = environmentAmbushMarker;
            mesh.Begin();
            // A little airborne chalk exclamation, not an aiming lane or a floor danger zone.
            // Two brackets pull inward as the sound resolves. The shape stays readable at 0% flash.
            Vector3 axis = new(0f, .75f, -.66f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 flank = Vector3.right * (side * Mathf.Lerp(.64f, .31f, converge));
                Vector3 tip = flank - Vector3.right * (side * .14f);
                Vector3 a = flank + axis * .19f;
                Vector3 b = flank - axis * .19f;
                mesh.Ribbon(a, tip, .104f, .104f, shadow, shadow, Vector3.forward);
                mesh.Ribbon(tip, b, .104f, .104f, shadow, shadow, Vector3.forward);
                mesh.Ribbon(a, tip, .048f, .052f, chalk, chalk, Vector3.forward);
                mesh.Ribbon(tip, b, .052f, .048f, chalk, chalk, Vector3.forward);
            }
            mesh.Ribbon(axis * .31f, -axis * .06f, .158f, .123f, shadow, shadow, Vector3.forward);
            mesh.Ribbon(axis * .30f, -axis * .055f, .081f, .066f, chalk, chalk, Vector3.forward);
            mesh.Stamp(-axis * .20f, Vector3.right * .070f, axis * .065f, shadow, AttackEffectMesh.Brush.Flat);
            mesh.Stamp(-axis * .20f, Vector3.right * .041f, axis * .039f, chalk, AttackEffectMesh.Brush.Flat);
            mesh.Upload();
        }

        private void HideEnvironmentAmbushWarning()
        {
            if (environmentAmbushShownAt < 0f)
                return;
            environmentAmbushShownAt = -1f;
            environmentAmbushMarker?.Hide();
        }
    }
}
