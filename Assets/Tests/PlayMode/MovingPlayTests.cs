using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // Sliding walls and hunters (Gor, 22 Dec) in the real game scene, on
    // the test levels in Editor/Resources.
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

        // Gor, 22 Dec: an old glow hid where the wall was. Now the light
        // rides on the wall and is gone at once.
        [UnityTest]
        public IEnumerator SlidingWall_FlashesBriefly_WhereItIsNow()
        {
            yield return Load("test-moving-1-sliding-wall");
            // Only the player's wave: the walls' own sounds light them too.
            _boot.waveSystem.OnSliderSounded = null;
            DebugSeams.ForcePlayerAt(_player, new Vector2(1.2f, -0.8f));
            yield return new WaitForSeconds(0.3f);
            yield return SendWave();
            Assert.AreEqual(1, _boot.Level.WavesUsed);

            var mesh = _boot.surfaceMemoryGpu.SlotMesh(SurfaceMemoryGpu.SliderSlotIndex);
            float until = Time.time + 2f;
            while (Time.time < until && mesh.vertexCount == 0) yield return null;
            Assert.Greater(mesh.vertexCount, 0, "the echo lights the wall");
            float shownAt = Time.time;
            int checkedVertices = 0;
            while (Time.time < shownAt + 3f && mesh.vertexCount > 0)
            {
                // Its left face, x = 2.3, lights in five equal pieces, each
                // as its own echo returns. Every lit piece must sit on the
                // wall where it is now (drawn last frame: a frame's slack).
                float bottom = _boot.Level.MoverPosition(1).Y - 1.1f;
                foreach (var v in mesh.vertices)
                {
                    float up = v.y - bottom;
                    if (Mathf.Abs(v.x - 2.3f) > 0.005f || up < -0.1f || up > 2.3f) continue; // another face, or a corner's glow
                    float piece = up / 0.44f;
                    Assert.Less(Mathf.Abs(piece - Mathf.Round(piece)) * 0.44f, 0.1f, "the light left the wall");
                    checkedVertices++;
                }
                yield return null;
            }
            Assert.Greater(checkedVertices, 0, "the left face was lit");
            Assert.AreEqual(0, mesh.vertexCount, "no memory left");
            Assert.Less(Time.time - shownAt, 2f);
        }

        [UnityTest]
        public IEnumerator SlidingWalls_Sound_AndTheirLightRidesAlong()
        {
            yield return Load("test-moving-1-sliding-wall");
            DebugSeams.ForcePlayerAt(_player, new Vector2(1.2f, -0.8f));
            var marker = GameObject.Find("Mover_2").GetComponent<SoundSourceMarker>();
            yield return new WaitForSeconds(3f);
            Assert.GreaterOrEqual(marker.Plays, 2);
            Assert.Greater(marker.Flashes, 0, "in sight: its light shows");
            Assert.AreEqual(0, _boot.Level.WavesUsed, "their sounds are free");
            // The player sent nothing: the sound lights its own wall only.
            Assert.AreEqual(0f, _boot.surfaceMemoryGpu.BrightnessAt(new Vector2(1.6f, 2f)), "the room stays dark");
            var mesh = _boot.surfaceMemoryGpu.SlotMesh(SurfaceMemoryGpu.SliderSlotIndex);
            float until = Time.time + 2f;
            while (Time.time < until && mesh.vertexCount == 0) yield return null;
            Assert.Greater(mesh.vertexCount, 0, "it echoes from its own sound");
            var at = _boot.Level.MoverPosition(1).ToUnity();
            Assert.Less(Vector2.Distance(at, marker.transform.position), 0.01f);
        }

        // Level 37: the wall presses the player into the red wall.
        [UnityTest]
        public IEnumerator ThePress_KillsAgainstTheRedWall()
        {
            yield return Load("37-bell-and-plate");
            DebugSeams.ForcePlayerAt(_player, new Vector2(0.5f, -3.4f));
            float until = Time.time + 5f;
            yield return null;
            Assert.IsFalse(_boot.Level.Dead);
            while (Time.time < until && !_boot.Level.Dead) yield return null;
            Assert.IsTrue(_boot.Level.Dead);
        }

        // Gor, 22 Dec: the wall's wave must touch the player directly, not
        // over other things.
        [UnityTest]
        public IEnumerator SlidingWall_IsNotHeardOrSeen_ThroughAWall()
        {
            yield return Load("30-red-hotel");
            var marker = GameObject.Find("Mover_1").GetComponent<SoundSourceMarker>();
            // In the hall, 2.4 m from the wall's edge: the shut door and the
            // hall's top wall are between.
            DebugSeams.ForcePlayerAt(_player, new Vector2(-0.6f, 2.5f));
            yield return new WaitForSeconds(2.5f);
            Assert.GreaterOrEqual(marker.Plays, 2);
            Assert.AreEqual(0, marker.Heard, "not through a wall");
            Assert.AreEqual(0, marker.Flashes);
            Assert.AreEqual(0, _boot.surfaceMemoryGpu.SlotMesh(SurfaceMemoryGpu.SliderSlotIndex).vertexCount);
            DebugSeams.ForcePlayerAt(_player, new Vector2(1.4f, 4.3f));
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(marker.Heard, 0, "nothing in between");
            Assert.Greater(marker.Flashes, 0);
        }

        // Level 30 shows the first moving wall (Gor, 22 Dec: it hits the
        // player near the end, who can still win): it shoves the player
        // toward the red wall and must stop short of it.
        [UnityTest]
        public IEnumerator TheCrossing_WallShovesThePlayer_ButNotIntoRed()
        {
            yield return Load("30-red-hotel");
            DebugSeams.ForcePlayerAt(_player, new Vector2(0f, 5.1f));
            float until = Time.time + 4f;
            while (Time.time < until && PlayerAt.X < 1.75f && !_boot.Level.Dead) yield return null;
            Assert.Greater(PlayerAt.X, 1.7f, "the wall pushes the player along");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(_boot.Level.Dead, "it stops before the red wall");
        }

        // Gor, 22 Dec: a red block is heard 1.5 x as far as a red wall shows
        // (1.2 m), so 1.8 m.
        [UnityTest]
        public IEnumerator RedBlock_IsHeardOnlyCloseBy()
        {
            yield return Load("test-moving-2-red-block");
            var marker = GameObject.Find("Mover_1").GetComponent<SoundSourceMarker>();
            // The spawn is 2.15 m from the first block at its closest.
            yield return new WaitForSeconds(2.5f);
            Assert.GreaterOrEqual(marker.Plays, 2);
            Assert.AreEqual(0, marker.Heard, "too far to hear");
            DebugSeams.ForcePlayerAt(_player, new Vector2(-4.3f, 0f));
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(marker.Heard, 0, "1.5 m away: heard");
            Assert.IsFalse(_boot.Level.Dead);
        }

        [UnityTest]
        public IEnumerator HunterGlow_StaysWhereTheHunterWas()
        {
            yield return Load("test-moving-3-patrol");
            DebugSeams.ForcePlayerAt(_player, new Vector2(4.4f, 1f));
            yield return null;
            yield return SendWave();
            var memory = _boot.surfaceMemoryGpu;
            var chunk = default(SurfaceMemoryGpu.ChunkAddress);
            foreach (var c in memory.LastPressChunks) if (_room.IsMoving(c.SegmentId)) chunk = c;
            Assert.AreEqual(4, chunk.VertexCount, "the wave reaches the hunter");
            var mesh = memory.SlotMesh(memory.LastPressSlot);
            var before = mesh.vertices[chunk.VertexStart];
            var hunterBefore = _boot.Level.HunterPosition(0);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(Vec2.Distance(hunterBefore, _boot.Level.HunterPosition(0)), 0.4f);
            Assert.AreEqual(before, mesh.vertices[chunk.VertexStart]);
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
            var mesh = _boot.surfaceMemoryGpu.SlotMesh(SurfaceMemoryGpu.SliderSlotIndex);
            float lit = Time.time + 2f;
            while (Time.time < lit && mesh.vertexCount == 0) yield return null;
            Assert.Greater(mesh.vertexCount, 0, "a moving red block shows to a wave from further off");
            Assert.Greater(mesh.colors[0].r, 0.9f, "red");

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
            var killer = _boot.surfaceMemoryGpu.Killer;
            Assert.AreEqual(_boot.Level.Level.Hunters[0].Shape.Length, killer.Count, "the whole hunter shows");
            foreach (int id in killer) Assert.IsTrue(_room.IsMoving(id));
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

        [UnityTest]
        public IEnumerator Predictor_GoesAheadOfThePlayer_AndShowsAsATriangle()
        {
            yield return Load("test-moving-5-predictor");
            Assert.AreEqual(3, _boot.Level.Level.Hunters[0].Shape.Length);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-4.8f, 2.6f));
            yield return null;
            yield return SendWave();
            // The next wave is allowed once this one has died away.
            yield return new WaitForSeconds(_room.tuning.lifeSeconds + _room.tuning.voiceCooldown + 0.1f);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-3.8f, 2.6f));
            yield return null;
            yield return SendWave();
            Assert.AreEqual(2, _boot.Level.WavesUsed);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-5.2f, -3f));
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(_boot.Level.HunterChasing(0));
            float until = Time.time + 6f;
            while (Time.time < until && _boot.Level.HunterChasing(0)) yield return null;
            Assert.Less(Vec2.Distance(new Vec2(-1.3f, 2.6f), _boot.Level.HunterPosition(0)), 0.4f, "2.5 m past the second wave");
            Assert.IsFalse(_boot.Level.Dead);
        }

        [UnityTest]
        public IEnumerator Sleeper_ThreeWavesClose_WakeIt_AndItCatchesThePlayer()
        {
            yield return Load("test-moving-7-sleeper");
            var view = GameObject.Find("Sleeper_1").GetComponent<SleeperView>();
            var start = _boot.Level.HunterPosition(0);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-1.2f, -1.2f));
            float brightest = 0f, shownFor = 0f;
            for (int i = 1; i <= 3; i++)
            {
                Assert.IsFalse(_boot.Level.Sleeper(0).Awake);
                yield return SendWave();
                // The next wave is allowed once this one has died away.
                float next = Time.time + _room.tuning.lifeSeconds + _room.tuning.voiceCooldown + 0.1f;
                while (Time.time < next && !_boot.Level.Dead)
                {
                    brightest = Mathf.Max(brightest, view.Shown);
                    if (i == 1 && view.Shown > 0.5f) shownFor += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(i, _boot.Level.Sleeper(0).Heard);
                Assert.AreEqual(i, view.Lit, "one mark for each");
                if (i < 3) Assert.Less(Vec2.Distance(start, _boot.Level.HunterPosition(0)), 1e-3f, "asleep");
            }
            Assert.Greater(brightest, 0.5f, "its ring and marks show when it stirs");
            Assert.Greater(shownFor, 0.9f, "long enough to read (Gor, 24 Dec)");
            float until = Time.time + 4f;
            while (Time.time < until && !_boot.Level.Dead) yield return null;
            Assert.AreEqual(LevelRunner.LossReason.Caught, _boot.Level.Loss);
        }

        [UnityTest]
        public IEnumerator DecoyBell_CountsDown_AndCallsTheListener()
        {
            yield return Load("test-moving-8-decoy-bell");
            var view = GameObject.Find("DecoyBell_1").GetComponent<DecoyBellView>();
            Assert.AreEqual(0, view.Count);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-0.3f, 2.6f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(3, view.Count);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-5.2f, 0f));
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(1, view.Count);
            Assert.IsFalse(_boot.Level.HunterChasing(0));
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(1, _boot.Level.Bell(0).Rings);
            Assert.AreEqual(1, GameObject.Find("Ring_1").GetComponent<ExitWaves>().Waves);
            Assert.IsTrue(_boot.Level.HunterChasing(0));
            float until = Time.time + 8f;
            while (Time.time < until && _boot.Level.HunterChasing(0)) yield return null;
            Assert.Less(Vec2.Distance(new Vec2(0f, 2.6f), _boot.Level.HunterPosition(0)), 0.4f);
            Assert.AreEqual(0, _boot.Level.WavesUsed, "the bell is free");
            Assert.IsFalse(_boot.Level.Sleeper(1).Awake, "too far from this bell");
        }

        [UnityTest]
        public IEnumerator DeadZone_WarnsThenKills_EvenBehindFurniture()
        {
            yield return Load("test-moving-6-dead-zone");
            var view = GameObject.Find("DeadZone_1").GetComponent<DeadZoneView>();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(ZoneClock.Phase.Quiet, _boot.Level.Zone(0).Now, "nobody in it");
            Assert.AreEqual(0f, view.Fill);

            DebugSeams.ForcePlayerAt(_player, new Vector2(-2.4f, -3.2f)); // behind the box
            yield return new WaitForSeconds(1.7f);
            Assert.AreEqual(ZoneClock.Phase.Warning, _boot.Level.Zone(0).Now);
            Assert.IsFalse(_boot.Level.Dead, "still being warned");
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(LevelRunner.LossReason.DeadZone, _boot.Level.Loss);
            Assert.Greater(view.Fill, 0.5f, "the red that killed the player stays");
        }

        [UnityTest]
        public IEnumerator DeadZone_StrikesAnEmptyRoom_WhenThePlayerGotOut()
        {
            yield return Load("test-moving-6-dead-zone");
            DebugSeams.ForcePlayerAt(_player, new Vector2(-2.4f, 0f));
            yield return new WaitForSeconds(1f);
            DebugSeams.ForcePlayerAt(_player, new Vector2(0f, 1.5f));
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(1, _boot.Level.Zone(0).Strikes);
            Assert.AreEqual(ZoneClock.Phase.Quiet, _boot.Level.Zone(1).Now, "the other room heard nothing");
            Assert.IsFalse(_boot.Level.Dead);
        }
    }
}
