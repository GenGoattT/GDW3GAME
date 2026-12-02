using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scoring
{
    // decoration style for each world
    public enum Ornament
    {
        Knotwork = 0,
        Meander = 1
    }

    // the three things the results judge: score, time and damage taken
    public enum FateThread
    {
        Renown = 0,
        Time = 1,
        Wounds = 2
    }

    // colours, names and art for each world (norse/greek) used by the score UI
    [CreateAssetMenu(menuName = "Stories End/Scoring/World Theme", fileName = "WorldTheme")]
    public class WorldTheme : ScriptableObject
    {
        [Serializable]
        public class Tier
        {
            public string name;
            public Color color = Color.white;
            public Sprite glyph;
        }

        [Serializable]
        public class Verdict
        {
            public string name;
            public string epitaph;
            public Color color = Color.white;
            public Sprite glyph;
            [Min(1)] public int strokes = 1;
        }

        [Serializable]
        public class Judge
        {
            public string name;
            public string craft;
            public FateThread thread;
            public Color color = Color.white;
        }

        [Serializable]
        public class DeedLabel
        {
            public Deed deed;
            public string label;
        }

        [Header("Words")]
        [SerializeField] private string renownLabel = "RENOWN";
        [SerializeField] private string resultsHeading = "THE NORNS WEAVE YOUR FATE";
        [SerializeField] private string braidCutLabel = "THREADS CUT";

        [Header("Look")]
        [SerializeField] private Ornament ornament = Ornament.Knotwork;
        [SerializeField] private Color accent = new Color(0.55f, 0.82f, 1f);
        [SerializeField] private Color backdrop = new Color(0.02f, 0.03f, 0.06f, 0.95f);
        [SerializeField] private Color threadColor = new Color(1f, 0.8f, 0.42f);
        [SerializeField] private Color cutColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField] private float particleGravity = -500f;
        [SerializeField] private float particleAspect = 2.2f;

        [Header("Art")]
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Material backdropMaterial;

        [Header("Ranks, lowest first")]
        [SerializeField] private List<Tier> tiers = new List<Tier>();
        [SerializeField] private List<Verdict> verdicts = new List<Verdict>();
        [SerializeField] private List<Judge> judges = new List<Judge>();
        [SerializeField] private List<DeedLabel> deedLabels = new List<DeedLabel>();

        private Dictionary<Deed, string> labelLookup;

        public string RenownLabel { get { return renownLabel; } }
        public string ResultsHeading { get { return resultsHeading; } }
        public string BraidCutLabel { get { return braidCutLabel; } }
        public Ornament Ornament { get { return ornament; } }
        public Color Accent { get { return accent; } }
        public Color Backdrop { get { return backdrop; } }
        public Color ThreadColor { get { return threadColor; } }
        public Sprite RingSprite { get { return ringSprite; } }
        public Material BackdropMaterial { get { return backdropMaterial; } }
        public Color CutColor { get { return cutColor; } }
        public float ParticleGravity { get { return particleGravity; } }
        public float ParticleAspect { get { return particleAspect; } }
        public IReadOnlyList<Tier> Tiers { get { return tiers; } }
        public IReadOnlyList<Verdict> Verdicts { get { return verdicts; } }
        public IReadOnlyList<Judge> Judges { get { return judges; } }
        public bool IsValid { get { return tiers.Count > 0 && verdicts.Count > 0 && judges.Count > 0; } }

        // display name for a deed in this world
        public string Label(Deed deed)
        {
            if (labelLookup == null)
            {
                labelLookup = new Dictionary<Deed, string>();
                foreach (DeedLabel entry in deedLabels) labelLookup[entry.deed] = entry.label;
            }

            return labelLookup.TryGetValue(deed, out string label) ? label : deed.ToString().ToUpperInvariant();
        }

        void OnValidate()
        {
            labelLookup = null;
        }
    }
}
