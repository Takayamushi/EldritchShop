using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>One tile lights up at a time, and the player follows the light without missing a beat.</summary>
    public sealed class FollowLightPuzzle : RoomPuzzle
    {
        private static readonly Color NextColor = new Color(1f, 0.92f, 0.55f, 0.95f);
        private static readonly Color WalkedColor = new Color(1f, 0.92f, 0.55f, 0.3f);
        private static readonly Color BrokenColor = new Color(0.9f, 0.25f, 0.3f, 0.5f);

        [Tooltip("The first tile, counted from the bottom left of the room.")]
        [SerializeField] private Vector2Int start;
        [Tooltip("The way from there: U, D, L and R.")]
        [SerializeField] private string directions;

        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<SpriteRenderer> lights = new List<SpriteRenderer>();
        private LightPath path;
        private AudioClip stepSound;
        private AudioClip brokenSound;

        /// <summary>The tile that is lit.</summary>
        public Vector2Int NextCell => cells[Mathf.Min(path.Progress, cells.Count - 1)];

        protected override void Awake()
        {
            base.Awake();
            stepSound = PlaceholderSound.CreateBell("Light step", 987.77);
            brokenSound = PlaceholderSound.CreateBell("Light broken", 196);
        }

        protected override void Start()
        {
            base.Start();

            Vector2Int cell = ToMapCell(start);
            AddCell(cell);
            foreach (char symbol in directions)
            {
                cell += Directions.Parse(symbol);
                AddCell(cell);
            }

            path = new LightPath(cells);
            ShowLights();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Destroy(stepSound);
            Destroy(brokenSound);
        }

        protected override void OnMove(MoveAttempt attempt)
        {
            if (attempt.Result != MoveResult.Moved)
                return;

            int before = path.Progress;
            if (!path.Step(Player.Cell, attempt.Judgement.Beat))
                Break(before);
            else if (path.Progress > before)
                Play(stepSound);

            ShowLights();
            if (path.IsComplete)
                Solve();
        }

        protected override void OnBeat(int beat)
        {
            int before = path.Progress;
            if (path.Tick(beat))
                return;

            Break(before);
            ShowLights();
        }

        private void Break(int walked)
        {
            Play(brokenSound);
            for (int i = 0; i < walked; i++)
                lights[i].color = BrokenColor;
        }

        private void AddCell(Vector2Int cell)
        {
            if (Map.Layout.TileAt(cell) != DungeonTile.Floor || Map.Layout.RoomOf(cell) != Room)
                throw new InvalidOperationException($"The light path leaves the floor of its room at {cell}.");

            cells.Add(cell);
            lights.Add(PlaceholderSprite.Create("Light", Map.RoomObject(Room), cell, new Vector2(0.85f, 0.85f),
                Color.clear, 2));
        }

        private void ShowLights()
        {
            for (int i = 0; i < lights.Count; i++)
            {
                if (i < path.Progress)
                    lights[i].color = WalkedColor;
                else if (i == path.Progress)
                    lights[i].color = NextColor;
            }
        }

        private void Update()
        {
            // The tiles that are not lit fade out, which leaves a broken path visible for a moment.
            for (int i = path.Progress + 1; i < lights.Count; i++)
            {
                Color color = lights[i].color;
                color.a = Mathf.MoveTowards(color.a, 0f, Time.deltaTime);
                lights[i].color = color;
            }
        }
    }
}
