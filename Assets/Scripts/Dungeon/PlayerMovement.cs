using System;
using EldritchShop.Rhythm;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Dungeon
{
    public enum MoveResult
    {
        Moved,

        /// <summary>On the beat, but a wall is in the way.</summary>
        Blocked,

        OffBeat,

        /// <summary>The player already moved on this beat.</summary>
        BeatAlreadyUsed
    }

    public readonly struct MoveAttempt
    {
        public MoveAttempt(Vector2Int direction, BeatJudgement judgement, MoveResult result)
        {
            Direction = direction;
            Judgement = judgement;
            Result = result;
        }

        public Vector2Int Direction { get; }
        public BeatJudgement Judgement { get; }
        public MoveResult Result { get; }
    }

    /// <summary>Moves the player one tile for each input on the beat. An off-beat input does not move the player.</summary>
    public sealed class PlayerMovement : MonoBehaviour
    {
        private const float LongestSlideInBeats = 0.25f;

        [SerializeField] private BeatClock clock;
        [SerializeField] private Room room;
        [SerializeField, Min(0.01f)] private float slideSeconds = 0.1f;

        private (InputAction action, Action<InputAction.CallbackContext> handler)[] inputs;
        private int lastUsedBeat = -1;
        private Vector3 slideFrom;
        private Vector3 slideTo;
        private float slideProgress = 1f;

        public event Action<MoveAttempt> MoveAttempted;

        /// <summary>The tile the player is on. It changes at once, while the sprite slides to it.</summary>
        public Vector2Int Cell { get; private set; }

        private void Awake()
        {
            InputActionMap map = InputSystem.actions.FindActionMap("Dungeon", true);
            inputs = new[]
            {
                CreateInput(map, "MoveUp", Vector2Int.up),
                CreateInput(map, "MoveDown", Vector2Int.down),
                CreateInput(map, "MoveLeft", Vector2Int.left),
                CreateInput(map, "MoveRight", Vector2Int.right)
            };
        }

        private void OnEnable()
        {
            clock.Started += ForgetUsedBeat;
            foreach (var (action, handler) in inputs)
            {
                action.performed += handler;
                action.Enable();
            }
        }

        private void OnDisable()
        {
            clock.Started -= ForgetUsedBeat;
            foreach (var (action, handler) in inputs)
            {
                action.performed -= handler;
                action.Disable();
            }
        }

        private void Start()
        {
            Cell = room.Layout.Start;
            transform.position = room.CellToWorld(Cell);
        }

        private void Update()
        {
            if (slideProgress >= 1f)
                return;

            float duration = Mathf.Min(slideSeconds, LongestSlideInBeats * (float)clock.Map.SecondsPerBeat);
            slideProgress = Mathf.Min(1f, slideProgress + Time.deltaTime / duration);
            transform.position = Vector3.Lerp(slideFrom, slideTo, Mathf.SmoothStep(0f, 1f, slideProgress));
        }

        /// <param name="inputRealtime">When the input was pressed, on the Time.realtimeSinceStartup timeline.</param>
        public MoveAttempt TryMove(Vector2Int direction, double inputRealtime)
        {
            BeatJudgement judgement = clock.Judge(inputRealtime);
            var attempt = new MoveAttempt(direction, judgement, Resolve(direction, judgement));
            MoveAttempted?.Invoke(attempt);
            return attempt;
        }

        private MoveResult Resolve(Vector2Int direction, BeatJudgement judgement)
        {
            if (!judgement.IsOnBeat)
                return MoveResult.OffBeat;
            if (judgement.Beat == lastUsedBeat)
                return MoveResult.BeatAlreadyUsed;

            lastUsedBeat = judgement.Beat;
            Vector2Int target = Cell + direction;
            if (!room.Layout.IsWalkable(target))
                return MoveResult.Blocked;

            Cell = target;
            slideFrom = transform.position;
            slideTo = room.CellToWorld(target);
            slideProgress = 0f;
            return MoveResult.Moved;
        }

        private void ForgetUsedBeat() => lastUsedBeat = -1;

        private (InputAction, Action<InputAction.CallbackContext>) CreateInput(InputActionMap map, string action,
            Vector2Int direction) => (map.FindAction(action, true), context => TryMove(direction, context.time));
    }
}
