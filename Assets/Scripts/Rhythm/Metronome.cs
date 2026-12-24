using System;
using UnityEngine;

namespace EldritchShop.Rhythm
{
    /// <summary>Plays a click on each beat of a track that has no audio file.</summary>
    [RequireComponent(typeof(BeatClock))]
    public sealed class Metronome : MonoBehaviour
    {
        private const double ScheduleAheadSeconds = 0.25;
        private const int SourceCount = 4;
        private const int BeatsPerBar = 4;

        [SerializeField] private LookAndSoundData look;

        private readonly AudioSource[] sources = new AudioSource[SourceCount];
        private BeatClock clock;
        private AudioClip accentClick;
        private AudioClip click;
        private int nextBeat;

        private void Awake()
        {
            clock = GetComponent<BeatClock>();
            accentClick = CreateClick("Metronome accent", 1760f);
            click = CreateClick("Metronome click", 1175f);

            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }

        private void OnEnable()
        {
            clock.Started += Restart;
            clock.Stopped += Restart;
        }

        private void OnDisable()
        {
            clock.Started -= Restart;
            clock.Stopped -= Restart;
            Restart();
        }

        private void OnDestroy()
        {
            Destroy(accentClick);
            Destroy(click);
        }

        private void Restart()
        {
            nextBeat = 0;
            foreach (AudioSource source in sources)
            {
                if (source != null)
                    source.Stop();
            }
        }

        private void Update()
        {
            if (!clock.NeedsMetronome)
                return;

            double now = AudioSettings.dspTime;

            // After a freeze, skip the beats that were missed instead of playing them all at once.
            while (clock.DspTimeOfBeat(nextBeat) < now)
                nextBeat++;

            while (clock.DspTimeOfBeat(nextBeat) < now + ScheduleAheadSeconds)
            {
                AudioSource source = sources[nextBeat % sources.Length];
                source.clip = nextBeat % BeatsPerBar == 0 ? accentClick : click;
                source.volume = look.MetronomeVolume;
                source.PlayScheduled(clock.DspTimeOfBeat(nextBeat));
                nextBeat++;
            }
        }

        private static AudioClip CreateClick(string clipName, float frequency)
        {
            const int sampleRate = 44100;
            const float length = 0.05f;

            var samples = new float[(int)(sampleRate * length)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                samples[i] = (float)(Math.Sin(2 * Math.PI * frequency * time) * Math.Exp(-time * 90));
            }

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
