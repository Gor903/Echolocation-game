using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // Keys, doors, plates and deadly red, in the real game scene.
    public class LevelMechanicsPlayTests
    {
        private PlayerController _player;
        private GameBootstrap _boot;
        private RoomBuilder _room;

        private IEnumerator Load(string id)
        {
            LevelSession.ForcedLevelId = id;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            _player = Object.FindFirstObjectByType<PlayerController>();
            _boot = Object.FindFirstObjectByType<GameBootstrap>();
            _room = Object.FindFirstObjectByType<RoomBuilder>();
            DebugSeams.SwapInputSource(_player, new FakeInputSource());
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LevelSession.ForcedLevelId = null;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Key_PickedUp_ThenWalkingToTheDoor_OpensIt()
        {
            yield return Load("12-hidden-plate");
            Assert.AreEqual(1, _room.Doors.Count);
            Assert.IsFalse(_room.IsDoorOpen(0));
            int segments = _room.Segments.All.Count;

            DebugSeams.ForcePlayerAt(_player, _boot.Level.Level.Keys[0].Position.ToUnity());
            yield return null;
            Assert.AreEqual(1, _boot.Level.KeysHeld);

            // Door's left face is x = 0.62; stand within reach of it.
            DebugSeams.ForcePlayerAt(_player, new Vector2(0.62f - _room.tuning.playerRadius - 0.1f, 0.7f));
            yield return null;
            Assert.IsTrue(_room.IsDoorOpen(0));
            Assert.IsFalse(_room.Doors[0].GetComponent<Collider2D>().enabled);
            Assert.AreEqual(segments, _room.Segments.All.Count, "opening a door must not renumber segments");
        }

        // Level 17: a plate and two keys, so three colours at once.
        [UnityTest]
        public IEnumerator Doors_ShareTheirOpenersColour_AndTheKeyLightsUpOnScreen()
        {
            yield return Load("17-the-key");
            var level = _boot.Level.Level;
            var seen = new System.Collections.Generic.HashSet<Color>();
            foreach (var segment in _room.Segments.All)
                if (segment.MaterialId >= (int)LevelObjectKind.Door) seen.Add(EchoAudio.ColorOf(segment.MaterialId));
            Assert.AreEqual(3, seen.Count, "each door has its own colour");
            for (int i = 0; i < level.Keys.Count; i++)
            {
                var shown = GameObject.Find($"Key_{level.Keys[i].Id}/Frame").GetComponent<SpriteRenderer>();
                Assert.AreSame(ProceduralSprites.KeyIcon(), shown.sprite);
                Assert.IsTrue(seen.Contains(new Color(shown.color.r, shown.color.g, shown.color.b, 1f)), "a door has the key's colour");
            }

            var icon = GameObject.Find("KeyIcon1").GetComponent<UnityEngine.UI.Image>();
            Assert.Less(icon.color.a, 0.5f, "faint before it is picked up");
            DebugSeams.ForcePlayerAt(_player, level.Keys[0].Position.ToUnity());
            yield return null;
            yield return null;
            Assert.AreEqual(1f, icon.color.a, 0.001f);
        }

        [UnityTest]
        public IEnumerator Door_StaysShut_WithoutTheKey()
        {
            yield return Load("12-hidden-plate");
            DebugSeams.ForcePlayerAt(_player, new Vector2(0.2f, 0.7f));
            yield return null;
            Assert.IsFalse(_room.IsDoorOpen(0));
        }

        [UnityTest]
        public IEnumerator Plate_OpensItsDoor_ForGood()
        {
            yield return Load("11-pressure-plate");
            DebugSeams.ForcePlayerAt(_player, _boot.Level.Level.Plates[0].Center.ToUnity());
            yield return null;
            Assert.IsTrue(_room.IsDoorOpen(0));
            DebugSeams.ForcePlayerAt(_player, new Vector2(0f, -3f));
            yield return null;
            Assert.IsTrue(_room.IsDoorOpen(0), "a plate with no seconds latches");
        }

        [UnityTest]
        public IEnumerator TouchingRed_KillsThePlayer_OnDangerLevels()
        {
            yield return Load("23-deadly-red");
            Assert.IsTrue(_boot.Level.Level.RedKills);
            // The top wall, y = 1.9, is red from x = -3.6 to -0.8.
            DebugSeams.ForcePlayerAt(_player, new Vector2(-1.4f, 1.9f - _room.tuning.playerRadius - 0.02f));
            yield return null;
            Assert.IsTrue(_boot.Level.Dead);
            Assert.IsFalse(_player.enabled);
        }

        // Gor, 23 Dec: show what killed the player before the game-over screen.
        [UnityTest]
        public IEnumerator RedThatKilled_IsLit_BeforeTheGameOverScreen()
        {
            yield return Load("24-slalom");
            var memory = _boot.surfaceMemoryGpu;
            Assert.AreEqual(0, memory.Killer.Count);
            // Into the second red block, without a single wave sent.
            DebugSeams.ForcePlayerAt(_player, new Vector2(-1.85f, -1f));
            yield return null;
            yield return null;
            Assert.IsTrue(_boot.Level.Dead);
            Assert.AreEqual(4, memory.Killer.Count, "the whole block, and only it");
            var mesh = memory.SlotMesh(SurfaceMemoryGpu.SliderSlotIndex);
            Assert.Greater(mesh.vertexCount, 0);
            Assert.Greater(mesh.colors[0].r, 0.9f, "red");
            Assert.AreEqual(1f, mesh.colors[0].a, 1e-3f, "fully lit");

            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(_boot.Level.GameOverShown, "time to see it");
            Assert.Greater(mesh.vertexCount, 0, "still lit");
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(_boot.Level.GameOverShown);
        }

        // Gor, 23 Dec: the exit could still be heard on the game-over screen.
        [UnityTest]
        public IEnumerator Exit_StopsTwinkling_WhenThePlayerDies()
        {
            yield return Load("24-slalom");
            var exit = _boot.Level.Exit;
            float until = Time.time + 1.5f;
            while (Time.time < until && exit.BeaconPings == 0) yield return null;
            Assert.AreEqual(1, exit.BeaconPings);
            DebugSeams.ForcePlayerAt(_player, new Vector2(-1.85f, -1f));
            yield return new WaitForSeconds(FloorMarker.BeaconSeconds + 0.5f);
            Assert.IsTrue(_boot.Level.GameOverShown);
            Assert.AreEqual(1, exit.BeaconPings, "silent once the player is dead");
        }

        [UnityTest]
        public IEnumerator RedWalls_Kill_FromTheFirstRedLevel()
        {
            // Gor (18 Dec): red hurts in 21 and 22 too, not only from 23.
            yield return Load("21-red-walls");
            DebugSeams.ForcePlayerAt(_player, new Vector2(4.5f - _room.tuning.playerRadius - 0.02f, 0f));
            yield return null;
            Assert.IsTrue(_boot.Level.Dead);
        }

        [UnityTest]
        public IEnumerator SoundSource_SendsItsOwnWave_WithoutCountingOne()
        {
            yield return Load("test-dripping-tap");
            var level = _boot.Level;
            Assert.AreEqual(1, level.Level.Sources.Count);
            var waves = Object.FindFirstObjectByType<WaveSystem>();
            float voiceGate = waves.VoiceBlockedUntil;
            // The drip's first beat is 1 s in.
            float until = Time.time + 1.6f;
            while (Time.time < until && level.SourceWaves == 0) yield return null;
            Assert.AreEqual(1, level.SourceWaves);
            Assert.AreEqual(0, level.WavesUsed, "a source's wave is free");
            Assert.AreEqual(voiceGate, waves.VoiceBlockedUntil, "a source's wave must not hold the player's voice");
            Assert.IsTrue(waves.ActiveVisibilityWaves.Exists(w => !w.FromPlayer));
        }

        [UnityTest]
        public IEnumerator ClockDoor_OpensOnItsBeat_AndShutsAgain()
        {
            yield return Load("test-clock-door");
            var door = _boot.Level.Level.Doors[0];
            Assert.IsTrue(door.Timed);
            Assert.IsFalse(_room.IsDoorOpen(0));
            // every 8, open 3, offset 4: open from 4 s to 7 s.
            while (_boot.Level.LevelTime < door.Offset + 0.3f) yield return null;
            Assert.IsTrue(_room.IsDoorOpen(0));
            while (_boot.Level.LevelTime < door.Offset + door.OpenSeconds + 0.3f) yield return null;
            Assert.IsFalse(_room.IsDoorOpen(0));
        }

        [UnityTest]
        public IEnumerator Exit_Twinkles_FromTheStart()
        {
            yield return Load("01-first-echo");
            var exit = _boot.Level.Exit;
            Assert.IsTrue(exit.IsGoal);
            float until = Time.time + 1.5f;
            while (Time.time < until && exit.BeaconPings == 0) yield return null;
            Assert.AreEqual(1, exit.BeaconPings, "the exit gives its first twinkle 1 s in");
            Assert.AreEqual(0f, exit.Brightness, "dark until its wave gets here");
        }

        // Gor, 22 Dec: the exit shows when its own wave touches the player.
        [UnityTest]
        public IEnumerator ExitsOwnWave_LightsIt_WhenItTouchesThePlayerDirectly()
        {
            yield return Load("01-first-echo");
            var exit = _boot.Level.Exit;
            float until = Time.time + 4f;
            while (Time.time < until && exit.Brightness < 0.9f) yield return null;
            Assert.Greater(exit.Brightness, 0.9f, "in plain sight, 6 m away");
            Assert.AreEqual(0, _boot.Level.WavesUsed);
        }

        [UnityTest]
        public IEnumerator ExitsOwnWave_DoesNotLightIt_RoundACorner()
        {
            yield return Load("03-around-the-corner");
            var exit = _boot.Level.Exit;
            // Near the exit, but the corner is in the way.
            DebugSeams.ForcePlayerAt(_player, new Vector2(0f, 0f));
            float until = Time.time + 6f;
            while (Time.time < until && exit.BeaconPings < 2) yield return null;
            yield return new WaitForSeconds(_room.tuning.lifeSeconds + 0.1f);
            Assert.GreaterOrEqual(exit.BeaconPings, 2);
            Assert.IsFalse(exit.EverRevealed);
        }

        // Gor, 18 Dec: each twinkle shows a small light beside the player,
        // on the exit's side.
        [UnityTest]
        public IEnumerator ExitTwinkle_ShowsAHintLight_BesideThePlayer_TowardsTheExit()
        {
            yield return Load("01-first-echo");
            var exit = _boot.Level.Exit;
            Assert.AreEqual(0f, exit.HintBrightness);
            float until = Time.time + 1.5f;
            while (Time.time < until && exit.BeaconPings == 0) yield return null;
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(exit.HintBrightness, 0.5f, "the exit is in sight: a bright hint");
            Vector2 player = _player.transform.position;
            Vector2 toExit = (exit.transform.position - _player.transform.position).normalized;
            Vector2 offset = exit.HintPosition - player;
            Assert.AreEqual(FloorMarker.HintDistance, offset.magnitude, 0.02f);
            Assert.Greater(Vector2.Dot(offset.normalized, toExit), 0.99f, "the hint sits on the exit's side");
            yield return new WaitForSeconds(FloorMarker.HintSeconds);
            Assert.AreEqual(0f, exit.HintBrightness, "and fades away");
        }

        // Gor, 19 Dec: the exit sends a visible wave with each twinkle. It
        // is drawn on its own: the player's waves are untouched.
        [UnityTest]
        public IEnumerator ExitTwinkle_SendsAVisibleWave_ThatIsNotThePlayers()
        {
            yield return Load("01-first-echo");
            var exit = _boot.Level.Exit;
            var waves = _boot.Level.ExitWaves;
            Assert.IsNotNull(waves, "the exit has its wave renderer");
            Assert.IsFalse(waves.Showing);
            float until = Time.time + 1.5f;
            while (Time.time < until && exit.BeaconPings == 0) yield return null;
            yield return null;
            Assert.AreEqual(1, waves.Waves, "one wave per twinkle");
            Assert.IsTrue(waves.Showing, "the ring is out");
            Assert.AreEqual(0, _boot.waveSystem.ActiveVisibilityWaves.Count, "not one of the player's waves");
            Assert.AreEqual(0f, exit.Brightness, "its wave hasn't touched the player yet");
            yield return new WaitForSeconds(_boot.room.tuning.lifeSeconds + 0.2f);
            Assert.IsFalse(waves.Showing, "gone once the ring's life is over");
        }

        // Gor, 19 Dec: the twinkle's sound can be switched off in settings;
        // the twinkle itself (hint light, wave) goes on.
        [UnityTest]
        public IEnumerator ExitTwinkleOff_StillTwinkles_WithHintAndWave()
        {
            bool saved = SoundSettings.ExitTwinkle;
            SoundSettings.ExitTwinkle = false;
            try
            {
                yield return Load("01-first-echo");
                var exit = _boot.Level.Exit;
                float until = Time.time + 1.5f;
                while (Time.time < until && exit.BeaconPings == 0) yield return null;
                yield return new WaitForSeconds(0.2f);
                Assert.AreEqual(1, exit.BeaconPings);
                Assert.Greater(exit.HintBrightness, 0.5f, "the hint light still shows");
                Assert.AreEqual(1, _boot.Level.ExitWaves.Waves, "and the wave still goes out");
            }
            finally
            {
                SoundSettings.ExitTwinkle = saved;
            }
        }

        // Gor, 18 Dec: a source's light shows only when its wave reaches
        // the player. In test-dripping-tap the drip sits beyond two walls.
        [UnityTest]
        public IEnumerator SourceLight_Shows_OnlyWhenItsWaveReachesThePlayerInSight()
        {
            yield return Load("test-dripping-tap");
            var marker = Object.FindFirstObjectByType<SoundSourceMarker>();
            Assert.IsNotNull(marker);
            float until = Time.time + 3f;
            while (Time.time < until && marker.Plays == 0) yield return null;
            Assert.AreEqual(1, marker.Plays);
            yield return new WaitForSeconds(2.5f); // the sound reaches the spawn ~2 s after the drip
            Assert.AreEqual(0, marker.Flashes, "the drip is out of sight of the spawn: no light");

            // Stand next to it and wait for the next drip (every 3 s).
            var drip = _boot.Level.Level.Sources[0].Position.ToUnity();
            DebugSeams.ForcePlayerAt(_player, drip + new Vector2(-1f, -0.5f));
            until = Time.time + 4f;
            while (Time.time < until && marker.Flashes == 0) yield return null;
            Assert.AreEqual(1, marker.Flashes, "in sight and close: the light flashes");
        }
    }
}
