using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>A path to walk one tile on every beat. It can start on any beat, and starts over after a mistake.</summary>
    public sealed class LightPath
    {
        private readonly IReadOnlyList<Vector2Int> cells;
        private int lastBeat;

        public LightPath(IReadOnlyList<Vector2Int> cells) => this.cells = cells;

        /// <summary>How many cells of the path have been walked.</summary>
        public int Progress { get; private set; }

        public bool IsComplete => Progress == cells.Count;

        /// <summary>The player stepped on a cell. Returns false when that broke off the path.</summary>
        public bool Step(Vector2Int cell, int beat)
        {
            if (IsComplete)
                return true;

            bool isBroken = Progress > 0 && (beat != lastBeat + 1 || cell != cells[Progress]);
            if (isBroken)
                Progress = 0;

            if (cell == cells[Progress])
            {
                Progress++;
                lastBeat = beat;
            }

            return !isBroken;
        }

        /// <summary>A beat was reached. Returns false when the player missed the beat before it.</summary>
        public bool Tick(int beat)
        {
            if (Progress == 0 || IsComplete || beat < lastBeat + 2)
                return true;

            Progress = 0;
            return false;
        }
    }
}
