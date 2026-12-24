using EldritchShop.Rhythm;
using NUnit.Framework;

namespace EldritchShop.Tests
{
    [Category("Rhythm")]
    public sealed class BeatTimingTests
    {
        private const double Window = 0.2;

        [TestCase(60, 1.0)]
        [TestCase(120, 0.5)]
        [TestCase(150, 0.4)]
        public void BeatsFollowTheBpm(double bpm, double secondsPerBeat)
        {
            var map = new BeatMap(bpm, 0.25);

            Assert.That(map.TimeOfBeat(0), Is.EqualTo(0.25).Within(1e-9));
            Assert.That(map.TimeOfBeat(400), Is.EqualTo(0.25 + 400 * secondsPerBeat).Within(1e-9));
            Assert.That(map.BeatAt(map.TimeOfBeat(7)), Is.EqualTo(7).Within(1e-9));
        }

        [Test]
        public void InputIsJudgedAgainstTheNearestBeat()
        {
            var map = new BeatMap(120, 0);

            BeatJudgement early = BeatJudge.Judge(map, 1.45, Window);
            BeatJudgement late = BeatJudge.Judge(map, 1.55, Window);

            Assert.That(early.Beat, Is.EqualTo(3));
            Assert.That(early.Offset, Is.EqualTo(-0.05).Within(1e-9));
            Assert.That(early.IsOnBeat, Is.True);
            Assert.That(late.Beat, Is.EqualTo(3));
            Assert.That(late.Offset, Is.EqualTo(0.05).Within(1e-9));
            Assert.That(late.IsOnBeat, Is.True);
        }

        [Test]
        public void SameDelayCanBeOnBeatInASlowTrackAndOffBeatInAFastOne()
        {
            const double delay = 0.09;

            Assert.That(BeatJudge.Judge(new BeatMap(90, 0), delay, Window).IsOnBeat, Is.True);
            Assert.That(BeatJudge.Judge(new BeatMap(180, 0), delay, Window).IsOnBeat, Is.False);
        }

        [Test]
        public void InputBeforeTheFirstBeatOnlyCountsInsideItsWindow()
        {
            var map = new BeatMap(120, 1);

            Assert.That(BeatJudge.Judge(map, 0.5, Window).IsOnBeat, Is.False);
            Assert.That(BeatJudge.Judge(map, 0.95, Window).IsOnBeat, Is.True);
        }

        [Test]
        public void BpmMustBeAboveZero()
        {
            Assert.That(() => new BeatMap(0, 0), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
        }
    }
}
