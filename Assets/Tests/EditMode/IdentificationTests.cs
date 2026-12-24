using System.Collections.Generic;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    [Category("Curios")]
    public sealed class IdentificationTests
    {
        private const int Fee = 5;

        private readonly List<CurioData> createdCurios = new List<CurioData>();
        private Inventory storage;
        private Wallet wallet;
        private Identification identification;

        [SetUp]
        public void Prepare()
        {
            storage = new Inventory();
            wallet = new Wallet();
            identification = new Identification(storage, wallet, Fee);
        }

        [TearDown]
        public void DestroyCurios()
        {
            foreach (CurioData curio in createdCurios)
                Object.DestroyImmediate(curio);
            createdCurios.Clear();
        }

        [Test]
        public void PayingTakesTheFeeAndIdentifiesOnlyThatCurio()
        {
            CurioItem curio = Find();
            CurioItem other = Find();
            wallet.Earn(12);
            Assert.That(identification.IsFree, Is.False);
            Assert.That(identification.CanIdentify(curio), Is.True);

            identification.Identify(curio);

            Assert.That(wallet.Coins, Is.EqualTo(12 - Fee));
            Assert.That(curio.IsIdentified, Is.True);
            Assert.That(other.IsIdentified, Is.False);
        }

        [Test]
        public void TheWalletCannotPayMoreThanItHolds()
        {
            wallet.Earn(3);
            int changes = 0;
            wallet.Changed += () => changes++;

            Assert.That(() => wallet.Pay(4), Throws.InstanceOf<System.InvalidOperationException>());
            Assert.That(wallet.Coins, Is.EqualTo(3));
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void TheWalletTakesNoNegativeAmounts()
        {
            wallet.Earn(3);
            int changes = 0;
            wallet.Changed += () => changes++;

            Assert.That(() => wallet.Earn(-1), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
            Assert.That(() => wallet.Pay(-1), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
            Assert.That(wallet.Coins, Is.EqualTo(3));
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void TheWalletTellsWhenCoinsAreEarnedOrPaid()
        {
            int changes = 0;
            wallet.Changed += () => changes++;

            wallet.Earn(7);
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(wallet.Coins, Is.EqualTo(7));

            wallet.Pay(7);
            Assert.That(changes, Is.EqualTo(2));
            Assert.That(wallet.Coins, Is.Zero);
        }

        [Test]
        public void WithTooFewCoinsAndSomethingToSellNothingIsIdentified()
        {
            CurioItem owned = Find();
            owned.Identify();
            CurioItem curio = Find();
            wallet.Earn(Fee - 1);

            Assert.That(identification.IsFree, Is.False);
            Assert.That(identification.CanIdentify(curio), Is.False);
            Assert.That(() => identification.Identify(curio), Throws.InstanceOf<System.InvalidOperationException>());
            Assert.That(curio.IsIdentified, Is.False);
            Assert.That(wallet.Coins, Is.EqualTo(Fee - 1));
        }

        [TestCase(0)]
        [TestCase(Fee - 1)]
        public void WithTooFewCoinsAndNothingToSellOneCurioIsFree(int coins)
        {
            CurioItem curio = Find();
            CurioItem other = Find();
            wallet.Earn(coins);
            Assert.That(identification.IsFree, Is.True);
            Assert.That(identification.CanIdentify(curio), Is.True);

            identification.Identify(curio);

            Assert.That(curio.IsIdentified, Is.True);
            Assert.That(wallet.Coins, Is.EqualTo(coins));
            Assert.That(identification.IsFree, Is.False);
            Assert.That(identification.CanIdentify(other), Is.False);
            Assert.That(() => identification.Identify(other), Throws.InstanceOf<System.InvalidOperationException>());
            Assert.That(other.IsIdentified, Is.False);
        }

        [Test]
        public void AnIdentifiedCurioIsNotIdentifiedAgain()
        {
            CurioItem curio = Find();
            wallet.Earn(2 * Fee);
            identification.Identify(curio);

            Assert.That(identification.CanIdentify(curio), Is.False);
            Assert.That(() => identification.Identify(curio), Throws.InstanceOf<System.InvalidOperationException>());
            Assert.That(wallet.Coins, Is.EqualTo(Fee));
        }

        /// <summary>A new, unidentified curio of the player.</summary>
        private CurioItem Find()
        {
            var data = ScriptableObject.CreateInstance<CurioData>();
            createdCurios.Add(data);
            var item = new CurioItem(data);
            storage.Add(item);
            return item;
        }
    }
}
