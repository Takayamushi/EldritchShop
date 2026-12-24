using System;
using UnityEngine;

namespace EldritchShop.Rhythm
{
    /// <summary>
    /// Plays a track and is the only source of beat times. Time comes from the audio playback,
    /// so beats stay in step with the music whatever the frame rate does.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(AudioSource))]
    public sealed class BeatClock : MonoBehaviour
    {
        private const double LeadInSeconds = 1.0;
        private const double ResyncThreshold = 0.1;
        private const double SmoothingPerSecond = 2.0;

        [SerializeField] private TrackData track;
        [SerializeField] private RhythmSettings settings;

        private AudioSource source;
        private AudioClip clip;
        private double startDspTime;
        private double dspMinusRealtime;
        private double lastRealtime;
        private int lastAnnouncedBeat;
        private int lastAnnouncedMiddle;

        /// <summary>Raised on the frame each beat is reached.</summary>
        public event Action<int> BeatReached;

        /// <summary>Raised halfway from a beat to the next, with the number of the beat before.</summary>
        public event Action<int> MiddleReached;

        /// <summary>Raised when a track starts, or restarts with another BPM.</summary>
        public event Action Started;

        public event Action Stopped;

        public bool IsRunning { get; private set; }
        public BeatMap Map { get; private set; }

        /// <summary>Starts from the settings asset. Changing it here does not change the asset.</summary>
        public float WindowFraction { get; set; }

        /// <summary>True when the track has no audio file, so something else has to make the beat heard.</summary>
        public bool NeedsMetronome => IsRunning && clip == null;

        /// <summary>Current position in beats, with a fraction.</summary>
        public double CurrentBeat => Map.BeatAt(TrackTimeAt(Time.realtimeSinceStartupAsDouble));

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            WindowFraction = settings.WindowFraction;
        }

        private void Start() => Play(track.Clip, track.BeatMap);

        public void Play(TrackData newTrack) => Play(newTrack.Clip, newTrack.BeatMap);

        public void Play(AudioClip newClip, BeatMap map)
        {
            clip = newClip;
            Map = map;
            startDspTime = AudioSettings.dspTime + LeadInSeconds;
            lastRealtime = Time.realtimeSinceStartupAsDouble;
            dspMinusRealtime = AudioSettings.dspTime - lastRealtime;
            lastAnnouncedBeat = -1;
            lastAnnouncedMiddle = -1;

            source.Stop();
            source.clip = clip;
            source.loop = true;
            if (clip != null)
                source.PlayScheduled(startDspTime);

            IsRunning = true;
            Started?.Invoke();
        }

        /// <summary>Silences the track and the beat until the next Play.</summary>
        public void Stop()
        {
            source.Stop();
            IsRunning = false;
            Stopped?.Invoke();
        }

        /// <summary>Judges an input by the time it was pressed, on the Time.realtimeSinceStartup timeline.</summary>
        public BeatJudgement Judge(double inputRealtime) =>
            BeatJudge.Judge(Map, TrackTimeAt(inputRealtime - settings.InputDelay), WindowFraction);

        /// <summary>The audio time at which a beat of a track without an audio file is heard.</summary>
        public double DspTimeOfBeat(int beat) => startDspTime + Map.TimeOfBeat(beat);

        private double TrackTimeAt(double realtime)
        {
            double elapsed = realtime + dspMinusRealtime - startDspTime;
            if (clip == null || elapsed < 0)
                return elapsed;

            return elapsed % ((double)clip.samples / clip.frequency);
        }

        private void Update()
        {
            if (!IsRunning)
                return;

            SyncToAudio();

            double currentBeat = CurrentBeat;

            // First, because a slow frame can reach both at once.
            int middle = (int)Math.Floor(currentBeat - 0.5);
            if (middle != lastAnnouncedMiddle)
            {
                lastAnnouncedMiddle = middle;
                if (middle >= 0)
                    MiddleReached?.Invoke(middle);
            }

            int beat = (int)Math.Floor(currentBeat);
            if (beat == lastAnnouncedBeat)
                return;

            lastAnnouncedBeat = beat;
            if (beat >= 0)
                BeatReached?.Invoke(beat);
        }

        /// <summary>
        /// The audio time moves in steps of one audio buffer, too coarse to judge an input with.
        /// Following its average distance from the smooth real time gives a precise time that cannot drift.
        /// </summary>
        private void SyncToAudio()
        {
            double realtime = Time.realtimeSinceStartupAsDouble;
            double error = AudioSettings.dspTime - realtime - dspMinusRealtime;

            // A large gap means that playback stopped for a while, such as on a pause.
            if (Math.Abs(error) > ResyncThreshold)
                dspMinusRealtime += error;
            else
                dspMinusRealtime += error * (1.0 - Math.Exp(-SmoothingPerSecond * (realtime - lastRealtime)));

            lastRealtime = realtime;
        }
    }
}
