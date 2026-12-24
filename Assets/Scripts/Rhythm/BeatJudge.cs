using System;

namespace EldritchShop.Rhythm
{
    public readonly struct BeatJudgement
    {
        public BeatJudgement(int beat, double offset, bool isOnBeat)
        {
            Beat = beat;
            Offset = offset;
            IsOnBeat = isOnBeat;
        }

        /// <summary>The beat closest to the input.</summary>
        public int Beat { get; }

        /// <summary>Seconds between the input and that beat. Negative is early, positive is late.</summary>
        public double Offset { get; }

        public bool IsOnBeat { get; }
    }

    public static class BeatJudge
    {
        /// <param name="windowFraction">
        /// Allowed distance on each side of a beat, as a fraction of the time between beats,
        /// so the window follows the BPM. 0.5 accepts everything.
        /// </param>
        public static BeatJudgement Judge(BeatMap map, double trackTime, double windowFraction)
        {
            int beat = map.NearestBeat(trackTime);
            double offset = trackTime - map.TimeOfBeat(beat);
            bool isOnBeat = beat >= 0 && Math.Abs(offset) <= windowFraction * map.SecondsPerBeat;
            return new BeatJudgement(beat, offset, isOnBeat);
        }
    }
}
