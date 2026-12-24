using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Walks the same round over and over, one tile per turn, whatever the player does.</summary>
    public sealed class RoutePattern : EnemyPattern
    {
        private readonly List<Vector2Int> cells = new List<Vector2Int>();

        /// <param name="route">Written as U, D, L and R. It has to end where it starts.</param>
        public RoutePattern(DungeonLayout layout, Vector2Int start, string route)
        {
            Vector2Int cell = start;
            foreach (char symbol in route)
            {
                cells.Add(cell);
                cell += Directions.Parse(symbol);
                if (!CanEnter(layout, cell))
                    throw new FormatException($"The route {route} from {start} is blocked at {cell}.");
            }

            if (cells.Count == 0 || cell != start)
                throw new FormatException($"The route '{route}' from {start} does not end where it starts.");
        }

        public override int Period => cells.Count;

        public override Vector2Int Next(Vector2Int cell, Vector2Int playerCell, int turn) =>
            cells[(turn + 1) % cells.Count];
    }
}
