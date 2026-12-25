using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EchoLocation.Core;
using EchoLocation.Game;
using Object = UnityEngine.Object;

namespace EchoLocation.Tests
{
    // After level 20 each ten levels open with one ad (Gor, 22 Dec), played
    // by the button itself (Gor, 23 Dec).
    public class BlockAdTests
    {
        private sealed class FakeAds : IAdService
        {
            public AdOutcome Outcome;
            public int Shown;
            public void Init() { }
            public void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done)
            {
                Shown++;
                done(Outcome);
            }
            public void ShowPrivacyOptions() { }
        }

        // A store that remembers one bought product.
        internal sealed class FakeStore : IPurchaseService
        {
            public string Bought;
            public string Asked;
            public void Init() { }
            public void SetProducts(System.Collections.Generic.IEnumerable<string> productIds) { }
            public string PriceOf(string productId) => null;
            public void Buy(string productId, Action<PurchaseOutcome> done)
            {
                Asked = productId;
                done(PurchaseOutcome.Unavailable);
            }
            public bool CanRestore => true;
            public void Restore(Action<bool> done)
            {
                if (Bought != null) PackOwnership.GrantProduct(Bought);
                done(true);
            }
            public event Action Changed { add { } remove { } }
        }

        private SavedProgress _saved;
        private bool _savedTestMode;
        private string _dir;
        private FakeAds _ads;

        [SetUp]
        public void SetUp()
        {
            _savedTestMode = CloudLevels.TestMode;
            _dir = Path.Combine(Application.temporaryCachePath, "block-ad-tests");
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            CloudLevels.Dir = _dir;
            LevelSession.Refresh();
            _saved = new SavedProgress();

            CloudLevels.TestMode = false;
            PackOwnership.ClearForTests();
            LevelUnlocks.AskAgainOnce();
            _ads = new FakeAds();
            Monetization.Override(_ads, new NullPurchaseService());
        }

        [TearDown]
        public void TearDown()
        {
            ConnectionPrompt.DebugOffline = false;
            CloudLevels.BaseUrlOverride = null;
            CloudLevels.TestMode = _savedTestMode;
            CloudLevels.Dir = null;
            LevelSession.Refresh();
            _saved.Restore();
            Monetization.Override(null, null);
            GameBootstrap.OpenMenu = true;
            Time.timeScale = 1f;
        }

        // The menu with levels 1-20 passed.
        private static IEnumerator MenuAfterTwenty()
        {
            SavedProgress.Pass(20);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
        }

        private static IEnumerator TapStart()
        {
            Object.FindFirstObjectByType<StartScreen>().startButton.onClick.Invoke();
            yield return null;
            yield return null;
        }

        private static string Line(BlockAd ad) => ad.GetComponent<Text>().text;

        [UnityTest]
        public IEnumerator Start_AfterLevelTwenty_SaysItPlaysAnAd_ThenPlaysTwentyOne()
        {
            yield return MenuAfterTwenty();
            var ad = Object.FindFirstObjectByType<BlockAd>();
            Assert.IsNotNull(ad, "START is marked");
            Assert.AreEqual("WATCH TO OPEN 21-30", Line(ad));

            _ads.Outcome = AdOutcome.Earned;
            yield return TapStart();
            Assert.AreEqual(1, _ads.Shown, "one tap plays the ad, no box in between");
            Assert.IsTrue(LevelUnlocks.IsOpen(2));
            Assert.IsFalse(LevelUnlocks.IsOpen(3), "31-40 need their own ad");
            StringAssert.Contains("21", PlayerPrefs.GetString("blocksUnlockedByAd"), "saved for the next start of the game");
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelRunner>(), "level 21 plays");
            Assert.AreEqual(20, LevelSession.CurrentIndex);
        }

        [UnityTest]
        public IEnumerator Start_BeforeLevelTwentyIsPassed_HasNoAd()
        {
            SavedProgress.Pass(19);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<BlockAd>());
            yield return TapStart();
            Assert.AreEqual(0, _ads.Shown);
            Assert.AreEqual(19, LevelSession.CurrentIndex, "level 20 plays");
        }

        [UnityTest]
        public IEnumerator AdClosedEarly_OpensNothing_AndCanBeTriedAgain()
        {
            yield return MenuAfterTwenty();
            _ads.Outcome = AdOutcome.Dismissed;
            yield return TapStart();
            Assert.IsFalse(LevelUnlocks.IsOpen(2));
            Assert.IsNull(Object.FindFirstObjectByType<LevelRunner>());
            StringAssert.Contains("TO THE END", Line(Object.FindFirstObjectByType<BlockAd>()));

            _ads.Outcome = AdOutcome.Earned;
            yield return TapStart();
            Assert.AreEqual(2, _ads.Shown);
            Assert.IsTrue(LevelUnlocks.IsOpen(2));
        }

        [UnityTest]
        public IEnumerator Offline_AsksToConnect_WithoutAnAd()
        {
            yield return MenuAfterTwenty();
            ConnectionPrompt.DebugOffline = true;
            yield return TapStart();
            Assert.IsNotNull(Object.FindFirstObjectByType<ConnectionPrompt>());
            Assert.AreEqual(0, _ads.Shown);
            Assert.IsFalse(LevelUnlocks.IsOpen(2));
        }

        // Only where the test machine has a network: the game first asks the phone.
        [UnityTest]
        public IEnumerator NoAd_OpensFree_OnlyWhenTheServerAnswers()
        {
            Assume.That(ConnectionPrompt.HasInternet, "needs a network interface");
            LogAssert.ignoreFailingMessages = true;
            yield return MenuAfterTwenty();
            _ads.Outcome = AdOutcome.Unavailable;

            CloudLevels.BaseUrlOverride = "https://127.0.0.1:9/";
            yield return TapStart();
            yield return WaitFor(() => Object.FindFirstObjectByType<ConnectionPrompt>() != null);
            Assert.IsNotNull(Object.FindFirstObjectByType<ConnectionPrompt>(), "no internet behind the Wi-Fi: connect first");
            Assert.IsFalse(LevelUnlocks.IsOpen(2));

            CloudLevels.BaseUrlOverride = null; // the project's own cloud folder
            Object.FindFirstObjectByType<ConnectionPrompt>().retryButton.onClick.Invoke();
            yield return WaitFor(() => LevelUnlocks.IsOpen(2));
            Assert.IsTrue(LevelUnlocks.IsOpen(2), "online but no ad: opens for free");
        }

        private static IEnumerator WaitFor(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 25f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
        }

        private static LevelSelect OpenLevelSelect()
        {
            Object.FindFirstObjectByType<StartScreen>().levelButton.GetComponent<Button>().onClick.Invoke();
            return Object.FindFirstObjectByType<LevelSelect>();
        }

        [UnityTest]
        public IEnumerator LevelSelect_BlursTheNextTen_UntilTheAdIsWatched()
        {
            yield return MenuAfterTwenty();
            var select = OpenLevelSelect();
            yield return null;
            CollectionAssert.AreEqual(new[] { 2 }, select.covers.Keys, "21-30 only: 31-40 are not reached yet");
            Assert.IsNotNull(select.tiles[20].GetComponent<UiBlur>());
            Assert.IsNotNull(select.tiles[29].GetComponent<UiBlur>());
            Assert.IsNull(select.tiles[19].GetComponent<UiBlur>());
            Assert.IsNull(select.tiles[30].GetComponent<UiBlur>());

            _ads.Outcome = AdOutcome.Dismissed;
            select.covers[2].onClick.Invoke();
            yield return null;
            Assert.IsFalse(LevelUnlocks.IsOpen(2));
            Assert.AreEqual(1, select.covers.Count);

            _ads.Outcome = AdOutcome.Earned;
            select.covers[2].onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, _ads.Shown);
            select = Object.FindFirstObjectByType<LevelSelect>();
            Assert.IsNotNull(select, "stays on the level select");
            Assert.AreEqual(0, select.covers.Count, "the blur is gone");
            Assert.IsNull(select.tiles[20].GetComponent<UiBlur>());
            Assert.IsTrue(select.tiles[20].interactable, "21 is ready");
            Assert.IsFalse(select.tiles[21].interactable, "22 waits for 21");
            Assert.IsNull(Object.FindFirstObjectByType<LevelRunner>());
        }

        [UnityTest]
        public IEnumerator LevelSelect_BeforeLevelTwentyIsPassed_HasNoBlur()
        {
            SavedProgress.Pass(12);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            var select = OpenLevelSelect();
            yield return null;
            Assert.AreEqual(0, select.covers.Count);
        }

        private static IEnumerator Finish(int level)
        {
            SavedProgress.Pass(level - 1);
            LevelSession.CurrentIndex = level - 1;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            var runner = Object.FindFirstObjectByType<LevelRunner>();
            DebugSeams.ForcePlayerAt(Object.FindFirstObjectByType<PlayerController>(), runner.Level.Exit.Center.ToUnity());
            yield return null;
            yield return null;
            Assert.IsTrue(runner.Completed, $"standing on the exit completes level {level}");
        }

        private static Button NextLevel => GameObject.Find("LevelCompletePanel").GetComponentsInChildren<Button>(true)[0];

        [UnityTest]
        public IEnumerator NextLevel_AfterTwenty_PlaysTheAd_ThenTwentyOne()
        {
            yield return Finish(20);
            Assert.AreEqual("WATCH TO OPEN 21-30", Line(Object.FindFirstObjectByType<BlockAd>()));

            _ads.Outcome = AdOutcome.Dismissed;
            NextLevel.onClick.Invoke();
            yield return null;
            Assert.AreEqual(19, LevelSession.CurrentIndex, "level 21 waits for the ad");

            _ads.Outcome = AdOutcome.Earned;
            NextLevel.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(2, _ads.Shown);
            Assert.AreEqual(20, LevelSession.CurrentIndex);
            Assert.IsFalse(Object.FindFirstObjectByType<LevelRunner>().Completed, "level 21 plays");
        }

        [UnityTest]
        public IEnumerator NextLevel_AfterThirty_NeedsItsOwnAd_AndAfterNineteenNone()
        {
            LevelUnlocks.Open(2);
            yield return Finish(30);
            Assert.AreEqual("WATCH TO OPEN 31-40", Line(Object.FindFirstObjectByType<BlockAd>()));

            yield return Finish(19);
            Assert.IsNull(Object.FindFirstObjectByType<BlockAd>());
            NextLevel.onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, _ads.Shown);
            Assert.AreEqual(19, LevelSession.CurrentIndex, "level 20 plays");
        }

        private void InstallPack()
        {
            Directory.CreateDirectory(_dir);
            var pack = new CloudPack
            {
                Id = "pack-41-80", Product = "pack_41_80", Size = 40,
                Release = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            };
            for (int i = 41; i <= 80; i++) pack.Levels.Add($"{i}-test");
            File.WriteAllText(Path.Combine(_dir, "installed.json"), CloudIndex.Write(new[] { pack }));
            CloudLevels.Dir = _dir;
            LevelSession.Refresh();
        }

        // Gor, 25 Dec: level 40 passed, 41-80 loaded, and the menu still said LEVEL 40.
        [UnityTest]
        public IEnumerator LoadingThePack_MovesTheMenuToLevel41_WithItsAd()
        {
            for (int block = 2; block < 4; block++) LevelUnlocks.Open(block);
            SavedProgress.Pass(40);
            LevelSession.CurrentIndex = 39;
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Assert.AreEqual("LEVEL 40", MenuLevel(), "nothing after it yet");

            var select = OpenLevelSelect();
            yield return null;
            InstallPack();
            select.Close();
            yield return null;
            yield return null;
            Assert.AreEqual("LEVEL 41", MenuLevel());
            var start = Object.FindFirstObjectByType<StartScreen>();
            Assert.IsNotNull(start.startAd, "START asks for the ad of 41-50");

            PackOwnership.GrantProduct("pack_41_80");
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Assert.AreEqual("LEVEL 41", MenuLevel(), "bought: no ad");
            Assert.IsNull(Object.FindFirstObjectByType<StartScreen>().startAd);
        }

        private static string MenuLevel() =>
            Object.FindFirstObjectByType<StartScreen>().levelButton.GetComponentInChildren<Text>(true).text;

        // Gor, 23 Dec: RESTORE PURCHASES only where packs are sold or opened with an ad.
        [UnityTest]
        public IEnumerator Restore_IsBesideTheAdOfASoldPack_AndOpensItForABuyer()
        {
            InstallPack();
            var store = new FakeStore();
            Monetization.Override(_ads, store);
            for (int block = 2; block < 4; block++) LevelUnlocks.Open(block);
            SavedProgress.Pass(40);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            LevelSession.CurrentIndex = 40;
            var select = OpenLevelSelect();
            yield return null;
            var ad = select.covers[4].GetComponentInChildren<BlockAd>();
            Assert.IsNotNull(ad.restoreButton, "41-50 are in a pack the store sells");

            ad.restoreButton.onClick.Invoke();
            Assert.AreEqual("NO PURCHASES FOUND", Line(ad));
            Assert.IsFalse(LevelUnlocks.IsOpen(4));

            store.Bought = "pack_41_80";
            ad.restoreButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(LevelUnlocks.IsOpen(4));
            Assert.AreEqual(0, _ads.Shown, "a buyer watches no ad");
            Assert.AreEqual(0, Object.FindFirstObjectByType<LevelSelect>().covers.Count);
        }

        [UnityTest]
        public IEnumerator Restore_IsNotShown_ForLevelsNobodyBuys()
        {
            Monetization.Override(_ads, new FakeStore());
            yield return MenuAfterTwenty();
            Assert.IsNull(Object.FindFirstObjectByType<BlockAd>().restoreButton);
        }

        [Test]
        public void DownloadedPack_OpensTenAtATime_OrWholeWhenBought()
        {
            InstallPack();
            Assert.AreEqual(80, LevelSession.Count);
            Assert.IsFalse(LevelUnlocks.IsOpen(4));
            LevelUnlocks.Open(4);
            Assert.IsTrue(LevelUnlocks.IsOpen(4));
            Assert.IsFalse(LevelUnlocks.IsOpen(5), "one ad opens ten levels, not the pack");

            PackOwnership.GrantProduct("pack_41_80");
            for (int block = 4; block < 8; block++) Assert.IsTrue(LevelUnlocks.IsOpen(block), $"bought: {LevelBlocks.RangeLabel(block)}");
            Assert.IsFalse(LevelUnlocks.IsOpen(2), "the pack buys 41-80, not 21-40");
        }

        [Test]
        public void OldProgress_StillNeedsTheAds_AndKeepsWhatWasBought()
        {
            InstallPack();
            SavedProgress.Pass(23);
            PackOwnership.GrantProduct("pack_41_80");
            LevelUnlocks.Open(2);
            LevelUnlocks.ForgetAskedForTests();
            LevelUnlocks.AskAgainOnce();
            Assert.IsFalse(LevelUnlocks.IsOpen(2), "opened by an older version without an ad");
            Assert.IsTrue(LevelSession.BestStars(LevelSession.Order[22]) > 0, "stars stay");
            for (int block = 4; block < 8; block++) Assert.IsTrue(LevelUnlocks.IsOpen(block), LevelBlocks.RangeLabel(block));

            LevelUnlocks.Open(2);
            LevelUnlocks.AskAgainOnce();
            Assert.IsTrue(LevelUnlocks.IsOpen(2), "only once: an ad watched from now on counts for good");
        }
    }
}
