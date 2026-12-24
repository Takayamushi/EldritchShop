using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    public enum EchoResult
    {
        /// <summary>It was not the player's turn.</summary>
        Ignored,
        Right,
        Wrong,
        RoundPassed
    }

    /// <summary>
    /// Rounds of a pattern that is shown one direction per beat and then repeated by the player.
    /// The player can take their time: only the order counts. After a mistake the round is shown again,
    /// and also when the player does nothing for a while.
    /// </summary>
    public sealed class EchoGame
    {
        private readonly List<Vector2Int[]> rounds = new List<Vector2Int[]>();
        private readonly int pauseBeats;
        private readonly int patienceBeats;
        private int firstBeat;
        private int lastActiveBeat;

        /// <param name="patterns">Written as U, D, L and R.</param>
        /// <param name="pauseBeats">Beats between entering, or the end of a round, and the next pattern.</param>
        /// <param name="patienceBeats">Beats without an answer before the pattern is shown again.</param>
        public EchoGame(IEnumerable<string> patterns, int pauseBeats = 2, int patienceBeats = 8)
        {
            this.pauseBeats = pauseBeats;
            this.patienceBeats = patienceBeats;
            foreach (string pattern in patterns)
            {
                if (string.IsNullOrEmpty(pattern))
                    throw new FormatException("A pattern is empty.");
                rounds.Add(Array.ConvertAll(pattern.ToCharArray(), Directions.Parse));
            }
        }

        public int RoundCount => rounds.Count;

        /// <summary>The round being played, counted from 0.</summary>
        public int Round { get; private set; }

        /// <summary>How many directions of this round the player has repeated.</summary>
        public int Progress { get; private set; }

        public bool IsComplete => Round == rounds.Count;

        public IReadOnlyList<Vector2Int> Pattern => rounds[Round];

        /// <summary>The direction that the player has to answer with next.</summary>
        public Vector2Int Expected => Pattern[Progress];

        public void Begin(int beat)
        {
            Round = 0;
            ShowFrom(beat + pauseBeats);
        }

        /// <summary>How many directions of the pattern have been shown by a beat.</summary>
        public int ShownCount(int beat) =>
            IsComplete ? 0 : Math.Max(0, Math.Min(Pattern.Count, beat - firstBeat + 1));

        public bool IsPlayersTurn(int beat) => !IsComplete && beat >= firstBeat + Pattern.Count;

        public EchoResult Answer(Vector2Int direction, int beat)
        {
            if (!IsPlayersTurn(beat))
                return EchoResult.Ignored;

            if (direction != Expected)
            {
                ShowFrom(beat + pauseBeats);
                return EchoResult.Wrong;
            }

            Progress++;
            lastActiveBeat = beat;
            if (Progress < Pattern.Count)
                return EchoResult.Right;

            Round++;
            if (!IsComplete)
                ShowFrom(beat + pauseBeats);
            return EchoResult.RoundPassed;
        }

        /// <summary>A beat was reached. Shows the pattern again when the player has waited for long.</summary>
        public void Tick(int beat)
        {
            if (IsPlayersTurn(beat) && beat > lastActiveBeat + patienceBeats)
                ShowFrom(beat);
        }

        private void ShowFrom(int beat)
        {
            Progress = 0;
            firstBeat = beat;
            lastActiveBeat = beat + Pattern.Count - 1;
        }
    }
}
