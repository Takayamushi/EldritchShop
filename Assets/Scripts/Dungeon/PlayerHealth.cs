using System;
using EldritchShop.Rhythm;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// The player's health. Entering a harmful tile costs one, and so does a beat spent on one,
    /// except for a short time after each hit.
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private BeatClock clock;
        [SerializeField, Min(1)] private int max = 3;
        [Tooltip("How long a hit protects from the next one. At 1.5, standing still hurts on every second beat.")]
        [SerializeField, Min(0f)] private float recoveryBeats = 1.5f;

        private float protectedUntil;

        public event Action Damaged;

        /// <summary>Raised once, after Damaged, when health reaches 0.</summary>
        public event Action Died;

        public int Max => max;
        public int Current { get; private set; }

        private void Awake() => Current = max;

        private void OnEnable()
        {
            movement.MoveAttempted += CheckMove;
            clock.BeatReached += CheckBeat;
        }

        private void OnDisable()
        {
            movement.MoveAttempted -= CheckMove;
            clock.BeatReached -= CheckBeat;
        }

        private void CheckMove(MoveAttempt attempt)
        {
            if (attempt.Result == MoveResult.Moved)
                CheckContact();
        }

        private void CheckBeat(int beat) => CheckContact();

        private void CheckContact()
        {
            if (Current == 0 || Time.time < protectedUntil || !map.IsHarmful(movement.Cell))
                return;

            Current--;
            protectedUntil = Time.time + recoveryBeats * (float)clock.Map.SecondsPerBeat;
            Damaged?.Invoke();
            if (Current == 0)
                Died?.Invoke();
        }
    }
}
