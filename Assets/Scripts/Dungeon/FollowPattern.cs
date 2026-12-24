using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Takes the shortest way to the player, but rests between its steps, so the player can outrun it.
    /// While the player stands on a door, it goes back to where it started and leaves the way in free.
    /// </summary>
    public sealed class FollowPattern : EnemyPattern
    {
        private static readonly Vector2Int[] Neighbors =
            { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };

        private readonly DungeonLayout layout;
        private readonly Vector2Int start;

        /// <param name="turnsPerStep">It rests on all but the last of them.</param>
        public FollowPattern(DungeonLayout layout, Vector2Int start, int turnsPerStep = 2)
        {
            Period = turnsPerStep;
            this.layout = layout;
            this.start = start;
        }

        public override int Period { get; }

        public override Vector2Int Next(Vector2Int cell, Vector2Int playerCell, int turn)
        {
            bool isResting = turn % Period != Period - 1;
            return isResting ? cell : StepTowards(cell, layout.IsDoor(playerCell) ? start : playerCell);
        }

        /// <summary>Searches from the target, so that the first way to arrive at the cell is the shortest one.</summary>
        private Vector2Int StepTowards(Vector2Int cell, Vector2Int target)
        {
            if (cell == target)
                return cell;

            var reached = new HashSet<Vector2Int> { target };
            var open = new Queue<Vector2Int>(reached);
            while (open.Count > 0)
            {
                Vector2Int current = open.Dequeue();
                foreach (Vector2Int direction in Neighbors)
                {
                    Vector2Int next = current + direction;

                    // The player can stand where an enemy cannot go, such as on a hazard.
                    if (next == cell)
                        return CanEnter(layout, current) ? current : cell;
                    if (CanEnter(layout, next) && reached.Add(next))
                        open.Enqueue(next);
                }
            }

            return cell;
        }
    }
}
