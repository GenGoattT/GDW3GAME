using System.Collections.Generic;
using UnityEngine;

namespace Project.Dialogue
{
    // generates the little talking blip sounds so we dont need voice clips
    public static class DialogueBabble
    {
        private const int SampleRate = 22050;
        private const int SyllableCount = 14;

        private static readonly Vector2[] vowels =
        {
            new Vector2(800f, 1200f),
            new Vector2(500f, 1900f),
            new Vector2(300f, 2300f),
            new Vector2(520f, 900f),
            new Vector2(330f, 800f),
            new Vector2(650f, 1650f)
        };

        private static readonly Dictionary<int, AudioClip[]> cache = new Dictionary<int, AudioClip[]>();

        // a set of blips for a voice pitch
        public static AudioClip[] For(float baseHz, float grit)
        {
            int key = Mathf.RoundToInt(baseHz) * 1000 + Mathf.RoundToInt(grit * 100f);
            if (cache.TryGetValue(key, out AudioClip[] clips) && clips[0] != null) return clips;

            clips = new AudioClip[SyllableCount];
            System.Random rng = new System.Random(key);
            for (int i = 0; i < SyllableCount; i++)
            {
                clips[i] = MakeSyllable(rng, baseHz, grit, i);
            }

            cache[key] = clips;
            return clips;
        }

        // random blip that isnt the same as last time
        public static AudioClip Pick(AudioClip[] clips, ref int last)
        {
            if (clips == null || clips.Length == 0) return null;
            int next = Random.Range(0, clips.Length);
            if (next == last) next = (next + 1) % clips.Length;
            last = next;
            return clips[next];
        }

        // makes one blip sound in code
        private static AudioClip MakeSyllable(System.Random rng, float baseHz, float grit, int index)
        {
            float length = 0.055f + (float)rng.NextDouble() * 0.045f;
            int samples = Mathf.CeilToInt(length * SampleRate);
            float[] data = new float[samples];

            Vector2 vowel = vowels[rng.Next(vowels.Length)];
            float pitch = baseHz * (0.88f + (float)rng.NextDouble() * 0.3f);
            float glide = ((float)rng.NextDouble() - 0.5f) * 0.25f;
            bool hasConsonant = rng.NextDouble() > 0.35;
            float consonantLength = 0.008f + (float)rng.NextDouble() * 0.012f;

            int harmonics = Mathf.Clamp(Mathf.FloorToInt(4000f / pitch), 4, 24);
            float[] gains = new float[harmonics];
            for (int h = 0; h < harmonics; h++)
            {
                float f = pitch * (h + 1);
                gains[h] = Resonance(f, vowel.x, 110f) + Resonance(f, vowel.y, 160f) * 0.7f + 0.04f;
            }

            float phase = 0f;
            float noise = 0f;
            float peak = 0.0001f;

            for (int s = 0; s < samples; s++)
            {
                float t = s / (float)SampleRate;
                float k = t / length;
                float hz = pitch * (1f + glide * k);
                phase += hz / SampleRate;
                if (phase > 1f) phase -= 1f;

                float voice = 0f;
                for (int h = 0; h < harmonics; h++)
                {
                    voice += Mathf.Sin(phase * (h + 1) * Mathf.PI * 2f) * gains[h];
                }

                float white = (float)rng.NextDouble() * 2f - 1f;
                noise = Mathf.Lerp(noise, white, 0.6f);

                float sample = voice;
                if (hasConsonant && t < consonantLength)
                {
                    float c = 1f - t / consonantLength;
                    sample = sample * (1f - c) + noise * c * 2.2f;
                }

                if (grit > 0f)
                {
                    float steps = Mathf.Lerp(64f, 6f, grit);
                    sample = Mathf.Round(sample * steps) / steps;
                }

                float attack = Mathf.Clamp01(t / 0.006f);
                float release = Mathf.Clamp01((length - t) / 0.025f);
                sample *= attack * release;

                data[s] = sample;
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }

            float scale = 0.6f / peak;
            for (int s = 0; s < samples; s++) data[s] *= scale;

            AudioClip clip = AudioClip.Create("Babble_" + index, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Resonance(float f, float center, float width)
        {
            float d = (f - center) / width;
            return 1f / (1f + d * d);
        }
    }
}
