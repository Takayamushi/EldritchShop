using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Puzzles/Echo", fileName = "Echo")]
    public sealed class EchoData : RoomPuzzleData
    {
        [Tooltip("The middle of the row of niches, counted from the bottom left of the room. Has to be a wall.")]
        [SerializeField] private Vector2Int display;
        [Tooltip("One for each round: U, D, L and R.")]
        [SerializeField] private string[] patterns = Array.Empty<string>();
        [Tooltip("Beats between entering, or the end of a round, and the next pattern.")]
        [SerializeField, Min(0)] private int pauseBeats = 2;
        [Tooltip("Beats without an answer before the pattern is shown again.")]
        [SerializeField, Min(1)] private int patienceBeats = 8;
        [SerializeField, Min(1)] private int mistakesBeforeHint = 2;

        public Vector2Int Display => display;
        public IReadOnlyList<string> Patterns => patterns;
        public int PauseBeats => pauseBeats;
        public int PatienceBeats => patienceBeats;
        public int MistakesBeforeHint => mistakesBeforeHint;

        public override string FindProblem() =>
            patterns.Length == 0 ? "There has to be a round." : FindProblemIn(patterns);
    }
}
