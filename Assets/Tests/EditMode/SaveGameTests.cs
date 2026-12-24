using System;
using System.Collections.Generic;
using EldritchShop.Game;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>What a saved game keeps, and how it comes back.</summary>
    [Category("GameFlow")]
    public sealed class SaveGameTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [TearDown]
        public void DestroyCreated()
        {
            foreach (UnityEngine.Object item in created)
                UnityEngine.Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void TheSaveKeepsTheDayTheCoinsAndEveryCurioOfThePlayer()
        {
            CurioData bowl = CreateCurio("Bowl");
            CurioData charm = CreateCurio("Charm");
            CurioData sold = CreateCurio("Sold");
            var storage = new Inventory();
            CurioItem shelved = Own(storage, bowl, identified: true);
            Own(storage, charm, identified: false);
            storage.PutOnShelf(shelved);
            CurioItem gone = Own(storage, sold, identified: true);
            storage.Remove(gone);

            GameSave save = GameSave.Capture(3, 42, storage, new[] { bowl, charm, sold });

            Assert.That(save.day, Is.EqualTo(3));
            Assert.That(save.coins, Is.EqualTo(42));
            Assert.That(save.curios.Length, Is.EqualTo(2), "The sold curio is not owned any more.");
            Assert.That(save.curios[0].curio, Is.EqualTo("Bowl"));
            Assert.That(save.curios[0].identified, Is.True);
            Assert.That(save.curios[0].shelf, Is.EqualTo(0));
            Assert.That(save.curios[1].curio, Is.EqualTo("Charm"));
            Assert.That(save.curios[1].identified, Is.False);
            Assert.That(save.curios[1].shelf, Is.EqualTo(-1));
            Assert.That(save.collected, Is.EquivalentTo(new[] { "Bowl", "Charm", "Sold" }));
        }

        [Test]
        public void TheSaveSurvivesWritingToJson()
        {
            var save = new GameSave
            {
                day = 2,
                coins = 7,
                curios = new[] { new SavedCurio { curio = "Bowl", identified = true, price = 25, shelf = 3 } },
                collected = new[] { "Bowl" }
            };

            GameSave back = JsonUtility.FromJson<GameSave>(JsonUtility.ToJson(save));

            Assert.That(back.day, Is.EqualTo(2));
            Assert.That(back.coins, Is.EqualTo(7));
            Assert.That(back.curios[0].curio, Is.EqualTo("Bowl"));
            Assert.That(back.curios[0].price, Is.EqualTo(25));
            Assert.That(back.curios[0].shelf, Is.EqualTo(3));
            Assert.That(back.collected, Is.EqualTo(new[] { "Bowl" }));
        }

        [Test]
        public void TheSaveFileIsWrittenReadAndDeleted()
        {
            string previous = SaveFile.Folder;
            SaveFile.Folder = Application.temporaryCachePath;
            try
            {
                SaveFile.Delete();
                Assert.That(SaveFile.Exists, Is.False);

                SaveFile.Write(new GameSave { day = 4, coins = 9 });

                Assert.That(SaveFile.Exists, Is.True);
                GameSave read = SaveFile.Read();
                Assert.That(read.day, Is.EqualTo(4));
                Assert.That(read.coins, Is.EqualTo(9));
            }
            finally
            {
                SaveFile.Delete();
                SaveFile.Folder = previous;
            }
        }

        [Test]
        public void ACuriosCanBePlacedOnTheShelfItWasOn()
        {
            var storage = new Inventory();
            CurioItem item = Own(storage, CreateCurio("Bowl"), identified: true);

            storage.PlaceOnShelf(item, 4);

            Assert.That(storage.Shelves[4], Is.SameAs(item));
            Assert.That(storage.IsShelved(item), Is.True);
        }

        [Test]
        public void AShelfThatIsTakenCannotHoldAnotherCurio()
        {
            var storage = new Inventory();
            CurioItem first = Own(storage, CreateCurio("Bowl"), identified: true);
            CurioItem second = Own(storage, CreateCurio("Charm"), identified: true);
            storage.PlaceOnShelf(first, 2);

            Assert.That(() => storage.PlaceOnShelf(second, 2), Throws.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void AnUnidentifiedCurioCannotBePlacedOnAShelf()
        {
            var storage = new Inventory();
            CurioItem item = Own(storage, CreateCurio("Bowl"), identified: false);

            Assert.That(() => storage.PlaceOnShelf(item, 0), Throws.InstanceOf<InvalidOperationException>());
        }

        [TestCase(1000, 995, TestName = "APriceAboveTheHighestIsLowered")]
        [TestCase(2, 5, TestName = "APriceBelowOneStepIsRaised")]
        [TestCase(40, 40, TestName = "APriceInRangeIsKept")]
        public void ASavedPriceIsRestoredWithinTheLimits(int saved, int expected)
        {
            var item = new CurioItem(CreateCurio("Bowl"), 5, 995);

            item.SetPrice(saved);

            Assert.That(item.Price, Is.EqualTo(expected));
        }

        [Test]
        public void AResumedGameStartsItsSavedDayInTheMorning()
        {
            var cycle = new DayNightCycle();

            cycle.ResumeMorning(5);

            Assert.That(cycle.DayNumber, Is.EqualTo(5));
            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.Preparation));
        }

        [Test]
        public void AGameCanOnlyResumeInTheMorning()
        {
            var cycle = new DayNightCycle();
            cycle.OpenShop();

            Assert.That(() => cycle.ResumeMorning(2), Throws.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void AnUnknownCurioIsNotInTheListOfAllCurios()
        {
            var money = ScriptableObject.CreateInstance<MoneyData>();
            created.Add(money);

            Assert.That(() => money.FindCurio("Nope"), Throws.InstanceOf<InvalidOperationException>());
        }

        private CurioData CreateCurio(string name)
        {
            var curio = ScriptableObject.CreateInstance<CurioData>();
            curio.name = name;
            created.Add(curio);
            return curio;
        }

        private static CurioItem Own(Inventory storage, CurioData data, bool identified)
        {
            var item = new CurioItem(data, 5, 995);
            if (identified)
                item.Identify();
            storage.Add(item);
            return item;
        }
    }
}
