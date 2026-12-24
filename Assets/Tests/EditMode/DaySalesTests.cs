using System;
using EldritchShop.Game;
using NUnit.Framework;

namespace EldritchShop.Tests
{
    [Category("Shop")]
    public sealed class DaySalesTests
    {
        [Test]
        public void EverySaleAddsUp()
        {
            var sales = new DaySales();
            Assert.That(sales.CuriosSold, Is.Zero);
            Assert.That(sales.CoinsEarned, Is.Zero);

            sales.Add(20);
            sales.Add(45);

            Assert.That(sales.CuriosSold, Is.EqualTo(2));
            Assert.That(sales.CoinsEarned, Is.EqualTo(65));
        }

        [Test]
        public void ANewDayStartsWithNothingSold()
        {
            var sales = new DaySales();
            sales.Add(20);

            sales.StartDay();

            Assert.That(sales.CuriosSold, Is.Zero);
            Assert.That(sales.CoinsEarned, Is.Zero);
        }

        [Test]
        public void ANegativePriceIsRefused()
        {
            var sales = new DaySales();

            Assert.That(() => sales.Add(-1), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(sales.CuriosSold, Is.Zero);
            Assert.That(sales.CoinsEarned, Is.Zero);
        }
    }
}
