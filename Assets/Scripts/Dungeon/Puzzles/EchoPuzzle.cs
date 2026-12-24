using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Four plates light up and ring in a pattern, and the player moves in the same directions in the next bar.
    /// A move into a wall counts, so the player can answer from anywhere in the room.
    /// </summary>
    public sealed class EchoPuzzle : RoomPuzzle
    {
        private const float PlateSize = 0.8f;
        private const float IdleAlpha = 0.12f;
        private const float FadePerSecond = 1.8f;

        private static readonly Color ShownColor = new Color(0.5f, 0.8f, 1f);
        private static readonly Color RightColor = new Color(0.4f, 1f, 0.5f);
        private static readonly Color WrongColor = new Color(1f, 0.25f, 0.25f);
        private static readonly Color TurnColor = new Color(0.95f, 0.8f, 0.35f);

        [Tooltip("The tile between the four plates, counted from the bottom left of the room.")]
        [SerializeField] private Vector2Int center;
        [Tooltip("Four beats each: U, D, L, R, or - for a rest.")]
        [SerializeField] private string[] patterns;

        private readonly Dictionary<Vector2Int, SpriteRenderer> plates = new Dictionary<Vector2Int, SpriteRenderer>();
        private readonly Dictionary<Vector2Int, AudioClip> tones = new Dictionary<Vector2Int, AudioClip>();
        private EchoGame game;
        private AudioClip failedSound;
        private AudioClip passedSound;

        public bool IsPlayersTurn(int beat) => game.IsPlayersTurn(beat);
        public Vector2Int ExpectedOn(int beat) => game.ExpectedOn(beat);

        protected override void Awake()
        {
            base.Awake();
            game = new EchoGame(patterns);
            tones.Add(Vector2Int.up, PlaceholderSound.CreateBell("Echo up", 880));
            tones.Add(Vector2Int.right, PlaceholderSound.CreateBell("Echo right", 659.25));
            tones.Add(Vector2Int.left, PlaceholderSound.CreateBell("Echo left", 523.25));
            tones.Add(Vector2Int.down, PlaceholderSound.CreateBell("Echo down", 440));
            failedSound = PlaceholderSound.CreateBell("Echo failed", 196);
            passedSound = PlaceholderSound.CreateBell("Echo passed", 1046.5);
        }

        protected override void Start()
        {
            base.Start();
            AddPlate(Vector2Int.zero, TurnColor);
            foreach (Vector2Int direction in tones.Keys)
                AddPlate(direction, ShownColor);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (AudioClip tone in tones.Values)
                Destroy(tone);
            Destroy(failedSound);
            Destroy(passedSound);
        }

        protected override void Begin(int beat) => game.Begin(beat);

        protected override void OnMove(MoveAttempt attempt)
        {
            bool isAnswer = attempt.Result == MoveResult.Moved || attempt.Result == MoveResult.Blocked;
            if (!isAnswer || !game.IsPlayersTurn(attempt.Judgement.Beat))
                return;

            bool isRight = game.Answer(attempt.Direction, attempt.Judgement.Beat);
            Light(attempt.Direction, isRight ? RightColor : WrongColor);
            Play(tones[attempt.Direction]);
        }

        protected override void OnBeat(int beat)
        {
            EchoResult result = game.Tick(beat);
            if (game.IsComplete)
            {
                Solve();
                return;
            }

            if (result == EchoResult.Passed)
                Play(passedSound);
            else if (result == EchoResult.Failed)
                Play(failedSound);

            Vector2Int shown = game.ShownOn(beat);
            if (shown != Vector2Int.zero)
            {
                Light(shown, ShownColor);
                Play(tones[shown]);
            }

            if (game.IsPlayersTurn(beat))
                Light(Vector2Int.zero, TurnColor);
        }

        private void Update()
        {
            foreach (SpriteRenderer plate in plates.Values)
            {
                Color color = plate.color;
                color.a = Mathf.MoveTowards(color.a, IdleAlpha, FadePerSecond * Time.deltaTime);
                plate.color = color;
            }
        }

        private void Light(Vector2Int direction, Color color) => plates[direction].color = color;

        private void AddPlate(Vector2Int direction, Color color)
        {
            color.a = IdleAlpha;
            plates.Add(direction, PlaceholderSprite.Create("Plate", Map.RoomObject(Room),
                ToMapCell(center + direction), new Vector2(PlateSize, PlateSize), color, 2));
        }
    }
}
