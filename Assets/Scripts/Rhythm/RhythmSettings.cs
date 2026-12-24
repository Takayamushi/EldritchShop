using UnityEngine;

namespace EldritchShop.Rhythm
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Rhythm Settings", fileName = "RhythmSettings")]
    public sealed class RhythmSettings : ScriptableObject
    {
        [Tooltip("How far from a beat an input still counts, as a fraction of the time between beats.")]
        [SerializeField, Range(0.05f, 0.45f)] private float windowFraction = 0.2f;
        [Tooltip("Seconds subtracted from every input time, to make up for audio and display delay.")]
        [SerializeField, Range(-0.2f, 0.3f)] private float inputDelay;

        public float WindowFraction => windowFraction;
        public float InputDelay => inputDelay;
    }
}
