using System;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// A double moves the opposite way on each of the player's moves. The two have to stand on the two marks at once.
    /// A wall stops only the one who walks into it, which is how the player changes their distance.
    /// </summary>
    public sealed class DreamDoublePuzzle : RoomPuzzle
    {
        private const float SlideTilesPerSecond = 10f;

        private static readonly Color MarkColor = new Color(0.5f, 0.8f, 1f, 0.35f);
        private static readonly Color SolvedMarkColor = new Color(0.4f, 1f, 0.5f, 0.6f);
        private static readonly Color DoubleColor = new Color(0.6f, 0.75f, 1f, 0.6f);

        [Tooltip("Counted from the bottom left of the room, like the marks.")]
        [SerializeField] private Vector2Int doubleStart;
        [SerializeField] private Vector2Int firstMark;
        [SerializeField] private Vector2Int secondMark;

        private SpriteRenderer firstMarkSprite;
        private SpriteRenderer secondMarkSprite;
        private Transform body;

        public Vector2Int DoubleCell { get; private set; }

        protected override void Start()
        {
            base.Start();
            DoubleCell = ToMapCell(doubleStart);
            firstMarkSprite = AddMark(firstMark);
            secondMarkSprite = AddMark(secondMark);
            body = PlaceholderSprite.Create("Double", Map.RoomObject(Room), DoubleCell, new Vector2(0.7f, 0.7f),
                DoubleColor, 9).transform;
        }

        /// <summary>Where the double goes from a cell when the player moves, or tries to, in a direction.</summary>
        public Vector2Int MoveDouble(Vector2Int from, Vector2Int playerDirection)
        {
            Vector2Int target = from - playerDirection;
            return Map.Layout.IsWalkable(target) && !Map.Layout.IsDoor(target) ? target : from;
        }

        public bool IsSolution(Vector2Int playerCell, Vector2Int doubleCell)
        {
            Vector2Int first = ToMapCell(firstMark);
            Vector2Int second = ToMapCell(secondMark);
            return playerCell == first && doubleCell == second || playerCell == second && doubleCell == first;
        }

        protected override void OnMove(MoveAttempt attempt)
        {
            if (attempt.Result != MoveResult.Moved && attempt.Result != MoveResult.Blocked)
                return;

            DoubleCell = MoveDouble(DoubleCell, attempt.Direction);
            if (!IsSolution(Player.Cell, DoubleCell))
                return;

            firstMarkSprite.color = SolvedMarkColor;
            secondMarkSprite.color = SolvedMarkColor;
            Solve();
        }

        private void Update() => body.position = Vector3.MoveTowards(body.position, Map.CellToWorld(DoubleCell),
            SlideTilesPerSecond * Time.deltaTime);

        private SpriteRenderer AddMark(Vector2Int cellInRoom)
        {
            Vector2Int cell = ToMapCell(cellInRoom);
            if (!Map.Layout.IsWalkable(cell))
                throw new InvalidOperationException($"The mark at {cell} is in a wall.");

            return PlaceholderSprite.Create("Mark", Map.RoomObject(Room), cell, new Vector2(0.85f, 0.85f), MarkColor, 2);
        }
    }
}
