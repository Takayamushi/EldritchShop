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
        [SerializeField] private DungeonData dungeon;
        [SerializeField] private EnemyData enemyData;
        [SerializeField] private LookAndSoundData look;

        private readonly Dictionary<Vector2Int, GameObject> rooms = new Dictionary<Vector2Int, GameObject>();
        private readonly Dictionary<Vector2Int, SpriteRenderer> doors = new Dictionary<Vector2Int, SpriteRenderer>();
        private readonly HashSet<Vector2Int> shutRooms = new HashSet<Vector2Int>();
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly Dictionary<Vector2Int, CurioPickup> pickups = new Dictionary<Vector2Int, CurioPickup>();

        public DungeonLayout Layout { get; private set; }

        /// <summary>The enemies that have not been eliminated.</summary>
        public IReadOnlyList<Enemy> Enemies => enemies;

        private void Awake()
        {
            Layout = dungeon.CreateLayout();

            foreach (Vector2Int room in Layout.Rooms)
                rooms.Add(room, BuildRoom(room));

            for (int i = 0; i < Layout.CurioSpots.Count; i++)
            {
                Vector2Int cell = Layout.CurioSpots[i];
                pickups.Add(cell,
                    CurioPickup.Create(dungeon.Curios[i], CellToWorld(cell), rooms[Layout.RoomOf(cell)].transform));
            }

            for (int i = 0; i < Layout.EnemyStarts.Count; i++)
            {
                Vector2Int cell = Layout.EnemyStarts[i];
                EnemyPattern pattern = dungeon.CreatePattern(Layout, i, enemyData.FollowerBeatsPerStep);
                enemies.Add(Enemy.Create(this, cell, pattern, rooms[Layout.RoomOf(cell)].transform));
            }
        }

        public Vector3 CellToWorld(Vector2Int cell) => transform.TransformPoint(new Vector2(cell.x, cell.y));

        public Vector3 RoomCenter(Vector2Int room) => transform.TransformPoint(new Vector2(
            room.x * Layout.RoomSize.x + (Layout.RoomSize.x - 1) / 2f,
            room.y * Layout.RoomSize.y + (Layout.RoomSize.y - 1) / 2f));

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
                    door.Value.color = areShut ? look.ShutDoorColor : look.DoorColor;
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

        /// <summary>The enemy can no longer hurt. Its object is left for the caller.</summary>
        public void RemoveEnemy(Enemy enemy) => enemies.Remove(enemy);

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

            for (int x = room.x * Layout.RoomSize.x; x < (room.x + 1) * Layout.RoomSize.x; x++)
            {
                for (int y = room.y * Layout.RoomSize.y; y < (room.y + 1) * Layout.RoomSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    SpriteRenderer tile = PlaceholderSprite.Create($"Tile {x},{y}", parent.transform, cell, Vector2.one,
                        ColorOf(cell), 0);
                    if (Layout.IsDoor(cell))
                        doors.Add(cell, tile);
                    if (Layout.TileAt(cell) == DungeonTile.Hazard)
                        PlaceholderSprite.Create("Hazard", parent.transform, cell, new Vector2(0.6f, 0.6f), look.HazardColor, 1);
                    if (Layout.TileAt(cell) == DungeonTile.WeakSpot)
                        BuildWeakSpot(cell, parent.transform);
                }
            }

            return parent;
        }

        /// <summary>A glow on the floor with a ring around it, which stays visible around an enemy.</summary>
        private void BuildWeakSpot(Vector2Int cell, Transform parent)
        {
            Color glowColor = look.WeakSpotColor;
            glowColor.a = 0.6f;
            PlaceholderSprite.Create("Weak Spot Ring", parent, cell, new Vector2(0.96f, 0.96f), look.WeakSpotColor, 1).sprite =
                PlaceholderSprite.Circle;
            PlaceholderSprite.Create("Weak Spot Floor", parent, cell, new Vector2(0.84f, 0.84f), look.FloorColor, 2).sprite =
                PlaceholderSprite.Circle;
            PlaceholderSprite.Create("Weak Spot Glow", parent, cell, new Vector2(0.84f, 0.84f), glowColor, 3).sprite =
                PlaceholderSprite.Glow;
        }

        private Color ColorOf(Vector2Int cell)
        {
            if (!Layout.IsWalkable(cell))
                return look.WallColor;
            if (Layout.TileAt(cell) == DungeonTile.Exit)
                return look.ExitColor;
            if (Layout.IsDoor(cell))
                return look.DoorColor;
            return (cell.x + cell.y) % 2 == 0 ? look.FloorColor : look.FloorAlternateColor;
        }
    }
}
