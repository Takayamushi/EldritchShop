#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Game;
using EldritchShop.Rhythm;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    public sealed class GameFlowTests : SilentTests
    {
        private GameFlow flow;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Main.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Object.FindFirstObjectByType<PlaceholderMenu>().Choose(0);
            flow = Object.FindFirstObjectByType<GameFlow>();
            yield return WaitForScene();
        }

        [UnityTest]
        public IEnumerator TheGameRunsFromTheFirstDayIntoTheSecond()
        {
            AssertIn(GamePhase.Preparation, "Shop", 1);

            yield return Advance();
            AssertIn(GamePhase.OpenShop, "Shop", 1);

            for (int customer = 1; customer <= 2; customer++)
            {
                yield return Advance();
                AssertIn(GamePhase.CustomerInteraction, "Shop", 1);
                Assert.That(flow.Cycle.CustomersToday, Is.EqualTo(customer));

                yield return Advance();
                AssertIn(GamePhase.OpenShop, "Shop", 1);
            }

            yield return Advance();
            AssertIn(GamePhase.Closed, "Shop", 1);

            yield return Advance();
            AssertIn(GamePhase.Exploration, "Dungeon", 1);
            AssertBeatIsRunning(true);

            yield return Advance();
            AssertIn(GamePhase.RewardOverview, "Dungeon", 1);
            AssertBeatIsRunning(false);

            yield return Advance();
            AssertIn(GamePhase.Preparation, "Shop", 2);
        }

        [UnityTest]
        public IEnumerator ANewGameStartsWithTwoIdentifiedCuriosOnTheShelves()
        {
            Assert.That(flow.Storage.Curios.Select(curio => curio.DisplayName),
                Is.EquivalentTo(new[] { "Chipped Tea Bowl", "Kobold's Bell" }));
            Assert.That(flow.Storage.Curios.All(curio => curio.IsIdentified), Is.True);
            Assert.That(flow.Storage.Shelved, Is.EqualTo(flow.Storage.Curios));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANewGameStartsWithCoinsForThreeIdentifications()
        {
            Assert.That(flow.Wallet.Coins, Is.GreaterThanOrEqualTo(3 * flow.Identification.Fee));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DyingEndsTheNight()
        {
            yield return StartTheNight();
            var walker = new DungeonWalker();
            yield return walker.SpeedUp();
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Hazard));
            AssertIn(GamePhase.Exploration, "Dungeon", 1);

            yield return walker.WaitForBeats(9);
            AssertIn(GamePhase.RewardOverview, "Dungeon", 1);
            Assert.That(walker.Player.enabled, Is.False, "The player can still move.");
            AssertBeatIsRunning(false);

            yield return Advance();
            AssertIn(GamePhase.Preparation, "Shop", 2);
        }

        [UnityTest]
        public IEnumerator CuriosFoundBeforeDyingAreInStorageTheNextMorning()
        {
            yield return StartTheNight();
            CurioItem[] startingCurios = flow.Storage.Curios.ToArray();
            var walker = new DungeonWalker();
            yield return walker.SpeedUp();
            yield return walker.WalkTo(walker.Layout.CurioSpots[2]);
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Hazard));
            yield return walker.WaitForBeats(9);

            AssertIn(GamePhase.RewardOverview, "Dungeon", 1);
            Assert.That(flow.LastFinds.Count, Is.EqualTo(1));

            yield return Advance();
            AssertIn(GamePhase.Preparation, "Shop", 2);
            Assert.That(flow.Storage.Curios, Is.EqualTo(startingCurios.Concat(flow.LastFinds)));
            Assert.That(flow.Storage.Shelved, Is.EqualTo(startingCurios));
            Assert.That(flow.Storage.Unshelved, Is.EqualTo(flow.LastFinds));
            Assert.That(flow.LastFinds[0].IsIdentified, Is.False);
            Assert.That(flow.LastFinds[0].Data.DisplayName, Is.EqualTo("Hearth Keeper's Spoon"));
        }

        [UnityTest]
        public IEnumerator TheRewardOverviewNamesEveryCurioFoundBeforeTheExit()
        {
            yield return StartTheNight();
            var walker = new DungeonWalker();
            yield return walker.SpeedUp();
            // From the last to the first, because the way from the first to the second leads over the exit.
            for (int i = walker.Layout.CurioSpots.Count - 1; i >= 0; i--)
                yield return walker.WalkTo(walker.Layout.CurioSpots[i]);
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Exit));

            AssertIn(GamePhase.RewardOverview, "Dungeon", 1);
            Assert.That(flow.LastFinds.Count, Is.EqualTo(3));
            string text = Object.FindFirstObjectByType<RewardOverview>().Text;
            Assert.That(text.Split("\n- ").Length - 1, Is.EqualTo(3), text);
        }

        [UnityTest]
        public IEnumerator ACollectedCurioIsGoneTheNextNight()
        {
            yield return StartTheNight();
            var firstNight = new DungeonWalker();
            yield return firstNight.SpeedUp();
            yield return firstNight.WalkTo(firstNight.Layout.CurioSpots[2]);

            do
                yield return Advance();
            while (flow.Cycle.Phase != GamePhase.Exploration);
            AssertIn(GamePhase.Exploration, "Dungeon", 2);

            yield return null;
            Assert.That(Object.FindObjectsByType<CurioPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                Is.EqualTo(2));

            var secondNight = new DungeonWalker();
            yield return secondNight.SpeedUp();
            yield return secondNight.WalkTo(secondNight.Layout.CurioSpots[2]);
            yield return Advance();
            Assert.That(flow.LastFinds, Is.Empty);
            Assert.That(flow.Storage.Curios.Count, Is.EqualTo(3));
        }

        /// <summary>Passes the first day and stops in the dungeon.</summary>
        private IEnumerator StartTheNight()
        {
            do
                yield return Advance();
            while (flow.Cycle.Phase != GamePhase.Exploration);
            yield return null;
        }

        private IEnumerator Advance()
        {
            flow.Advance();
            yield return WaitForScene();
        }

        private IEnumerator WaitForScene()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            do
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The scene did not load.");
                yield return null;
            }
            while (flow.IsLoading);
        }

        private static void AssertBeatIsRunning(bool isRunning) =>
            Assert.That(Object.FindFirstObjectByType<BeatClock>().IsRunning, Is.EqualTo(isRunning));

        private void AssertIn(GamePhase phase, string scene, int dayNumber)
        {
            Assert.That(flow.Cycle.Phase, Is.EqualTo(phase));
            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(dayNumber));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
            Assert.That(SceneManager.sceneCount, Is.EqualTo(2), "Only Main and one other scene stay loaded.");
        }
    }
}
#endif
