using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>A placeholder that stays on its tile and hurts on contact.</summary>
    public sealed class Enemy : MonoBehaviour
    {
        private static readonly Color BodyColor = new Color(0.75f, 0.35f, 0.85f);

        public Vector2Int Cell { get; private set; }

        public static Enemy Create(DungeonMap map, Vector2Int cell, Transform parent)
        {
            var enemy = new GameObject("Enemy").AddComponent<Enemy>();
            enemy.Cell = cell;
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = map.CellToWorld(cell);
            PlaceholderSprite.Create("Body", enemy.transform, Vector2.zero, new Vector2(0.75f, 0.75f), BodyColor, 9);
            return enemy;
        }
    }
}
