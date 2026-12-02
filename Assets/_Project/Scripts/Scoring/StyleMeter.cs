using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scoring
{
    // the style system
    // heat fills up the rank, different kill types grow the braid (combo)
    // and taking damage cuts it
    public class StyleMeter
    {
        private readonly ScoringConfig config;
        private readonly int tierCount;
        private readonly HashSet<Deed> braid = new HashSet<Deed>();
        private readonly Queue<Deed> recent = new Queue<Deed>();

        private float heat;
        private float graceTimer;

        public event Action<int> Promoted;
        public event Action<int> Demoted;
        public event Action<int> BraidGrew;
        public event Action<int> BraidCut;

        public StyleMeter(ScoringConfig config, int tierCount)
        {
            this.config = config;
            this.tierCount = Mathf.Max(1, tierCount);
        }

        public int Renown { get; private set; }
        public int Tier { get; private set; }
        public int PeakTier { get; private set; }
        public int LongestBraid { get; private set; }
        public int Strands { get { return braid.Count; } }
        public float TierFill { get { return Mathf.Clamp01(heat - Tier); } }
        public bool IsCold { get { return heat <= 0f; } }
        public float Multiplier { get { return config.TierMultiplier(Tier) + Strands * config.MultiplierPerStrand; } }

        // points for a kill, less if you keep doing the same move
        public int AwardKill(Deed method, int baseRenown, out bool isRepeat)
        {
            int repeats = 0;
            foreach (Deed deed in recent)
            {
                if (deed == method) repeats++;
            }

            isRepeat = repeats > 0;
            recent.Enqueue(method);
            while (recent.Count > config.RepeatMemory) recent.Dequeue();

            if (braid.Count < config.MaxStrands && braid.Add(method))
            {
                LongestBraid = Mathf.Max(LongestBraid, braid.Count);
                if (BraidGrew != null) BraidGrew.Invoke(braid.Count);
            }

            return Award(Mathf.RoundToInt(baseRenown * config.RepeatScale(repeats)));
        }

        public int Award(int baseRenown)
        {
            int gained = Mathf.RoundToInt(baseRenown * Multiplier);
            Renown += gained;
            AddHeat(baseRenown);
            return gained;
        }

        public void AddHeat(float amount)
        {
            if (amount <= 0f) return;

            graceTimer = config.DecayGrace;
            heat = Mathf.Min(tierCount, heat + amount / config.HeatPerTier);

            int reached = Mathf.Min(tierCount - 1, Mathf.FloorToInt(heat));
            if (reached <= Tier) return;

            heat = Mathf.Min(tierCount, Mathf.Max(heat, reached + config.PromotionHeadroom));
            Tier = reached;
            PeakTier = Mathf.Max(PeakTier, Tier);
            if (Promoted != null) Promoted.Invoke(Tier);
        }

        // getting hurt loses heat and cuts the braid
        public void TakeWound(float damage)
        {
            LoseHeat(damage * config.TiersLostPerDamage);
            CutBraid();
        }

        // heat slowly drains over time
        public void Tick(float deltaTime)
        {
            if (graceTimer > 0f)
            {
                graceTimer -= deltaTime;
                return;
            }

            if (heat > 0f) LoseHeat(config.DecayFor(Tier, tierCount) * deltaTime);
        }

        // lose heat and rank down if needed
        private void LoseHeat(float amount)
        {
            heat = Mathf.Max(0f, heat - amount);

            int reached = Mathf.Min(tierCount - 1, Mathf.FloorToInt(heat));
            if (reached < Tier)
            {
                Tier = reached;
                if (Demoted != null) Demoted.Invoke(Tier);
            }

            if (heat <= 0f) CutBraid();
        }

        private void CutBraid()
        {
            int lost = braid.Count;
            if (lost == 0) return;

            braid.Clear();
            if (BraidCut != null) BraidCut.Invoke(lost);
        }
    }
}
