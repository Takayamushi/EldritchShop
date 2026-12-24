using System;
using System.Collections;
using System.Collections.Generic;
using EldritchShop.Dungeon;
using EldritchShop.Rhythm;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Plays the dungeon in the loaded scene: walks on the beat, at a high BPM to keep tests short.</summary>
    public sealed class DungeonWalker
    {
        private const double Bpm = 240;

        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private readonly BeatClock clock = UnityEngine.Object.FindFirstObjectByType<BeatClock>();
        private readonly DungeonMap map = UnityEngine.Object.FindFirstObjectByType<DungeonMap>();
        private readonly RoomPuzzle[] puzzles =
            UnityEngine.Object.FindObjectsByType<RoomPuzzle>(FindObjectsSortMode.None);

        public PlayerMovement Player { get; } = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        public DungeonLayout Layout => map.Layout;

        /// <summary>Call this once, a frame or more after the scene has loaded.</summary>
        public IEnumerator SpeedUp()
        {
            clock.Play(null, new BeatMap(Bpm, 0));
            yield return WaitForBeat(1);
        }

        /// <summary>
        /// Takes the shortest way that hurts nobody, and solves the puzzles on the way.
        /// The target itself may be harmful.
        /// </summary>
        public IEnumerator WalkTo(Vector2Int target)
        {
            while (Player.Cell != target)
                yield return StepTowards(target);
        }

        /// <summary>Solves the puzzle of the room or, when there is none left, takes one step of the shortest way.</summary>
        public IEnumerator StepTowards(Vector2Int target)
        {
            RoomPuzzle puzzle = UnsolvedPuzzle();
            if (puzzle != null)
                yield return Solve(puzzle);
            else
                yield return Move(FindPath(Player.Cell, target)[0]);
        }

        /// <summary>The puzzle of the room the player is in, or null when there is none left to solve.</summary>
        public RoomPuzzle UnsolvedPuzzle() =>
            Array.Find(puzzles, puzzle => puzzle.Room == Layout.RoomOf(Player.Cell) && !puzzle.IsSolved);

        public IEnumerator Solve(RoomPuzzle puzzle)
        {
            float deadline = Time.realtimeSinceStartup + 60f;
            while (!puzzle.IsSolved)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), $"{puzzle.name} was not solved.");
                switch (puzzle)
                {
                    case FollowLightPuzzle light:
                        // After a break the player can already stand on the lit tile, and has to step onto it again.
                        yield return Move(Player.Cell == light.NextCell
                            ? Array.Find(Directions, direction => !map.IsHarmful(Player.Cell + direction)
                                && map.Layout.IsWalkable(Player.Cell + direction))
                            : FindPath(Player.Cell, light.NextCell)[0]);
                        break;
                    case EchoPuzzle echo:
                        yield return AnswerEcho(echo);
                        break;
                    case DreamDoublePuzzle dream:
                        yield return Try(FindDoubleSolution(dream, Player.Cell, dream.DoubleCell)[0]);
                        break;
                    default:
                        throw new AssertionException($"The walker cannot solve {puzzle.name}.");
                }
            }
        }

        /// <summary>
        /// The moves that bring the player and the double to the marks without hurting the player,
        /// or null when there is no way.
        /// </summary>
        public List<Vector2Int> FindDoubleSolution(DreamDoublePuzzle puzzle, Vector2Int player, Vector2Int dreamDouble)
        {
            var from = (player, dreamDouble);
            var cameFrom = new Dictionary<(Vector2Int, Vector2Int), ((Vector2Int, Vector2Int) state, Vector2Int direction)>
                { { from, default } };
            var open = new Queue<(Vector2Int, Vector2Int)>();
            open.Enqueue(from);
            while (open.Count > 0)
            {
                (Vector2Int playerCell, Vector2Int doubleCell) = open.Dequeue();
                if (puzzle.IsSolution(playerCell, doubleCell))
                {
                    var moves = new List<Vector2Int>();
                    for (var state = (playerCell, doubleCell); state != from; state = cameFrom[state].state)
                        moves.Add(cameFrom[state].direction);
                    moves.Reverse();
                    return moves;
                }

                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int step = Layout.Step(playerCell, direction);
                    bool isFree = map.CanMove(playerCell, step);
                    var next = (isFree ? step : playerCell, puzzle.MoveDouble(doubleCell, direction));
                    if (isFree && map.IsHarmful(step) || cameFrom.ContainsKey(next))
                        continue;

                    cameFrom.Add(next, ((playerCell, doubleCell), direction));
                    open.Enqueue(next);
                }
            }

            return null;
        }

        /// <summary>Goes through the nearest door and stops there, whatever room is behind it.</summary>
        public IEnumerator LeaveRoom()
        {
            Vector2Int room = Layout.RoomOf(Player.Cell);
            List<Vector2Int> way = null;
            for (int x = 0; x < Layout.Width; x++)
            {
                for (int y = 0; y < Layout.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    bool isBehindDoor = Array.Exists(Directions, direction => Layout.IsDoor(cell)
                        && Layout.IsWalkable(cell + direction) && Layout.RoomOf(cell + direction) == room);
                    if (!isBehindDoor || Layout.RoomOf(cell) == room)
                        continue;

                    List<Vector2Int> candidate = FindPath(Player.Cell, cell);
                    if (candidate != null && (way == null || candidate.Count < way.Count))
                        way = candidate;
                }
            }

            Assert.That(way, Is.Not.Null, "The room has no way out.");
            foreach (Vector2Int direction in way)
                yield return Move(direction);
        }

        /// <summary>Makes one move on the beat, and waits for the next beat.</summary>
        public IEnumerator Move(Vector2Int direction)
        {
            Vector2Int from = Player.Cell;
            yield return Try(direction);
            Assert.That(Player.Cell, Is.Not.EqualTo(from), $"The move {direction} from {from} failed.");
        }

        /// <summary>Like Move, but the way may be blocked.</summary>
        public IEnumerator Try(Vector2Int direction)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            MoveAttempt attempt = Player.TryMove(direction, now - clock.Judge(now).Offset);
            Assert.That(attempt.Result, Is.EqualTo(MoveResult.Moved).Or.EqualTo(MoveResult.Blocked));
            yield return WaitForBeat(attempt.Judgement.Beat + 1);
        }

        private IEnumerator AnswerEcho(EchoPuzzle echo)
        {
            int beat = clock.Judge(Time.realtimeSinceStartupAsDouble).Beat;
            if (echo.IsPlayersTurn(beat))
                yield return Try(echo.Expected);
            else
                yield return WaitForBeat(beat + 1);
        }

        public Vector2Int FindTile(DungeonTile tile)
        {
            for (int x = 0; x < Layout.Width; x++)
            {
                for (int y = 0; y < Layout.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (Layout.TileAt(cell) == tile && FindPath(Player.Cell, cell) != null)
                        return cell;
                }
            }

            throw new AssertionException($"No {tile} can be reached.");
        }

        public IEnumerator WaitForBeats(int count)
        {
            yield return WaitForBeat((int)clock.CurrentBeat + count);
        }

        private IEnumerator WaitForBeat(int beat)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (clock.CurrentBeat < beat)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The beat clock is not running.");
                yield return null;
            }
        }

        /// <summary>The directions to move in, or null when there is no way.</summary>
        private List<Vector2Int> FindPath(Vector2Int from, Vector2Int to)
        {
            var cameFrom = new Dictionary<Vector2Int, (Vector2Int cell, Vector2Int direction)> { { from, default } };
            var open = new Queue<Vector2Int>();
            open.Enqueue(from);
            while (open.Count > 0 && !cameFrom.ContainsKey(to))
            {
                Vector2Int cell = open.Dequeue();
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = Layout.Step(cell, direction);
                    if (!Layout.IsWalkable(next) || cameFrom.ContainsKey(next) || next != to && map.IsHarmful(next))
                        continue;

                    cameFrom.Add(next, (cell, direction));
                    open.Enqueue(next);
                }
            }

            if (!cameFrom.ContainsKey(to))
                return null;

            var path = new List<Vector2Int>();
            for (Vector2Int cell = to; cell != from; cell = cameFrom[cell].cell)
                path.Add(cameFrom[cell].direction);
            path.Reverse();
            return path;
        }
    }
}
