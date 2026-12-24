using System;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>Directions written as letters: U, D, L and R.</summary>
    public static class Directions
    {
        public static Vector2Int Parse(char symbol)
        {
            switch (symbol)
            {
                case 'U':
                    return Vector2Int.up;
                case 'D':
                    return Vector2Int.down;
                case 'L':
                    return Vector2Int.left;
                case 'R':
                    return Vector2Int.right;
                default:
                    throw new FormatException($"Unknown direction '{symbol}'.");
            }
        }
    }
}
