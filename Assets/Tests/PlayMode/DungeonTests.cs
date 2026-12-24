#if UNITY_EDITOR
using System.Collections;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EldritchShop.Tests
{
    public sealed class DungeonTests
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
        public IEnumerator TheDungeonCanBeCrossedUnhurtToTheExit()
        {
            yield return walker.WalkTo(walker.FindTile(DungeonTile.Exit));

            Assert.That(endings, Is.EqualTo(1));
            Assert.That(health.Current, Is.EqualTo(health.Max));
        }

        [UnityTest]
        public IEnumerator TouchingAnEnemyCostsOneHealth()
        {
            yield return walker.WalkTo(walker.Layout.EnemyStarts[0]);

            Assert.That(health.Current, Is.EqualTo(health.Max - 1));
        }

        [UnityTest]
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
        public IEnumerator AllThreeCuriosCanBePickedUpOnce()
        {
            var run = Object.FindFirstObjectByType<DungeonRun>();
            foreach (Vector2Int spot in walker.Layout.CurioSpots)
                yield return walker.WalkTo(spot);

            Assert.That(run.FoundCurios.Count, Is.EqualTo(3));
            Assert.That(run.FoundCurios, Is.Unique);
            Assert.That(map.TakeCurio(walker.Player.Cell), Is.Null, "The curio is still there.");
        }

        private void AssertOnlyVisible(Vector2Int room)
        {
            foreach (Transform child in map.transform)
                Assert.That(child.gameObject.activeSelf, Is.EqualTo(child.name == $"Room {room.x},{room.y}"), child.name);
        }
    }
}
#endif
