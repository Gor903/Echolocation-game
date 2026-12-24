using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // The seconds left on a timed plate's door, on screen (Gor, 22 Dec).
    public class DoorCountdownTests
    {
        private PlayerController _player;
        private LevelRunner _level;
        private RoomBuilder _room;

        private IEnumerator Load(string id)
        {
            LevelSession.ForcedLevelId = id;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            _player = Object.FindFirstObjectByType<PlayerController>();
            _room = Object.FindFirstObjectByType<RoomBuilder>();
            _level = Object.FindFirstObjectByType<GameBootstrap>().Level;
            DebugSeams.SwapInputSource(_player, new FakeInputSource());
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LevelSession.ForcedLevelId = null;
            Time.timeScale = 1f;
            if (Camera.main != null) Camera.main.targetTexture = null;
            yield return null;
        }

        // Null while hidden: Find skips inactive objects.
        private static Text Countdown()
        {
            var go = GameObject.Find("DoorCountdown");
            return go != null ? go.GetComponent<Text>() : null;
        }

        [UnityTest]
        public IEnumerator TimedPlate_CountsDownOnScreen_UntilTheDoorShuts()
        {
            yield return Load("16-long-run");
            var plate = _level.Level.Plates.Find(p => p.Seconds > 0f);
            int door = _level.Level.Doors.FindIndex(d => d.Plate == plate.Id);
            Assert.IsNull(Countdown(), "nothing on screen before the plate");

            DebugSeams.ForcePlayerAt(_player, plate.Center.ToUnity());
            yield return null;
            yield return null;
            Assert.AreEqual($"DOOR {Mathf.CeilToInt(plate.Seconds)}", Countdown().text, "full while standing on it");
            Assert.AreEqual(EchoAudio.ColorOf(new LockColors(_level.Level).Doors[door]), Countdown().color, "in the door's colour");

            DebugSeams.ForcePlayerAt(_player, _level.Level.Spawn.ToUnity());
            Time.timeScale = 4f;
            float limit = Time.time + plate.Seconds + 2f;
            while (Time.time < limit && _level.DoorSecondsLeft > 2.5f) yield return null;
            Assert.IsTrue(_room.IsDoorOpen(door));
            Assert.AreEqual($"DOOR {Mathf.CeilToInt(_level.DoorSecondsLeft)}", Countdown().text);
            Assert.AreEqual(SonarStyle.Red, Countdown().color, "red for the last seconds");

            while (Time.time < limit && _room.IsDoorOpen(door)) yield return null;
            Assert.IsFalse(_room.IsDoorOpen(door));
            Assert.IsNull(Countdown(), "gone once the door shuts");
        }

        [UnityTest]
        public IEnumerator PlateThatOpensForGood_ShowsNoCountdown()
        {
            yield return Load("11-pressure-plate");
            DebugSeams.ForcePlayerAt(_player, _level.Level.Plates[0].Center.ToUnity());
            yield return null;
            yield return null;
            Assert.IsTrue(_room.IsDoorOpen(0));
            Assert.IsNull(Countdown());
        }

        // Pictures to check by eye (see LevelShots).
        [UnityTest, Category("LevelShots")]
        public IEnumerator Pictures()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),
                "pictures need a graphics device (not -nographics)");
            yield return Load("16-long-run");
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            Camera.main.targetTexture = rt;
            var plate = _level.Level.Plates.Find(p => p.Seconds > 0f);
            DebugSeams.ForcePlayerAt(_player, plate.Center.ToUnity());
            yield return null;
            yield return null;
            Save(rt, "k_door_countdown_title");
            DebugSeams.ForcePlayerAt(_player, _level.Level.Spawn.ToUnity());
            while (_level.DoorSecondsLeft > plate.Seconds * 0.6f) yield return null;
            yield return null;
            Save(rt, "l_door_countdown");
            while (_level.DoorSecondsLeft > 2.5f) yield return null;
            yield return null;
            Save(rt, "m_door_countdown_red");
            Camera.main.targetTexture = null;
            rt.Release();
            Object.Destroy(rt);
        }

        private static void Save(RenderTexture rt, string name)
        {
            Canvas.ForceUpdateCanvases();
            Camera.main.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(ArtifactPaths.Dir("store-art", "level-shots"), name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
