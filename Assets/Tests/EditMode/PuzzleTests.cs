using System;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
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
            var game = new EchoGame(new[] { "L-R-" });
            game.Begin(3);

            Assert.That(game.ShownOn(4), Is.EqualTo(Vector2Int.zero), "Entering is too close to the next bar.");
            Assert.That(game.ShownOn(8), Is.EqualTo(Vector2Int.left));
            Assert.That(game.ShownOn(9), Is.EqualTo(Vector2Int.zero));
            Assert.That(game.ShownOn(10), Is.EqualTo(Vector2Int.right));
            Assert.That(game.IsPlayersTurn(11), Is.False);
            Assert.That(game.IsPlayersTurn(12), Is.True);
            Assert.That(game.ExpectedOn(14), Is.EqualTo(Vector2Int.right));
            Assert.That(game.IsPlayersTurn(16), Is.False);
        }

        [Test]
        public void TheEchoMovesOnAfterARightAnswerAndRepeatsAfterAWrongOne()
        {
            var game = new EchoGame(new[] { "L-R-", "UDUD" });
            game.Begin(0);

            game.Answer(Vector2Int.left, 8);
            Assert.That(game.Tick(12), Is.EqualTo(EchoResult.Failed), "The second direction is missing.");
            Assert.That(game.ShownOn(12), Is.EqualTo(Vector2Int.left));

            game.Answer(Vector2Int.left, 16);
            game.Answer(Vector2Int.up, 17);
            game.Answer(Vector2Int.right, 18);
            Assert.That(game.Tick(20), Is.EqualTo(EchoResult.Failed), "There was a move on a rest.");

            game.Answer(Vector2Int.left, 24);
            game.Answer(Vector2Int.right, 26);
            Assert.That(game.Tick(27), Is.EqualTo(EchoResult.None));
            Assert.That(game.Tick(28), Is.EqualTo(EchoResult.Passed));
            Assert.That(game.ShownOn(28), Is.EqualTo(Vector2Int.up));
            Assert.That(game.IsComplete, Is.False);

            for (int beat = 32; beat < 36; beat++)
                Assert.That(game.Answer(game.ExpectedOn(beat), beat), Is.True);
            Assert.That(game.Tick(36), Is.EqualTo(EchoResult.Passed));
            Assert.That(game.IsComplete, Is.True);
        }

        [TestCase("LR")]
        [TestCase("L?R-")]
        public void TheEchoRejectsABrokenPattern(string pattern)
        {
            Assert.That(() => new EchoGame(new[] { pattern }), Throws.InstanceOf<FormatException>());
        }
    }
}
