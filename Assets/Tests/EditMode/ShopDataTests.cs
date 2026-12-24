using System.Collections.Generic;
using System.Linq;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Checks every curio and customer in the project, so new ones are covered without a new test.</summary>
    public sealed class ShopDataTests
    {
        [Test]
        [Category("Curios")]
        public void EveryCurioIsComplete()
        {
            List<CurioData> curios = LoadAll<CurioData>();
            Assert.That(curios, Is.Not.Empty);

            foreach (CurioData curio in curios)
            {
                Assert.That(curio.DisplayName, Is.Not.Empty, curio.name);
                Assert.That(curio.Description, Is.Not.Empty, curio.name);
                Assert.That(curio.OriginHint, Is.Not.Empty, curio.name);
                Assert.That(curio.BasePrice, Is.GreaterThan(0), curio.name);
            }

            Assert.That(curios.Select(curio => curio.DisplayName), Is.Unique);
        }

        [Test]
        [Category("Customers")]
        public void EveryCustomerIsCompleteAndCanBeSatisfied()
        {
            List<CustomerData> customers = LoadAll<CustomerData>();
            Assert.That(customers, Is.Not.Empty);

            foreach (CustomerData customer in customers)
            {
                Assert.That(customer.DisplayName, Is.Not.Empty, customer.name);
                Assert.That(customer.Peculiarities, Is.Not.Empty, customer.name);
                Assert.That(customer.DreamHints, Is.Not.Empty.And.All.Not.Empty, customer.name);
                Assert.That(customer.Requests, Is.Not.Empty, customer.name);

                foreach (CustomerRequest request in customer.Requests)
                {
                    Assert.That(request.Description, Is.Not.Empty, customer.name);
                    // The description is not in the customer's voice, so they need lines of their own.
                    Assert.That(request.Lines, Is.Not.Empty.And.All.Not.Empty, customer.name);
                    Assert.That(request.Lines, Has.None.EqualTo(request.Description), customer.name);
                    Assert.That(request.MatchingCurios, Is.Not.Empty, customer.name);
                    Assert.That(request.MatchingCurios.All(curio => curio != null), Is.True,
                        $"{customer.name} asks for a curio that is missing.");
                }
            }

            Assert.That(customers.Select(customer => customer.DisplayName), Is.Unique);
        }

        [Test]
        [Category("Customers")]
        public void EveryCustomerNamesThePricesWhileHaggling()
        {
            foreach (CustomerData customer in LoadAll<CustomerData>())
            {
                Assert.That(customer.OfferLine(17), Does.Contain("17").And.Not.Contain("{"), customer.name);
                Assert.That(customer.TooMuchLine(43, 17), Does.Contain("17").And.Not.Contain("{"), customer.name);
                Assert.That(customer.SoldLine(43), Does.Not.Contain("{"), customer.name);
                Assert.That(customer.OutOfPatienceLine(43, 17), Does.Not.Contain("{"), customer.name);
            }
        }

        [Test]
        [Category("Customers")]
        public void ARequestAcceptsOnlyItsMatchingCurios()
        {
            CustomerRequest request = Load<CustomerData>("Customers/SolangePierre").Requests[0];

            Assert.That(request.IsFulfilledBy(Load<CurioData>("Curios/HearthKeepersSpoon")), Is.True);
            Assert.That(request.IsFulfilledBy(Load<CurioData>("Curios/LeshysMossCharm")), Is.True);
            Assert.That(request.IsFulfilledBy(Load<CurioData>("Curios/CrackedAsson")), Is.False);
            Assert.That(request.IsFulfilledBy(null), Is.False);
        }

        [Test]
        [Category("Customers")]
        public void TheStartingCuriosFitTheCustomersOfTheFirstDay()
        {
            CustomerRequest solange = Load<CustomerData>("Customers/SolangePierre").Requests[0];
            CustomerRequest dmitri = Load<CustomerData>("Customers/DmitriOrlov").Requests[0];

            Assert.That(solange.IsFulfilledBy(Load<CurioData>("Curios/ChippedTeaBowl")), Is.True);
            Assert.That(dmitri.IsFulfilledBy(Load<CurioData>("Curios/KoboldsBell")), Is.True);
        }

        [Test]
        [Category("Customers")]
        public void TheFindsOfTheFirstNightCanSatisfyBothCustomers()
        {
            CustomerRequest solange = Load<CustomerData>("Customers/SolangePierre").Requests[0];
            CustomerRequest dmitri = Load<CustomerData>("Customers/DmitriOrlov").Requests[0];
            CurioData[] finds =
            {
                Load<CurioData>("Curios/HearthKeepersSpoon"), Load<CurioData>("Curios/LeshysMossCharm"),
                Load<CurioData>("Curios/CrackedAsson")
            };

            CurioData[] forSolange = finds.Where(solange.IsFulfilledBy).ToArray();
            Assert.That(forSolange, Is.Not.Empty);
            foreach (CurioData taken in forSolange)
            {
                Assert.That(finds.Any(curio => curio != taken && dmitri.IsFulfilledBy(curio)), Is.True,
                    $"Nothing is left for Dmitri after Solange takes {taken.name}.");
            }
        }

        [Test]
        [Category("Curios")]
        public void ACurioHidesItsNameUntilItIsIdentified()
        {
            var item = new CurioItem(Load<CurioData>("Curios/CrackedAsson"));
            Assert.That(item.DisplayName, Is.EqualTo("Unidentified curio"));

            item.Identify();
            Assert.That(item.DisplayName, Is.EqualTo(item.Data.DisplayName));
        }

        [Test]
        [Category("Curios")]
        public void TheInventoryRemembersWhatWasCollected()
        {
            var asson = Load<CurioData>("Curios/CrackedAsson");
            var inventory = new Inventory();
            Assert.That(inventory.HasCollected(asson), Is.False);

            inventory.Add(new CurioItem(asson));
            Assert.That(inventory.HasCollected(asson), Is.True);
            Assert.That(inventory.HasCollected(Load<CurioData>("Curios/LeshysMossCharm")), Is.False);
        }

        [Test]
        [Category("Curios")]
        public void OnlyAnIdentifiedCurioOfThePlayerGoesOnAShelf()
        {
            var item = new CurioItem(Load<CurioData>("Curios/CrackedAsson"));
            var inventory = new Inventory();
            item.Identify();
            Assert.That(() => inventory.PutOnShelf(item), Throws.InstanceOf<System.InvalidOperationException>());

            var unidentified = new CurioItem(item.Data);
            inventory.Add(unidentified);
            Assert.That(() => inventory.PutOnShelf(unidentified), Throws.InstanceOf<System.InvalidOperationException>());

            inventory.Add(item);
            inventory.PutOnShelf(item);
            Assert.That(inventory.Shelved, Is.EqualTo(new[] { item }));
            Assert.That(inventory.Unshelved, Is.EqualTo(new[] { unidentified }));
            Assert.That(() => inventory.PutOnShelf(item), Throws.InstanceOf<System.InvalidOperationException>());
        }

        private static T Load<T>(string path) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/Data/{path}.asset");

        private static List<T> LoadAll<T>() where T : ScriptableObject =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToList();
    }
}
