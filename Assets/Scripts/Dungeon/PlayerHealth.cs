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
        [SerializeField] private PlayerData data;

        private float protectedUntil;

        public event Action Damaged;

        /// <summary>Raised once, after Damaged, when health reaches 0.</summary>
        public event Action Died;

        public int Max { get; private set; }
        public int Current { get; private set; }

        private void Awake()
        {
            Max = data.MaxHealth;
            Current = Max;
        }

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
            protectedUntil = Time.time + data.RecoveryBeats * (float)clock.Map.SecondsPerBeat;
            Damaged?.Invoke();
            if (Current == 0)
                Died?.Invoke();
        }
    }
}
