using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EchoLocation.EditorTools;
using EchoLocation.Game;
using Object = UnityEngine.Object;

namespace EchoLocation.Tests
{
    // Plays every step of EchoLocation > Player stories and checks that the
    // game shows what the window promises. It changes the saved game, so it
    // runs only on GitHub.
    public class PlayerStoriesTests
    {
        private SavedProgress _saved;

        private static string[] Names() => Array.ConvertAll(StoryList.All, s => s.Name);

        [SetUp]
        public void SetUp()
        {
            Assume.That(TestRun.Is);
            _saved = new SavedProgress();
            // The damaged files and the lost connection are reported as warnings.
            LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            if (_saved == null) return;
            PlayerStories.Leave();
            TestMenu.SetOffline(false);
            CloudLevels.DebugDayOffset = 0;
            Monetization.Override(null, null);
            _saved.Restore();
            GameBootstrap.OpenMenu = true;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator EveryStep_ShowsWhatTheWindowSays([ValueSource(nameof(Names))] string name)
        {
            int story = Array.FindIndex(StoryList.All, s => s.Name == name);
            var steps = StoryList.All[story].Steps;
            for (int i = 0; i < steps.Length; i++)
            {
                var s = steps[i];
                string where = $"story {story + 1} step {i + 1}: ";
                PlayerStories.Store.Paid = 0;
                PlayerStories.Begin(story, i, s.KeepScreen);
                if (!s.KeepScreen)
                {
                    TestScenes.LoadMenu();
                    yield return null;
                    yield return null;
                }
                if (s.StartPlays.HasValue) yield return PressStart(s, where);
                else yield return MoreLevels(s, where);
            }
        }

        private static IEnumerator PressStart(StoryStep s, string where)
        {
            var screen = Object.FindFirstObjectByType<StartScreen>();
            Assert.AreEqual(s.StartHasAd, screen.startAd != null, where + "ad on START");
            screen.startButton.onClick.Invoke();
            yield return WaitFor(() => s.StartPlays.Value ? Object.FindFirstObjectByType<LevelRunner>() != null : AllText().Contains(s.StartSays));
            Assert.AreEqual(s.StartPlays.Value, Object.FindFirstObjectByType<LevelRunner>() != null, where + "a level plays. " + AllText());
            if (s.StartPlays.Value) Assert.AreEqual(s.Passed, LevelSession.CurrentIndex, where + "the next level");
            else StringAssert.Contains(s.StartSays, AllText(), where);
        }

        private static IEnumerator MoreLevels(StoryStep s, string where)
        {
            int before = LevelSession.Count;
            if (!s.KeepScreen)
            {
                var start = Object.FindFirstObjectByType<StartScreen>();
                PackOfferPanel.Show(start.transform.parent as RectTransform, start.startButton, null);
                yield return WaitFor(Settled);
            }
            if (s.LoadsAtOnce > 0)
            {
                Assert.AreEqual(s.LoadsAtOnce, LevelSession.Count, where + "levels after opening");
                Assert.IsNull(Panel, where + "closes by itself");
                yield break;
            }
            foreach (var line in s.See) StringAssert.Contains(line.Replace("[ad] ", ""), Shown, where);
            Assert.AreEqual(s.Button != null, Panel.actionButton.gameObject.activeSelf, where + "button. " + Shown);
            if (s.FixedPack) Assert.AreEqual("Fixed level", LevelSession.NameOf(LevelSession.Order[40]), where);
            if (s.Button == null) yield break;

            StringAssert.Contains("|" + s.Button + "|", Shown + "|", where);
            if (s.ButtonLoads == 0 && s.ButtonSays == null) yield break;
            Panel.actionButton.onClick.Invoke();
            yield return WaitFor(Settled);
            Assert.AreEqual(s.ButtonLoads > 0 ? s.ButtonLoads : before, LevelSession.Count, where + "levels after the button. " + (Panel != null ? Shown : ""));
            if (s.ButtonSays != null) StringAssert.Contains(s.ButtonSays, Shown, where);
            Assert.AreEqual(s.Button.StartsWith("BUY") && s.ButtonLoads > 0 ? 1 : 0, PlayerStories.Store.Paid, where + "payments");
        }

        private static PackOfferPanel Panel => Object.FindFirstObjectByType<PackOfferPanel>();

        private static bool Settled() => !CloudLevels.Busy && (Panel == null || !Shown.Contains("LOADING"));

        private static string Shown => TextOf(Panel.GetComponentsInChildren<Text>());

        private static string AllText() => TextOf(Object.FindObjectsByType<Text>(FindObjectsSortMode.None));

        private static string TextOf(Text[] texts)
        {
            var lines = new List<string>();
            foreach (var t in texts)
                if (t.text.Length > 0) lines.Add(System.Text.RegularExpressions.Regex.Replace(t.text, " +", " "));
            return string.Join("|", lines);
        }

        private static IEnumerator WaitFor(Func<bool> done)
        {
            yield return null;
            yield return null;
            float until = Time.realtimeSinceStartup + 25f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            yield return null;
        }
    }
}
