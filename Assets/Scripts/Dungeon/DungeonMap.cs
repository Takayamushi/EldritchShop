using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Builds a dungeon out of placeholder tiles, with one child object for each room.
    /// A tile is one unit, and cell (0, 0) is at this object.
    /// </summary>
    public sealed class DungeonMap : MonoBehaviour
    {
        [SerializeField] private TextAsset map;
        [SerializeField] private Vector2Int roomSize = new Vector2Int(11, 7);
        [SerializeField] private Color floorColor = new Color(0.20f, 0.19f, 0.30f);
        [SerializeField] private Color floorAlternateColor = new Color(0.23f, 0.22f, 0.34f);
        [SerializeField] private Color wallColor = new Color(0.08f, 0.07f, 0.13f);
        [SerializeField] private Color doorColor = new Color(0.42f, 0.30f, 0.24f);
        [SerializeField] private Color hazardColor = new Color(0.85f, 0.25f, 0.30f);
        [SerializeField] private Color curioSpotColor = new Color(0.45f, 0.35f, 0.65f);
        [SerializeField] private Color exitColor = new Color(0.95f, 0.80f, 0.35f);

        private readonly Dictionary<Vector2Int, GameObject> rooms = new Dictionary<Vector2Int, GameObject>();
        private readonly List<Enemy> enemies = new List<Enemy>();

        public DungeonLayout Layout { get; private set; }

        private void Awake()
        {
            Layout = DungeonLayout.Parse(map.text, roomSize);

            foreach (Vector2Int room in Layout.Rooms)
                rooms.Add(room, BuildRoom(room));

            foreach (Vector2Int cell in Layout.CurioSpots)
                AddMark("Curio Spot", rooms[Layout.RoomOf(cell)].transform, cell, 0.4f, curioSpotColor);

            foreach (Vector2Int cell in Layout.EnemyStarts)
                enemies.Add(Enemy.Create(this, cell, rooms[Layout.RoomOf(cell)].transform));
        }

        public Vector3 CellToWorld(Vector2Int cell) => transform.TransformPoint(new Vector2(cell.x, cell.y));

        public Vector3 RoomCenter(Vector2Int room) => transform.TransformPoint(new Vector2(
            room.x * roomSize.x + (roomSize.x - 1) / 2f,
            room.y * roomSize.y + (roomSize.y - 1) / 2f));

        public void SetRoomVisible(Vector2Int room, bool isVisible) => rooms[room].SetActive(isVisible);

        /// <summary>True where the player gets hurt: on a hazard, or in contact with an enemy.</summary>
        public bool IsHarmful(Vector2Int cell) =>
            Layout.TileAt(cell) == DungeonTile.Hazard || enemies.Exists(enemy => enemy.Cell == cell);

        private GameObject BuildRoom(Vector2Int room)
        {
            var parent = new GameObject($"Room {room.x},{room.y}");
            parent.transform.SetParent(transform, false);

            for (int x = room.x * roomSize.x; x < (room.x + 1) * roomSize.x; x++)
            {
                for (int y = room.y * roomSize.y; y < (room.y + 1) * roomSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    PlaceholderSprite.Create($"Tile {x},{y}", parent.transform, cell, Vector2.one, ColorOf(cell), 0);
                    if (Layout.TileAt(cell) == DungeonTile.Hazard)
                        AddMark("Hazard", parent.transform, cell, 0.6f, hazardColor);
                }
            }

            return parent;
        }

        private Color ColorOf(Vector2Int cell)
        {
            if (!Layout.IsWalkable(cell))
                return wallColor;
            if (Layout.TileAt(cell) == DungeonTile.Exit)
                return exitColor;
            if (Layout.IsDoor(cell))
                return doorColor;
            return (cell.x + cell.y) % 2 == 0 ? floorColor : floorAlternateColor;
        }

        private static void AddMark(string markName, Transform room, Vector2Int cell, float size, Color color) =>
            PlaceholderSprite.Create(markName, room, cell, new Vector2(size, size), color, 1);
    }
}
