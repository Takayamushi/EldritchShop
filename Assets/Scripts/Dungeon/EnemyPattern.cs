using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Where an enemy goes. It takes one turn between each two beats,
    /// so it stands still whenever the player can move.
    /// </summary>
    public abstract class EnemyPattern
    {
        /// <summary>How many turns it takes until the pattern repeats.</summary>
        public abstract int Period { get; }

        /// <param name="cell">Where the enemy is.</param>
        /// <param name="turn">Counted from 0, when the player enters the room.</param>
        /// <returns>The cell it goes to: the same one, or one beside it.</returns>
        public abstract Vector2Int Next(Vector2Int cell, Vector2Int playerCell, int turn);

        /// <summary>Enemies stay out of hazards, the exit and doors, so a door is always safe to stand on.</summary>
        protected static bool CanEnter(DungeonLayout layout, Vector2Int cell)
        {
            DungeonTile tile = layout.TileAt(cell);
            return (tile == DungeonTile.Floor || tile == DungeonTile.WeakSpot) && !layout.IsDoor(cell);
        }
    }
}
