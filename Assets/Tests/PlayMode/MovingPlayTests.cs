using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // Sliding walls and hunters (Gor, 22 Dec) in the real game scene, on
    // the four test levels in Editor/Resources.
    public class MovingPlayTests
    {
        private PlayerController _player;
        private FakeInputSource _input;
        private GameBootstrap _boot;
        private RoomBuilder _room;

        private Vec2 PlayerAt => ((Vector2)_player.transform.position).ToCore();

        private IEnumerator Load(string id)
        {
            LevelSession.ForcedLevelId = id;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            _player = Object.FindFirstObjectByType<PlayerController>();
            _boot = Object.FindFirstObjectByType<GameBootstrap>();
            _room = Object.FindFirstObjectByType<RoomBuilder>();
            _input = new FakeInputSource();
            DebugSeams.SwapInputSource(_player, _input);
        }

        private IEnumerator SendWave()
        {
            _input.VoicePressedThisFrame = true;
            yield return null;
            _input.VoicePressedThisFrame = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LevelSession.ForcedLevelId = null;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Glow_StaysWhereTheWallWas_WhileTheWallMovesOn()
        {
            yield return Load("test-moving-1-sliding-wall");
            var mover = _boot.Level.Level.Movers[1];
            DebugSeams.ForcePlayerAt(_player, new Vector2(1.2f, -0.8f));
            yield return new WaitForSeconds(0.3f);
            yield return SendWave();
            Assert.AreEqual(1, _boot.Level.WavesUsed);

            var memory = _boot.surfaceMemoryGpu;
            var chunks = new System.Collections.Generic.List<SurfaceMemoryGpu.ChunkAddress>();
            foreach (var c in memory.LastPressChunks) if (_room.IsMoving(c.SegmentId)) chunks.Add(c);
            Assert.Greater(chunks.Count, 0, "the wave reaches the sliding wall");
            var mesh = memory.SlotMesh(memory.LastPressSlot);
            var before = mesh.vertices[chunks[0].VertexStart];
            var wallBefore = _boot.Level.MoverPosition(1);

            // Its echo is back after ~0.4 s, and it slides at 0.8 m/s.
            yield return new WaitForSeconds(1f);
            Assert.Greater(Vec2.Distance(wallBefore, _boot.Level.MoverPosition(1)), 0.4f, "the wall moved on");
            Assert.AreEqual(before, mesh.vertices[chunks[0].VertexStart], "its glow did not");
            Assert.Greater(mesh.colors[chunks[0].VertexStart].a, 0.5f, "and it is lit");
            var edge = _room.Segments.All[_room.BodyFirstSegment(1)].A;
            Assert.IsTrue(Vec2.Distance(edge, mover.Shape[0] + _boot.Level.MoverPosition(1)) < 1e-3f, "waves and sight use the new place");
        }

        [UnityTest]
        public IEnumerator SlidingWall_PushesThePlayer_AndTurnsBackInsteadOfCrushing()
        {
            yield return Load("test-moving-1-sliding-wall");
            var mover = _boot.Level.Level.Movers[1];
            // Just above the wall, which slides up towards the room's top.
            DebugSeams.ForcePlayerAt(_player, new Vector2(2.5f, 0.6f));
            float highest = -10f, playerHighest = -10f, until = Time.time + 5f;
            bool turnedBack = false;
            while (Time.time < until && !turnedBack)
            {
                yield return new WaitForFixedUpdate();
                yield return null;
                var at = _boot.Level.MoverPosition(1);
                Assert.IsFalse(mover.Touches(at, PlayerAt, _room.tuning.playerRadius - 0.03f), $"wall {at.X},{at.Y} is over the player {PlayerAt.X},{PlayerAt.Y}");
                Assert.IsTrue(_room.RoomPolygon.Contains(PlayerAt), "pushed out of the room");
                highest = Mathf.Max(highest, at.Y);
                playerHighest = Mathf.Max(playerHighest, PlayerAt.Y);
                turnedBack = at.Y < highest - 0.2f;
            }
            Assert.Greater(playerHighest, 1.7f, "pushed up to the top wall");
            Assert.IsTrue(turnedBack, "pinned: the wall turns back");
            Assert.IsFalse(_boot.Level.Dead);
        }

        [UnityTest]
        public IEnumerator MovingRed_LightsRed_AndKills()
        {
            yield return Load("test-moving-2-red-block");
            // 1.7 m from the first block: a red wall would stay dark.
            DebugSeams.ForcePlayerAt(_player, new Vector2(-4.5f, -1.2f));
            yield return null;
            yield return SendWave();
            var memory = _boot.surfaceMemoryGpu;
            var colors = memory.SlotMesh(memory.LastPressSlot).colors;
            bool red = false;
            foreach (var c in memory.LastPressChunks)
                if (_room.IsMoving(c.SegmentId) && c.Recorded && colors[c.VertexStart].r > 0.9f) red = true;
            Assert.IsTrue(red, "a moving red block shows red to a wave from further off");

            DebugSeams.ForcePlayerAt(_player, new Vector2(-2.5f, 1.7f));
            float until = Time.time + 8f;
            while (Time.time < until && !_boot.Level.Dead) yield return null;
            Assert.AreEqual(LevelRunner.LossReason.TouchedRed, _boot.Level.Loss);
        }

        [UnityTest]
        public IEnumerator Patrol_WalksItsRound_AndCatchesThePlayerInItsWay()
        {
            yield return Load("test-moving-3-patrol");
            Assert.IsFalse(_boot.Level.Dead);
            DebugSeams.ForcePlayerAt(_player, new Vector2(0.5f, 2.1f));
            float until = Time.time + 4f;
            while (Time.time < until && !_boot.Level.Dead) yield return null;
            Assert.AreEqual(LevelRunner.LossReason.Caught, _boot.Level.Loss);
        }

        [UnityTest]
        public IEnumerator NoiseHunter_GoesToWhereTheWaveWasSent_NotToThePlayer()
        {
            yield return Load("test-moving-4-noise-hunter");
            var start = _boot.Level.HunterPosition(0);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vec2.Distance(start, _boot.Level.HunterPosition(0)), 1e-3f, "quiet: it waits");

            var spot = new Vector2(0.6f, 3f);
            DebugSeams.ForcePlayerAt(_player, spot);
            yield return null;
            yield return SendWave();
            DebugSeams.ForcePlayerAt(_player, new Vector2(5.3f, -2.9f));
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(_boot.Level.HunterChasing(0));
            float until = Time.time + 6f;
            while (Time.time < until && _boot.Level.HunterChasing(0)) yield return null;
            Assert.Less(Vec2.Distance(spot.ToCore(), _boot.Level.HunterPosition(0)), 0.4f);
            Assert.IsFalse(_boot.Level.Dead);
        }
    }
}
