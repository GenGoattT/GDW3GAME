using UnityEngine;

namespace Project.Combat
{
    // anything that can be shot
    public interface IDamageable
    {
        bool IsDead { get; }
        void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection);
    }
}
