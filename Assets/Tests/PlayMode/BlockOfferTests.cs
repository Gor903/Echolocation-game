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
    // After level 20 each ten levels open with one ad (Gor, 22 Dec).
    public class BlockOfferTests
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

        private SavedProgress _saved;
        private bool _savedTestMode;
        private string _dir;
        private FakeAds _ads;

        [SetUp]
        public void SetUp()
        {
            _savedTestMode = CloudLevels.TestMode;
            _dir = Path.Combine(Application.temporaryCachePath, "block-offer-tests");
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            CloudLevels.Dir = _dir;
            LevelSession.Refresh();
            _saved = new SavedProgress();

            CloudLevels.TestMode = false;
            PackOwnership.ClearForTests();
            LevelUnlocks.KeepEarlier();
            PackOwnership.ClearForTests();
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

        // The menu with levels 1-20 passed, after a tap on START.
        private static IEnumerator TapStart()
        {
            SavedProgress.Pass(20);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<StartScreen>().startButton.onClick.Invoke();
            yield return null;
        }

        private static BlockOfferPanel Offer => Object.FindFirstObjectByType<BlockOfferPanel>();

        [UnityTest]
        public IEnumerator Start_AfterLevelTwenty_OffersTheAd_AndWatchingItPlaysTwentyOne()
        {
            yield return TapStart();
            Assert.IsNotNull(Offer, "START offers the ad instead of playing level 21");
            Assert.IsNull(Object.FindFirstObjectByType<LevelRunner>());

            _ads.Outcome = AdOutcome.Earned;
            Offer.watchButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(1, _ads.Shown);
            Assert.IsTrue(LevelUnlocks.IsOpen(2));
            Assert.IsFalse(LevelUnlocks.IsOpen(3), "31-40 need their own ad");
            StringAssert.Contains("21", PlayerPrefs.GetString("blocksUnlockedByAd"), "saved for the next start of the game");
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelRunner>(), "level 21 plays");
            Assert.AreEqual(20, LevelSession.CurrentIndex);
        }

        [UnityTest]
        public IEnumerator AdClosedEarly_OpensNothing()
        {
            yield return TapStart();
            _ads.Outcome = AdOutcome.Dismissed;
            Offer.watchButton.onClick.Invoke();
            yield return null;
            Assert.IsNotNull(Offer, "the box stays, to try again");
            Assert.IsFalse(LevelUnlocks.IsOpen(2));
        }

        [UnityTest]
        public IEnumerator Offline_AsksToConnect_WithoutAnAd()
        {
            yield return TapStart();
            ConnectionPrompt.DebugOffline = true;
            Offer.watchButton.onClick.Invoke();
            yield return null;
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
            yield return TapStart();
            _ads.Outcome = AdOutcome.Unavailable;

            CloudLevels.BaseUrlOverride = "https://127.0.0.1:9/";
            Offer.watchButton.onClick.Invoke();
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

        [UnityTest]
        public IEnumerator LevelSelect_TileTwentyOne_OffersTheAd()
        {
            SavedProgress.Pass(20);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<StartScreen>().levelButton.GetComponent<Button>().onClick.Invoke();
            yield return null;
            var select = Object.FindFirstObjectByType<LevelSelect>();
            Assert.IsTrue(select.tiles[20].interactable, "21 offers the ad");
            Assert.IsFalse(select.tiles[21].interactable, "22 is locked");
            select.tiles[20].onClick.Invoke();
            yield return null;
            Assert.IsNotNull(Offer);
            Assert.IsNull(Object.FindFirstObjectByType<LevelRunner>());
        }

        [UnityTest]
        public IEnumerator NextLevel_AfterTwenty_OffersTheAd()
        {
            SavedProgress.Pass(19);
            LevelSession.CurrentIndex = 19;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            var runner = Object.FindFirstObjectByType<LevelRunner>();
            DebugSeams.ForcePlayerAt(Object.FindFirstObjectByType<PlayerController>(), runner.Level.Exit.Center.ToUnity());
            yield return null;
            yield return null;
            Assert.IsTrue(runner.Completed, "standing on the exit completes level 20");

            GameObject.Find("LevelCompletePanel").GetComponentsInChildren<Button>(true)[0].onClick.Invoke();
            yield return null;
            Assert.IsNotNull(Offer, "NEXT LEVEL offers the ad");
            Assert.AreEqual(19, LevelSession.CurrentIndex, "level 21 waits for it");

            _ads.Outcome = AdOutcome.Earned;
            Offer.watchButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(20, LevelSession.CurrentIndex);
            Assert.IsFalse(Object.FindFirstObjectByType<LevelRunner>().Completed, "level 21 plays");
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
        public void EarlierPlayers_KeepTheirPackAndTheLevelsTheyPlayed()
        {
            InstallPack();
            SavedProgress.Pass(23);
            LevelUnlocks.ForgetKeptForTests();
            LevelUnlocks.KeepEarlier();
            Assert.IsTrue(LevelUnlocks.IsOpen(2), "played levels in 21-30 before");
            Assert.IsFalse(LevelUnlocks.IsOpen(3));
            for (int block = 4; block < 8; block++) Assert.IsTrue(LevelUnlocks.IsOpen(block), LevelBlocks.RangeLabel(block));

            PackOwnership.ClearForTests();
            LevelUnlocks.KeepEarlier();
            Assert.IsFalse(LevelUnlocks.IsOpen(4), "only once: a pack downloaded from now on needs its ads");
        }
    }
}
