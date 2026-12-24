using System;
using EldritchShop.Rhythm;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Shows the beat coming: markers slide in from both sides and meet the target on each beat.
    /// A marker is inside the band exactly while an input would be on beat, before any input delay.
    /// </summary>
    public sealed class BeatIndicator : MonoBehaviour
    {
        private const float Spacing = 1.2f;
        private const int VisibleBeats = 4;
        private const double PulseBeats = 0.35;
        private const float PulseGrowth = 0.6f;
        private const float BandHeight = 0.8f;

        // One more than the visible beats, for the beat that just passed and is still in the window.
        private const int PairCount = VisibleBeats + 1;

        private static readonly Vector2 TargetSize = new Vector2(0.2f, 0.6f);

        [SerializeField] private BeatClock clock;

        private readonly SpriteRenderer[] leftMarkers = new SpriteRenderer[PairCount];
        private readonly SpriteRenderer[] rightMarkers = new SpriteRenderer[PairCount];
        private GameObject content;
        private Transform band;
        private Transform target;

        private void Awake()
        {
            content = new GameObject("Beat Bar");
            Transform parent = content.transform;
            parent.SetParent(transform, false);

            PlaceholderSprite.Create("Track", parent, Vector2.zero, new Vector2(2f * VisibleBeats * Spacing, 0.06f),
                new Color(1f, 1f, 1f, 0.2f), 1);
            band = PlaceholderSprite.Create("Window", parent, Vector2.zero, new Vector2(0f, BandHeight),
                new Color(1f, 1f, 1f, 0.18f), 2).transform;
            target = PlaceholderSprite.Create("Target", parent, Vector2.zero, TargetSize,
                new Color(0.95f, 0.8f, 0.35f), 3).transform;

            for (int i = 0; i < PairCount; i++)
            {
                leftMarkers[i] = CreateMarker(parent);
                rightMarkers[i] = CreateMarker(parent);
            }

            content.SetActive(false);
        }

        private void LateUpdate()
        {
            bool isRunning = clock.IsRunning;
            if (content.activeSelf != isRunning)
                content.SetActive(isRunning);
            if (!isRunning)
                return;

            double current = clock.CurrentBeat;
            float window = clock.WindowFraction;

            band.localScale = new Vector3(2f * window * Spacing, BandHeight, 1f);

            float pulse = 0f;
            if (current >= 0)
                pulse = (float)Math.Max(0.0, 1.0 - (current - Math.Floor(current)) / PulseBeats);
            float scale = 1f + PulseGrowth * pulse;
            target.localScale = new Vector3(TargetSize.x * scale, TargetSize.y * scale, 1f);

            int firstBeat = Math.Max(0, (int)Math.Ceiling(current - window));
            for (int i = 0; i < PairCount; i++)
            {
                double beatsAway = firstBeat + i - current;
                bool isVisible = beatsAway <= VisibleBeats;
                leftMarkers[i].enabled = isVisible;
                rightMarkers[i].enabled = isVisible;
                if (!isVisible)
                    continue;

                // After its beat a marker carries on through the target until it leaves the band.
                float distance = (float)beatsAway * Spacing;
                leftMarkers[i].transform.localPosition = new Vector3(-distance, 0f, 0f);
                rightMarkers[i].transform.localPosition = new Vector3(distance, 0f, 0f);
            }
        }

        private static SpriteRenderer CreateMarker(Transform parent) =>
            PlaceholderSprite.Create("Marker", parent, Vector2.zero, new Vector2(0.08f, 0.45f),
                new Color(0.6f, 0.85f, 1f), 4);
    }
}
