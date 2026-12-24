using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// The tiles of one room, read from text: '#' is a wall, '.' is floor and 'P' is where the player starts.
    /// Cell (0, 0) is at the bottom left.
    /// </summary>
    public sealed class RoomLayout
    {
        private readonly bool[,] walkable;

        private RoomLayout(bool[,] walkable, Vector2Int start)
        {
            this.walkable = walkable;
            Start = start;
        }

        public int Width => walkable.GetLength(0);
        public int Height => walkable.GetLength(1);
        public Vector2Int Start { get; }

        public bool IsWalkable(Vector2Int cell) =>
            cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height && walkable[cell.x, cell.y];

        public static RoomLayout Parse(string text)
        {
            var rows = new List<string>();
            foreach (string line in text.Split('\n'))
            {
                string row = line.Trim();
                if (row.Length > 0)
                    rows.Add(row);
            }

            if (rows.Count == 0)
                throw new FormatException("The room has no tiles.");

            int width = rows[0].Length;
            var walkable = new bool[width, rows.Count];
            Vector2Int? start = null;

            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                string row = rows[rowIndex];
                if (row.Length != width)
                    throw new FormatException($"Row {rowIndex + 1} has {row.Length} tiles instead of {width}.");

                int y = rows.Count - 1 - rowIndex;
                for (int x = 0; x < width; x++)
                {
                    switch (row[x])
                    {
                        case '#':
                            break;
                        case '.':
                            walkable[x, y] = true;
                            break;
                        case 'P' when start == null:
                            walkable[x, y] = true;
                            start = new Vector2Int(x, y);
                            break;
                        case 'P':
                            throw new FormatException("The room has more than one start tile.");
                        default:
                            throw new FormatException($"Unknown tile '{row[x]}' in row {rowIndex + 1}.");
                    }
                }
            }

            if (start == null)
                throw new FormatException("The room has no start tile.");

            return new RoomLayout(walkable, start.Value);
        }
    }
}
