using Project.Combat;
using Project.Scoring;
using UnityEngine;

namespace Project.Player
{
    // ultrakill style healing - hurting enemies close to you gives health back
    // so playing aggressive keeps you alive instead of hiding
    [RequireComponent(typeof(Health))]
    public class BloodHeal : MonoBehaviour
    {
        [Tooltip("Part of the damage you deal that comes back as health.")]
        [Range(0f, 1f)] public float healFraction = 0.5f;
        [Tooltip("Full healing when the hit is this close.")]
        public float fullHealRange = 4f;
        [Tooltip("No healing past this distance.")]
        public float maxHealRange = 9f;
        [Tooltip("Most health one hit can give back.")]
        public float maxHealPerHit = 25f;

        private Health health;

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            CombatFeed.Hit += OnEnemyHit;
        }

        private void OnDisable()
        {
            CombatFeed.Hit -= OnEnemyHit;
        }

        // heal based on how close the hit was
        private void OnEnemyHit(HitReport hit)
        {
            if (health == null || health.IsDead) return;

            float dist = Vector3.Distance(transform.position, hit.Point);
            if (dist >= maxHealRange) return;

            float closeness = 1f - Mathf.InverseLerp(fullHealRange, maxHealRange, dist);
            float amount = Mathf.Min(hit.Damage * healFraction, maxHealPerHit) * closeness;
            if (amount > 0f) health.Heal(amount);
        }
    }
}
