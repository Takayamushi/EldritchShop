using System;
using System.Collections.Generic;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Builds a dungeon out of placeholder tiles, with one child object for each room.
    /// A tile is one unit, and cell (0, 0) is at this object.
    /// Wakes up before the things that stand on it.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class DungeonMap : MonoBehaviour
    {
        [SerializeField] private TextAsset map;
        [SerializeField] private Vector2Int roomSize = new Vector2Int(11, 7);
        [Tooltip("One for each 'C' on the map, in reading order: rows from top to bottom, each from left to right.")]
        [SerializeField] private CurioData[] curios = Array.Empty<CurioData>();
        [SerializeField] private Color floorColor = new Color(0.20f, 0.19f, 0.30f);
        [SerializeField] private Color floorAlternateColor = new Color(0.23f, 0.22f, 0.34f);
        [SerializeField] private Color wallColor = new Color(0.08f, 0.07f, 0.13f);
        [SerializeField] private Color doorColor = new Color(0.42f, 0.30f, 0.24f);
        [SerializeField] private Color shutDoorColor = new Color(0.22f, 0.15f, 0.17f);
        [SerializeField] private Color hazardColor = new Color(0.85f, 0.25f, 0.30f);
        [SerializeField] private Color exitColor = new Color(0.95f, 0.80f, 0.35f);

        private readonly Dictionary<Vector2Int, GameObject> rooms = new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, SpriteRenderer> doors = new Dictionary<Vector2Int, SpriteRenderer>();
        private readonly HashSet<Vector2Int> shutRooms = new HashSet<Vector2Int>();
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly Dictionary<Vector2Int, CurioPickup> pickups = new Dictionary<Vector2Int, CurioPickup>();

        public DungeonLayout Layout { get; private set; }

        private void Awake()
        {
            Layout = DungeonLayout.Parse(map.text, roomSize);

            foreach (Vector2Int room in Layout.Rooms)
                rooms.Add(room, BuildRoom(room));

            if (curios.Length != Layout.CurioSpots.Count)
                throw new InvalidOperationException(
                    $"The map has {Layout.CurioSpots.Count} spots for curios, but {curios.Length} curios are set.");

            for (int i = 0; i < curios.Length; i++)
            {
                Vector2Int cell = Layout.CurioSpots[i];
                pickups.Add(cell, CurioPickup.Create(curios[i], CellToWorld(cell), rooms[Layout.RoomOf(cell)].transform));
            }

            foreach (Vector2Int cell in Layout.EnemyStarts)
                enemies.Add(Enemy.Create(this, cell, rooms[Layout.RoomOf(cell)].transform));
        }

        public Vector3 CellToWorld(Vector2Int cell) => transform.TransformPoint(new Vector2(cell.x, cell.y));

        public Vector3 RoomCenter(Vector2Int room) => transform.TransformPoint(new Vector2(
            room.x * roomSize.x + (roomSize.x - 1) / 2f,
            room.y * roomSize.y + (roomSize.y - 1) / 2f));

        /// <summary>The parent for things in a room. It is hidden while the player is in another room.</summary>
        public Transform RoomObject(Vector2Int room) => rooms[room].transform;

        /// <summary>Shut doors keep the player in. A room can always be entered.</summary>
        public void SetDoorsShut(Vector2Int room, bool areShut)
        {
            if (areShut)
                shutRooms.Add(room);
            else
                shutRooms.Remove(room);

            foreach (KeyValuePair<Vector2Int, SpriteRenderer> door in doors)
            {
                if (Layout.RoomOf(door.Key) == room)
                    door.Value.color = areShut ? shutDoorColor : doorColor;
            }
        }

        public bool CanMove(Vector2Int from, Vector2Int to)
        {
            Vector2Int room = Layout.RoomOf(from);
            return Layout.IsWalkable(to) && (Layout.RoomOf(to) == room || !shutRooms.Contains(room));
        }

        public void SetRoomVisible(Vector2Int room, bool isVisible) => rooms[room].SetActive(isVisible);

        /// <summary>True where the player gets hurt: on a hazard, or in contact with an enemy.</summary>
        public bool IsHarmful(Vector2Int cell) =>
            Layout.TileAt(cell) == DungeonTile.Hazard || enemies.Exists(enemy => enemy.Cell == cell);

        /// <summary>Takes the curio on a cell off the map. Returns null when there is none.</summary>
        public CurioData TakeCurio(Vector2Int cell)
        {
            if (!pickups.TryGetValue(cell, out CurioPickup pickup))
                return null;

            pickups.Remove(cell);
            Destroy(pickup.gameObject);
            return pickup.Curio;
        }

        public void RemoveCurios(Predicate<CurioData> shouldRemove)
        {
            foreach (Vector2Int cell in Layout.CurioSpots)
            {
                if (pickups.TryGetValue(cell, out CurioPickup pickup) && shouldRemove(pickup.Curio))
                    TakeCurio(cell);
            }
        }

        private GameObject BuildRoom(Vector2Int room)
        {
            var parent = new GameObject($"Room {room.x},{room.y}");
            parent.transform.SetParent(transform, false);

            for (int x = room.x * roomSize.x; x < (room.x + 1) * roomSize.x; x++)
            {
                for (int y = room.y * roomSize.y; y < (room.y + 1) * roomSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    SpriteRenderer tile = PlaceholderSprite.Create($"Tile {x},{y}", parent.transform, cell, Vector2.one,
                        ColorOf(cell), 0);
                    if (Layout.IsDoor(cell))
                        doors.Add(cell, tile);
                    if (Layout.TileAt(cell) == DungeonTile.Hazard)
                        PlaceholderSprite.Create("Hazard", parent.transform, cell, new Vector2(0.6f, 0.6f), hazardColor, 1);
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
    }
}
