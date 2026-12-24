using System.Collections.Generic;
using System.Linq;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Checks the shelves and the prices of the curios.</summary>
    [Category("Curios")]
    public sealed class StockTests
    {
        private readonly List<CurioData> createdCurios = new List<CurioData>();
        private Inventory storage;

        [SetUp]
        public void Prepare() => storage = new Inventory();

        [TearDown]
        public void DestroyCurios()
        {
            foreach (CurioData curio in createdCurios)
                Object.DestroyImmediate(curio);
            createdCurios.Clear();
        }

        [TestCase(40, 45, 35)]
        [TestCase(23, 25, 20)]
        [TestCase(5, 10, 5)]
        [TestCase(1, 5, 5)]
        public void PricesStartAtTheBasePriceAndGoInStepsOfFive(int basePrice, int raised, int lowered)
        {
            Assert.That(Create(basePrice).Price, Is.EqualTo(basePrice));

            CurioItem curio = Create(basePrice);
            curio.RaisePrice();
            Assert.That(curio.Price, Is.EqualTo(raised));

            curio = Create(basePrice);
            curio.LowerPrice();
            Assert.That(curio.Price, Is.EqualTo(lowered));
        }

        [Test]
        public void PricesStopAtTheHighest()
        {
            CurioItem curio = Create(CurioItem.HighestPrice - 1);
            curio.RaisePrice();
            curio.RaisePrice();
            Assert.That(curio.Price, Is.EqualTo(CurioItem.HighestPrice));
        }

        [Test]
        public void AnotherPriceStepAndHighestPriceCanBeSet()
        {
            CurioData data = Create(23).Data;
            var raised = new CurioItem(data, 10, 100);
            raised.RaisePrice();
            Assert.That(raised.Price, Is.EqualTo(30));

            var lowered = new CurioItem(data, 10, 100);
            lowered.LowerPrice();
            Assert.That(lowered.Price, Is.EqualTo(20));
            lowered.LowerPrice();
            lowered.LowerPrice();
            Assert.That(lowered.Price, Is.EqualTo(10), "The lowest price is one step.");

            for (int i = 0; i < 10; i++)
                raised.RaisePrice();
            Assert.That(raised.Price, Is.EqualTo(100));
        }

        [Test]
        public void TwoOfTheSameCurioHaveTheirOwnPrices()
        {
            CurioItem first = Create(40);
            var second = new CurioItem(first.Data);

            first.RaisePrice();

            Assert.That(second.Price, Is.EqualTo(40));
        }

        [Test]
        public void ANewCurioFillsTheGapOnTheShelves()
        {
            CurioItem[] curios = Own(4);
            foreach (CurioItem curio in curios.Take(3))
                storage.PutOnShelf(curio);

            storage.TakeOffShelf(curios[1]);
            Assert.That(storage.Shelves.Take(3), Is.EqualTo(new[] { curios[0], null, curios[2] }));
            Assert.That(storage.Shelved, Is.EqualTo(new[] { curios[0], curios[2] }));
            Assert.That(storage.Unshelved, Is.EqualTo(new[] { curios[1], curios[3] }));

            storage.PutOnShelf(curios[3]);
            Assert.That(storage.Shelved, Is.EqualTo(new[] { curios[0], curios[3], curios[2] }));
        }

        [Test]
        public void EachShelfHoldsOneCurio()
        {
            CurioItem[] curios = Own(Inventory.ShelfCount + 1);
            foreach (CurioItem curio in curios.Take(Inventory.ShelfCount))
                storage.PutOnShelf(curio);
            CurioItem last = curios[Inventory.ShelfCount];

            Assert.That(storage.HasEmptyShelf, Is.False);
            Assert.That(storage.CanPutOnShelf(last), Is.False);
            Assert.That(() => storage.PutOnShelf(last), Throws.InstanceOf<System.InvalidOperationException>());

            storage.TakeOffShelf(curios[0]);
            Assert.That(storage.CanPutOnShelf(last), Is.True);
        }

        [Test]
        public void OnlyACurioOnAShelfIsTakenOff()
        {
            CurioItem curio = Own(1)[0];
            Assert.That(() => storage.TakeOffShelf(curio), Throws.InstanceOf<System.InvalidOperationException>());
        }

        [Test]
        public void TheInventoryTellsWhenACurioMoves()
        {
            int changes = 0;
            storage.Changed += () => changes++;

            CurioItem curio = Own(1)[0];
            Assert.That(changes, Is.EqualTo(1));
            storage.PutOnShelf(curio);
            Assert.That(changes, Is.EqualTo(2));
            storage.TakeOffShelf(curio);
            Assert.That(changes, Is.EqualTo(3));
        }

        /// <summary>New, identified curios of the player.</summary>
        private CurioItem[] Own(int count)
        {
            var curios = new CurioItem[count];
            for (int i = 0; i < count; i++)
            {
                curios[i] = Create(10);
                curios[i].Identify();
                storage.Add(curios[i]);
            }

            return curios;
        }

        private CurioItem Create(int basePrice)
        {
            var data = ScriptableObject.CreateInstance<CurioData>();
            createdCurios.Add(data);
            var serialized = new SerializedObject(data);
            serialized.FindProperty("basePrice").intValue = basePrice;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return new CurioItem(data);
        }
    }
}
