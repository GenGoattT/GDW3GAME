using UnityEngine;

namespace Project.Combat
{
    // what caused a hit, used by the scoring to give different points
    public enum HitSource
    {
        None = 0,
        Pistol = 1,
        ShardThrow = 2,
        ShardZip = 3,
        Shotgun = 4,
        Stake = 5,
        SnapWall = 6,
        SnapCollide = 7,
        Constrict = 8,
        Tripwire = 9
    }

    // remembers what weapon is doing damage right now so the score system can read it
    public static class HitContext
    {
        public static HitSource Current { get; private set; }

        // same as normal TakeDamage but tags the hit with a source
        public static void TakeDamage(this IDamageable target, float amount, Vector3 point, Vector3 direction, HitSource source)
        {
            HitSource previous = Current;
            Current = source;

            try
            {
                target.TakeDamage(amount, point, direction);
            }
            finally
            {
                Current = previous;
            }
        }

        // reset when play mode starts
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = HitSource.None;
        }
    }
}
