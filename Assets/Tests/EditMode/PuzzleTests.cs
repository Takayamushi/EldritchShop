using System;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    [Category("Puzzles")]
    public sealed class PuzzleTests
    {
        private static readonly Vector2Int First = new Vector2Int(1, 1);
        private static readonly Vector2Int Second = new Vector2Int(2, 1);
        private static readonly Vector2Int Third = new Vector2Int(2, 2);

        private LightPath path;

        [SetUp]
        public void CreatePath() => path = new LightPath(new[] { First, Second, Third });

        [Test]
        public void TheLightPathIsCompleteAfterAStepOnEveryBeat()
        {
            Assert.That(path.Step(First, 7), Is.True);
            Assert.That(path.Tick(8), Is.True);
            Assert.That(path.Step(Second, 8), Is.True);
            Assert.That(path.IsComplete, Is.False);
            Assert.That(path.Step(Third, 9), Is.True);
            Assert.That(path.IsComplete, Is.True);
        }

        [Test]
        public void AMissedBeatBreaksTheLightPath()
        {
            path.Step(First, 7);

            // The input window of beat 8 is only over by beat 9.
            Assert.That(path.Tick(8), Is.True);
            Assert.That(path.Tick(9), Is.False);
            Assert.That(path.Progress, Is.Zero);
        }

        [Test]
        public void AStepBesideTheLightPathBreaksIt()
        {
            path.Step(First, 7);

            Assert.That(path.Step(new Vector2Int(1, 2), 8), Is.False);
            Assert.That(path.Progress, Is.Zero);
        }

        [Test]
        public void TheEchoShowsAPatternAndThenWaitsForTheAnswer()
        {
            var game = new EchoGame(new[] { "LR" });
            game.Begin(3);

            Assert.That(game.ShownCount(4), Is.Zero);
            Assert.That(game.ShownCount(5), Is.EqualTo(1));
            Assert.That(game.ShownCount(6), Is.EqualTo(2));
            Assert.That(game.Answer(Vector2Int.right, 6), Is.EqualTo(EchoResult.Ignored), "The pattern is still shown.");
            Assert.That(game.IsPlayersTurn(6), Is.False);
            Assert.That(game.IsPlayersTurn(7), Is.True);
        }

        [Test]
        public void TheEchoAcceptsAnAnswerWithPauses()
        {
            var game = new EchoGame(new[] { "LR", "UD" });
            game.Begin(0);

            Assert.That(game.Answer(Vector2Int.left, 7), Is.EqualTo(EchoResult.Right));
            game.Tick(12);
            Assert.That(game.Answer(Vector2Int.right, 12), Is.EqualTo(EchoResult.RoundPassed));
            Assert.That(game.IsComplete, Is.False);

            Assert.That(game.ShownCount(13), Is.Zero);
            Assert.That(game.ShownCount(14), Is.EqualTo(1));
            Assert.That(game.Answer(Vector2Int.up, 16), Is.EqualTo(EchoResult.Right));
            Assert.That(game.Answer(Vector2Int.down, 17), Is.EqualTo(EchoResult.RoundPassed));
            Assert.That(game.IsComplete, Is.True);
        }

        [Test]
        public void TheEchoShowsTheSameRoundAgainAfterAMistake()
        {
            var game = new EchoGame(new[] { "LR", "UD" });
            game.Begin(0);
            game.Answer(Vector2Int.left, 4);
            game.Answer(Vector2Int.right, 5);

            Assert.That(game.Answer(Vector2Int.up, 9), Is.EqualTo(EchoResult.Right));
            Assert.That(game.Answer(Vector2Int.up, 10), Is.EqualTo(EchoResult.Wrong));
            Assert.That(game.Round, Is.EqualTo(1));
            Assert.That(game.Progress, Is.Zero);
            Assert.That(game.IsPlayersTurn(11), Is.False);
            Assert.That(game.ShownCount(12), Is.EqualTo(1));
        }

        [Test]
        public void TheEchoShowsThePatternAgainWhenThePlayerWaitsForLong()
        {
            var game = new EchoGame(new[] { "LR" });
            game.Begin(0);

            game.Tick(11);
            Assert.That(game.IsPlayersTurn(11), Is.True);
            game.Tick(12);
            Assert.That(game.IsPlayersTurn(12), Is.False);
            Assert.That(game.ShownCount(12), Is.EqualTo(1));
        }

        [Test]
        public void TheEchoCanPauseLongerAndHaveLessPatience()
        {
            var game = new EchoGame(new[] { "LR" }, 4, 3);
            game.Begin(0);

            Assert.That(game.ShownCount(3), Is.Zero);
            Assert.That(game.ShownCount(4), Is.EqualTo(1));
            Assert.That(game.IsPlayersTurn(6), Is.True);
            game.Tick(8);
            Assert.That(game.IsPlayersTurn(8), Is.True);
            game.Tick(9);
            Assert.That(game.IsPlayersTurn(9), Is.False);
            Assert.That(game.ShownCount(9), Is.EqualTo(1));

            Assert.That(game.Answer(Vector2Int.up, 11), Is.EqualTo(EchoResult.Wrong));
            Assert.That(game.ShownCount(14), Is.Zero);
            Assert.That(game.ShownCount(15), Is.EqualTo(1));
        }

        [TestCase("")]
        [TestCase("L?R")]
        public void TheEchoRejectsABrokenPattern(string pattern)
        {
            Assert.That(() => new EchoGame(new[] { pattern }), Throws.InstanceOf<FormatException>());
        }
    }
}
