using System.IO;
using System.Linq;
using EldritchShop.EditorTools;
using EldritchShop.Game;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Checks what a saved game keeps, and the file that holds it.</summary>
    [Category("GameFlow")]
    public sealed class SaveGameTests
    {
        private CurioCatalog catalog;
        private DayNightCycle cycle;
        private Wallet wallet;
        private Inventory storage;

        [SetUp]
        public void Prepare()
        {
            catalog = AssetDatabase.LoadAssetAtPath<CurioCatalog>(CurioCatalogUpdater.CatalogPath);
            cycle = new DayNightCycle();
            wallet = new Wallet();
            storage = new Inventory();
            SaveFile.FolderOverride = Path.Combine(Application.temporaryCachePath, "test-save-edit");
            if (Directory.Exists(SaveFile.FolderOverride))
                Directory.Delete(SaveFile.FolderOverride, true);
            Directory.CreateDirectory(SaveFile.FolderOverride);
        }

        [TearDown]
        public void UseThePlayersFolderAgain() => SaveFile.FolderOverride = null;

        [Test]
        public void TheCatalogListsEveryCurioOfTheProject()
        {
            string[] curios = AssetDatabase.FindAssets($"t:{nameof(CurioData)}", new[] { "Assets/Data" });

            Assert.That(catalog.Entries.Select(entry => entry.id), Is.EquivalentTo(curios));
            foreach (CurioCatalog.Entry entry in catalog.Entries)
                Assert.That(AssetDatabase.GetAssetPath(entry.curio), Is.EqualTo(AssetDatabase.GUIDToAssetPath(entry.id)));
        }

        [Test]
        public void CoinsDayAndCuriosSurviveTheFile()
        {
            CurioItem sold = Add(0);
            CurioItem shelved = Add(1);
            CurioItem unknown = Add(2);
            shelved.Identify();
            shelved.RaisePrice();
            storage.PutOnShelf(shelved);
            storage.Remove(sold);
            wallet.Earn(70);
            cycle.SkipToNextMorning();

            Assert.That(SaveFile.Write(SavedGame.Capture(cycle, wallet, storage, catalog)), Is.True);
            SavedGame saved = SaveFile.Read(catalog);
            var newWallet = new Wallet();
            var newStorage = new Inventory();
            saved.Restore(newWallet, newStorage, catalog, data => new CurioItem(data));

            Assert.That(saved.day, Is.EqualTo(2));
            Assert.That(saved.isNight, Is.False);
            Assert.That(newWallet.Coins, Is.EqualTo(70));
            Assert.That(newStorage.Curios.Select(item => item.Data), Is.EqualTo(new[] { shelved.Data, unknown.Data }));
            Assert.That(newStorage.Curios[0].IsIdentified, Is.True);
            Assert.That(newStorage.Curios[0].Price, Is.EqualTo(shelved.Price));
            Assert.That(newStorage.Curios[1].IsIdentified, Is.False);
            Assert.That(newStorage.ShelfOf(newStorage.Curios[0]), Is.EqualTo(0));
            Assert.That(newStorage.ShelfOf(newStorage.Curios[1]), Is.EqualTo(-1));
            Assert.That(newStorage.HasCollected(sold.Data), Is.True, "A sold curio stays collected.");
        }

        [Test]
        public void ASavedNightResumesAsANight()
        {
            cycle.Resume(4, true);

            Assert.That(cycle.Phase, Is.EqualTo(GamePhase.Exploration));
            Assert.That(cycle.DayNumber, Is.EqualTo(4));
        }

        [Test]
        public void WithoutAFileThereIsNothingToContinue() => Assert.That(SaveFile.Read(catalog), Is.Null);

        [TestCase("not a saved game")]
        [TestCase("")]
        [TestCase("{\"version\":1,\"day\":2,\"collected\":[\"gone\"]}")]
        public void AFileThatDoesNotFitIsNotContinued(string contents)
        {
            File.WriteAllText(SaveFile.FilePath, contents);

            Assert.That(SaveFile.Read(catalog), Is.Null);
        }

        private CurioItem Add(int entry)
        {
            var item = new CurioItem(catalog.Entries[entry].curio);
            storage.Add(item);
            return item;
        }
    }
}
