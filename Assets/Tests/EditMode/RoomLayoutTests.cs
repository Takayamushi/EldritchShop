using System;
using EldritchShop.Dungeon;
using NUnit.Framework;
using UnityEngine;

namespace EldritchShop.Tests
{
    public sealed class RoomLayoutTests
    {
        [Test]
        public void ReadsTilesWithTheOriginAtTheBottomLeft()
        {
            RoomLayout room = RoomLayout.Parse("####\n#..#\r\n#P##\n####\n");

            Assert.That(room.Width, Is.EqualTo(4));
            Assert.That(room.Height, Is.EqualTo(4));
            Assert.That(room.Start, Is.EqualTo(new Vector2Int(1, 1)));
            Assert.That(room.IsWalkable(new Vector2Int(2, 2)), Is.True);
            Assert.That(room.IsWalkable(new Vector2Int(2, 1)), Is.False);
            Assert.That(room.IsWalkable(new Vector2Int(-1, 0)), Is.False);
            Assert.That(room.IsWalkable(new Vector2Int(4, 0)), Is.False);
        }

        [TestCase("")]
        [TestCase("...")]
        [TestCase("P.P")]
        [TestCase("P..\n..")]
        [TestCase("P?")]
        public void RejectsABrokenRoom(string text)
        {
            Assert.That(() => RoomLayout.Parse(text), Throws.InstanceOf<FormatException>());
        }
    }
}
