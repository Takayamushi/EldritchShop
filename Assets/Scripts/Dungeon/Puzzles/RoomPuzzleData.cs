using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    public abstract class RoomPuzzleData : GameData
    {
        [Tooltip("The position of the room on the grid of rooms.")]
        [SerializeField] private Vector2Int room;

        public Vector2Int Room => room;

        /// <summary>Says what is wrong with directions written as U, D, L and R. Empty when nothing is.</summary>
        protected static string FindProblemIn(IEnumerable<string> directions)
        {
            foreach (string text in directions)
            {
                if (string.IsNullOrEmpty(text))
                    return "The directions are empty.";

                try
                {
                    foreach (char symbol in text)
                        Directions.Parse(symbol);
                }
                catch (FormatException problem)
                {
                    return problem.Message;
                }
            }

            return string.Empty;
        }
    }
}
