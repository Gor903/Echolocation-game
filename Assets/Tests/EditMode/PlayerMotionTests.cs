using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // The player's circle never crosses a wall (Gor, 17 Dec: "I can pass
    // blue walls"). Level 7's dividing wall is only 0.2 m thick, thinner
    // than the player (radius 0.15, 0.3 m across).
    public class PlayerMotionTests
    {
        // Tuning.asset playerRadius.
        private const float Radius = 0.15f;
        // Tuning moveSpeed 2.2 m/s at the 50 Hz fixed step.
        private const float Step = 2.2f * 0.02f;

        private static string LevelsDir
        {
            get
            {
                string root = Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
                return Path.Combine(root, "Assets", "Resources", "Levels");
            }
        }

        private static LevelData Load(string id) =>
            LevelParser.Parse(File.ReadAllText(Path.Combine(LevelsDir, id + ".json")), id);

        // Same order RoomBuilder uses: room outline, objects, closed doors.
        private static List<Segment> SegmentsOf(LevelData level)
        {
            var sources = new List<SegmentSource>
            {
                new SegmentSource(level.Room, interiorIsLeft: true, level.RoomReflectivity, 0),
            };
            foreach (var o in level.Objects) sources.Add(new SegmentSource(o.Points, false, null, (int)o.Kind));
            foreach (var d in level.Doors) sources.Add(new SegmentSource(d.Points, false, null, (int)LevelObjectKind.Door));
            return new List<Segment>(RoomSegments.From(sources).All);
        }

        private static IEnumerable<string> ShippedLevels()
        {
            foreach (var path in Directory.GetFiles(LevelsDir, "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                if (id != "levels") yield return id;
            }
        }

        [Test]
        public void WalkingIntoTheThinDividingWall_NeverGetsThrough()
        {
            var level = Load("12-hidden-plate");
            var segments = SegmentsOf(level);
            // The wall's left face is x = 0.6; walk right into it from many
            // heights and angles, for a long time.
            for (float y = -1f; y <= 2.4f; y += 0.2f)
            {
                for (float angle = -80f; angle <= 80f; angle += 10f)
                {
                    var p = new Vec2(-0.1f, y);
                    if (PlayerMotion.Overlaps(p, segments, Radius)) continue;
                    var dir = Vec2.FromAngle(angle * MathF.PI / 180f);
                    for (int i = 0; i < 300; i++)
                    {
                        p = PlayerMotion.Move(p, dir * Step, segments, Radius, out _);
                        // Bounce off the room's top/bottom so we keep hitting the divider.
                        if (p.Y > 2.4f || p.Y < -1f) dir = new Vec2(dir.X, -dir.Y);
                    }
                    // Divider face x = 0.6, closed door face x = 0.62: the centre stays a radius short.
                    Assert.Less(p.X, 0.62f - Radius + 2e-3f, $"start y {y} angle {angle} ended at ({p.X}, {p.Y}), past the wall");
                    Assert.IsFalse(PlayerMotion.Overlaps(p, segments, Radius - 2e-3f), $"start y {y} angle {angle}: inside a wall at ({p.X}, {p.Y})");
                }
            }
        }

        [Test]
        public void PushingIntoAWallAtAnAngle_SlidesAlongIt()
        {
            var square = new[] { new Vec2(-2, -2), new Vec2(2, -2), new Vec2(2, 2), new Vec2(-2, 2) };
            var segments = new List<Segment>(RoomSegments.From(new[] { new SegmentSource(square, true, null, 0) }).All);
            var p = new Vec2(0f, 2f - Radius); // touching the top wall
            var dir = Vec2.FromAngle(MathF.PI / 4f); // up-right, into the wall
            var moved = PlayerMotion.Move(p, dir * 0.1f, segments, Radius, out bool touched);
            Assert.IsTrue(touched);
            Assert.Greater(moved.X, p.X + 0.05f, "slides right along the wall");
            Assert.AreEqual(2f - Radius, moved.Y, 2e-3f, "stays against the wall, not in it");
        }

        [Test]
        public void ABigJump_StillCannotSkipAWall()
        {
            var square = new[] { new Vec2(-2, -2), new Vec2(2, -2), new Vec2(2, 2), new Vec2(-2, 2) };
            var segments = new List<Segment>(RoomSegments.From(new[] { new SegmentSource(square, true, null, 0) }).All);
            var moved = PlayerMotion.Move(new Vec2(0, 0), new Vec2(10f, 0f), segments, Radius, out _);
            Assert.LessOrEqual(moved.X, 2f - Radius + 1e-3f);
        }

        [Test]
        public void RandomWalks_InEveryLevel_StayInsideTheRoomAndOutOfObjects()
        {
            // The levels side by side: one after the other took up to three
            // minutes on a slow CI machine, Unity's limit for one test.
            var levels = new List<(string Id, LevelData Level)>();
            foreach (var id in ShippedLevels()) levels.Add((id, Load(id)));
            var problems = new string[levels.Count];
            System.Threading.Tasks.Parallel.For(0, levels.Count, i => problems[i] = WalkProblem(levels[i].Id, levels[i].Level, new Random(17 + i)));
            Assert.IsEmpty(string.Join("\n", Array.FindAll(problems, x => x != null)));
        }

        // Null when every walk stays where it may be.
        private static string WalkProblem(string id, LevelData level, Random rng)
        {
            var segments = SegmentsOf(level);
            var room = new Polygon(level.Room);
            var solid = new List<(string Name, Polygon Shape)>();
            foreach (var o in level.Objects) solid.Add(($"a {o.Kind}", new Polygon(o.Points)));
            foreach (var d in level.Doors) solid.Add(("a closed door", new Polygon(d.Points)));
            for (int walk = 0; walk < 20; walk++)
            {
                var p = level.Spawn;
                var dir = Vec2.FromAngle((float)(rng.NextDouble() * 2 * Math.PI));
                for (int i = 0; i < 1500; i++)
                {
                    if (rng.NextDouble() < 0.03) dir = Vec2.FromAngle((float)(rng.NextDouble() * 2 * Math.PI));
                    float speed = rng.NextDouble() < 0.2 ? 0.3f : 1f; // half-pushed sticks too
                    p = PlayerMotion.Move(p, dir * (Step * speed), segments, Radius, out _);
                    if (!room.Contains(p)) return $"{id}: walk {walk} left the room at ({p.X}, {p.Y})";
                    foreach (var (name, shape) in solid)
                        if (shape.Contains(p)) return $"{id}: walk {walk} entered {name} at ({p.X}, {p.Y})";
                }
            }
            return null;
        }
    }
}
