using UnityEngine;

namespace Project.Scoring
{
    // the final numbers for a run and the grade for each
    public class RunResult
    {
        public WorldTheme Theme;
        public ScoringConfig.Level Level;
        public float Time;
        public float Wounds;
        public int Renown;
        public int Kills;
        public int EnemyTotal;
        public int Deaths;
        public int LongestBraid;
        public int PeakTier;

        public float Overall { get; private set; }
        public int VerdictIndex { get; private set; }
        public bool IsNewBest { get; private set; }

        public WorldTheme.Verdict Verdict => Theme.Verdicts[VerdictIndex];

        // score from 0 to 1 for one category
        public float Score(FateThread thread)
        {
            switch (thread)
            {
                case FateThread.Renown:
                    return Level.goldRenown > 0 ? Mathf.Clamp01(Renown / (float)Level.goldRenown) : 1f;
                case FateThread.Time:
                    return Falloff(Time, Level.goldTime, Level.slowTime);
                default:
                    return Falloff(Wounds, Level.goldWounds, Level.worstWounds);
            }
        }

        public string Describe(FateThread thread, float k)
        {
            switch (thread)
            {
                case FateThread.Renown: return Mathf.RoundToInt(Renown * k).ToString("N0");
                case FateThread.Time: return FormatTime(Time * k);
                default: return Mathf.RoundToInt(Wounds * k).ToString();
            }
        }

        public string MetricName(FateThread thread)
        {
            switch (thread)
            {
                case FateThread.Renown: return Theme.RenownLabel;
                case FateThread.Time: return "TIME";
                default: return "WOUNDS TAKEN";
            }
        }

        // work out all the grades
        public void Evaluate(ScoringConfig config)
        {
            float total = 0f;
            foreach (WorldTheme.Judge judge in Theme.Judges) total += Score(judge.thread);

            Overall = Mathf.Clamp01(total / Theme.Judges.Count - config.DeathPenalty(Deaths));
            VerdictIndex = config.VerdictFor(Overall, Theme.Verdicts.Count);
        }

        // save the best score with PlayerPrefs
        public void SaveBest(string sceneName)
        {
            string key = "Scoring.BestRenown." + sceneName;
            IsNewBest = Renown > PlayerPrefs.GetInt(key, 0);
            if (!IsNewBest) return;

            PlayerPrefs.SetInt(key, Renown);
            PlayerPrefs.Save();
        }

        // 1 at best, 0 at worst
        private static float Falloff(float value, float best, float worst)
        {
            if (value <= best) return 1f;
            return worst > best ? Mathf.Clamp01((worst - value) / (worst - best)) : 0f;
        }

        // mm:ss
        private static string FormatTime(float seconds)
        {
            int hundredths = Mathf.FloorToInt(seconds * 100f);
            return $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
        }
    }
}
