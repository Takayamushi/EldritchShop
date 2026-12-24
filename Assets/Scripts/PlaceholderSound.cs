using System;
using UnityEngine;

namespace EldritchShop
{
    /// <summary>Makes short sounds from a formula, until there are recorded ones.</summary>
    public static class PlaceholderSound
    {
        private const int SampleRate = 44100;

        /// <param name="wave">The sound's value, from -1 to 1, at a time in seconds. The caller destroys the clip.</param>
        public static AudioClip Create(string name, float seconds, Func<double, double> wave)
        {
            var samples = new float[(int)(SampleRate * seconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                double time = (double)i / SampleRate;

                // Short fades at both ends prevent clicks.
                double fade = Math.Min(1.0, Math.Min(time, seconds - time) / 0.005);
                samples[i] = (float)(wave(time) * fade);
            }

            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>A soft bell at one pitch.</summary>
        public static AudioClip CreateBell(string name, double frequency) => Create(name, 0.4f, time =>
            Bell(frequency, time));

        /// <summary>A bell that comes back twice, fainter each time.</summary>
        public static AudioClip CreateEcho(string name, double frequency) => Create(name, 0.9f, time =>
            Bell(frequency, time) + 0.4 * Bell(frequency, time - 0.22) + 0.16 * Bell(frequency, time - 0.44));

        private static double Bell(double frequency, double time) => time < 0 ? 0 :
            (Math.Sin(2 * Math.PI * frequency * time) + 0.3 * Math.Sin(4 * Math.PI * frequency * time))
            * Math.Exp(-time * 9) * 0.6;
    }
}
