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
    // Pictures of levels to check by eye, not a correctness test: the
    // round, many-sided and boss rooms (Gor, 20 Dec) with a few waves sent,
    // the camera pulled back to show the whole room. Runs on CI through
    // the "store screenshots" workflow with category LevelShots (Xvfb +
    // software GL, like ScreenshotCapture), published as levelshots-*.
    [Category("LevelShots")]
    public class LevelShots
    {
        const int Width = 1920, Height = 1080;
        const float Step = 1f / 30f;

        static string OutDir => ArtifactPaths.Dir("store-art", "level-shots");

        RenderTexture _rt;

        [SetUp]
        public void SetUp()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null),
                "pictures need a graphics device (not -nographics)");
            _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        }

        [TearDown]
        public void TearDown()
        {
            ClockDriver.EchoClock.Manual = false;
            LevelSession.ForcedLevelId = null;
            SafeAreaFitter.Simulated = null;
            Time.timeScale = 1f;
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
        }

        [UnityTest]
        public IEnumerator ShapedAndBossLevels()
        {
            // Close up: a round pillar at the game's own zoom.
            yield return Shot("a_round_pillars_closeup", "25-red-pillars", zoomOut: false,
                new Vector2(-4.2f, 0.3f), new Vector2(-2.1f, 0.4f));
            yield return Shot("b_the_web_boss", "10-four-rooms", zoomOut: true,
                new Vector2(0f, -6.1f), new Vector2(4.4f, 0.6f), new Vector2(0f, 2.8f));
            yield return Shot("c_hexagon", "06-soft-walls", zoomOut: true,
                new Vector2(-3.2f, -4.2f), new Vector2(2.2f, -1.4f), new Vector2(3.4f, 1f));
            yield return Shot("d_three_vaults", "18-plate-then-key", zoomOut: true,
                new Vector2(-6.4f, -4f), new Vector2(-0.6f, 0.3f), new Vector2(6.3f, 0.4f));
            yield return Shot("e_the_wheel_boss", "20-locked-hotel", zoomOut: true,
                new Vector2(0f, -5.2f), new Vector2(-4.6f, -1.6f), new Vector2(-1.9f, -1.4f));
            yield return Shot("f_red_pillars", "25-red-pillars", zoomOut: true,
                new Vector2(-5.1f, 0.6f), new Vector2(-2.1f, 0.2f), new Vector2(0f, 0f), new Vector2(2.3f, 1f));
            yield return Shot("g_the_crossing_boss", "30-red-hotel", zoomOut: true,
                new Vector2(-1.6f, -6.4f), new Vector2(-2.2f, -0.3f), new Vector2(2.4f, 0.4f), new Vector2(1.4f, 4.3f));
            yield return Shot("h_one_or_the_other", "36-dark-hall", zoomOut: true,
                new Vector2(-4.6f, 2.4f), new Vector2(-2.4f, -1.6f), new Vector2(2.6f, 1.4f));
            yield return Shot("i_night_watch_boss", "40-last-echo", zoomOut: true,
                new Vector2(-4f, -2.6f), new Vector2(-1.8f, 2.4f), new Vector2(2.8f, 3.4f), new Vector2(2.8f, -3f));
        }

        // Doors in the colour of their key or plate (Gor, 24 Dec), and the
        // keys on screen. Its own category too, to run it alone.
        [Category("DoorColours")]
        [UnityTest]
        public IEnumerator DoorColours()
        {
            yield return Shot("o_level_17_doors", "17-the-key", zoomOut: true,
                new Vector2(4.4f, 0f), new Vector2(0f, 0f), new Vector2(-2.5f, 0f), new Vector2(3.5f, 2.7f),
                new Vector2(-2.2f, -2f), new Vector2(-4.9f, 1.9f));
            yield return OnCamera();
            Save(Camera.main, "o_level_17_keys_on_screen");
            yield return Shot("p_level_20_doors", "20-locked-hotel", zoomOut: true,
                new Vector2(1.2f, -4.2f), new Vector2(3.6f, 3.4f), new Vector2(-3.6f, 3.4f), new Vector2(-1.2f, 4f), new Vector2(-3.6f, -2f));
        }

        // The level select with a red tile in each state: 10 passed, 20 next,
        // 30 and 40 locked.
        [UnityTest]
        public IEnumerator LevelSelectScreen()
        {
            var saved = new Dictionary<string, int>();
            int savedIndex = LevelSession.CurrentIndex;
            try
            {
                for (int i = 0; i < LevelSession.Order.Count; i++)
                {
                    string id = LevelSession.Order[i];
                    saved[id] = LevelSession.BestStars(id);
                    if (i < 19) PlayerPrefs.SetInt("levelStars." + id, 3);
                    else PlayerPrefs.DeleteKey("levelStars." + id);
                }
                LevelSession.CurrentIndex = 0;
                TestScenes.LoadMenu();
                yield return null;
                yield return null;
                var cam = Camera.main;
                Assert.IsNotNull(cam, "no main camera for the menu");
                cam.targetTexture = _rt;
                yield return null;
                yield return null;
                Object.FindFirstObjectByType<StartScreen>().levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                yield return null;
                Save(cam, "j_level_select");
            }
            finally
            {
                foreach (var kv in saved)
                {
                    if (kv.Value > 0) PlayerPrefs.SetInt("levelStars." + kv.Key, kv.Value);
                    else PlayerPrefs.DeleteKey("levelStars." + kv.Key);
                }
                LevelSession.CurrentIndex = savedIndex;
            }
        }

        // The ad after level 20 (Gor, 23 Dec): the menu, the level select with
        // 21-30 blurred and then open, and NEXT LEVEL on the complete panel.
        [UnityTest]
        public IEnumerator AdScreens()
        {
            var saved = new SavedProgress();
            try
            {
                LevelUnlocks.AskAgainOnce();
                PackOwnership.ClearForTests();
                SavedProgress.Pass(20);
                TestScenes.LoadMenu();
                yield return OnCamera();
                Save(Camera.main, "k_start_ad");
                var screen = Object.FindFirstObjectByType<StartScreen>();
                screen.levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return OnCamera();
                Save(Camera.main, "l_levels_before_ad");
                Object.FindFirstObjectByType<LevelSelect>().Close();
                LevelUnlocks.Open(2);
                yield return null;
                screen.levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return OnCamera();
                Save(Camera.main, "m_levels_after_ad");

                PackOwnership.ClearForTests();
                LevelSession.CurrentIndex = 19;
                TestScenes.LoadGame();
                yield return OnCamera();
                var runner = Object.FindFirstObjectByType<LevelRunner>();
                DebugSeams.ForcePlayerAt(Object.FindFirstObjectByType<PlayerController>(), runner.Level.Exit.Center.ToUnity());
                yield return OnCamera();
                yield return null;
                Save(Camera.main, "n_next_level_ad");
            }
            finally
            {
                saved.Restore();
            }
        }

        // Every screen on an iPhone 17 Pro (Gor, 23 Dec), whose safe area
        // leaves out the camera cutout and the home bar.
        // Some thirty pictures: a slow CI machine needs more than the usual three minutes.
        [UnityTest]
        public IEnumerator PackOnSale()
        {
            var saved = new SavedProgress();
            string dir = Path.Combine(Application.temporaryCachePath, "pack-shot");
            try
            {
                Directory.CreateDirectory(dir);
                CloudLevels.Dir = dir;
                var pack = new CloudPack { Id = "pack-41-80", Product = "pack_41_80", Size = 40, Release = System.DateTime.UtcNow.Date };
                for (int i = 41; i <= 80; i++) pack.Levels.Add($"{i}-test");
                File.WriteAllText(Path.Combine(dir, "remote-packs.json"), CloudIndex.Write(new[] { pack }));
                LevelSession.Refresh();
                _rt.Release();
                _rt = new RenderTexture(2622, 1206, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                SafeAreaFitter.Simulated = BackArrowTests.IPhone;
                Monetization.Override(null, new BlockAdTests.FakeStore());
                PackOwnership.ClearForTests();
                SavedProgress.Pass(40);
                TestScenes.LoadMenu();
                yield return OnCamera();
                var start = Object.FindFirstObjectByType<StartScreen>();
                start.levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return OnCamera();
                PackOfferPanel.Show(Object.FindFirstObjectByType<LevelSelect>().GetComponent<RectTransform>(), start.startButton, null, check: false);
                yield return OnCamera();
                Save(Camera.main, "buy_41_80");
            }
            finally
            {
                CloudLevels.Dir = null;
                Monetization.Override(null, null);
                LevelSession.Refresh();
                saved.Restore();
            }
        }

        [Timeout(600000)]
        [UnityTest]
        public IEnumerator IPhoneScreens()
        {
            var saved = new SavedProgress();
            string dir = Path.Combine(Application.temporaryCachePath, "iphone-shots");
            try
            {
                Directory.CreateDirectory(dir);
                CloudLevels.Dir = dir;
                var pack = new CloudPack { Id = "pack-41-80", Product = "pack_41_80", Size = 40, Release = System.DateTime.UtcNow.Date };
                for (int i = 41; i <= 80; i++) pack.Levels.Add($"{i}-test");
                File.WriteAllText(Path.Combine(dir, "remote-packs.json"), CloudIndex.Write(new[] { pack }));
                LevelSession.Refresh();
                _rt.Release();
                _rt = new RenderTexture(2622, 1206, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                SafeAreaFitter.Simulated = BackArrowTests.IPhone;
                // A store, so the shop page shows RESTORE PURCHASES.
                Monetization.Override(null, new BlockAdTests.FakeStore());
                PackOwnership.ClearForTests();
                SavedProgress.Pass(20);

                TestScenes.LoadMenu();
                yield return OnCamera();
                Save(Camera.main, "iphone_1_start");
                var start = Object.FindFirstObjectByType<StartScreen>();
                start.levelButton.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return OnCamera();
                Save(Camera.main, "iphone_2_levels");
                PackOfferPanel.Show(Object.FindFirstObjectByType<LevelSelect>().GetComponent<RectTransform>(), start.startButton, null, check: false);
                yield return OnCamera();
                Save(Camera.main, "iphone_8_buy_levels");

                // MORE LEVELS on other days: {game installed, pack release days}, from today, and the levels passed.
                foreach (var (name, installed, days, passed) in new[]
                {
                    ("release_1_waiting", 0, new[] { 14, 28 }, 40),
                    ("release_2_first_week", -14, new[] { 0, 14 }, 40),
                    ("release_3_after_the_week", -21, new[] { -7, 7 }, 40),
                    ("release_4_late_player", -2, new[] { -16, -2, 12 }, 40),
                    ("pass_1_first_week", -2, new[] { -3, 11 }, 23),
                    ("pass_2_after_the_week", -21, new[] { -14, 7 }, 23),
                    ("late_1_first_day", 0, new[] { -29, -15, -1, 13 }, 0),
                    ("late_2_week_over_passed", -8, new[] { -36, -22, -8, 6 }, 40),
                    ("late_3_week_over_not_passed", -8, new[] { -36, -22, -8, 6 }, 25),
                })
                {
                    Object.DestroyImmediate(Object.FindFirstObjectByType<PackOfferPanel>().gameObject);
                    InstallDates.Set(InstallDates.Game, System.DateTime.UtcNow.AddDays(installed));
                    ReleaseDatesTests.SaveList(dir, days);
                    SavedProgress.Pass(passed);
                    PackOfferPanel.Show(Object.FindFirstObjectByType<LevelSelect>().GetComponent<RectTransform>(), start.startButton, null, check: false);
                    yield return OnCamera();
                    Save(Camera.main, name);
                }
                Object.DestroyImmediate(Object.FindFirstObjectByType<PackOfferPanel>().gameObject);
                // The menu behind these is on level 21; the reminder is the one a new player sees.
                SavedProgress.Pass(3);
                OfflineReminder.ForgetForTests();
                ConnectionPrompt.DebugOffline = true;
                TestScenes.LoadMenu();
                yield return new WaitForSecondsRealtime(1f);
                yield return OnCamera();
                Save(Camera.main, "offline_1_reminder");
                // The waves move: the same popup a moment later.
                yield return new WaitForSecondsRealtime(0.7f);
                yield return OnCamera();
                Save(Camera.main, "offline_1_reminder_later");
                Object.DestroyImmediate(Object.FindFirstObjectByType<InfoPopup>().gameObject);
                SavedProgress.Pass(10);
                PlayerPrefs.DeleteKey(OfflinePlay.StartedKey);
                Object.FindFirstObjectByType<StartScreen>().startButton.onClick.Invoke();
                yield return OnCamera();
                Save(Camera.main, "offline_2_next_ten");
                ConnectionPrompt.DebugOffline = false;
                SavedProgress.Pass(20);

                PackOwnership.GrantBlock(2);
                LevelSession.CurrentIndex = 23;
                TestScenes.LoadGame();
                yield return OnCamera();
                var boot = Object.FindFirstObjectByType<GameBootstrap>();
                DebugSeams.AdvanceClock(0f);
                var at = new Vector2(-2.85f, 0.1f);
                DebugSeams.ForcePlayerAt(boot.player, at);
                yield return null;
                DebugSeams.ForceVoice(boot.waveSystem, at);
                boot.Level.OnWave(at);
                for (float t = 0f; t < 0.5f; t += Step)
                {
                    DebugSeams.AdvanceClock(Step);
                    yield return null;
                }
                Save(Camera.main, "iphone_3_playing");
                boot.pauseOverlay.Pause();
                yield return OnCamera();
                Save(Camera.main, "iphone_4_paused");
                boot.pauseOverlay.settingsButton.Open();
                yield return OnCamera();
                Save(Camera.main, "iphone_7_settings");
                boot.pauseOverlay.Resume();
                // Into the second red block of level 24.
                DebugSeams.ForcePlayerAt(boot.player, new Vector2(-1.85f, -1f));
                yield return new WaitForSecondsRealtime(1f);
                Save(Camera.main, "iphone_6_what_killed_you");
                yield return new WaitForSecondsRealtime(2f);
                Save(Camera.main, "iphone_6_game_over");

                PackOwnership.ClearForTests();
                LevelSession.CurrentIndex = 19;
                TestScenes.LoadGame();
                yield return OnCamera();
                boot = Object.FindFirstObjectByType<GameBootstrap>();
                DebugSeams.ForcePlayerAt(boot.player, boot.Level.Level.Exit.Center.ToUnity());
                yield return OnCamera();
                Save(Camera.main, "iphone_5_level_complete");

                // Level 10 short of stars.
                SavedProgress.Pass(8, 1);
                LevelSession.CurrentIndex = 8;
                TestScenes.LoadGame();
                yield return OnCamera();
                boot = Object.FindFirstObjectByType<GameBootstrap>();
                DebugSeams.ForcePlayerAt(boot.player, boot.Level.Level.Exit.Center.ToUnity());
                yield return OnCamera();
                Save(Camera.main, "stars_1_next_level");
                GameObject.Find("LevelCompletePanel").GetComponentsInChildren<UnityEngine.UI.Button>(true)[0].onClick.Invoke();
                yield return OnCamera();
                Save(Camera.main, "stars_2_popup");
                GameBootstrap.ShowLevels();
                yield return OnCamera();
                yield return OnCamera();
                Save(Camera.main, "stars_3_level_select");

                // Half way through a download.
                CloudLevels.ClearForTests();
                PackOwnership.GrantProduct("pack_41_80");
                TestScenes.LoadMenu();
                yield return OnCamera();
                start = Object.FindFirstObjectByType<StartScreen>();
                PackOfferPanel.Show(start.transform.parent as RectTransform, start.startButton, null);
                for (float until = Time.realtimeSinceStartup + 20f; CloudLevels.DownloadedLevels < 22 && Time.realtimeSinceStartup < until;) yield return null;
                yield return null;
                Save(Camera.main, "download_progress");
                while (CloudLevels.Busy) yield return null;
            }
            finally
            {
                ConnectionPrompt.DebugOffline = false;
                CloudLevels.Dir = null;
                Monetization.Override(null, null);
                LevelSession.Refresh();
                saved.Restore();
            }
        }

        IEnumerator OnCamera()
        {
            yield return null;
            yield return null;
            Camera.main.targetTexture = _rt;
            yield return null;
            yield return null;
        }

        IEnumerator Shot(string name, string level, bool zoomOut, params Vector2[] voices)
        {
            LevelSession.ForcedLevelId = level;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            var cam = Camera.main;
            Assert.IsNotNull(cam, $"no main camera for {name}");
            cam.targetTexture = _rt;
            var boot = Object.FindFirstObjectByType<GameBootstrap>();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var waves = Object.FindFirstObjectByType<WaveSystem>();
            Assume.That(boot != null && player != null && waves != null);
            if (zoomOut)
            {
                // Hold the camera on the whole room.
                var rig = Object.FindFirstObjectByType<CameraRig>();
                if (rig != null) rig.target = null;
                var room = boot.Level.Level.Room;
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var p in room)
                {
                    minX = Mathf.Min(minX, p.X); minY = Mathf.Min(minY, p.Y);
                    maxX = Mathf.Max(maxX, p.X); maxY = Mathf.Max(maxY, p.Y);
                }
                cam.transform.position = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, -10f);
                cam.orthographicSize = Mathf.Max((maxY - minY) * 0.5f, (maxX - minX) * 0.5f * Height / Width) + 0.8f;
            }
            yield return null;
            yield return null;
            DebugSeams.AdvanceClock(0f);
            yield return null;

            foreach (var at in voices)
            {
                DebugSeams.ForcePlayerAt(player, at);
                yield return null;
                DebugSeams.ForceVoice(waves, at);
                boot.Level.OnWave(at);
                for (float t = 0f; t < 0.5f; t += Step)
                {
                    DebugSeams.AdvanceClock(Step);
                    yield return null;
                }
            }

            cam.targetTexture = _rt;
            yield return null;
            Save(cam, name);
        }

        void Save(Camera cam, string name)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = _rt;
            var tex = new Texture2D(_rt.width, _rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, _rt.width, _rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string path = Path.Combine(OutDir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            TestContext.WriteLine($"LevelShots wrote {path}");
        }
    }
}
