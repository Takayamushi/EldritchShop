using System;
using EldritchShop.Rhythm;
using UnityEngine;

namespace EldritchShop.Dungeon
{
    /// <summary>
    /// A puzzle that keeps the doors of its room shut from the inside until it is solved.
    /// It begins when the player enters, and can always be tried again.
    /// </summary>
    public abstract class RoomPuzzle : MonoBehaviour
    {
        [SerializeField] private DungeonMap map;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private BeatClock clock;
        [Tooltip("The position of the room on the grid of rooms.")]
        [SerializeField] private Vector2Int room;
        [SerializeField, Range(0f, 1f)] private float volume = 0.4f;

        private AudioSource source;
        private AudioClip solvedSound;
        private bool hasBegun;
        private int lastBeat;

        public Vector2Int Room => room;
        public bool IsSolved { get; private set; }

        protected DungeonMap Map => map;
        protected PlayerMovement Player => movement;

        protected virtual void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;

            // Three rising notes.
            solvedSound = PlaceholderSound.Create("Puzzle solved", 0.6f, time =>
            {
                int note = Math.Min(2, (int)(time / 0.12));
                double[] frequencies = { 523.25, 659.25, 783.99 };
                return Math.Sin(2 * Math.PI * frequencies[note] * time) * Math.Exp(-(time - note * 0.12) * 6) * 0.5;
            });
        }

        protected virtual void Start() => map.SetDoorsShut(room, true);

        protected virtual void OnDestroy() => Destroy(solvedSound);

        private void OnEnable()
        {
            movement.MoveAttempted += HandleMove;
            clock.BeatReached += HandleBeat;
        }

        private void OnDisable()
        {
            movement.MoveAttempted -= HandleMove;
            clock.BeatReached -= HandleBeat;
        }

        /// <summary>The player entered the room on this beat, or the track started over.</summary>
        protected virtual void Begin(int beat)
        {
        }

        /// <summary>The player tried to move inside the room. PlayerMovement has already moved them.</summary>
        protected abstract void OnMove(MoveAttempt attempt);

        protected virtual void OnBeat(int beat)
        {
        }

        protected Vector2Int ToMapCell(Vector2Int cellInRoom) => room * map.Layout.RoomSize + cellInRoom;

        protected void Play(AudioClip sound) => source.PlayOneShot(sound, volume);

        protected void Solve()
        {
            IsSolved = true;
            map.SetDoorsShut(room, false);
            Play(solvedSound);
        }

        private void HandleMove(MoveAttempt attempt)
        {
            if (IsSolved || map.Layout.RoomOf(movement.Cell) != room)
                return;

            if (!hasBegun)
                BeginAt(attempt.Judgement.Beat);

            // The move that brought the player into the room is not a part of the puzzle.
            bool isEntering = attempt.Result == MoveResult.Moved
                && map.Layout.RoomOf(movement.Cell - attempt.Direction) != room;
            if (!isEntering)
                OnMove(attempt);
        }

        private void HandleBeat(int beat)
        {
            if (IsSolved || !movement.isActiveAndEnabled || map.Layout.RoomOf(movement.Cell) != room)
                return;

            // The player can also start in the room, without a move into it.
            if (!hasBegun || beat < lastBeat)
                BeginAt(beat);
            lastBeat = beat;
            OnBeat(beat);
        }

        private void BeginAt(int beat)
        {
            hasBegun = true;

            // An early input comes before its beat is reached.
            lastBeat = beat - 1;
            Begin(beat);
        }
    }
}
