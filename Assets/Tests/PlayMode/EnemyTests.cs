#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EldritchShop.Tests
{
    [Category("Enemies")]
    public sealed class EnemyTests : SilentTests
    {
        private static readonly Vector2Int RouteRoom = new Vector2Int(1, 1);
        private static readonly Vector2Int FollowerRoom = new Vector2Int(2, 1);
        private static readonly Vector2Int SouthDoor = new Vector2Int(5, 0);
        private static readonly Vector2Int WestDoor = new Vector2Int(0, 3);

        private DungeonWalker walker;
        private DungeonMap map;
        private PlayerHealth health;
        private Enemy enemy;
        private Vector2Int corner;

        [UnityTest]
        public IEnumerator SteppingOntoAnEnemyOnAWeakSpotEliminatesIt()
        {
            yield return Enter(RouteRoom, SouthDoor);
            yield return walker.WalkTo(corner + new Vector2Int(5, 2));
            yield return WaitUntil(() => enemy.IsWeak);
            Assert.That(enemy.Cell, Is.EqualTo(corner + new Vector2Int(5, 3)));

            yield return walker.Move(Vector2Int.up);
            AssertEliminated();

            // The rest of its route is safe now.
            yield return walker.WaitForBeats(8);
            Assert.That(health.Current, Is.EqualTo(health.Max));
        }

        [UnityTest]
        public IEnumerator SteppingOntoAnEnemyBesideAWeakSpotOnlyHurts()
        {
            yield return Enter(RouteRoom, SouthDoor);
            yield return walker.WalkTo(corner + new Vector2Int(8, 3));
            yield return WaitUntil(() => enemy.Cell == corner + new Vector2Int(7, 3));

            Assert.That(enemy.IsWeak, Is.False);
            yield return walker.Move(Vector2Int.left);
            Assert.That(health.Current, Is.EqualTo(health.Max - 1));
            Assert.That(map.Enemies, Has.Member(enemy));
        }

        [UnityTest]
        public IEnumerator AWeakEnemyThatWalksIntoThePlayerStillHurts()
        {
            yield return Enter(RouteRoom, SouthDoor);
            yield return walker.WalkTo(corner + new Vector2Int(5, 3));
            yield return WaitUntil(() => health.Current < health.Max);

            Assert.That(map.Enemies, Has.Member(enemy));
        }

        [UnityTest]
        public IEnumerator AFollowerCanBeLuredOntoAWeakSpotAndEliminated()
        {
            yield return Enter(FollowerRoom, WestDoor);

            // The weak spot is on its way here.
            yield return walker.WalkTo(corner + new Vector2Int(3, 2));
            yield return WaitUntil(() => enemy.IsWeak);

            yield return walker.Move(enemy.Cell - walker.Player.Cell);
            AssertEliminated();
        }

        [UnityTest]
        public IEnumerator AFollowerReachesAndHurtsAPlayerWhoStandsStill()
        {
            yield return Enter(FollowerRoom, WestDoor);
            yield return walker.WalkTo(corner + new Vector2Int(1, 3));
            yield return WaitUntil(() => health.Current < health.Max);

            Assert.That(enemy.Cell, Is.EqualTo(walker.Player.Cell));
            Assert.That(map.Enemies, Has.Member(enemy));
        }

        [UnityTest]
        public IEnumerator EnemiesStartOverWhenThePlayerComesBack()
        {
            yield return Enter(FollowerRoom, WestDoor);
            yield return walker.WalkTo(corner + new Vector2Int(1, 3));
            yield return WaitUntil(() => enemy.Cell != enemy.StartCell);

            yield return walker.LeaveRoom();
            yield return walker.WalkTo(corner + WestDoor);
            Assert.That(enemy.Cell, Is.EqualTo(enemy.StartCell));
            Assert.That(health.Current, Is.EqualTo(health.Max));
        }

        /// <summary>Loads the dungeon with the player on a door of the room.</summary>
        private IEnumerator Enter(Vector2Int room, Vector2Int door)
        {
            void Begin(Scene scene, LoadSceneMode mode) =>
                Object.FindFirstObjectByType<DungeonRun>().StartIn(room, door);

            SceneManager.sceneLoaded += Begin;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Dungeon/Dungeon.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            SceneManager.sceneLoaded -= Begin;
            yield return null;

            walker = new DungeonWalker();
            map = Object.FindFirstObjectByType<DungeonMap>();
            health = Object.FindFirstObjectByType<PlayerHealth>();
            corner = room * walker.Layout.RoomSize;
            enemy = map.Enemies.Single(candidate => walker.Layout.RoomOf(candidate.Cell) == room);
            yield return walker.SpeedUp();
        }

        /// <summary>Checks once on each beat.</summary>
        private IEnumerator WaitUntil(Func<bool> condition)
        {
            for (int beats = 0; !condition(); beats++)
            {
                Assert.That(beats, Is.LessThan(60), "It took too long.");
                yield return walker.WaitForBeats(1);
            }
        }

        private void AssertEliminated()
        {
            Assert.That(map.Enemies, Has.No.Member(enemy));
            Assert.That(health.Current, Is.EqualTo(health.Max));
        }
    }
}
#endif
