using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// The room goes dark and signs glow in the niches of its wall, one per beat. When the torches flare up,
    /// the player moves in the same directions, and each right move lights its niche again.
    /// A candle lights for each finished round. A move into a wall counts, so the player can answer from anywhere.
    /// </summary>
    public sealed class EchoPuzzle : RoomPuzzle
    {
        private const int MistakesBeforeHint = 2;
        private const float DarknessAlpha = 0.6f;
        private const float DarknessPerSecond = 2.5f;
        private const float TorchDistance = 3f;
        private const float FlameGrowthPerSecond = 3f;

        private static readonly Color StoneColor = new Color(0.27f, 0.25f, 0.33f);
        private static readonly Color NicheColor = new Color(0.03f, 0.02f, 0.06f);
        private static readonly Color DarknessColor = new Color(0.01f, 0.01f, 0.05f);
        private static readonly Color GhostColor = new Color(0.5f, 0.8f, 1f);
        private static readonly Color FireColor = new Color(1f, 0.7f, 0.3f);
        private static readonly Color WrongColor = new Color(0.9f, 0.15f, 0.2f);
        private static readonly Color CoreColor = new Color(1f, 0.95f, 0.7f);

        // On the lowest floor row, clear of the candles and the beat.
        private static readonly Vector2 HintAnchor = new Vector2(0.5f, 0.65f);
        private static readonly GUIContent Hint =
            new GUIContent("Watch the signs. When the torches burn, move the same way.");

        [Tooltip("The middle of the row of niches, counted from the bottom left of the room. Has to be a wall.")]
        [SerializeField] private Vector2Int display;
        [Tooltip("One for each round: U, D, L and R.")]
        [SerializeField] private string[] patterns;

        private readonly Dictionary<Vector2Int, AudioClip> tones = new Dictionary<Vector2Int, AudioClip>();
        private readonly List<GameObject> niches = new List<GameObject>();
        private readonly List<SpriteRenderer> signs = new List<SpriteRenderer>();
        private readonly List<Transform> torches = new List<Transform>();
        private readonly List<Transform> candles = new List<Transform>();
        private EchoGame game;
        private AudioClip wrongSound;
        private SpriteRenderer darkness;
        private float darknessStrength;
        private float torchStrength;
        private int mistakes;
        private bool isWatching;
        private bool isAnswering;

        /// <summary>The direction that the player has to answer with next.</summary>
        public Vector2Int Expected => game.Expected;

        public bool IsPlayersTurn(int beat) => game.IsPlayersTurn(beat);

        protected override void Awake()
        {
            base.Awake();
            game = new EchoGame(patterns);
            tones.Add(Vector2Int.up, PlaceholderSound.CreateEcho("Echo up", 880));
            tones.Add(Vector2Int.right, PlaceholderSound.CreateEcho("Echo right", 659.25));
            tones.Add(Vector2Int.left, PlaceholderSound.CreateEcho("Echo left", 523.25));
            tones.Add(Vector2Int.down, PlaceholderSound.CreateEcho("Echo down", 440));
            wrongSound = PlaceholderSound.CreateEcho("Echo wrong", 110);
        }

        protected override void Start()
        {
            base.Start();

            Transform parent = Map.RoomObject(Room);
            Vector2Int size = Map.Layout.RoomSize;
            Vector2 middle = ToMapCell(Vector2Int.zero) + new Vector2((size.x - 1) / 2f, (size.y - 1) / 2f);
            darkness = PlaceholderSprite.Create("Darkness", parent, middle, size, Color.clear, 7);

            Vector2 wall = ToMapCell(display);
            torches.Add(AddFlame("Torch", wall + TorchDistance * Vector2.left));
            torches.Add(AddFlame("Torch", wall + TorchDistance * Vector2.right));

            // On the wall across from the niches.
            Vector2 candleWall = ToMapCell(new Vector2Int(display.x, 0));
            for (int i = 0; i < game.RoundCount; i++)
                candles.Add(AddFlame("Candle", candleWall + new Vector2(i - (game.RoundCount - 1) / 2f, 0f)));

            BuildNiches();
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
            BuildNiches();
            isWatching = true;
            isAnswering = false;
        }

        protected override void OnMove(MoveAttempt attempt)
        {
            if (attempt.Result != MoveResult.Moved && attempt.Result != MoveResult.Blocked)
                return;

            int niche = game.Progress;
            EchoResult result = game.Answer(attempt.Direction, attempt.Judgement.Beat);
            if (result == EchoResult.Ignored)
                return;

            // An input just before its beat can come before the signs are cleared.
            if (niche == 0)
                BeginAnswer();

            bool isRight = result != EchoResult.Wrong;
            ShowSign(niche, attempt.Direction, isRight ? FireColor : WrongColor);
            Play(isRight ? tones[attempt.Direction] : wrongSound);

            if (!isRight)
                mistakes++;
            if (result != EchoResult.Right)
                isAnswering = false;

            if (game.IsComplete)
            {
                isWatching = false;
                Solve();
            }
            else
            {
                isWatching = !isAnswering;
            }
        }

        protected override void OnBeat(int beat)
        {
            game.Tick(beat);

            if (game.IsPlayersTurn(beat))
            {
                if (game.Progress == 0)
                    BeginAnswer();
                return;
            }

            int shown = game.ShownCount(beat);
            if (shown == 0)
                return;

            if (shown == 1)
            {
                BuildNiches();
                isWatching = true;
                isAnswering = false;
            }

            Vector2Int direction = game.Pattern[shown - 1];
            ShowSign(shown - 1, direction, GhostColor);
            Play(tones[direction]);
        }

        private void Update()
        {
            darknessStrength = Mathf.MoveTowards(darknessStrength, isWatching ? 1f : 0f, DarknessPerSecond * Time.deltaTime);
            Color color = DarknessColor;
            color.a = DarknessAlpha * darknessStrength;
            darkness.color = color;

            bool areTorchesLit = isAnswering || IsSolved;
            torchStrength = Mathf.MoveTowards(torchStrength, areTorchesLit ? 1f : 0f, FlameGrowthPerSecond * Time.deltaTime);
            foreach (Transform torch in torches)
                ShowFlame(torch, 0.85f * torchStrength);

            for (int i = 0; i < candles.Count; i++)
                ShowFlame(candles[i], i < game.Round ? 0.4f : 0f);
        }

        private void OnGUI()
        {
            // The room speaks for itself, but nobody should stay stuck on it.
            if (!IsSolved && mistakes >= MistakesBeforeHint)
                PlaceholderPanel.Draw(Hint, HintAnchor);
        }

        private void BeginAnswer()
        {
            isWatching = false;
            isAnswering = true;
            foreach (SpriteRenderer sign in signs)
                sign.enabled = false;
        }

        private void ShowSign(int niche, Vector2Int direction, Color color)
        {
            SpriteRenderer sign = signs[niche];
            sign.enabled = true;
            sign.color = color;
            sign.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (Vector2)direction);
        }

        /// <summary>Makes one empty niche for each direction of the round.</summary>
        private void BuildNiches()
        {
            foreach (GameObject niche in niches)
                Destroy(niche);
            niches.Clear();
            signs.Clear();

            int count = game.Pattern.Count;
            for (int i = 0; i < count; i++)
            {
                var niche = new GameObject("Niche");
                niche.transform.SetParent(Map.RoomObject(Room), false);
                niche.transform.localPosition = ToMapCell(display) + new Vector2(i - (count - 1) / 2f, 0f);
                niches.Add(niche);

                PlaceholderSprite.Create("Stone", niche.transform, Vector2.zero, new Vector2(0.94f, 0.94f), StoneColor, 9);
                PlaceholderSprite.Create("Hollow", niche.transform, Vector2.zero, new Vector2(0.78f, 0.78f), NicheColor, 10);
                SpriteRenderer sign = PlaceholderSprite.Create("Sign", niche.transform, Vector2.zero,
                    new Vector2(0.6f, 0.6f), GhostColor, 11);
                sign.sprite = PlaceholderSprite.Arrow;
                sign.enabled = false;
                signs.Add(sign);
            }
        }

        private Transform AddFlame(string flameName, Vector2 position)
        {
            Transform parent = Map.RoomObject(Room);
            PlaceholderSprite.Create($"{flameName} Holder", parent, position + 0.25f * Vector2.down,
                new Vector2(0.16f, 0.45f), StoneColor, 9);

            SpriteRenderer flame = PlaceholderSprite.Create($"{flameName} Flame", parent,
                position + 0.05f * Vector2.down, Vector2.zero, FireColor, 11);
            flame.sprite = PlaceholderSprite.Flame;
            PlaceholderSprite.Create("Core", flame.transform, 0.06f * Vector2.up, new Vector2(0.5f, 0.5f),
                CoreColor, 12).sprite = PlaceholderSprite.Flame;
            return flame.transform;
        }

        private static void ShowFlame(Transform flame, float size)
        {
            // The position makes each flame flicker on its own.
            float flicker = Mathf.PerlinNoise(8f * Time.time, flame.position.x);
            flame.localScale = Vector3.one * (size * (0.8f + 0.4f * flicker));
        }
    }
}
