using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scoring
{
    // all the score numbers in one asset so they are easy to tweak
    [CreateAssetMenu(menuName = "Stories End/Scoring/Scoring Config", fileName = "ScoringConfig")]
    public class ScoringConfig : ScriptableObject
    {
        public const string ResourcePath = "Scoring/ScoringConfig";

        [Serializable]
        public class Level
        {
            public string sceneName;
            public string displayName = "UNNAMED";
            public WorldTheme theme;
            public string nextScene;
            public bool playTitleDrop;
            [Header("Full thread at gold, nothing at the other end")]
            public float goldTime = 180f;
            public float slowTime = 600f;
            public int goldRenown = 3000;
            public float goldWounds = 10f;
            public float worstWounds = 100f;
        }

        [Serializable]
        public class DeedValue
        {
            public Deed deed;
            public int renown = 50;
        }

        [Header("Levels")]
        [SerializeField] private Level fallbackLevel = new Level();
        [SerializeField] private List<Level> levels = new List<Level>();

        [Header("Deeds")]
        [SerializeField] private List<DeedValue> deedValues = new List<DeedValue>();
        [SerializeField] private int defaultDeedValue = 50;
        [SerializeField] private float multiKillWindow = 1.5f;
        [SerializeField] private float quickSwapWindow = 1.5f;
        [SerializeField] private float longRange = 30f;
        [SerializeField] private float pointBlankRange = 4f;
        [SerializeField, Range(0f, 1f)] private float lastStandHealth = 0.3f;

        [Header("Heat")]
        [SerializeField] private float heatPerTier = 240f;
        [SerializeField] private float heatPerDamage = 1f;
        [SerializeField] private float maxDamageCounted = 30f;
        [SerializeField] private float promotionHeadroom = 0.25f;
        [SerializeField] private float decayGrace = 2.5f;
        [SerializeField] private Vector2 decayPerSecond = new Vector2(0.08f, 0.22f);
        [SerializeField] private float tiersLostPerDamage = 0.03f;

        [Header("Multiplier")]
        [SerializeField] private float[] tierMultipliers = { 1f, 1.25f, 1.5f, 2f, 2.5f, 3f };
        [SerializeField] private int maxStrands = 5;
        [SerializeField] private float multiplierPerStrand = 0.2f;

        [Header("Repeats")]
        [SerializeField] private int repeatMemory = 5;
        [SerializeField, Range(0f, 1f)] private float repeatFalloff = 0.7f;
        [SerializeField, Range(0f, 1f)] private float minRepeatScale = 0.25f;

        [Header("Verdict")]
        [SerializeField] private float[] verdictThresholds = { 0f, 0.3f, 0.5f, 0.68f, 0.85f, 0.999f };
        [SerializeField] private float deathPenalty = 0.06f;
        [SerializeField] private float maxDeathPenalty = 0.3f;

        public float MultiKillWindow { get { return multiKillWindow; } }
        public float QuickSwapWindow { get { return quickSwapWindow; } }
        public float LongRange { get { return longRange; } }
        public float PointBlankRange { get { return pointBlankRange; } }
        public float LastStandHealth { get { return lastStandHealth; } }
        public float HeatPerTier { get { return Mathf.Max(1f, heatPerTier); } }
        public float HeatPerDamage { get { return heatPerDamage; } }
        public float MaxDamageCounted { get { return maxDamageCounted; } }
        public float PromotionHeadroom { get { return promotionHeadroom; } }
        public float DecayGrace { get { return decayGrace; } }
        public float TiersLostPerDamage { get { return tiersLostPerDamage; } }
        public int MaxStrands { get { return Mathf.Max(1, maxStrands); } }
        public float MultiplierPerStrand { get { return multiplierPerStrand; } }
        public int RepeatMemory { get { return Mathf.Max(1, repeatMemory); } }

        // settings for a level by scene name
        public Level FindLevel(string sceneName)
        {
            foreach (Level level in levels)
            {
                if (level.sceneName == sceneName && level.theme != null) return level;
            }
            return fallbackLevel;
        }

        // points for a deed
        public int ValueOf(Deed deed)
        {
            foreach (DeedValue entry in deedValues)
            {
                if (entry.deed == deed) return entry.renown;
            }
            return defaultDeedValue;
        }

        // higher ranks give more points
        public float TierMultiplier(int tier)
        {
            if (tierMultipliers.Length == 0) return 1f;
            return tierMultipliers[Mathf.Clamp(tier, 0, tierMultipliers.Length - 1)];
        }

        // higher ranks drain faster
        public float DecayFor(int tier, int tierCount)
        {
            float k = tierCount > 1 ? tier / (tierCount - 1f) : 0f;
            return Mathf.Lerp(decayPerSecond.x, decayPerSecond.y, k);
        }

        // less points for doing the same thing over and over
        public float RepeatScale(int repeats)
        {
            return Mathf.Max(minRepeatScale, Mathf.Pow(repeatFalloff, repeats));
        }

        public float DeathPenalty(int deaths)
        {
            return Mathf.Min(maxDeathPenalty, deaths * deathPenalty);
        }

        // final grade from the overall score
        public int VerdictFor(float overall, int verdictCount)
        {
            int result = 0;
            int count = Mathf.Min(verdictCount, verdictThresholds.Length);
            for (int i = 0; i < count; i++)
            {
                if (overall >= verdictThresholds[i]) result = i;
            }
            return result;
        }
    }
}
