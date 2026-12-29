using FamilyPortrait.Audio;
using FamilyPortrait.Controls;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health))]
    public sealed class BreakableTarget : MonoBehaviour
    {
        [SerializeField] private GameObject intact;
        [SerializeField] private GameObject broken;
        [SerializeField] private Collider obstruction;
        private Health health;
        private AudioClip recordedBreak;
        private bool authoredDebris;
        internal event System.Action BrokenForCheckpoint;
        internal bool CheckpointBroken { get; private set; }

        internal void ConfigureVisuals(GameObject whole, GameObject shards, Collider surface)
        {
            intact = whole;
            broken = shards;
            obstruction = surface;
            if (broken != null)
                broken.SetActive(CheckpointBroken);
        }

        // Only props with an authored material-specific cue opt out of the
        // existing recorded wood crack. Checkpoint restore never plays a cue.
        internal void ConfigureRecordedBreak(AudioClip clip) => recordedBreak = clip;
        internal void UseAuthoredDebris() => authoredDebris = true;

        internal void RestoreCheckpointBroken()
        {
            CheckpointBroken = true;
            if (health == null)
                health = GetComponent<Health>();
            health.RestoreCheckpoint(health.Max, 0f, 0f);
            ApplyBrokenVisual();
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            if (CheckpointBroken)
                ApplyBrokenVisual();
            else if (broken != null)
                broken.SetActive(false);
        }

        private void OnEnable() => health.Died += Break;
        private void OnDisable() => health.Died -= Break;

        private void Break(Health _)
        {
            CheckpointBroken = true;
            if (recordedBreak != null)
                Stage02Audio.Active?.PlayRecordedBreak(recordedBreak, obstruction != null ? obstruction.bounds.center : transform.position);
            else
                Stage02Audio.Active?.PlayBreak(transform.position);
            if (Stage02Audio.Active != null)
                GameControls.Rumble(.16f, .33f, .088f);
            // Use the physical prop's bounds rather than its authoring pivot, often
            // on the floor or in a neighboring wall. Restore never plays live effects.
            Bounds bounds = obstruction != null ? obstruction.bounds : default;
            if (bounds.size.sqrMagnitude < .0001f)
                bounds = new Bounds(transform.position + Vector3.up * .32f, Vector3.one * .55f);
            var viewOrigin = new Vector3(bounds.center.x, Mathf.Max(bounds.min.y + .14f, bounds.center.y - .30f),
                bounds.center.z);
            if (!authoredDebris) RoomInteractionAccent.Emit(transform.parent, viewOrigin, RoomInteractionAccent.Kind.Debris,
                Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * .68f, .34f, .98f));
            ApplyBrokenVisual();
            BrokenForCheckpoint?.Invoke();
        }

        private void ApplyBrokenVisual()
        {
            if (intact == null && broken == null)
            {
                gameObject.SetActive(false);
                return;
            }

            if (intact != null)
                intact.SetActive(false);
            if (broken != null)
                broken.SetActive(true);
            if (obstruction != null)
                obstruction.enabled = false;
        }
    }
}
