using System.Collections;
using System.IO;
using System.Reflection;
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
    // Category StoreDrafts takes the same pictures into level-shots, published
    // as levelshots-*, so drafts never reach the store art on Pages (newest shots-*).
    [Category("StoreShots")]
    [Category("StoreDrafts")]
    public class ScreenshotCapture
    {
        // Each store and device wants its own size: SHOTS_SIZE=2868x1320 (else 1920x1080).
        static readonly int[] Size = System.Array.ConvertAll(
            (System.Environment.GetEnvironmentVariable("SHOTS_SIZE") ?? "1920x1080").Split('x'), int.Parse);
        static int Width => Size[0];
        static int Height => Size[1];
        const float Step = 1f / 30f;
        const string DownloadedPack = "pack-41-80";

        static bool Drafts => System.Environment.GetEnvironmentVariable("SHOTS_CATEGORY") == "StoreDrafts";
        static string OutDir => ArtifactPaths.Dir("store-art", Drafts ? "level-shots" : "screenshots");

        RenderTexture _rt;
        string _packDir;
        SavedProgress _saved;

        [SetUp]
        public void SetUp()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),
                "screenshots need a graphics device (not -nographics)");
            _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            InstallPack();
            // The first menu ever opened takes the ad-opened levels back once.
            LevelUnlocks.AskAgainOnce();
            _saved = new SavedProgress();
            // Hunters and moving walls run on game time: the same on a slow machine.
            Time.captureDeltaTime = Step;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            ClockDriver.EchoClock.Manual = false;
            if (_saved != null)
            {
                _saved.Restore();
                _saved = null;
                CloudLevels.Dir = null;
                LevelSession.Refresh();
                if (Directory.Exists(_packDir)) Directory.Delete(_packDir, true);
            }
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
        }

        // Levels 41-80 as on a phone that downloaded them, from the repo's own files.
        void InstallPack()
        {
            string source = Path.Combine(Application.dataPath, "..", "cloud", "levels");
            _packDir = Path.Combine(Application.temporaryCachePath, "store-shots");
            if (Directory.Exists(_packDir)) Directory.Delete(_packDir, true);
            Directory.CreateDirectory(_packDir);
            var pack = CloudIndex.Parse(File.ReadAllText(Path.Combine(source, "packs.json"))).Find(p => p.Id == DownloadedPack);
            Assert.IsNotNull(pack, DownloadedPack + " is not in packs.json");
            foreach (var id in pack.Levels) File.Copy(Path.Combine(source, id + ".json"), Path.Combine(_packDir, id + ".json"));
            File.WriteAllText(Path.Combine(_packDir, "installed.json"), CloudIndex.Write(new[] { pack }));
            CloudLevels.Dir = _packDir;
            LevelSession.Refresh();
            Assert.AreEqual(80, LevelSession.Count);
        }

        [UnityTest]
        public IEnumerator Levels41To80()
        {
            yield return Levels("levels_41_80", 63);
        }

        // The first release: levels 1-40, and MORE LEVELS with the packs to
        // come, from the pack list and release days in the repo.
        [UnityTest]
        public IEnumerator FirstRelease()
        {
            string source = Path.Combine(Application.dataPath, "..", "cloud", "levels");
            var remote = CloudIndex.Parse(File.ReadAllText(Path.Combine(source, "packs.json")));
            ReleaseDates.Apply(remote, File.ReadAllText(Path.Combine(source, "release-dates.json")));
            // As publish_levels.py does: a pack that isn't out has no levels online.
            foreach (var pack in remote)
                if (!pack.Release.HasValue) pack.Levels.Clear();
            File.Delete(Path.Combine(_packDir, "installed.json"));
            File.WriteAllText(Path.Combine(_packDir, "remote-packs.json"), CloudIndex.Write(remote));
            CloudLevels.Dir = _packDir;
            LevelSession.Refresh();
            Assert.AreEqual(40, LevelSession.Count);
            yield return Levels("levels_1_40", 24);

            PackOfferPanel.Show(Object.FindFirstObjectByType<LevelSelect>().GetComponent<RectTransform>(),
                Object.FindFirstObjectByType<StartScreen>(FindObjectsInactive.Include).startButton, null, check: false);
            yield return Settle();
            yield return Shoot("more_levels_coming_soon");
        }

        IEnumerator Levels(string shot, int passed)
        {
            GiveStars(passed);
            LevelSession.CurrentIndex = passed;
            TestScenes.LoadMenu();
            yield return Settle();
            var screen = Object.FindFirstObjectByType<StartScreen>();
            Assert.IsNotNull(screen);
            screen.levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Settle();
            yield return Shoot(shot);
        }

        // A level as it opens: its number, name and hint, and the first wave.
        [UnityTest]
        public IEnumerator LevelOpens()
        {
            yield return Scene("opens_12_the_key", 12, true, (new Vector2(-3.4f, 0.9f), 0.45f), (new Vector2(-1.4f, 0.8f), 0.45f));
            yield return Scene("opens_31_sliding_door", 31, true, (new Vector2(-3.4f, -0.9f), 0.45f), (new Vector2(-1.5f, -0.5f), 0.45f));
            yield return Scene("opens_61_point_it_wrong", 61, true, (new Vector2(-4.6f, 0f), 0.45f), (new Vector2(-3.2f, 1.2f), 0.45f));
        }

        // Each scene: a level, then waves voiced at a few spots; every
        // wave is followed for `after` seconds on the echo clock.
        [UnityTest]
        public IEnumerator Gameplay()
        {
            yield return Scene("key_12_the_key", 12, false,
                (new Vector2(-1.5f, 0.3f), 0.45f), (new Vector2(-2f, -2.4f), 0.4f), (new Vector2(-0.6f, -3.5f), 0.45f));
            yield return Scene("key_17_closed_doors", 17, false,
                (new Vector2(-3f, 0f), 0.45f), (new Vector2(-1.6f, -0.1f), 0.4f), (new Vector2(-0.2f, 0f), 0.45f));
            yield return Scene("key_27_guarded", 27, false,
                (new Vector2(1.2f, 1.4f), 0.45f), (new Vector2(2.6f, 0.9f), 0.4f), (new Vector2(4.1f, 0.7f), 0.45f));
            yield return Scene("red_24_slalom", 24, false,
                (new Vector2(-5.6f, 0.6f), 0.45f), (new Vector2(-2.9f, 0f), 0.4f), (new Vector2(0.05f, 0f), 0.45f));
            yield return Scene("red_25_pillars", 25, false,
                (new Vector2(-3.9f, -1.2f), 0.45f), (new Vector2(-2.2f, 0.9f), 0.4f), (new Vector2(0f, 0.9f), 0.45f));
            yield return Scene("predictor_64_zigzag", 64, false,
                (new Vector2(-2.6f, 1.6f), 0.45f), (new Vector2(-0.8f, 1.1f), 0.4f), (new Vector2(1f, 0.8f), 0.45f));
            yield return Scene("predictor_65_pillars", 65, false,
                (new Vector2(-4.4f, 2f), 0.45f), (new Vector2(-2.8f, 2f), 0.4f), (new Vector2(-1.3f, 1.5f), 0.45f));
        }

        // Level 40's guard on its round, seen coming round the corner.
        [UnityTest]
        public IEnumerator Guard()
        {
            yield return StartLevel(40, false);
            var runner = Object.FindFirstObjectByType<GameBootstrap>().Level;
            for (int i = 0; i < 600 && runner.HunterPosition(0).Y < 1.3f; i++) yield return null;
            Assert.Greater(runner.HunterPosition(0).Y, 1.2f, "the guard never came");
            yield return Waves((new Vector2(2.7f, 3.2f), 0.45f), (new Vector2(3.7f, 3.4f), 0.4f), (new Vector2(4.7f, 3.4f), 0.4f));
            yield return Shoot("guard_40_night_watch");
        }

        // Walking onto the exit: the level complete panel over the blurred room.
        [UnityTest]
        public IEnumerator LevelComplete()
        {
            yield return StartLevel(12, false);
            yield return Waves((new Vector2(3.6f, 0.6f), 0.5f));
            var boot = Object.FindFirstObjectByType<GameBootstrap>();
            DebugSeams.ForcePlayerAt(boot.player, boot.Level.Level.Exit.Center.ToUnity());
            yield return Settle();
            yield return Settle();
            Assert.IsTrue(boot.Level.Completed);
            yield return Shoot("level_complete");
        }

        IEnumerator Scene(string shot, int level, bool title, params (Vector2 at, float after)[] voices)
        {
            yield return StartLevel(level, title);
            yield return Waves(voices);
            var runner = Object.FindFirstObjectByType<GameBootstrap>().Level;
            Assert.IsFalse(runner.Dead, $"{shot}: the player died ({runner.Loss})");
            yield return Shoot(shot);
        }

        // Played by its number, so the HUD and the title show it as to a player.
        IEnumerator StartLevel(int number, bool title)
        {
            GiveStars(number - 1);
            LevelSession.CurrentIndex = number - 1;
            TestScenes.LoadGame();
            yield return Settle();
            ShowTitle(title);
            DebugSeams.AdvanceClock(0f); // manual echo clock: the same frame every run
            yield return null;
        }

        // The title fades on real time, which a slow machine spends unevenly:
        // held fully lit, or already gone.
        static void ShowTitle(bool show)
        {
            var runner = Object.FindFirstObjectByType<GameBootstrap>().Level;
            var field = typeof(LevelRunner).GetField("_startedAt", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, "LevelRunner._startedAt was renamed");
            field.SetValue(runner, Time.unscaledTime + (show ? 1000f : -1000f));
        }

        static IEnumerator Waves(params (Vector2 at, float after)[] voices)
        {
            var boot = Object.FindFirstObjectByType<GameBootstrap>();
            foreach (var (at, after) in voices)
            {
                DebugSeams.ForcePlayerAt(boot.player, at);
                yield return null;
                DebugSeams.ForceVoice(boot.waveSystem, at);
                // As a real press does: counts the wave and lights the exit, keys and plates.
                boot.Level.OnWave(at);
                for (float t = 0f; t < after; t += Step)
                {
                    DebugSeams.AdvanceClock(Step);
                    yield return null;
                }
            }
        }

        // The first `levels` levels passed, mostly with three stars, and every ten opened.
        static void GiveStars(int levels)
        {
            SavedProgress.Pass(0);
            for (int i = 0; i < levels; i++) LevelSession.RecordStars(LevelSession.Order[i], i % 4 == 2 ? 2 : 3);
            for (int block = 2; block <= levels / LevelBlocks.Size; block++) LevelUnlocks.Open(block);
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
