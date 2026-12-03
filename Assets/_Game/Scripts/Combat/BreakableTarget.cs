using FamilyPortrait.Audio;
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

        private void Awake()
        {
            health = GetComponent<Health>();
            if (broken != null)
                broken.SetActive(false);
        }

        private void OnEnable() => health.Died += Break;
        private void OnDisable() => health.Died -= Break;

        private void Break(Health _)
        {
            Stage02Audio.Active?.PlayBreak(transform.position);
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
