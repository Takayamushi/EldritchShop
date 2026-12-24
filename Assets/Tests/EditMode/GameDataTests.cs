using System.Collections.Generic;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Game;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.Tests
{
    /// <summary>Checks all game data in the project, and what the data says about itself.</summary>
    [Category("GameData")]
    public sealed class GameDataTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            foreach (Object item in created)
                Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void NoGameDataInTheProjectHasAProblem()
        {
            string[] paths = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Data" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .ToArray();
            int checkedCount = 0;
            foreach (string path in paths)
            {
                var data = AssetDatabase.LoadAssetAtPath<GameData>(path);
                if (data == null)
                    continue;

                Assert.That(data.FindProblem(), Is.Empty, path);
                checkedCount++;
            }

            Assert.That(checkedCount, Is.GreaterThan(0));
        }

        [Test]
        public void TheShopDaySaysHowLongTheWaitingTakes()
        {
            ShopDayData day = CreateDay(11f, 14f);

            Assert.That(day.FindProblem(), Is.Empty);
            Assert.That(day.Summary,
                Is.EqualTo("A day takes 16 seconds of waiting: 4 until A, 6 until B, 6 until closing."));
        }

        [TestCase(8f, 14f, TestName = "AnArrivalBeforeOpeningIsReported")]
        [TestCase(11f, 18f, TestName = "AnArrivalAfterClosingIsReported")]
        public void AnArrivalOutsideTheOpeningHoursIsReported(float first, float second)
        {
            ShopDayData day = CreateDay(first, second);

            Assert.That(day.FindProblem(), Does.Contain("between opening and closing"));
            Assert.That(day.Summary, Is.Empty);
        }

        [Test]
        public void ADungeonWithAWrongNumberOfCuriosReportsIt()
        {
            SerializedObject dungeon = CopyTheFirstDungeon(out DungeonData data);
            SerializedProperty curios = dungeon.FindProperty("curios");
            // The new element is a copy of the last one, so none is empty.
            curios.arraySize++;
            dungeon.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(data.FindProblem(), Does.Contain("curios are set"));
        }

        [Test]
        public void ADungeonWithABlockedRouteReportsIt()
        {
            SerializedObject dungeon = CopyTheFirstDungeon(out DungeonData data);
            SerializedProperty routes = dungeon.FindProperty("enemyRoutes");
            Assert.That(routes.arraySize, Is.GreaterThan(0), "The first dungeon has no enemy.");
            // Longer than any room is high.
            routes.GetArrayElementAtIndex(0).stringValue = new string('U', 100);
            dungeon.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(data.FindProblem(), Does.Contain("is blocked"));
        }

        [Test]
        public void ARequestWithoutLinesSaysItsDescription()
        {
            CustomerData customer = CreateCustomer("A", HagglingStyle.Easy);
            var serialized = new SerializedObject(customer);
            SerializedProperty request = serialized.FindProperty("requests").GetArrayElementAtIndex(0);
            request.FindPropertyRelative("description").stringValue = "Something quiet.";
            request.FindPropertyRelative("lines").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(customer.Requests[0].Lines, Is.EqualTo(new[] { "Something quiet." }));
        }

        [Test]
        public void ACustomerWithAnEmptyLineReportsIt()
        {
            CustomerData customer = CreateCustomer("A", HagglingStyle.Easy);
            Assert.That(customer.FindProblem(), Is.Empty);
            var serialized = new SerializedObject(customer);
            SerializedProperty lines = serialized.FindProperty("requests").GetArrayElementAtIndex(0)
                .FindPropertyRelative("lines");
            lines.arraySize = 1;
            lines.GetArrayElementAtIndex(0).stringValue = " ";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(customer.FindProblem(), Does.Contain("is empty"));
        }

        [TestCase("lowestLimitPercent", 140, "above the highest limit", TestName = "ALowestLimitAboveTheHighestIsReported")]
        [TestCase("firstOfferPercent", 110, "first offer is above", TestName = "AFirstOfferAboveTheLowestLimitIsReported")]
        [TestCase("easyFirstOfferPercent", 110, "first offer is above", TestName = "AnEasyCustomersFirstOfferAboveTheLowestLimitIsReported")]
        [TestCase("hardFirstOfferPercent", 110, "first offer is above", TestName = "AHardCustomersFirstOfferAboveTheLowestLimitIsReported")]
        public void HagglingValuesThatContradictEachOtherAreReported(string property, int value, string problem)
        {
            HagglingData haggling = CreateHaggling();
            var serialized = new SerializedObject(haggling);
            serialized.FindProperty(property).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(haggling.FindProblem(), Does.Contain(problem));
            Assert.That(haggling.Summary, Is.Empty);
        }

        [Test]
        public void HagglingSaysWhatACustomerOffersAndPays()
        {
            HagglingData haggling = CreateHaggling();

            Assert.That(haggling.FindProblem(), Is.Empty);
            Assert.That(haggling.Summary,
                Is.EqualTo("For a curio worth 20 coins, a medium customer first offers 15 and pays at most 20 to 26."));
        }

        [Test]
        public void ACustomerWithoutHagglingLinesStillNamesThePrices()
        {
            CustomerData customer = CreateCustomer("A", HagglingStyle.Easy);

            Assert.That(customer.OfferLine(17), Does.Contain("17").And.Not.Contain("{"));
            Assert.That(customer.TooMuchLine(43, 17), Does.Contain("43").And.Contain("17").And.Not.Contain("{"));
            Assert.That(customer.SoldLine(43), Does.Contain("43").And.Not.Contain("{"));
            Assert.That(customer.OutOfPatienceLine(43, 17), Does.Contain("43").And.Not.Contain("{"));
        }

        private SerializedObject CopyTheFirstDungeon(out DungeonData copy)
        {
            var original = AssetDatabase.LoadAssetAtPath<DungeonData>("Assets/Data/Dungeons/FirstDreamDungeon.asset");
            copy = Object.Instantiate(original);
            created.Add(copy);
            return new SerializedObject(copy);
        }

        private HagglingData CreateHaggling()
        {
            var haggling = ScriptableObject.CreateInstance<HagglingData>();
            created.Add(haggling);
            return haggling;
        }

        /// <summary>A day from 9 to 17 at 2 seconds per hour, with the customers A and B.</summary>
        private ShopDayData CreateDay(float firstArrival, float secondArrival)
        {
            var day = ScriptableObject.CreateInstance<ShopDayData>();
            created.Add(day);
            var serialized = new SerializedObject(day);
            serialized.FindProperty("openingHour").floatValue = 9f;
            serialized.FindProperty("closingHour").floatValue = 17f;
            serialized.FindProperty("secondsPerHour").floatValue = 2f;

            SerializedProperty arrivals = serialized.FindProperty("arrivalHours");
            arrivals.arraySize = 2;
            arrivals.GetArrayElementAtIndex(0).floatValue = firstArrival;
            arrivals.GetArrayElementAtIndex(1).floatValue = secondArrival;

            // The easier one comes first, whatever the order in the pool.
            SerializedProperty pool = serialized.FindProperty("customerPool");
            pool.arraySize = 2;
            pool.GetArrayElementAtIndex(0).objectReferenceValue = CreateCustomer("B", HagglingStyle.Hard);
            pool.GetArrayElementAtIndex(1).objectReferenceValue = CreateCustomer("A", HagglingStyle.Easy);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return day;
        }

        private CustomerData CreateCustomer(string name, HagglingStyle style)
        {
            var customer = ScriptableObject.CreateInstance<CustomerData>();
            created.Add(customer);
            var serialized = new SerializedObject(customer);
            serialized.FindProperty("displayName").stringValue = name;
            serialized.FindProperty("hagglingStyle").enumValueIndex = (int)style;
            serialized.FindProperty("requests").arraySize = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return customer;
        }
    }
}
