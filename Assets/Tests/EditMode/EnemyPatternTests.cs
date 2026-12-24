using System;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    [Category("Enemies")]
    public sealed class EnemyPatternTests
    {
        private static readonly Vector2Int Start = new Vector2Int(3, 1);

        [Test]
        public void ARouteIsWalkedOverAndOver()
        {
            var pattern = new RoutePattern(Parse("#######", "#P....#", "#######"), Start, "LLRR");
            var expected = new[] { 2, 1, 2, 3, 2, 1, 2, 3 };

            Vector2Int cell = Start;
            for (int turn = 0; turn < expected.Length; turn++)
            {
                cell = pattern.Next(cell, Vector2Int.one, turn);
                Assert.That(cell, Is.EqualTo(new Vector2Int(expected[turn], 1)), $"Turn {turn}");
            }
        }

        [TestCase("", TestName = "RejectsAnEmptyRoute")]
        [TestCase("LL", TestName = "RejectsARouteThatDoesNotReturn")]
        [TestCase("UD", TestName = "RejectsARouteIntoAWall")]
        [TestCase("RRLL", TestName = "RejectsARouteIntoAHazard")]
        [TestCase("?", TestName = "RejectsAnUnknownDirection")]
        public void RejectsABrokenRoute(string route)
        {
            DungeonLayout layout = Parse("#######", "#P...^#", "#######");
            Assert.That(() => new RoutePattern(layout, Start, route), Throws.InstanceOf<FormatException>());
        }

        [Test]
        public void AFollowerMovesOnEverySecondTurnUntilItReachesThePlayer()
        {
            var pattern = new FollowPattern(Parse("#######", "#P....#", "#######"), Start);
            var player = new Vector2Int(1, 1);

            Assert.That(pattern.Next(Start, player, 0), Is.EqualTo(Start));
            Assert.That(pattern.Next(Start, player, 1), Is.EqualTo(new Vector2Int(2, 1)));
            Assert.That(pattern.Next(new Vector2Int(2, 1), player, 2), Is.EqualTo(new Vector2Int(2, 1)));
            Assert.That(pattern.Next(new Vector2Int(2, 1), player, 3), Is.EqualTo(player));
            Assert.That(pattern.Next(player, player, 5), Is.EqualTo(player));
        }

        [Test]
        public void AFollowerWithOneTurnPerStepMovesOnEveryTurn()
        {
            var pattern = new FollowPattern(Parse("#######", "#P....#", "#######"), Start, 1);
            var player = new Vector2Int(1, 1);

            Assert.That(pattern.Period, Is.EqualTo(1));
            Assert.That(pattern.Next(Start, player, 0), Is.EqualTo(new Vector2Int(2, 1)));
            Assert.That(pattern.Next(new Vector2Int(2, 1), player, 1), Is.EqualTo(player));
        }

        [Test]
        public void AFollowerWithThreeTurnsPerStepRestsForTwo()
        {
            var pattern = new FollowPattern(Parse("#######", "#P....#", "#######"), Start, 3);
            var player = new Vector2Int(1, 1);
            var next = new Vector2Int(2, 1);

            Assert.That(pattern.Period, Is.EqualTo(3));
            Assert.That(pattern.Next(Start, player, 0), Is.EqualTo(Start));
            Assert.That(pattern.Next(Start, player, 1), Is.EqualTo(Start));
            Assert.That(pattern.Next(Start, player, 2), Is.EqualTo(next));
            Assert.That(pattern.Next(next, player, 3), Is.EqualTo(next));
            Assert.That(pattern.Next(next, player, 5), Is.EqualTo(player));
        }

        [Test]
        public void AFollowerWalksAroundHazards()
        {
            var pattern = new FollowPattern(Parse("#######", "#.....#", "#P^...#", "#######"), Start);

            Assert.That(pattern.Next(Start, new Vector2Int(1, 1), 1), Is.EqualTo(new Vector2Int(3, 2)));
            Assert.That(pattern.Next(new Vector2Int(3, 1), new Vector2Int(2, 1), 1), Is.EqualTo(new Vector2Int(3, 1)),
                "The player stands on the hazard.");
        }

        [Test]
        public void AFollowerGoesBackToItsStartWhileThePlayerIsOnADoor()
        {
            DungeonLayout layout = DungeonLayout.Parse("##############\n#P..........##\n##############",
                new Vector2Int(7, 3));
            var door = new Vector2Int(6, 1);
            var pattern = new FollowPattern(layout, Start);

            Assert.That(layout.IsDoor(door), Is.True);
            Assert.That(pattern.Next(new Vector2Int(5, 1), door, 1), Is.EqualTo(new Vector2Int(4, 1)));
            Assert.That(pattern.Next(Start, door, 1), Is.EqualTo(Start));
        }

        /// <summary>A map of a single room.</summary>
        private static DungeonLayout Parse(params string[] rows) =>
            DungeonLayout.Parse(string.Join("\n", rows), new Vector2Int(rows[0].Length, rows.Length));
    }
}
