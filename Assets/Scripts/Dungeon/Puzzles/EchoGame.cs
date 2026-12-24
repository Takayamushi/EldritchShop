using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    public enum EchoResult
    {
        /// <summary>The round is still going on.</summary>
        None,
        Passed,
        Failed
    }

    /// <summary>
    /// Rounds of a pattern that is shown for one bar and repeated by the player in the next.
    /// A round with a mistake is shown again.
    /// </summary>
    public sealed class EchoGame
    {
        public const int BeatsPerBar = 4;

        /// <summary>Beats between entering the room and the first pattern, at the least.</summary>
        private const int LeadInBeats = 2;

        private readonly List<Vector2Int[]> rounds = new List<Vector2Int[]>();
        private readonly Vector2Int[] answers = new Vector2Int[BeatsPerBar];
        private int round;
        private int firstBeat;

        /// <param name="patterns">Four beats each, written as U, D, L, R, or - for a rest.</param>
        public EchoGame(IEnumerable<string> patterns)
        {
            foreach (string pattern in patterns)
            {
                if (pattern.Length != BeatsPerBar)
                    throw new FormatException($"The pattern '{pattern}' does not have {BeatsPerBar} beats.");
                rounds.Add(Array.ConvertAll(pattern.ToCharArray(),
                    symbol => symbol == '-' ? Vector2Int.zero : Directions.Parse(symbol)));
            }
        }

        public bool IsComplete => round == rounds.Count;

        public void Begin(int beat)
        {
            round = 0;
            firstBeat = (beat + LeadInBeats + BeatsPerBar - 1) / BeatsPerBar * BeatsPerBar;
            Array.Clear(answers, 0, answers.Length);
        }

        /// <summary>The direction that the room shows on a beat, or zero.</summary>
        public Vector2Int ShownOn(int beat)
        {
            int slot = beat - firstBeat;
            return !IsComplete && slot >= 0 && slot < BeatsPerBar ? rounds[round][slot] : Vector2Int.zero;
        }

        /// <summary>True on the beats of the player's turn.</summary>
        public bool IsPlayersTurn(int beat)
        {
            int slot = beat - firstBeat - BeatsPerBar;
            return !IsComplete && slot >= 0 && slot < BeatsPerBar;
        }

        /// <summary>The direction to answer with on a beat of the player's turn. Zero is a rest.</summary>
        public Vector2Int ExpectedOn(int beat) =>
            IsPlayersTurn(beat) ? rounds[round][beat - firstBeat - BeatsPerBar] : Vector2Int.zero;

        /// <summary>Records an input of the player's turn. Returns whether it was right.</summary>
        public bool Answer(Vector2Int direction, int beat)
        {
            answers[beat - firstBeat - BeatsPerBar] = direction;
            return direction == ExpectedOn(beat);
        }

        /// <summary>A beat was reached. Ends the round when the player's turn is over.</summary>
        public EchoResult Tick(int beat)
        {
            if (IsComplete || beat < firstBeat + 2 * BeatsPerBar)
                return EchoResult.None;

            bool isRight = true;
            for (int i = 0; i < BeatsPerBar; i++)
                isRight &= answers[i] == rounds[round][i];

            if (isRight)
                round++;
            firstBeat += 2 * BeatsPerBar;
            Array.Clear(answers, 0, answers.Length);
            return isRight ? EchoResult.Passed : EchoResult.Failed;
        }
    }
}
