using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // Every screen but the start menu has a way back on screen, and Android's
    // back gesture does the same (Gor, 23 Dec, from approved pictures).
    public class BackArrowTests
    {
        // The part of an iPhone 17 Pro's screen beside the camera cutout and
        // above the home bar (62 and 20 pt of 874 x 402).
        public static readonly Rect IPhone = new Rect(62f / 874f, 20f / 402f, 750f / 874f, 362f / 402f);

        private SavedProgress _saved;

        [SetUp]
        public void SetUp()
        {
            _saved = new SavedProgress();
            SavedProgress.Pass(0);
            LevelSession.CurrentIndex = 0;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SafeAreaFitter.Simulated = null;
            _saved.Restore();
            GameBootstrap.OpenMenu = true;
            Time.timeScale = 1f;
            yield return null;
        }

        private static IEnumerator Menu()
        {
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
        }

        private static IEnumerator Level()
        {
            TestScenes.LoadGame();
            yield return null;
            yield return null;
        }

        private static Button ArrowIn(Component screen) => screen.transform.Find("BackArrow").GetComponent<Button>();

        [UnityTest]
        public IEnumerator Menu_BackClosesTheScreenOnTop_AndTheStartMenuHasNone()
        {
            yield return Menu();
            Assert.IsNull(GameObject.Find("BackArrow"), "nowhere to go back to");
            BackKey.Press();

            var start = Object.FindFirstObjectByType<StartScreen>();
            start.levelButton.GetComponent<Button>().onClick.Invoke();
            yield return null;
            var select = Object.FindFirstObjectByType<LevelSelect>();
            ConnectionPrompt.Show(select.GetComponent<RectTransform>(), start.startButton, null);

            BackKey.Press();
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<ConnectionPrompt>(), "the box goes first");
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelSelect>());

            BackKey.Press();
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<LevelSelect>());
        }

        [UnityTest]
        public IEnumerator Playing_ArrowPauses_AndThePauseArrowResumes()
        {
            yield return Level();
            var pause = Object.FindFirstObjectByType<GameBootstrap>().pauseOverlay;
            ArrowIn(pause.panel.transform.parent).onClick.Invoke();
            Assert.IsTrue(pause.IsPaused);

            pause.settingsButton.Open();
            yield return null;
            BackKey.Press();
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<SettingsScreen>(), "back closes the settings");
            Assert.IsTrue(pause.IsPaused, "and stays paused");

            pause.backButton.onClick.Invoke();
            Assert.IsFalse(pause.IsPaused);
            BackKey.Press();
            Assert.IsTrue(pause.IsPaused, "Android's back pauses too");
            BackKey.Press();
            Assert.IsFalse(pause.IsPaused);
        }

        [UnityTest]
        public IEnumerator LevelComplete_ArrowGoesToTheMenu()
        {
            yield return Level();
            var runner = Object.FindFirstObjectByType<LevelRunner>();
            DebugSeams.ForcePlayerAt(Object.FindFirstObjectByType<PlayerController>(), runner.Level.Exit.Center.ToUnity());
            yield return null;
            yield return null;
            Assert.IsTrue(runner.Completed);
            ArrowIn(GameObject.Find("LevelCompletePanel").transform).onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<StartScreen>());
        }

        [UnityTest]
        public IEnumerator Pause_DarkensTheStripsBesideTheCutoutToo()
        {
            SafeAreaFitter.Simulated = IPhone;
            yield return Level();
            var pause = Object.FindFirstObjectByType<GameBootstrap>().pauseOverlay;
            pause.Pause();
            yield return null;
            var screen = new Vector3[4];
            var tint = new Vector3[4];
            pause.panel.GetComponentInParent<Canvas>().rootCanvas.GetComponent<RectTransform>().GetWorldCorners(screen);
            pause.panel.transform.Find("Tint").GetComponent<RectTransform>().GetWorldCorners(tint);
            for (int i = 0; i < 4; i += 2)
                Assert.Less(Vector2.Distance(screen[i], tint[i]), 0.01f, $"corner {i}: {tint[i]} for {screen[i]}");
        }

        // Batch mode's screen is not an iPhone's shape, so only the width is checked.
        [UnityTest]
        public IEnumerator LevelSelect_FitsBesideAnIPhonesCutout()
        {
            SafeAreaFitter.Simulated = IPhone;
            yield return Menu();
            Object.FindFirstObjectByType<StartScreen>().levelButton.GetComponent<Button>().onClick.Invoke();
            yield return null;
            var select = Object.FindFirstObjectByType<LevelSelect>();
            var area = select.GetComponent<RectTransform>();
            Assert.Less(area.rect.width, 1700f, "the simulated safe area is on");
            foreach (var button in select.GetComponentsInChildren<Button>(true))
            {
                var corners = new Vector3[4];
                button.GetComponent<RectTransform>().GetWorldCorners(corners);
                float left = area.InverseTransformPoint(corners[0]).x, right = area.InverseTransformPoint(corners[2]).x;
                Assert.GreaterOrEqual(left, area.rect.xMin - 0.5f, button.name);
                Assert.LessOrEqual(right, area.rect.xMax + 0.5f, button.name);
            }
        }
    }
}
