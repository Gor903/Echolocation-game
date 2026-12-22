using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // Store screenshots, not a correctness test. Runs on CI through
    // `tools/ci_unity.sh shots` (Xvfb + software GL), never under -nographics:
    //  - Camera.Render() under -nographics has no graphics device and segfaults the editor.
    //  - ScreenCapture + WaitForEndOfFrame hangs under -batchmode (no frame pump).
    // So each frame is the main camera rendered into a 1920x1080 texture; the
    // Canvas is Screen Space - Camera, so the UI comes along.
    [Category("StoreShots")]
    public class ScreenshotCapture
    {
        const int Width = 1920, Height = 1080;
        const float Step = 1f / 30f;

        static string OutDir => ArtifactPaths.Dir("store-art", "screenshots");

        RenderTexture _rt;
        readonly Dictionary<string, int> _savedStars = new Dictionary<string, int>();
        int _savedIndex;

        [SetUp]
        public void SetUp()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),
                "screenshots need a graphics device (not -nographics)");
            _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            _savedIndex = LevelSession.CurrentIndex;
        }

        [TearDown]
        public void TearDown()
        {
            ClockDriver.EchoClock.Manual = false;
            LevelSession.ForcedLevelId = null;
            foreach (var kv in _savedStars)
            {
                if (kv.Value > 0) PlayerPrefs.SetInt("levelStars." + kv.Key, kv.Value);
                else PlayerPrefs.DeleteKey("levelStars." + kv.Key);
            }
            _savedStars.Clear();
            LevelSession.CurrentIndex = _savedIndex;
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
        }

        // The menu, then LEVEL with the first dozen levels already passed.
        [UnityTest]
        public IEnumerator Menus()
        {
            GiveStars(12);
            TestScenes.LoadMenu();
            yield return Settle();
            yield return Shoot("01_start_screen");

            var screen = Object.FindFirstObjectByType<StartScreen>();
            Assume.That(screen, Is.Not.Null);
            screen.levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Settle();
            yield return Shoot("02_level_select");
        }

        // Each scene: a level, then waves voiced at a few spots; every
        // wave is followed for `after` seconds on the echo clock.
        [UnityTest]
        public IEnumerator Gameplay()
        {
            yield return Scene("03_pillar_hall", "07-pillar-hall",
                (new Vector2(-6.2f, -3.8f), 0.5f), (new Vector2(-4.1f, -1.5f), 0.45f), (new Vector2(-1.9f, -0.8f), 0.5f));
            yield return Scene("04_furniture", "05-furniture",
                (new Vector2(-4.4f, -3f), 0.5f), (new Vector2(-1.2f, 0.2f), 0.45f), (new Vector2(1.7f, 0.4f), 0.5f));
            yield return Scene("05_the_key", "12-hidden-plate",
                (new Vector2(-4.6f, 0.7f), 0.5f), (new Vector2(-2f, -0.9f), 0.45f), (new Vector2(-1.4f, -3.4f), 0.5f));
            yield return Scene("06_deadly_red", "24-slalom",
                (new Vector2(-5.3f, -0.9f), 0.5f), (new Vector2(-2.9f, 0.3f), 0.45f), (new Vector2(0f, 0.6f), 0.5f));
            yield return Scene("07_night_watch", "40-last-echo",
                (new Vector2(-1.9f, 2.6f), 0.5f), (new Vector2(-0.4f, 2.2f), 0.45f), (new Vector2(0.9f, 1.4f), 0.5f));
            yield return Scene("08_crossing", "30-red-hotel",
                (new Vector2(-1.8f, -0.6f), 0.5f), (new Vector2(0.2f, 1.9f), 0.45f), (new Vector2(2.2f, 0.4f), 0.5f));
        }

        // Walking onto the exit: the level complete panel over the blurred room.
        [UnityTest]
        public IEnumerator LevelComplete()
        {
            yield return StartLevel("05-furniture");
            var player = Object.FindFirstObjectByType<PlayerController>();
            var waves = Object.FindFirstObjectByType<WaveSystem>();
            yield return Voice(player, waves, new Vector2(1.7f, 0.4f), 0.6f);
            var boot = Object.FindFirstObjectByType<GameBootstrap>();
            DebugSeams.ForcePlayerAt(player, boot.Level.Level.Exit.Center.ToUnity());
            yield return Settle();
            yield return Settle();
            yield return Shoot("09_level_complete");
        }

        IEnumerator Scene(string shot, string level, params (Vector2 at, float after)[] voices)
        {
            yield return StartLevel(level);
            var player = Object.FindFirstObjectByType<PlayerController>();
            var waves = Object.FindFirstObjectByType<WaveSystem>();
            Assume.That(player, Is.Not.Null);
            Assume.That(waves, Is.Not.Null);
            foreach (var v in voices)
                yield return Voice(player, waves, v.at, v.after);
            yield return Shoot(shot);
        }

        IEnumerator StartLevel(string id)
        {
            LevelSession.ForcedLevelId = id;
            TestScenes.LoadGame();
            yield return Settle();
            DebugSeams.AdvanceClock(0f); // manual echo clock: the same frame every run
            yield return null;
        }

        static IEnumerator Voice(PlayerController player, WaveSystem waves, Vector2 at, float after)
        {
            DebugSeams.ForcePlayerAt(player, at);
            yield return null;
            DebugSeams.ForceVoice(waves, at);
            // As a real press does: counts the wave and lights the exit, keys and plates.
            var boot = Object.FindFirstObjectByType<GameBootstrap>();
            if (boot != null && boot.Level != null) boot.Level.OnWave(at);
            for (float t = 0f; t < after; t += Step)
            {
                DebugSeams.AdvanceClock(Step);
                yield return null;
            }
        }

        void GiveStars(int levels)
        {
            var order = LevelSession.Order;
            for (int i = 0; i < levels && i < order.Count; i++)
            {
                string id = order[i];
                if (!_savedStars.ContainsKey(id)) _savedStars[id] = LevelSession.BestStars(id);
                PlayerPrefs.SetInt("levelStars." + id, i % 4 == 2 ? 2 : 3);
            }
        }

        // Points the camera at the shot's texture first, so the Canvas lays out at 1920x1080.
        IEnumerator Settle()
        {
            yield return null;
            yield return null;
            if (Camera.main != null) Camera.main.targetTexture = _rt;
            yield return null;
            yield return null;
        }

        IEnumerator Shoot(string name)
        {
            var cam = Camera.main;
            Assert.IsNotNull(cam, $"no main camera for {name}");
            cam.targetTexture = _rt;
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = _rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            Directory.CreateDirectory(OutDir);
            string path = Path.Combine(OutDir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            TestContext.WriteLine($"ScreenshotCapture wrote {path}");
            Assert.IsTrue(File.Exists(path), $"{path} was not written");
        }
    }
}
