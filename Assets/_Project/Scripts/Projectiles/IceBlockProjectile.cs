using Project.Audio;
using UnityEngine;
using Project.Combat;

namespace Project.Enemies
{
    // ice block the giant throws at the player
    public class IceBlockProjectile : MonoBehaviour
    {
        public float damage = 30f;
        public float radius = 0.6f;
        public float lifetime = 8f;
        public float spinSpeed = 180f;
        public LayerMask hitMask = ~0;
        public GameObject shatterEffect;

        private Vector3 velocity;
        private Vector3 gravity;
        private Vector3 spinAxis;
        private Transform owner;
        private bool launched;

        // attached to the giant's hand before the throw
        public void Hold(Transform parent)
        {
            launched = false;
            transform.SetParent(parent, true);
        }

        // throw it with an arc
        public void Launch(Vector3 initialVelocity, Vector3 gravityVector, Transform thrower)
        {
            transform.SetParent(null, true);
            velocity = initialVelocity;
            gravity = gravityVector;
            owner = thrower;
            spinAxis = Random.onUnitSphere;
            launched = true;
            Destroy(gameObject, lifetime);
        }

        // move with gravity and check for hits
        void Update()
        {
            if (!launched) return;

            float dt = Time.deltaTime;
            velocity += gravity * dt;
            Vector3 step = velocity * dt;
            float distance = step.magnitude;

            if (distance > 0.0001f && TryFindHit(step / distance, distance, out RaycastHit hit))
            {
                Impact(hit);
                return;
            }

            transform.position += step;
            transform.Rotate(spinAxis, spinSpeed * dt, Space.World);
        }

        // spherecast along the path, ignores the thrower and other enemies
        private bool TryFindHit(Vector3 direction, float distance, out RaycastHit best)
        {
            best = default;
            bool found = false;
            float nearest = float.MaxValue;

            RaycastHit[] hits = Physics.SphereCastAll(transform.position, radius, direction, distance, hitMask, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (owner != null && hit.transform.IsChildOf(owner)) continue;
                if (hit.collider.GetComponentInParent<BaseEnemy>() != null) continue;
                if (hit.distance >= nearest) continue;

                nearest = hit.distance;
                best = hit;
                found = true;
            }

            return found;
        }

        // damage whatever it hit and shatter
        private void Impact(RaycastHit hit)
        {
            IDamageable dmg = hit.collider.GetComponentInParent<IDamageable>();
            if (dmg != null && !dmg.IsDead)
                dmg.TakeDamage(damage, hit.point, velocity.normalized);

            if (shatterEffect != null)
                Instantiate(shatterEffect, hit.point, Quaternion.LookRotation(hit.normal));

            GameAudio.Play(SfxId.IceShatter, hit.point);

            Destroy(gameObject);
        }
    }
}
