using System.Collections.Generic;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    public class RedOutlineTests
    {
        private static Vec2[] Square(float x, float y, float half) => new[]
        {
            new Vec2(x - half, y - half), new Vec2(x + half, y - half),
            new Vec2(x + half, y + half), new Vec2(x - half, y + half),
        };

        // Room segments 0-3 (0 and 1 red), a red box 4-7, another red box 8-11.
        private static readonly RoomSegments Room = RoomSegments.From(new[]
        {
            new SegmentSource(Square(0f, 0f, 5f), true, new[] { 0f, 0f, 1f, 1f }, 0),
            new SegmentSource(Square(-2f, 0f, 0.5f), false, new float[4], 0),
            new SegmentSource(Square(2f, 0f, 0.5f), false, new float[4], 0),
        });

        [Test]
        public void RedObject_IsTheWholeObject_AndNothingElse() =>
            CollectionAssert.AreEquivalent(new[] { 4, 5, 6, 7 }, RedOutline.Of(Room.All, 6));

        [Test]
        public void RedWall_StopsWhereTheRedStops()
        {
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, RedOutline.Of(Room.All, 0));
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, RedOutline.Of(Room.All, 1));
        }
    }
}
