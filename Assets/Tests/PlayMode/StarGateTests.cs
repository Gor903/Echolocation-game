using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // Every tenth level needs 18 stars from the nine before it (Gor, 23 Dec).
    public class StarGateTests
    {
        private SavedProgress _saved;

        [SetUp]
        public void SetUp() => _saved = new SavedProgress();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _saved.Restore();
            StartScreen.OpenLevels = false;
            GameBootstrap.OpenMenu = true;
            Time.timeScale = 1f;
            yield return null;
        }

        private static InfoPopup Popup => Object.FindFirstObjectByType<InfoPopup>();

        private static string TextOf(InfoPopup popup, string name) => popup.transform.Find(name).GetComponent<Text>().text;

        [UnityTest]
        public IEnumerator AfterLevelNine_ShortOfStars_NextLevelAsksForThem()
        {
            SavedProgress.Pass(8, 1);
            LevelSession.CurrentIndex = 8;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            var runner = Object.FindFirstObjectByType<LevelRunner>();
            DebugSeams.ForcePlayerAt(Object.FindFirstObjectByType<PlayerController>(), runner.Level.Exit.Center.ToUnity());
            yield return null;
            yield return null;
            Assert.IsTrue(runner.Completed);

            // Eight levels with one star, and three for this one.
            GameObject.Find("LevelCompletePanel").GetComponentsInChildren<Button>(true)[0].onClick.Invoke();
            yield return null;
            Assert.AreEqual(8, LevelSession.CurrentIndex, "level 10 doesn't play");
            Assert.AreEqual("11 / 18", TextOf(Popup, "Headline"));
            StringAssert.Contains("7 MORE STARS IN LEVELS 1-9", TextOf(Popup, "Info"));

            Popup.mainButton.onClick.Invoke();
            yield return null;
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelSelect>(), "CHOOSE LEVEL opens the level select");
        }

        [UnityTest]
        public IEnumerator TheMenu_AsksForStars_AndPlaysOnceTheyAreThere()
        {
            SavedProgress.Pass(9, 1);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            var start = Object.FindFirstObjectByType<StartScreen>();
            start.startButton.onClick.Invoke();
            Assert.AreEqual("9 / 18", TextOf(Popup, "Headline"));
            Popup.mainButton.onClick.Invoke();
            yield return null;
            Object.FindFirstObjectByType<LevelSelect>().tiles[9].onClick.Invoke();
            Assert.AreEqual("9 / 18", TextOf(Popup, "Headline"), "the tile says the same");
            Assert.IsNull(Object.FindFirstObjectByType<LevelRunner>());

            SavedProgress.Pass(9);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<StartScreen>().startButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelRunner>());
            Assert.AreEqual(9, LevelSession.CurrentIndex);
        }
    }
}
