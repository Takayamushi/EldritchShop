using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    [Category("Shop")]
    public sealed class QuadTests
    {
        // Bottom left, top left, top right, bottom right, with a top that slopes down to the right.
        private static readonly Vector2[] Slanted =
        {
            new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(4f, 2f), new Vector2(4f, 0f)
        };

        [Test]
        public void ItContainsOnlyWhatLiesInsideTheShape()
        {
            Assert.That(Quad.Contains(Slanted, new Vector2(1f, 1f)), Is.True);
            Assert.That(Quad.Contains(Slanted, new Vector2(5f, 1f)), Is.False);
            // Within the bounds, but above the sloping top.
            Assert.That(Quad.Contains(Slanted, new Vector2(3f, 3.5f)), Is.False);
        }

        [Test]
        public void TheBoundsReachEveryCorner()
        {
            Assert.That(Quad.Bounds(Slanted), Is.EqualTo(new Rect(0f, 0f, 4f, 4f)));
        }
    }
}
