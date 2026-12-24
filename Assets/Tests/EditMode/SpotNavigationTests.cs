using EldritchShop.Shop;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    [Category("Shop")]
    public sealed class SpotNavigationTests
    {
        [Test]
        public void ItGoesToTheNearestSpotInTheDirection()
        {
            ShopSpot current = SpotAt(0f, 0f);
            ShopSpot near = SpotAt(2f, 0f);
            ShopSpot far = SpotAt(5f, 0f);
            ShopSpot behind = SpotAt(-1f, 0f);
            var spots = new[] { current, far, behind, near };

            Assert.That(SpotNavigation.Next(spots, current, Vector2.right), Is.SameAs(near));
            Assert.That(SpotNavigation.Next(spots, current, Vector2.left), Is.SameAs(behind));
        }

        [Test]
        public void ASpotStraightAheadWinsOverANearerOneToTheSide()
        {
            ShopSpot current = SpotAt(0f, 0f);
            ShopSpot aside = SpotAt(2f, 2f);
            ShopSpot ahead = SpotAt(0f, 4f);
            var spots = new[] { current, aside, ahead };

            Assert.That(SpotNavigation.Next(spots, current, Vector2.up), Is.SameAs(ahead));
        }

        [Test]
        public void ItStaysWhenNothingLiesInTheDirection()
        {
            ShopSpot current = SpotAt(0f, 0f);
            // Above, and too far to the side to count as being to the right.
            ShopSpot above = SpotAt(1f, 5f);
            var spots = new[] { current, above };

            Assert.That(SpotNavigation.Next(spots, current, Vector2.down), Is.SameAs(current));
            Assert.That(SpotNavigation.Next(spots, current, Vector2.right), Is.SameAs(current));
        }

        private static ShopSpot SpotAt(float x, float y) =>
            new ShopSpot(ShopSpotKind.Curio, new Rect(x - 0.5f, y - 0.5f, 1f, 1f));
    }
}
