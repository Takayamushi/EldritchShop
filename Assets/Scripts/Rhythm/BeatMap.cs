using System;

namespace EldritchShop.Rhythm
{
    /// <summary>Converts between track time in seconds and beats. Beat 0 is the first beat of the track.</summary>
    public readonly struct BeatMap
    {
        public BeatMap(double bpm, double firstBeatTime)
        {
            if (!(bpm > 0))
                throw new ArgumentOutOfRangeException(nameof(bpm), bpm, "BPM must be above zero.");

            Bpm = bpm;
            FirstBeatTime = firstBeatTime;
        }

        public double Bpm { get; }
        public double FirstBeatTime { get; }
        public double SecondsPerBeat => 60.0 / Bpm;

        /// <summary>Position in beats, with a fraction. Negative before the first beat.</summary>
        public double BeatAt(double trackTime) => (trackTime - FirstBeatTime) / SecondsPerBeat;

        public double TimeOfBeat(int beat) => FirstBeatTime + beat * SecondsPerBeat;

        public int NearestBeat(double trackTime) => (int)Math.Floor(BeatAt(trackTime) + 0.5);
    }
}
