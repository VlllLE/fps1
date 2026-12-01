using UnityEngine;

namespace FpsTactical
{
    /// <summary>The short rising sting of the ACED popup, generated in code like the bomb beeps (no audio asset).</summary>
    public static class TacticalAcedSting
    {
        public const int SampleRate = 22050;
        public const float Seconds = 0.9f;
        public const float Volume = 0.7f;

        private static readonly float[] Notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        private static AudioClip clip;

        /// <summary>Stings played so far (tests).</summary>
        public static int PlayCount { get; private set; }

        public static AudioClip GetClip()
        {
            if (clip != null)
                return clip;

            int samples = Mathf.CeilToInt(SampleRate * Seconds);
            float[] data = Generate(samples);
            clip = AudioClip.Create("TacticalAcedSting", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }

        public static float[] Generate(int samples)
        {
            var data = new float[samples];
            float noteLength = 0.11f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                int note = Mathf.Min(Notes.Length - 1, Mathf.FloorToInt(t / noteLength));
                float local = t - note * noteLength;
                float freq = Notes[note];
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.25f;
                float attack = Mathf.Clamp01(local / 0.006f);
                bool last = note == Notes.Length - 1;
                float decay = last ? Mathf.Exp(-(t - noteLength * (Notes.Length - 1)) * 4.5f) : Mathf.Exp(-local * 14f);
                data[i] = tone * attack * decay * 0.8f;
            }

            return data;
        }

        public static void Play(AudioSource source)
        {
            PlayCount++;
            if (source != null)
                source.PlayOneShot(GetClip(), Volume);
        }
    }
}
