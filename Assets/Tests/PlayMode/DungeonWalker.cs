using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Rhythm;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Plays the dungeon in the loaded scene: walks on the beat, at a high BPM to keep tests short.</summary>
    public sealed class DungeonWalker
    {
        private const double Bpm = 720;

        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private static readonly Vector2Int[] DirectionsAndWaiting =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.zero };

        private readonly BeatClock clock = UnityEngine.Object.FindFirstObjectByType<BeatClock>();
        private readonly DungeonMap map = UnityEngine.Object.FindFirstObjectByType<DungeonMap>();
        private readonly Dictionary<(EnemyPattern, Vector2Int, Vector2Int, int), Vector2Int> enemyMoves =
            new Dictionary<(EnemyPattern, Vector2Int, Vector2Int, int), Vector2Int>();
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
        /// Takes the shortest way that neither hurts the player nor eliminates an enemy, waiting where it has to,
        /// and solves the puzzles on the way. The target itself may be a hazard.
        /// </summary>
        public IEnumerator WalkTo(Vector2Int target)
        {
            while (Player.Cell != target)
                yield return StepTowards(target);
        }

        /// <summary>
        /// Solves the puzzle of the room or, when there is none left, takes one step of the shortest way or waits a beat.
        /// </summary>
        public IEnumerator StepTowards(Vector2Int target)
        {
            RoomPuzzle puzzle = UnsolvedPuzzle();
            if (puzzle != null)
                yield return Solve(puzzle);
            else
                yield return MoveOrWait(FindPath(Player.Cell, target)[0]);
        }

        private IEnumerator MoveOrWait(Vector2Int direction)
        {
            if (direction == Vector2Int.zero)
                yield return WaitForBeats(1);
            else
                yield return Move(direction);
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
            Vector2Int target = default;
            int shortest = int.MaxValue;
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
                    if (candidate == null || candidate.Count >= shortest)
                        continue;

                    shortest = candidate.Count;
                    target = cell;
                }
            }

            Assert.That(shortest, Is.LessThan(int.MaxValue), "The room has no way out.");
            while (Layout.RoomOf(Player.Cell) == room)
                yield return StepTowards(target);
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

        /// <summary>
        /// The directions to move in, with zero for a beat of waiting, or null when there is no way.
        /// Knows where the enemies will be, because their patterns are not random.
        /// </summary>
        private List<Vector2Int> FindPath(Vector2Int from, Vector2Int to)
        {
            Enemy enemy = EnemyIn(Layout.RoomOf(from));
            Moment start = enemy == null
                ? new Moment(from, null, default, 0)
                : new Moment(from, enemy, enemy.Cell, enemy.Turn % enemy.Pattern.Period);
            var cameFrom = new Dictionary<Moment, (Moment moment, Vector2Int direction)> { { start, default } };
            var open = new Queue<Moment>();
            open.Enqueue(start);
            while (open.Count > 0)
            {
                Moment current = open.Dequeue();
                if (current.Player == to)
                {
                    var path = new List<Vector2Int>();
                    for (Moment moment = current; !moment.Equals(start); moment = cameFrom[moment].moment)
                        path.Add(cameFrom[moment].direction);
                    path.Reverse();
                    return path;
                }

                foreach (Vector2Int direction in DirectionsAndWaiting)
                {
                    if (!TryStep(current, direction, to, out Moment next) || cameFrom.ContainsKey(next))
                        continue;

                    cameFrom.Add(next, (current, direction));
                    open.Enqueue(next);
                }
            }

            return null;
        }

        /// <summary>One beat and the enemy's turn after it. Fails when the player would be blocked, hurt or strike.</summary>
        private bool TryStep(Moment moment, Vector2Int direction, Vector2Int target, out Moment next)
        {
            next = default;
            bool isWaiting = direction == Vector2Int.zero;
            Vector2Int cell = isWaiting ? moment.Player : Layout.Step(moment.Player, direction);
            if (!Layout.IsWalkable(cell) || cell != target && Layout.TileAt(cell) == DungeonTile.Hazard)
                return false;

            if (Layout.RoomOf(cell) != Layout.RoomOf(moment.Player))
            {
                // Enemies start over when the player comes in.
                Enemy enemy = EnemyIn(Layout.RoomOf(cell));
                moment = new Moment(cell, enemy, enemy == null ? default : enemy.StartCell, 0);
            }
            else if (moment.Enemy != null && (cell == moment.EnemyCell
                || !isWaiting && Layout.Strikes(moment.Player, cell, moment.EnemyCell)))
            {
                return false;
            }

            if (moment.Enemy == null)
            {
                next = new Moment(cell, null, default, 0);
                return true;
            }

            Vector2Int enemyCell = NextCell(moment.Enemy.Pattern, moment.EnemyCell, cell, moment.Turn);
            next = new Moment(cell, moment.Enemy, enemyCell, (moment.Turn + 1) % moment.Enemy.Pattern.Period);
            return enemyCell != cell;
        }

        /// <summary>Remembers each answer, so that planning stays much shorter than a beat.</summary>
        private Vector2Int NextCell(EnemyPattern pattern, Vector2Int cell, Vector2Int player, int turn)
        {
            var key = (pattern, cell, player, turn);
            if (!enemyMoves.TryGetValue(key, out Vector2Int next))
            {
                next = pattern.Next(cell, player, turn);
                enemyMoves.Add(key, next);
            }

            return next;
        }

        /// <summary>The enemy of a room, or null. The walker can only plan for one.</summary>
        private Enemy EnemyIn(Vector2Int room) =>
            map.Enemies.SingleOrDefault(enemy => Layout.RoomOf(enemy.Cell) == room);

        /// <summary>Where the player and the enemy of the same room are on a beat.</summary>
        private readonly struct Moment : IEquatable<Moment>
        {
            public Moment(Vector2Int player, Enemy enemy, Vector2Int enemyCell, int turn)
            {
                Player = player;
                Enemy = enemy;
                EnemyCell = enemyCell;
                Turn = turn;
            }

            public Vector2Int Player { get; }
            public Enemy Enemy { get; }
            public Vector2Int EnemyCell { get; }
            public int Turn { get; }

            public bool Equals(Moment other) => Player == other.Player && EnemyCell == other.EnemyCell
                && Turn == other.Turn && ReferenceEquals(Enemy, other.Enemy);

            public override bool Equals(object other) => other is Moment moment && Equals(moment);

            public override int GetHashCode() => (Player, EnemyCell, Turn).GetHashCode();
        }
    }
}
