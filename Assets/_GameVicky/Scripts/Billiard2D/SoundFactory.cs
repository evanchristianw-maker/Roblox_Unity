using UnityEngine;

namespace Billiard2D
{
    /// <summary>Efek suara dibuat prosedural, jadi tidak butuh file audio.</summary>
    public static class SoundFactory
    {
        static System.Random rng = new System.Random(7);

        static float Noise()
        {
            return (float)(rng.NextDouble() * 2.0 - 1.0);
        }

        static AudioClip Make(string name, float dur, System.Func<float, float> f)
        {
            int rate = 44100;
            int n = (int)(rate * dur);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                d[i] = Mathf.Clamp(f(t), -1f, 1f);
            }
            AudioClip c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }

        public static AudioClip BallHit()
        {
            return Make("ball", 0.14f, t =>
                Mathf.Sin(2f * Mathf.PI * 3100f * t) * Mathf.Exp(-t * 70f) * 0.6f +
                Mathf.Sin(2f * Mathf.PI * 1700f * t) * Mathf.Exp(-t * 45f) * 0.4f +
                Noise() * Mathf.Exp(-t * 180f) * 0.4f);
        }

        public static AudioClip Cushion()
        {
            return Make("cushion", 0.25f, t =>
                Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 28f) * 0.9f +
                Noise() * Mathf.Exp(-t * 90f) * 0.35f);
        }

        public static AudioClip Pocket()
        {
            return Make("pocket", 0.6f, t =>
                Noise() * Mathf.Exp(-t * 8f) * 0.25f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 22f * t)) +
                Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 10f) * 0.5f);
        }

        public static AudioClip CueHit()
        {
            return Make("cue", 0.1f, t =>
                Mathf.Sin(2f * Mathf.PI * 1100f * t) * Mathf.Exp(-t * 55f) * 0.6f +
                Noise() * Mathf.Exp(-t * 140f) * 0.7f);
        }
    }
}
