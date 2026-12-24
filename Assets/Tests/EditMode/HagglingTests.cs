using System.Collections.Generic;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>The rules of haggling, with plain values of its own and a curio worth 20 coins that is for sale at 30.</summary>
    [Category("Customers")]
    public sealed class HagglingTests
    {
        // Two thirds of the way from 100 to 130 percent, so that the customer pays at most 24.
        private const float Generosity = 2f / 3f;

        private readonly List<Object> created = new List<Object>();
        private HagglingData data;

        [SetUp]
        public void CreateData()
        {
            data = ScriptableObject.CreateInstance<HagglingData>();
            created.Add(data);
            // The same for every test, whatever the styles are set to in the game.
            SetStyle("easy", 75, 100, 130, 33, 4, false);
        }

        [TearDown]
        public void DestroyCreated()
        {
            foreach (Object item in created)
                Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void AnAskedPriceIsAgreedToUpToWhatTheCustomerPaysAtMost()
        {
            Haggling haggling = Begin(CreateCurio(30));
            Assert.That(haggling.Offer, Is.EqualTo(15));
            Assert.That(haggling.HighestAsk, Is.EqualTo(30));
            Assert.That(haggling.CanAsk, Is.True);

            Assert.That(haggling.Ask(24), Is.EqualTo(HagglingAnswer.Agreed));
            Assert.That(haggling.Patience, Is.EqualTo(haggling.MostPatience));

            Assert.That(haggling.Ask(25), Is.EqualTo(HagglingAnswer.Refused));
        }

        [Test]
        public void ARefusedPriceCostsPatienceAndRaisesTheOffer()
        {
            Haggling haggling = Begin(CreateCurio(30));

            Assert.That(haggling.Ask(30), Is.EqualTo(HagglingAnswer.Refused));

            Assert.That(haggling.Patience, Is.EqualTo(haggling.MostPatience - 1));
            Assert.That(haggling.Offer, Is.EqualTo(18));
            Assert.That(haggling.HighestAsk, Is.EqualTo(29));
        }

        [Test]
        public void APriceThatIsFarTooMuchCostsMorePatience()
        {
            Haggling haggling = Begin(CreateCurio(40));

            Assert.That(haggling.Ask(31), Is.EqualTo(HagglingAnswer.Refused));

            Assert.That(haggling.Patience, Is.EqualTo(haggling.MostPatience - 2));
        }

        [Test]
        public void ACustomerWithoutPatienceHagglesNoMore()
        {
            Haggling haggling = Begin(CreateCurio(30));
            for (int left = haggling.MostPatience - 1; left > 0; left--)
            {
                Assert.That(haggling.Ask(haggling.HighestAsk), Is.EqualTo(HagglingAnswer.Refused));
                Assert.That(haggling.Patience, Is.EqualTo(left));
            }

            Assert.That(haggling.Ask(haggling.HighestAsk), Is.EqualTo(HagglingAnswer.OutOfPatience));
            Assert.That(haggling.Patience, Is.Zero);
            Assert.That(() => haggling.Ask(haggling.HighestAsk), Throws.InstanceOf<System.InvalidOperationException>());
        }

        [Test]
        public void TheOfferStaysWithinWhatTheCustomerPaysAtMost()
        {
            Set(data, "easy.patience", 6);
            Haggling haggling = Begin(CreateCurio(30));

            while (haggling.Patience > 0 && haggling.CanAsk)
            {
                Assert.That(haggling.Ask(haggling.HighestAsk), Is.Not.EqualTo(HagglingAnswer.Agreed));
                Assert.That(haggling.Offer, Is.LessThanOrEqualTo(24));
            }

            Assert.That(haggling.Offer, Is.EqualTo(24));
        }

        [Test]
        public void TheOfferStaysWithinThePriceOnTheShelf()
        {
            Set(data, "easy.raisePercent", 100);
            CurioItem curio = CreateCurio(25);
            Haggling haggling = Begin(curio);

            Assert.That(haggling.Ask(25), Is.EqualTo(HagglingAnswer.Refused));

            Assert.That(haggling.Offer, Is.EqualTo(24));
            Assert.That(haggling.Offer, Is.LessThanOrEqualTo(curio.Price));
            Assert.That(haggling.CanAsk, Is.False);
        }

        [Test]
        public void NobodyOffersMoreThanThePriceOnTheShelf()
        {
            Haggling haggling = Begin(CreateCurio(10));

            Assert.That(haggling.Offer, Is.EqualTo(10));
            Assert.That(haggling.CanAsk, Is.False);
        }

        [TestCase(15, TestName = "AskingForTheOfferIsNotPossible")]
        [TestCase(14, TestName = "AskingForLessThanTheOfferIsNotPossible")]
        [TestCase(31, TestName = "AskingForMoreThanThePriceOnTheShelfIsNotPossible")]
        public void APriceOutsideTheRangeCannotBeAsked(int price)
        {
            Haggling haggling = Begin(CreateCurio(30));

            Assert.That(() => haggling.Ask(price), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
            Assert.That(haggling.Patience, Is.EqualTo(haggling.MostPatience));
        }

        [Test]
        public void ARefusedPriceCannotBeAskedAgain()
        {
            Haggling haggling = Begin(CreateCurio(30));
            haggling.Ask(30);

            Assert.That(() => haggling.Ask(30), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
        }

        [Test]
        public void HagglingGoesOnOverTheSameCurioAndBeginsAnewOverAnother()
        {
            CurioItem curio = CreateCurio(30);
            Haggling haggling = Begin(curio);
            haggling.Ask(30);

            haggling.Begin(curio);
            Assert.That(haggling.Offer, Is.EqualTo(18));
            Assert.That(haggling.HighestAsk, Is.EqualTo(29));

            CurioItem other = CreateCurio(35);
            haggling.Begin(other);
            Assert.That(haggling.Curio, Is.SameAs(other));
            Assert.That(haggling.Offer, Is.EqualTo(15));
            Assert.That(haggling.HighestAsk, Is.EqualTo(35));
            Assert.That(haggling.Patience, Is.EqualTo(haggling.MostPatience - 1));
        }

        [TestCase(0f, 20, TestName = "TheLeastGenerousCustomerPaysTheLowestLimit")]
        [TestCase(1f, 26, TestName = "TheMostGenerousCustomerPaysTheHighestLimit")]
        public void GenerosityDecidesWhatACustomerPaysAtMost(float generosity, int limit)
        {
            var haggling = new Haggling(data, HagglingStyle.Easy, generosity);
            haggling.Begin(CreateCurio(30));

            Assert.That(haggling.Ask(limit), Is.EqualTo(HagglingAnswer.Agreed));
            Assert.That(haggling.Ask(limit + 1), Is.EqualTo(HagglingAnswer.Refused));
        }

        [Test]
        public void EachStyleHasItsOwnOfferAndPatience()
        {
            SetStyle("medium", 60, 100, 120, 25, 3, true);
            var haggling = new Haggling(data, HagglingStyle.Medium, Generosity);
            haggling.Begin(CreateCurio(30));

            Assert.That(haggling.Offer, Is.EqualTo(12));
            Assert.That(haggling.Patience, Is.EqualTo(3));
            Assert.That(haggling.MostPatience, Is.EqualTo(3));
        }

        [Test]
        public void AFairFirstPriceIsRefusedByAStyleThatWantsToWin()
        {
            Haggling haggling = BeginWithAWinner(CreateCurio(30));

            Assert.That(haggling.Ask(22), Is.EqualTo(HagglingAnswer.RefusedFirstPrice));
            Assert.That(haggling.Patience, Is.EqualTo(haggling.MostPatience - 1));
            Assert.That(haggling.HighestAsk, Is.EqualTo(21));
            Assert.That(haggling.Offer, Is.GreaterThan(15).And.LessThan(22));

            Assert.That(haggling.Ask(21), Is.EqualTo(HagglingAnswer.Agreed));
        }

        [Test]
        public void OnlyTheFirstPriceOfAVisitIsRefusedForBeingFirst()
        {
            Haggling haggling = BeginWithAWinner(CreateCurio(30));

            // Too much is refused as ever, and counts as the first price.
            Assert.That(haggling.Ask(30), Is.EqualTo(HagglingAnswer.Refused));
            Assert.That(haggling.Ask(22), Is.EqualTo(HagglingAnswer.Agreed));

            haggling.Begin(CreateCurio(30));
            Assert.That(haggling.Ask(22), Is.EqualTo(HagglingAnswer.Agreed));
        }

        [Test]
        public void TheOfferStaysBelowARefusedFirstPrice()
        {
            Haggling haggling = BeginWithAWinner(CreateCurio(30));
            int offer = haggling.Offer;

            Assert.That(haggling.Ask(offer + 1), Is.EqualTo(HagglingAnswer.RefusedFirstPrice));

            Assert.That(haggling.Offer, Is.EqualTo(offer));
            Assert.That(haggling.CanAsk, Is.False);
        }

        [Test]
        public void ARemovedCurioLeavesItsShelfButStaysCollected()
        {
            CurioItem curio = CreateCurio(30);
            var inventory = new Inventory();
            curio.Identify();
            inventory.Add(curio);
            inventory.PutOnShelf(curio);

            inventory.Remove(curio);

            Assert.That(inventory.Curios, Is.Empty);
            Assert.That(inventory.Shelved, Is.Empty);
            Assert.That(inventory.IsShelved(curio), Is.False);
            Assert.That(inventory.HasCollected(curio.Data), Is.True);
            Assert.That(() => inventory.Remove(curio), Throws.InstanceOf<System.InvalidOperationException>());
        }

        private Haggling Begin(CurioItem curio)
        {
            var haggling = new Haggling(data, HagglingStyle.Easy, Generosity);
            haggling.Begin(curio);
            return haggling;
        }

        /// <summary>Like <see cref="Begin"/>, with a customer who never takes the first price.</summary>
        private Haggling BeginWithAWinner(CurioItem curio)
        {
            SetStyle("medium", 75, 100, 130, 33, 4, true);
            var haggling = new Haggling(data, HagglingStyle.Medium, Generosity);
            haggling.Begin(curio);
            return haggling;
        }

        private void SetStyle(string style, int firstOffer, int lowest, int highest, int raise, int patience,
            bool refusesFirstPrice)
        {
            Set(data, style + ".firstOfferPercent", firstOffer);
            Set(data, style + ".lowestLimitPercent", lowest);
            Set(data, style + ".highestLimitPercent", highest);
            Set(data, style + ".raisePercent", raise);
            Set(data, style + ".patience", patience);
            var serialized = new SerializedObject(data);
            serialized.FindProperty(style + ".refusesFirstPrice").boolValue = refusesFirstPrice;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A curio worth 20 coins with this price on the shelf.</summary>
        private CurioItem CreateCurio(int shelfPrice)
        {
            var curio = ScriptableObject.CreateInstance<CurioData>();
            created.Add(curio);
            Set(curio, "basePrice", 20);

            var item = new CurioItem(curio, 1);
            while (item.Price < shelfPrice)
                item.RaisePrice();
            while (item.Price > shelfPrice)
                item.LowerPrice();
            return item;
        }

        private static void Set(Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
