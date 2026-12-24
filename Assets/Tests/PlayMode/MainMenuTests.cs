#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Game;
using EldritchShop.Menu;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    [Category("Menu")]
    public sealed class MainMenuTests : SilentTests
    {
        private const int NewGame = 0;
        private const int RoomTester = 1;
        private const int DayTester = 2;
        private const int Continue = 3;

        private PlaceholderMenu menu;
        private PuzzleRoomTester tester;

        [UnitySetUp]
        public IEnumerator OpenMenu()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Main.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.That(SceneManager.sceneCount, Is.EqualTo(1), "The game started without a choice.");
            menu = Object.FindFirstObjectByType<PlaceholderMenu>();
            tester = Object.FindFirstObjectByType<PuzzleRoomTester>();
        }

        [SetUp]
        public void SaveInAFolderOfTheTest()
        {
            SaveFile.Folder = Application.temporaryCachePath;
            SaveFile.Delete();
        }

        [TearDown]
        public void ForgetTheSaveOfTheTest()
        {
            SaveFile.Delete();
            SaveFile.Folder = Application.persistentDataPath;
        }

        [UnityTest]
        public IEnumerator ContinueStartsTheSavedMorningWithItsCoinsAndCurios()
        {
            menu.Choose(NewGame);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Shop");
            GameSave saved = SaveFile.Read();
            Assert.That(saved.day, Is.EqualTo(1));
            Assert.That(saved.curios.Length, Is.EqualTo(2), "The two starting curios.");

            saved.coins = 42;
            SaveFile.Write(saved);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Main.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            menu = Object.FindFirstObjectByType<PlaceholderMenu>();
            Assert.That(menu.Options, Contains.Item("Continue"));

            menu.Choose(Continue);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Shop");

            var flow = Object.FindFirstObjectByType<GameFlow>();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(1));
            Assert.That(flow.Wallet.Coins, Is.EqualTo(42));
            Assert.That(flow.Storage.Curios.Count, Is.EqualTo(2));
            Assert.That(flow.Storage.Shelved.Count, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator NewGameStartsTheFirstDay()
        {
            menu.Choose(NewGame);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Shop");

            var flow = Object.FindFirstObjectByType<GameFlow>();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(1));
            Assert.That(menu.enabled, Is.False, "The menu is still there.");
        }

        [UnityTest]
        public IEnumerator EachRoomCanBeLeftToReturnToTheSelector()
        {
            menu.Choose(RoomTester);
            string[] options = menu.Options.ToArray();
            var rooms = AssetDatabase.LoadAssetAtPath<PuzzleRoomList>("Assets/Data/PuzzleRooms/PuzzleRooms.asset");
            Assert.That(options.Length, Is.EqualTo(rooms.Rooms.Count + 1), "Every room of the list, and the way back.");

            for (int i = 0; i < options.Length - 1; i++)
            {
                yield return PlayRoom(i);
                var walker = new DungeonWalker();
                Vector2Int room = walker.Layout.RoomOf(walker.Player.Cell);
                RoomPuzzle puzzle = walker.UnsolvedPuzzle();
                Assert.That(puzzle != null || RoomsWithEnemies().Contains(room),
                    $"{options[i]} does not start in a room with a puzzle or an enemy.");
                Assert.That(walker.Layout.IsDoor(walker.Player.Cell), $"{options[i]} does not start at a door.");
                Assert.That(Object.FindFirstObjectByType<DungeonCamera>().Room, Is.EqualTo(room));

                yield return walker.SpeedUp();
                if (puzzle != null)
                {
                    yield return walker.Solve(puzzle);
                    Assert.That(tester.IsPlaying, Is.True, "Solving alone does not end the test of a room.");
                }

                yield return walker.LeaveRoom();
                yield return WaitForSelector();
                Assert.That(menu.Options, Is.EqualTo(options));
                Assert.That(menu.Selected, Is.EqualTo(i));
            }
        }

        [UnityTest]
        public IEnumerator TheSelectorListsEveryRoomWithAPuzzleOrAnEnemy()
        {
            menu.Choose(RoomTester);
            int listed = menu.Options.Count - 1;
            yield return PlayRoom(0);

            RoomPuzzle[] puzzles = Object.FindObjectsByType<RoomPuzzle>(FindObjectsSortMode.None);
            Assert.That(listed, Is.EqualTo(puzzles.Length + RoomsWithEnemies().Length));
        }

        [UnityTest]
        public IEnumerator ATestedRoomHasSoundAndNoCurios()
        {
            menu.Choose(RoomTester);
            for (int i = 0; i < menu.Options.Count - 1; i++)
            {
                yield return PlayRoom(i);
                Assert.That(Object.FindObjectsByType<CurioPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                    Is.Empty);
                Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, Is.EqualTo(1));

                tester.Leave();
                yield return WaitForSelector();
            }
        }

        [UnityTest]
        public IEnumerator ARoomCanBeLeftUnsolved()
        {
            menu.Choose(RoomTester);
            yield return PlayRoom(1);

            tester.Leave();
            yield return WaitForSelector();

            menu.Choose(menu.Options.Count - 1);
            Assert.That(menu.Options[NewGame], Is.EqualTo("New Game"));
        }

        [UnityTest]
        public IEnumerator TheDayTesterPlaysOneDayWithFindsAndReturnsToTheMenu()
        {
            menu.Choose(DayTester);
            var flow = Object.FindFirstObjectByType<GameFlow>();
            yield return WaitUntil(() => !flow.IsLoading && SceneManager.GetActiveScene().name == "Shop");

            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(2));
            var dayTest = AssetDatabase.LoadAssetAtPath<DayTestData>("Assets/Data/Settings/DayTest.asset");
            Assert.That(flow.LastFinds.Select(curio => curio.Data), Is.EqualTo(dayTest.Finds));
            Assert.That(flow.LastFinds.All(curio => !curio.IsIdentified), Is.True);
            Assert.That(flow.Storage.Unshelved, Is.EqualTo(flow.LastFinds));

            while (flow.Cycle.Phase != GamePhase.Exploration)
                flow.Advance();
            yield return WaitUntil(() => flow == null && SceneManager.sceneCount == 1);
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Main"));
            menu = Object.FindFirstObjectByType<PlaceholderMenu>();
            Assert.That(menu.enabled, Is.True);
            menu.Choose(NewGame);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Shop");

            flow = Object.FindFirstObjectByType<GameFlow>();
            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(1));
            Assert.That(flow.LastFinds, Is.Empty);
        }

        private static Vector2Int[] RoomsWithEnemies()
        {
            var map = Object.FindFirstObjectByType<DungeonMap>();
            return map.Enemies.Select(enemy => map.Layout.RoomOf(enemy.Cell)).Distinct().ToArray();
        }

        private IEnumerator PlayRoom(int room)
        {
            menu.Choose(room);
            Assert.That(menu.enabled, Is.False);
            yield return WaitUntil(() => tester.IsPlaying);
            yield return null;
        }

        private IEnumerator WaitForSelector()
        {
            yield return WaitUntil(() => menu.enabled && SceneManager.sceneCount == 1);
            Assert.That(tester.IsPlaying, Is.False);
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "It took too long.");
                yield return null;
            }
        }
    }
}
#endif
