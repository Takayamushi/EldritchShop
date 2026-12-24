using System;
using System.Collections.Generic;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.Tests
{
    public sealed class DungeonLayoutTests
    {
        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        [Test]
        public void ReadsTilesWithTheOriginAtTheBottomLeft()
        {
            DungeonLayout layout = DungeonLayout.Parse("####\n#.^#\r\n#PX#\n####\n", new Vector2Int(4, 4));

            Assert.That(layout.Width, Is.EqualTo(4));
            Assert.That(layout.Height, Is.EqualTo(4));
            Assert.That(layout.Start, Is.EqualTo(new Vector2Int(1, 1)));
            Assert.That(layout.TileAt(new Vector2Int(1, 1)), Is.EqualTo(DungeonTile.Floor));
            Assert.That(layout.TileAt(new Vector2Int(2, 1)), Is.EqualTo(DungeonTile.Exit));
            Assert.That(layout.TileAt(new Vector2Int(2, 2)), Is.EqualTo(DungeonTile.Hazard));
            Assert.That(layout.IsWalkable(new Vector2Int(0, 1)), Is.False);
            Assert.That(layout.IsWalkable(new Vector2Int(-1, 1)), Is.False);
            Assert.That(layout.IsWalkable(new Vector2Int(4, 1)), Is.False);
        }

        [Test]
        public void DividesTheMapIntoRoomsJoinedByDoors()
        {
            DungeonLayout layout = DungeonLayout.Parse("############\n#P...EC#####\n############", new Vector2Int(4, 3));

            Assert.That(layout.Rooms, Is.EquivalentTo(new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) }));
            Assert.That(layout.RoomOf(new Vector2Int(3, 1)), Is.EqualTo(new Vector2Int(0, 0)));
            Assert.That(layout.RoomOf(new Vector2Int(4, 1)), Is.EqualTo(new Vector2Int(1, 0)));
            Assert.That(layout.IsDoor(new Vector2Int(3, 1)), Is.True);
            Assert.That(layout.IsDoor(new Vector2Int(4, 1)), Is.True);
            Assert.That(layout.IsDoor(new Vector2Int(2, 1)), Is.False);
            Assert.That(layout.IsDoor(new Vector2Int(3, 0)), Is.False);
            Assert.That(layout.EnemyStarts, Is.EqualTo(new[] { new Vector2Int(5, 1) }));
            Assert.That(layout.CurioSpots, Is.EqualTo(new[] { new Vector2Int(6, 1) }));
        }

        [Test]
        public void OneStepOntoADoorLeadsIntoTheNextRoom()
        {
            DungeonLayout layout = DungeonLayout.Parse("############\n#P....C#####\n############", new Vector2Int(4, 3));

            Assert.That(layout.Step(new Vector2Int(1, 1), Vector2Int.right), Is.EqualTo(new Vector2Int(2, 1)));
            Assert.That(layout.Step(new Vector2Int(2, 1), Vector2Int.right), Is.EqualTo(new Vector2Int(4, 1)));
            Assert.That(layout.Step(new Vector2Int(4, 1), Vector2Int.right), Is.EqualTo(new Vector2Int(5, 1)));
            Assert.That(layout.Step(new Vector2Int(5, 1), Vector2Int.left), Is.EqualTo(new Vector2Int(3, 1)));
            Assert.That(layout.Step(new Vector2Int(4, 1), Vector2Int.left), Is.EqualTo(new Vector2Int(3, 1)));
            Assert.That(layout.Step(new Vector2Int(1, 1), Vector2Int.left), Is.EqualTo(new Vector2Int(0, 1)));
        }

        [Test]
        public void OnlyAStrikeTileInTheRightPlaceEliminatesAnEnemy()
        {
            DungeonLayout layout = DungeonLayout.Parse("######\n#....#\n#P+..#\n#....#\n######", new Vector2Int(6, 5));
            var plain = new Vector2Int(1, 2);
            var strike = new Vector2Int(2, 2);
            var beyond = new Vector2Int(3, 2);

            Assert.That(layout.TileAt(strike), Is.EqualTo(DungeonTile.Strike));
            Assert.That(layout.IsWalkable(strike), Is.True);
            Assert.That(layout.Strikes(plain, strike, beyond), Is.True, "Onto the strike tile, beside the enemy.");
            Assert.That(layout.Strikes(strike, beyond, beyond), Is.True, "From the strike tile into the enemy.");
            Assert.That(layout.Strikes(plain, strike, new Vector2Int(4, 2)), Is.False, "The enemy is too far away.");
            Assert.That(layout.Strikes(plain, strike, new Vector2Int(3, 3)), Is.False, "The enemy is diagonal.");
            Assert.That(layout.Strikes(strike, plain, beyond), Is.False, "Away from the strike tile.");
            Assert.That(layout.Strikes(new Vector2Int(4, 2), beyond, beyond), Is.False, "From a plain tile.");
        }

        [TestCase("", TestName = "RejectsAnEmptyMap")]
        [TestCase("###\n#.#\n###", TestName = "RejectsAMapWithoutAStart")]
        [TestCase("######\n#P##P#\n######", TestName = "RejectsTwoStarts")]
        [TestCase("###\n#P#\n##", TestName = "RejectsRowsOfDifferentLengths")]
        [TestCase("####\n#P.#\n####", TestName = "RejectsAMapThatRoomsDoNotFill")]
        [TestCase("###\n#P?\n###", TestName = "RejectsAnUnknownTile")]
        [TestCase("######\n#P.#.#\n######", TestName = "RejectsADoorThatLeadsNowhere")]
        public void RejectsABrokenMap(string text)
        {
            Assert.That(() => DungeonLayout.Parse(text, new Vector2Int(3, 3)), Throws.InstanceOf<FormatException>());
        }

        [Test]
        public void TheFirstDungeonHasItsContentsAndCanBeCrossedUnhurt()
        {
            var map = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Dungeons/FirstDream.txt");
            DungeonLayout layout = DungeonLayout.Parse(map.text, new Vector2Int(11, 7));

            Assert.That(layout.Rooms.Count, Is.EqualTo(7));
            Assert.That(layout.EnemyStarts.Count, Is.EqualTo(2));
            Assert.That(layout.CurioSpots.Count, Is.EqualTo(3));

            HashSet<Vector2Int> reached = ReachUnhurt(layout);
            foreach (Vector2Int spot in layout.CurioSpots)
                Assert.That(reached, Does.Contain(spot));

            var roomsReached = new HashSet<Vector2Int>();
            bool isExitReached = false;
            foreach (Vector2Int cell in reached)
            {
                roomsReached.Add(layout.RoomOf(cell));
                isExitReached |= layout.TileAt(cell) == DungeonTile.Exit;
            }

            Assert.That(roomsReached, Is.EquivalentTo(layout.Rooms));
            Assert.That(isExitReached, Is.True);
        }

        /// <summary>Every cell the player can get to without touching a hazard or an enemy's starting tile.</summary>
        private static HashSet<Vector2Int> ReachUnhurt(DungeonLayout layout)
        {
            var reached = new HashSet<Vector2Int> { layout.Start };
            var open = new Queue<Vector2Int>(reached);
            var enemies = new HashSet<Vector2Int>(layout.EnemyStarts);
            while (open.Count > 0)
            {
                Vector2Int cell = open.Dequeue();
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = layout.Step(cell, direction);
                    if (layout.IsWalkable(next) && layout.TileAt(next) != DungeonTile.Hazard
                        && !enemies.Contains(next) && reached.Add(next))
                        open.Enqueue(next);
                }
            }

            return reached;
        }
    }
}
