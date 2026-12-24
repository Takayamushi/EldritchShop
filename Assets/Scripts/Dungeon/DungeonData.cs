using System;
using System.Collections.Generic;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>One dungeon: its map, and what the letters on it stand for.</summary>
    [CreateAssetMenu(menuName = "Eldritch Shop/Dungeon", fileName = "Dungeon")]
    public sealed class DungeonData : GameData
    {
        [SerializeField] private TextAsset map;
        [SerializeField] private Vector2Int roomSize = new Vector2Int(11, 7);
        [Tooltip("One for each 'C' on the map, in reading order: rows from top to bottom, each from left to right.")]
        [SerializeField] private CurioData[] curios = Array.Empty<CurioData>();
        [Tooltip("One for each 'E' on the map, in the same order. A route such as LLRR is walked over and over, "
            + "and has to end where it starts. An enemy without a route follows the player.")]
        [SerializeField] private string[] enemyRoutes = Array.Empty<string>();

        public TextAsset Map => map;
        public Vector2Int RoomSize => roomSize;
        public IReadOnlyList<CurioData> Curios => curios;

        public DungeonLayout CreateLayout()
        {
            DungeonLayout layout = DungeonLayout.Parse(map.text, roomSize);
            if (curios.Length != layout.CurioSpots.Count)
                throw new FormatException(
                    $"The map has {layout.CurioSpots.Count} spots for curios, but {curios.Length} curios are set.");
            if (enemyRoutes.Length != layout.EnemyStarts.Count)
                throw new FormatException(
                    $"The map has {layout.EnemyStarts.Count} enemies, but {enemyRoutes.Length} routes are set.");
            return layout;
        }

        /// <param name="number">Counts the enemies on the map, from 0.</param>
        /// <param name="beatsPerStep">For an enemy that follows the player.</param>
        public EnemyPattern CreatePattern(DungeonLayout layout, int number, int beatsPerStep)
        {
            Vector2Int start = layout.EnemyStarts[number];
            return string.IsNullOrEmpty(enemyRoutes[number])
                ? new FollowPattern(layout, start, beatsPerStep)
                : new RoutePattern(layout, start, enemyRoutes[number]);
        }

        public override string FindProblem()
        {
            if (map == null)
                return "The map is empty.";
            if (roomSize.x < 1 || roomSize.y < 1)
                return "A room has to have a size.";
            if (Array.Exists(curios, curio => curio == null))
                return "One of the curios is empty.";

            try
            {
                DungeonLayout layout = CreateLayout();
                for (int i = 0; i < enemyRoutes.Length; i++)
                    CreatePattern(layout, i, 1);
                return string.Empty;
            }
            catch (FormatException problem)
            {
                return problem.Message;
            }
        }
    }
}
