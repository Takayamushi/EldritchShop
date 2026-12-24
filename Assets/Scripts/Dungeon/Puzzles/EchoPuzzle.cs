using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// Arrows appear in a row of slots, one per beat, and disappear. Then the player moves in the same directions,
    /// and each right move fills its slot. A move into a wall counts, so the player can answer from anywhere.
    /// </summary>
    public sealed class EchoPuzzle : RoomPuzzle
    {
        private const float SlotSize = 0.85f;
        private const float ArrowSize = 0.65f;
        private const float LabelDistance = 4.2f;

        private static readonly Color SlotColor = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color TurnSlotColor = new Color(0.95f, 0.8f, 0.35f, 0.45f);
        private static readonly Color ShownColor = new Color(0.5f, 0.8f, 1f);
        private static readonly Color RightColor = new Color(0.4f, 1f, 0.5f);
        private static readonly Color WrongColor = new Color(1f, 0.25f, 0.25f);

        [Tooltip("The middle of the row of slots, counted from the bottom left of the room. A wall keeps it in view.")]
        [SerializeField] private Vector2Int display;
        [Tooltip("One for each round: U, D, L and R.")]
        [SerializeField] private string[] patterns;

        private readonly Dictionary<Vector2Int, AudioClip> tones = new Dictionary<Vector2Int, AudioClip>();
        private readonly List<SpriteRenderer> slots = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> arrows = new List<SpriteRenderer>();
        private readonly GUIContent label = new GUIContent();
        private EchoGame game;
        private AudioClip wrongSound;

        /// <summary>The direction that the player has to answer with next.</summary>
        public Vector2Int Expected => game.Expected;

        public bool IsPlayersTurn(int beat) => game.IsPlayersTurn(beat);

        protected override void Awake()
        {
            base.Awake();
            game = new EchoGame(patterns);
            tones.Add(Vector2Int.up, PlaceholderSound.CreateBell("Echo up", 880));
            tones.Add(Vector2Int.right, PlaceholderSound.CreateBell("Echo right", 659.25));
            tones.Add(Vector2Int.left, PlaceholderSound.CreateBell("Echo left", 523.25));
            tones.Add(Vector2Int.down, PlaceholderSound.CreateBell("Echo down", 440));
            wrongSound = PlaceholderSound.CreateBell("Echo wrong", 196);
        }

        protected override void Start()
        {
            base.Start();
            BuildSlots();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (AudioClip tone in tones.Values)
                Destroy(tone);
            Destroy(wrongSound);
        }

        protected override void Begin(int beat)
        {
            game.Begin(beat);
            BuildSlots();
            label.text = WatchText;
        }

        protected override void OnMove(MoveAttempt attempt)
        {
            if (attempt.Result != MoveResult.Moved && attempt.Result != MoveResult.Blocked)
                return;

            int slot = game.Progress;
            EchoResult result = game.Answer(attempt.Direction, attempt.Judgement.Beat);
            if (result == EchoResult.Ignored)
                return;

            // An input just before its beat can come before the arrows are cleared.
            if (slot == 0)
                ShowTurn();

            bool isRight = result != EchoResult.Wrong;
            ShowArrow(slot, attempt.Direction, isRight ? RightColor : WrongColor);
            Play(isRight ? tones[attempt.Direction] : wrongSound);

            if (!isRight)
                label.text = "Not quite. Watch again.";
            else if (result == EchoResult.RoundPassed)
                label.text = "Good!";

            if (game.IsComplete)
                Solve();
        }

        protected override void OnBeat(int beat)
        {
            game.Tick(beat);

            if (game.IsPlayersTurn(beat))
            {
                if (game.Progress == 0)
                    ShowTurn();
                return;
            }

            int shown = game.ShownCount(beat);
            if (shown == 0)
                return;

            if (shown == 1)
            {
                BuildSlots();
                label.text = WatchText;
            }

            Vector2Int direction = game.Pattern[shown - 1];
            ShowArrow(shown - 1, direction, ShownColor);
            Play(tones[direction]);
        }

        private string WatchText => $"Watch ({game.Round + 1} of {game.RoundCount})";

        private void OnGUI()
        {
            if (IsSolved || string.IsNullOrEmpty(label.text))
                return;

            Vector3 position = Map.CellToWorld(ToMapCell(display)) + LabelDistance * Vector3.right;
            Vector2 onScreen = Camera.main.WorldToViewportPoint(position);
            PlaceholderPanel.Draw(label, new Vector2(onScreen.x, 1f - onScreen.y));
        }

        private void ShowTurn()
        {
            label.text = "Your turn: move the same way";
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].color = TurnSlotColor;
                arrows[i].enabled = false;
            }
        }

        private void ShowArrow(int slot, Vector2Int direction, Color color)
        {
            SpriteRenderer arrow = arrows[slot];
            arrow.enabled = true;
            arrow.color = color;
            arrow.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (Vector2)direction);
        }

        /// <summary>Makes one empty slot for each direction of the round.</summary>
        private void BuildSlots()
        {
            foreach (SpriteRenderer slot in slots)
                Destroy(slot.gameObject);
            foreach (SpriteRenderer arrow in arrows)
                Destroy(arrow.gameObject);
            slots.Clear();
            arrows.Clear();

            Transform parent = Map.RoomObject(Room);
            int count = game.Pattern.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2 position = ToMapCell(display) + new Vector2(i - (count - 1) / 2f, 0f);
                slots.Add(PlaceholderSprite.Create("Slot", parent, position,
                    new Vector2(SlotSize, SlotSize), SlotColor, 2));

                SpriteRenderer arrow = PlaceholderSprite.Create("Arrow", parent, position,
                    new Vector2(ArrowSize, ArrowSize), Color.clear, 3);
                arrow.sprite = PlaceholderSprite.Arrow;
                arrow.enabled = false;
                arrows.Add(arrow);
            }
        }
    }
}
