#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Game;
using EldritchShop.Menu;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    public sealed class MainMenuTests : SilentTests
    {
        private const int NewGame = 0;
        private const int RoomTester = 1;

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

        [UnityTest]
        public IEnumerator NewGameStartsTheFirstNight()
        {
            menu.Choose(NewGame);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Dungeon");

            var flow = Object.FindFirstObjectByType<GameFlow>();
            Assert.That(flow.Cycle.Phase, Is.EqualTo(GamePhase.Exploration));
            Assert.That(flow.Cycle.DayNumber, Is.EqualTo(1));
            Assert.That(menu.enabled, Is.False, "The menu is still there.");
        }

        [UnityTest]
        public IEnumerator EachRoomCanBeSolvedAndLeftToReturnToTheSelector()
        {
            menu.Choose(RoomTester);
            string[] options = menu.Options.ToArray();
            Assert.That(options.Length, Is.EqualTo(4), "Three rooms and the way back.");

            for (int i = 0; i < options.Length - 1; i++)
            {
                yield return PlayRoom(i);
                var walker = new DungeonWalker();
                RoomPuzzle puzzle = walker.UnsolvedPuzzle();
                Assert.That(puzzle, Is.Not.Null, $"{options[i]} does not start in a puzzle room.");
                Assert.That(walker.Layout.IsDoor(walker.Player.Cell), $"{options[i]} does not start at a door.");
                Assert.That(Object.FindFirstObjectByType<DungeonCamera>().Room, Is.EqualTo(puzzle.Room));

                yield return walker.SpeedUp();
                yield return walker.Solve(puzzle);
                Assert.That(tester.IsPlaying, Is.True, "Solving alone does not end the test of a room.");

                yield return walker.LeaveRoom();
                yield return WaitForSelector();
                Assert.That(menu.Options, Is.EqualTo(options));
                Assert.That(menu.Selected, Is.EqualTo(i));
            }
        }

        [UnityTest]
        public IEnumerator TheSelectorListsEveryPuzzleRoomOfTheDungeon()
        {
            menu.Choose(RoomTester);
            int listed = menu.Options.Count - 1;
            yield return PlayRoom(0);

            RoomPuzzle[] puzzles = Object.FindObjectsByType<RoomPuzzle>(FindObjectsSortMode.None);
            Assert.That(listed, Is.EqualTo(puzzles.Length));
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
