using System;
using Project.Combat;
using Project.Enemies;
using UnityEngine;

namespace Project.Scoring
{
    // info about one hit on an enemy
    public struct HitReport
    {
        public readonly BaseEnemy Enemy;
        public readonly HitSource Source;
        public readonly Vector3 Point;
        public readonly float Damage;

        public HitReport(BaseEnemy enemy, HitSource source, Vector3 point, float damage)
        {
            Enemy = enemy;
            Source = source;
            Point = point;
            Damage = damage;
        }
    }

    // enemies report hits and kills here and the score system listens
    public static class CombatFeed
    {
        public static event Action<HitReport> Hit;
        public static event Action<HitReport> Killed;
        public static event Action ArenaCleared;

        public static void RaiseHit(HitReport report) { Hit?.Invoke(report); }

        public static void RaiseKilled(HitReport report) { Killed?.Invoke(report); }

        public static void RaiseArenaCleared() { ArenaCleared?.Invoke(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Hit = null;
            Killed = null;
            ArenaCleared = null;
        }
    }
}
