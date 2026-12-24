using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    public enum DungeonTile
    {
        Wall,
        Floor,
        Hazard,

        /// <summary>From here the player can eliminate an enemy.</summary>
        Strike,

        Exit
    }

    /// <summary>
    /// The tiles of a whole dungeon, read from a text map. Cell (0, 0) is at the bottom left.
    /// The map is divided into rooms of one size, and two rooms are connected where both have an opening
    /// in the wall between them.
    /// <para>
    /// '#' is a wall, '.' floor, '^' a hazard, '+' a strike tile, 'X' the exit, 'P' where the player starts,
    /// 'E' where an enemy starts and 'C' a spot for a curio. A block of only walls is not a room.
    /// </para>
    /// </summary>
    public sealed class DungeonLayout
    {
        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private readonly DungeonTile[,] tiles;
        private readonly List<Vector2Int> rooms = new List<Vector2Int>();
        private readonly List<Vector2Int> enemyStarts = new List<Vector2Int>();
        private readonly List<Vector2Int> curioSpots = new List<Vector2Int>();

        private DungeonLayout(DungeonTile[,] tiles, Vector2Int roomSize)
        {
            this.tiles = tiles;
            RoomSize = roomSize;
        }

        public int Width => tiles.GetLength(0);
        public int Height => tiles.GetLength(1);
        public Vector2Int RoomSize { get; }
        public Vector2Int Start { get; private set; }

        /// <summary>The position of each room on the grid of rooms.</summary>
        public IReadOnlyList<Vector2Int> Rooms => rooms;

        public IReadOnlyList<Vector2Int> EnemyStarts => enemyStarts;
        public IReadOnlyList<Vector2Int> CurioSpots => curioSpots;

        /// <summary>Everything outside the map is a wall.</summary>
        public DungeonTile TileAt(Vector2Int cell) =>
            cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height
                ? tiles[cell.x, cell.y]
                : DungeonTile.Wall;

        public bool IsWalkable(Vector2Int cell) => TileAt(cell) != DungeonTile.Wall;

        /// <summary>The room that a cell of the map is in.</summary>
        public Vector2Int RoomOf(Vector2Int cell) => new Vector2Int(cell.x / RoomSize.x, cell.y / RoomSize.y);

        /// <summary>True for an opening in the outer wall of a room.</summary>
        public bool IsDoor(Vector2Int cell)
        {
            int x = cell.x % RoomSize.x;
            int y = cell.y % RoomSize.y;
            return IsWalkable(cell) && (x == 0 || x == RoomSize.x - 1 || y == 0 || y == RoomSize.y - 1);
        }

        /// <summary>
        /// Where one move leads: the next cell or, when that is a door on the way out of the room,
        /// the door on the other side. The result can be a wall.
        /// </summary>
        public Vector2Int Step(Vector2Int cell, Vector2Int direction)
        {
            Vector2Int next = cell + direction;
            Vector2Int beyond = next + direction;
            bool leavesRoom = RoomOf(next) == RoomOf(cell) && IsWalkable(next)
                && IsWalkable(beyond) && RoomOf(beyond) != RoomOf(next);
            return leavesRoom ? beyond : next;
        }

        /// <summary>
        /// Whether a move eliminates an enemy: it ends on a strike tile right beside the enemy,
        /// or goes from a strike tile straight into it.
        /// </summary>
        public bool Strikes(Vector2Int from, Vector2Int to, Vector2Int enemy) =>
            TileAt(to) == DungeonTile.Strike && AreAdjacent(to, enemy)
            || TileAt(from) == DungeonTile.Strike && to == enemy;

        public static bool AreAdjacent(Vector2Int a, Vector2Int b) => (a - b).sqrMagnitude == 1;

        public static DungeonLayout Parse(string text, Vector2Int roomSize)
        {
            if (roomSize.x < 3 || roomSize.y < 3)
                throw new FormatException("A room needs at least 3 by 3 tiles.");

            List<string> rows = ReadRows(text);
            int width = rows[0].Length;
            if (width % roomSize.x != 0 || rows.Count % roomSize.y != 0)
            {
                throw new FormatException(
                    $"The map is {width} by {rows.Count} tiles, which rooms of {roomSize.x} by {roomSize.y} cannot fill.");
            }

            var layout = new DungeonLayout(new DungeonTile[width, rows.Count], roomSize);
            bool hasStart = false;
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = new Vector2Int(x, rows.Count - 1 - rowIndex);
                    char symbol = rows[rowIndex][x];
                    if (symbol == 'P')
                    {
                        if (hasStart)
                            throw new FormatException("The map has more than one start tile.");
                        hasStart = true;
                    }

                    layout.Place(cell, symbol);
                }
            }

            if (!hasStart)
                throw new FormatException("The map has no start tile.");

            layout.CheckDoors();
            return layout;
        }

        private static List<string> ReadRows(string text)
        {
            var rows = new List<string>();
            foreach (string line in text.Split('\n'))
            {
                string row = line.Trim();
                if (row.Length == 0)
                    continue;
                if (rows.Count > 0 && row.Length != rows[0].Length)
                    throw new FormatException($"Row {rows.Count + 1} has {row.Length} tiles instead of {rows[0].Length}.");
                rows.Add(row);
            }

            if (rows.Count == 0)
                throw new FormatException("The map has no tiles.");

            return rows;
        }

        private void Place(Vector2Int cell, char symbol)
        {
            switch (symbol)
            {
                case '#':
                    return;
                case '.':
                    tiles[cell.x, cell.y] = DungeonTile.Floor;
                    break;
                case '^':
                    tiles[cell.x, cell.y] = DungeonTile.Hazard;
                    break;
                case '+':
                    tiles[cell.x, cell.y] = DungeonTile.Strike;
                    break;
                case 'X':
                    tiles[cell.x, cell.y] = DungeonTile.Exit;
                    break;
                case 'P':
                    tiles[cell.x, cell.y] = DungeonTile.Floor;
                    Start = cell;
                    break;
                case 'E':
                    tiles[cell.x, cell.y] = DungeonTile.Floor;
                    enemyStarts.Add(cell);
                    break;
                case 'C':
                    tiles[cell.x, cell.y] = DungeonTile.Floor;
                    curioSpots.Add(cell);
                    break;
                default:
                    throw new FormatException($"Unknown tile '{symbol}' at {cell.x},{cell.y}.");
            }

            Vector2Int room = RoomOf(cell);
            if (!rooms.Contains(room))
                rooms.Add(room);
        }

        /// <summary>An opening has to lead to an opening in the next room.</summary>
        private void CheckDoors()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (IsDoor(cell) && !LeadsToAnotherRoom(cell))
                        throw new FormatException($"The opening at {x},{y} does not lead to another room.");
                }
            }
        }

        private bool LeadsToAnotherRoom(Vector2Int door)
        {
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int next = door + direction;
                if (IsWalkable(next) && RoomOf(next) != RoomOf(door))
                    return true;
            }

            return false;
        }
    }
}
