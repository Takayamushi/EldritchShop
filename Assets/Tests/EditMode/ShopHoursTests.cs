using System;
using EldritchShop.Game;
using NUnit.Framework;

namespace EldritchShop.Tests
{
    public sealed class ShopHoursTests
    {
        [Test]
        public void TimeHaltsAtEachArrivalHoweverMuchPasses()
        {
            var hours = new ShopHours(new[] { 11f, 14f });
            Assert.That(hours.Now, Is.EqualTo(9f));

            Assert.That(hours.Pass(1f, 0), Is.False);
            Assert.That(hours.Now, Is.EqualTo(10f));
            Assert.That(hours.Pass(100f, 0), Is.True);
            Assert.That(hours.Now, Is.EqualTo(11f));
            Assert.That(hours.Pass(100f, 1), Is.True);
            Assert.That(hours.Now, Is.EqualTo(14f));
        }

        [Test]
        public void TheShopClosesOnlyAfterTheLastCustomer()
        {
            var hours = new ShopHours(new[] { 11f, 14f });
            hours.Pass(100f, 0);

            // Still waiting for the second customer, so closing time does not come.
            Assert.That(hours.Pass(100f, 1), Is.True);
            Assert.That(hours.Now, Is.EqualTo(14f));

            Assert.That(hours.Pass(2f, 2), Is.False);
            Assert.That(hours.Now, Is.EqualTo(16f));
            Assert.That(hours.Pass(100f, 2), Is.True);
            Assert.That(hours.Now, Is.EqualTo(17f));
        }

        [Test]
        public void SkippingGoesToTheNextArrivalOrToClosing()
        {
            var hours = new ShopHours(new[] { 11f, 14f });

            hours.Skip(0);
            Assert.That(hours.Now, Is.EqualTo(11f));
            hours.Skip(1);
            Assert.That(hours.Now, Is.EqualTo(14f));
            hours.Skip(2);
            Assert.That(hours.Now, Is.EqualTo(17f));
        }

        [Test]
        public void ANewDayStartsAtOpeningTimeAgain()
        {
            var hours = new ShopHours(new[] { 11f });
            hours.Skip(1);

            hours.StartDay();

            Assert.That(hours.Now, Is.EqualTo(9f));
            Assert.That(hours.Pass(100f, 0), Is.True);
            Assert.That(hours.Now, Is.EqualTo(11f));
        }

        [Test]
        public void ArrivalsOutOfOrderOrOutsideTheOpeningHoursAreRefused()
        {
            Assert.That(() => new ShopHours(new[] { 14f, 11f }), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => new ShopHours(new[] { 8f }), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => new ShopHours(new[] { 11f, 18f }), Throws.InstanceOf<ArgumentException>());
        }
    }
}
