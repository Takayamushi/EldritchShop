#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    public sealed class DungeonTests : SilentTests
    {
        private DungeonWalker walker;
        private DungeonMap map;
        private DungeonCamera view;
        private PlayerHealth health;
        private int endings;

        [UnitySetUp]
        public IEnumerator LoadDungeon()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Dungeon/Dungeon.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            walker = new DungeonWalker();
            map = Object.FindFirstObjectByType<DungeonMap>();
            view = Object.FindFirstObjectByType<DungeonCamera>();
            health = Object.FindFirstObjectByType<PlayerHealth>();
            endings = 0;
            Object.FindFirstObjectByType<DungeonRun>().Ended += () => endings++;
            yield return walker.SpeedUp();
        }

        [UnityTest]
        [Category("Dungeon")]
        public IEnumerator OneStepOntoADoorMovesPlayerAndCameraToTheNextRoom()
        {
            Vector2Int firstRoom = view.Room;
            Vector3 startPosition = Camera.main.transform.position;
            AssertOnlyVisible(firstRoom);

            var nextDoor = new Vector2Int(walker.Layout.RoomSize.x, walker.Layout.Start.y);
            yield return walker.WalkTo(nextDoor + 2 * Vector2Int.left);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Camera.main.transform.position, Is.EqualTo(startPosition), "The camera moved inside a room.");

            yield return walker.Move(Vector2Int.right);
            Assert.That(walker.Player.Cell, Is.EqualTo(nextDoor));
            yield return new WaitForSeconds(0.5f);
            Assert.That(view.Room, Is.EqualTo(firstRoom + Vector2Int.right));
            AssertOnlyVisible(view.Room);
            Vector3 moved = Camera.main.transform.position - startPosition;
            Assert.That(Vector3.Distance(moved, Vector3.right * walker.Layout.RoomSize.x), Is.LessThan(0.001f));
        }

        [UnityTest]
        [Category("Dungeon")]
        public IEnumerator TheDungeonCanBeCrossedUnhurtToTheExit()
        {
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Exit));

            Assert.That(endings, Is.EqualTo(1));
            Assert.That(health.Current, Is.EqualTo(health.Max));
            Assert.That(map.Enemies.Count, Is.EqualTo(walker.Layout.EnemyStarts.Count),
                "An enemy was eliminated instead of avoided.");
        }

        [UnityTest]
        [Category("Dungeon")]
        public IEnumerator StayingOnAHazardHurtsUntilThePlayerDies()
        {
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Hazard));
            Assert.That(health.Current, Is.EqualTo(health.Max - 1));
            Assert.That(endings, Is.Zero);

            yield return walker.WaitForBeats(3 * health.Max);
            Assert.That(health.Current, Is.Zero);
            Assert.That(endings, Is.EqualTo(1));
        }

        [UnityTest]
        [Category("Dungeon")]
        public IEnumerator EveryCurioCanBePickedUpOnce()
        {
            var run = Object.FindFirstObjectByType<DungeonRun>();
            foreach (Vector2Int spot in walker.Layout.CurioSpots)
                yield return walker.WalkTo(spot);

            Assert.That(run.FoundCurios.Count, Is.EqualTo(walker.Layout.CurioSpots.Count));
            Assert.That(run.FoundCurios, Is.Unique);
            Assert.That(map.TakeCurio(walker.Player.Cell), Is.Null, "The curio is still there.");
        }

        [UnityTest]
        [Category("Puzzles")]
        public IEnumerator EveryPuzzleShutsItsRoomUntilItIsSolved()
        {
            // In the order in which the player reaches them.
            var puzzles = new RoomPuzzle[]
            {
                Object.FindFirstObjectByType<FollowLightPuzzle>(),
                Object.FindFirstObjectByType<EchoPuzzle>(),
                Object.FindFirstObjectByType<DreamDoublePuzzle>()
            };

            foreach (RoomPuzzle puzzle in puzzles)
            {
                Vector2Int inside = puzzle.Room * walker.Layout.RoomSize + new Vector2Int(5, 3);
                AssertDoorsAreShut(puzzle, true);
                while (walker.Layout.RoomOf(walker.Player.Cell) != puzzle.Room)
                    yield return walker.StepTowards(inside);

                AssertDoorsAreShut(puzzle, true);
                yield return walker.Solve(puzzle);
                AssertDoorsAreShut(puzzle, false);
            }
        }

        [UnityTest]
        [Category("Puzzles")]
        public IEnumerator AWrongAnswerDoesNotSolveTheEcho()
        {
            var echo = Object.FindFirstObjectByType<EchoPuzzle>();
            Vector2Int inside = echo.Room * walker.Layout.RoomSize + new Vector2Int(5, 3);
            while (walker.Layout.RoomOf(walker.Player.Cell) != echo.Room)
                yield return walker.StepTowards(inside);

            // Always moving up is never the whole answer.
            for (int i = 0; i < 24; i++)
                yield return walker.Try(Vector2Int.up);
            Assert.That(echo.IsSolved, Is.False);

            yield return walker.Solve(echo);
            Assert.That(echo.IsSolved, Is.True);
        }

        [UnityTest]
        [Category("Puzzles")]
        public IEnumerator TheDreamDoubleCanAlwaysStillBeSolved()
        {
            var dream = Object.FindFirstObjectByType<DreamDoublePuzzle>();
            Vector2Int corner = dream.Room * walker.Layout.RoomSize;
            var playerCells = new List<Vector2Int>();
            for (int x = 0; x < walker.Layout.RoomSize.x; x++)
            {
                for (int y = 0; y < walker.Layout.RoomSize.y; y++)
                {
                    Vector2Int cell = corner + new Vector2Int(x, y);
                    if (walker.Layout.IsWalkable(cell))
                        playerCells.Add(cell);
                }
            }

            // The double stays off the doors.
            List<Vector2Int> doubleCells = playerCells.FindAll(cell => !walker.Layout.IsDoor(cell));
            foreach (Vector2Int player in playerCells)
            {
                foreach (Vector2Int dreamDouble in doubleCells)
                    Assert.That(walker.FindDoubleSolution(dream, player, dreamDouble), Is.Not.Null,
                        $"Player at {player}, double at {dreamDouble}");
            }

            yield break;
        }

        private void AssertDoorsAreShut(RoomPuzzle puzzle, bool areShut)
        {
            Vector2Int size = walker.Layout.RoomSize;
            Vector2Int corner = puzzle.Room * size;
            foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                for (int x = 0; x < size.x; x++)
                {
                    for (int y = 0; y < size.y; y++)
                    {
                        Vector2Int door = corner + new Vector2Int(x, y);
                        Vector2Int beyond = door + direction;
                        if (walker.Layout.IsDoor(door) && walker.Layout.IsWalkable(beyond)
                            && walker.Layout.RoomOf(beyond) != puzzle.Room)
                            Assert.That(map.CanMove(door, beyond), Is.EqualTo(!areShut), $"{puzzle.name}, door at {door}");
                    }
                }
            }
        }

        private void AssertOnlyVisible(Vector2Int room)
        {
            foreach (Transform child in map.transform)
                Assert.That(child.gameObject.activeSelf, Is.EqualTo(child.name == $"Room {room.x},{room.y}"), child.name);
        }
    }
}
#endif
