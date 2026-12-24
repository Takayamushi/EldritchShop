using UnityEngine;

namespace EldritchShop.Rhythm
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Track", fileName = "Track")]
    public sealed class TrackData : ScriptableObject
    {
        [Tooltip("Leave empty to play a metronome click instead.")]
        [SerializeField] private AudioClip clip;
        [SerializeField, Min(1f)] private float bpm = 120f;
        [Tooltip("Seconds from the start of the audio file to its first beat.")]
        [SerializeField, Min(0f)] private float firstBeatTime;

        public AudioClip Clip => clip;
        public BeatMap BeatMap => new BeatMap(bpm, firstBeatTime);
    }
}
