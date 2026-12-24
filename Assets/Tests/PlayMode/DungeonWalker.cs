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

        private readonly BeatClock clock = Object.FindFirstObjectByType<BeatClock>();
        private readonly DungeonMap map = Object.FindFirstObjectByType<DungeonMap>();

        public PlayerMovement Player { get; } = Object.FindFirstObjectByType<PlayerMovement>();
        public DungeonLayout Layout => map.Layout;

        /// <summary>Call this once, a frame or more after the scene has loaded.</summary>
        public IEnumerator SpeedUp()
        {
            clock.Play(null, new BeatMap(Bpm, 0));
            yield return WaitForBeat(1);
        }

        /// <summary>Takes the shortest way that hurts nobody. The target itself may be harmful.</summary>
        public IEnumerator WalkTo(Vector2Int target)
        {
            foreach (Vector2Int direction in FindPath(Player.Cell, target))
                yield return Move(direction);
        }

        /// <summary>Makes one move on the beat, and waits for the next beat.</summary>
        public IEnumerator Move(Vector2Int direction)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            MoveAttempt attempt = Player.TryMove(direction, now - clock.Judge(now).Offset);
            Assert.That(attempt.Result, Is.EqualTo(MoveResult.Moved), $"The move {direction} from {Player.Cell} failed.");
            yield return WaitForBeat(attempt.Judgement.Beat + 1);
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
