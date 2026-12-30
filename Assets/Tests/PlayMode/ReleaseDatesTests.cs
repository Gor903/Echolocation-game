using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EchoLocation.Core;
using EchoLocation.Game;
using Object = UnityEngine.Object;

namespace EchoLocation.Tests
{
    // MORE LEVELS with release days, the paid week of each player, and the
    // notification on a release day (Gor, 23 Dec, from approved pictures).
    public class ReleaseDatesTests
    {
        private sealed class FakePhone : INotificationService
        {
            public NotificationPermission Answer = NotificationPermission.Allowed;
            public readonly List<(DateTime When, string Text)> Planned = new List<(DateTime, string)>();
            public List<(DateTime When, string Text)> Release => Planned.FindAll(m => !m.Text.StartsWith("Come back"));
            // The last one: the release day's.
            public DateTime? When => Release.Count > 0 ? Release[Release.Count - 1].When : (DateTime?)null;
            public string Text => Release[Release.Count - 1].Text;
            public int Asked, SettingsOpened;
            public NotificationPermission Permission { get; set; } = NotificationPermission.NotAsked;

            public void Ask(Action done)
            {
                Asked++;
                Permission = Answer;
                done?.Invoke();
            }

            public void Schedule(int id, DateTime when, string title, string text) => Planned.Add((when, text));
            public void CancelAll() => Planned.Clear();
            public void OpenSettings() => SettingsOpened++;
        }

        private SavedProgress _saved;
        private string _dir;
        private FakePhone _phone;

        private static DateTime Today => DateTime.UtcNow.Date;

        [SetUp]
        public void SetUp()
        {
            _saved = new SavedProgress();
            SavedProgress.Pass(40);
            _dir = Path.Combine(Application.temporaryCachePath, "release-dates-tests");
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            CloudLevels.Dir = _dir;
            LevelSession.Refresh();
            PackOwnership.ClearForTests();
            InstallDates.ClearForTests();
            ReleaseNotifications.ClearForTests();
            _phone = new FakePhone();
            ReleaseNotifications.Service = _phone;
            Monetization.Override(new NullAdService(editor: false), new BlockAdTests.FakeStore());
        }

        [TearDown]
        public void TearDown()
        {
            ConnectionPrompt.DebugOffline = false;
            CloudLevels.BaseUrlOverride = null;
            CloudLevels.Dir = null;
            LevelSession.Refresh();
            _saved.Restore();
            ReleaseNotifications.ClearForTests();
            ReleaseNotifications.Service = null;
            GameVersion.ForgetForTests();
            Monetization.Override(null, null);
            GameBootstrap.OpenMenu = true;
            Time.timeScale = 1f;
        }

        // 41-80, 81-120, ...: out on these days from today.
        public static void SaveList(string dir, params int[] days)
        {
            var packs = new List<CloudPack>();
            for (int i = 0; i < days.Length; i++)
            {
                int first = 41 + i * 40;
                var pack = new CloudPack
                {
                    Id = $"pack-{first}-{first + 39}", Product = $"pack_{first}_{first + 39}", Size = 40, Release = Today.AddDays(days[i]),
                };
                if (days[i] <= 0)
                    for (int n = first; n < first + 40; n++) pack.Levels.Add($"{n}-test");
                packs.Add(pack);
            }
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "remote-packs.json"), CloudIndex.Write(packs));
            CloudLevels.Dir = dir;
        }

        // The same packs as the server has them: the list without days, and the days.
        private static void SaveServer(string dir, params int[] days)
        {
            SaveList(dir, days);
            string kept = Path.Combine(dir, "remote-packs.json");
            var packs = CloudIndex.Parse(File.ReadAllText(kept));
            File.Delete(kept);
            SaveDates(dir, days.Select(d => (int?)d).ToArray());
            foreach (var pack in packs) pack.Release = null;
            File.WriteAllText(Path.Combine(dir, CloudLevels.IndexFile), CloudIndex.Write(packs));
        }

        // Days from today for 41-80, 81-120, ...; null is "soon".
        private static void SaveDates(string dir, params int?[] days) =>
            File.WriteAllText(Path.Combine(dir, CloudLevels.DatesFile), "{ \"format\": 1, \"dates\": { "
                + string.Join(", ", days.Select((d, i) => $"\"{41 + i * 40}-{80 + i * 40}\": \"{(d.HasValue ? Today.AddDays(d.Value).ToString("yyyy-MM-dd") : "soon")}\""))
                + " } }");

        private static string Day(int fromToday) =>
            Today.AddDays(fromToday).ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();

        private IEnumerator Open(params int[] days)
        {
            SaveList(_dir, days);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            var start = Object.FindFirstObjectByType<StartScreen>();
            PackOfferPanel.Show(start.transform.parent as RectTransform, start.startButton, null, check: false);
            yield return null;
        }

        private static string Shown
        {
            get
            {
                var lines = new List<string>();
                foreach (var t in Object.FindFirstObjectByType<PackOfferPanel>().GetComponentsInChildren<Text>())
                    if (t.text.Length > 0) lines.Add(System.Text.RegularExpressions.Regex.Replace(t.text, " +", " "));
                return string.Join("|", lines);
            }
        }

        private static PackOfferPanel Panel => Object.FindFirstObjectByType<PackOfferPanel>();

        [UnityTest]
        public IEnumerator BeforeTheRelease_ShowsOnlyItsDay()
        {
            yield return Open(14, 28);
            StringAssert.Contains("LEVELS 41-80|COMING " + Day(14), Shown);
            StringAssert.DoesNotContain("81-120", Shown);
            Assert.IsFalse(Panel.actionButton.gameObject.activeSelf);
            Assert.IsTrue(Panel.restoreButton.gameObject.activeSelf, "Restore is there before anything is for sale");
        }

        // Gor, 25 Dec: 41-80 were bought, then got a later day. The popup said
        // "Out today" with GET LEVELS.
        [UnityTest]
        public IEnumerator BoughtPack_WithALaterDay_ShowsOnlyItsDay()
        {
            PackOwnership.GrantProduct("pack_41_80");
            yield return Open(21, 26);
            StringAssert.Contains("LEVELS 41-80|COMING " + Day(21), Shown);
            StringAssert.DoesNotContain("OUT TODAY", Shown);
            StringAssert.DoesNotContain("PASS LEVEL", Shown);
            Assert.IsFalse(Panel.actionButton.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ReleaseDay_Sells_AndShowsTheNextDay()
        {
            InstallDates.Set(InstallDates.Game, Today.AddDays(-14));
            yield return Open(0, 14);
            StringAssert.Contains("OUT TODAY · FREE WITH IN 7 DAYS", Shown);
            StringAssert.Contains("|BUY|", Shown);
            StringAssert.Contains("LEVELS 81-120|COMING " + Day(14), Shown);
            Assert.IsTrue(Panel.restoreButton.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator AfterTheWeek_GetLevels()
        {
            InstallDates.Set(InstallDates.Game, Today.AddDays(-21));
            yield return Open(-7, 7);
            StringAssert.Contains($"OUT SINCE {Day(-7)} · ONE PER TEN LEVELS", Shown);
            StringAssert.Contains("|GET LEVELS 41-80|", Shown);
        }

        [UnityTest]
        public IEnumerator LatePlayer_BuysOrWaits_AndSeesEveryDay()
        {
            InstallDates.Set(InstallDates.Game, DateTime.UtcNow.AddDays(-2));
            yield return Open(-16, -2, 12);
            StringAssert.Contains($"OUT SINCE {Day(-16)} · FREE WITH IN 5 DAYS", Shown);
            StringAssert.Contains("|BUY|", Shown);
            StringAssert.Contains("LEVELS 81-120|OUT NOW · AFTER 41-80", Shown);
            StringAssert.Contains("LEVELS 121-160|COMING " + Day(12), Shown);
        }

        // Gor, 23 Dec: money loads the next pack at any time; the free way waits
        // for the last level before it.
        [UnityTest]
        public IEnumerator LevelBeforeThePackNotPassed_OnlyMoneyLoadsIt()
        {
            SavedProgress.Pass(23);
            InstallDates.Set(InstallDates.Game, DateTime.UtcNow.AddDays(-2));
            yield return Open(-16, -2, 12);
            StringAssert.Contains($"OUT SINCE {Day(-16)} · FREE WITH IN 5 DAYS", Shown);
            StringAssert.Contains("PASS LEVEL 40 TO START THIS PACK|23 OF 40", Shown);
            StringAssert.Contains("LEVELS 81-120|OUT NOW · AFTER 41-80", Shown);
            StringAssert.Contains("LEVELS 121-160|COMING " + Day(12), Shown);
            StringAssert.Contains("|BUY|", Shown);

            InstallDates.Set(InstallDates.Game, Today.AddDays(-21));
            yield return Open(-14, 7);
            StringAssert.Contains($"OUT SINCE {Day(-14)} · FREE WITH AFTER LEVEL 40", Shown);
            StringAssert.Contains("PASS LEVEL 40 TO START THIS PACK|23 OF 40", Shown);
            StringAssert.Contains("|BUY|", Shown);
            Assert.IsFalse(LevelSession.ReadyForNextPack);

            SavedProgress.Pass(40);
            Panel.Refresh();
            StringAssert.DoesNotContain("PASS LEVEL", Shown);
            StringAssert.Contains("|GET LEVELS 41-80|", Shown);
        }

        // Gor, 24 Dec: three packs are out before the game is installed. The
        // player sees all of them from level 1 and gets the first free after a week.
        [UnityTest]
        public IEnumerator ThreePacksOut_AreAllShown_AndFreeAfterAWeek()
        {
            SavedProgress.Pass(0);
            InstallDates.Set(InstallDates.Game, DateTime.UtcNow);
            yield return Open(-29, -15, -1, 13);
            StringAssert.Contains($"OUT SINCE {Day(-29)} · FREE WITH IN 7 DAYS", Shown);
            StringAssert.Contains("PASS LEVEL 40 TO START THIS PACK|0 OF 40", Shown);
            StringAssert.Contains("LEVELS 81-120|OUT NOW · AFTER 41-80|LEVELS 121-160|OUT NOW · AFTER 81-120", Shown);
            StringAssert.Contains("LEVELS 161-200|COMING " + Day(13), Shown);
            StringAssert.Contains("|BUY|", Shown);

            InstallDates.Set(InstallDates.Game, DateTime.UtcNow.AddDays(-8));
            Panel.Refresh();
            StringAssert.Contains("FREE WITH AFTER LEVEL 40", Shown);
            StringAssert.Contains("|BUY|", Shown);

            SavedProgress.Pass(40);
            Panel.Refresh();
            StringAssert.Contains("LEVELS 81-120|OUT NOW · AFTER 41-80|LEVELS 121-160|OUT NOW · AFTER 81-120", Shown);
            StringAssert.Contains("|GET LEVELS 41-80|", Shown);

            // More packs than rows: the next release day keeps the last one.
            SavedProgress.Pass(0);
            yield return Open(-57, -43, -29, -15, -1, 13);
            StringAssert.Contains("LEVELS 121-160|OUT NOW · AFTER 81-120|LEVELS 241-280|COMING " + Day(13), Shown);
        }

        // Gor, 23 Dec: every kind of news in the same popup, before and after a
        // download: the box, the texts and OK keep their places.
        [UnityTest]
        public IEnumerator EveryState_IsTheSamePopup()
        {
            InstallDates.Set(InstallDates.Game, Today.AddDays(-21));
            string first = null;
            foreach (var days in new[] { new[] { 14 }, new[] { 0, 14 }, new[] { -7, 7 }, null })
            {
                if (days != null) yield return Open(days);
                else
                {
                    ConnectionPrompt.DebugOffline = true;
                    Object.DestroyImmediate(Panel.gameObject);
                    var start = Object.FindFirstObjectByType<StartScreen>();
                    PackOfferPanel.Show(start.transform.parent as RectTransform, start.startButton, null);
                    yield return null;
                    StringAssert.Contains("NO CONNECTION", Shown);
                    StringAssert.Contains("|TRY AGAIN|", Shown);
                }
                var places = new List<string>();
                foreach (var name in new[] { "Box", "Title", "Headline", "Info" })
                {
                    var r = Panel.transform.Find(name).GetComponent<RectTransform>();
                    places.Add($"{name} {r.anchoredPosition} {r.sizeDelta}");
                }
                Assert.IsTrue(Panel.okButton.gameObject.activeSelf);
                string now = string.Join(", ", places) + Panel.okButton.GetComponent<RectTransform>().anchoredPosition.y;
                Assert.AreEqual(first ?? now, now);
                first = now;
            }
            Panel.okButton.onClick.Invoke();
            yield return null;
            Assert.IsNull(Panel, "OK closes it");
        }

        // Gor, 23 Dec: only a reminder, once each time the game is opened.
        [UnityTest]
        public IEnumerator OpenedOffline_RemindsOnce_AndTheFirstTenPlay()
        {
            SavedProgress.Pass(3);
            PlayerPrefs.DeleteKey(OfflinePlay.StartedKey);
            OfflineReminder.ForgetForTests();
            ConnectionPrompt.DebugOffline = true;
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            var popup = Object.FindFirstObjectByType<InfoPopup>();
            StringAssert.Contains("CONNECT SOON", popup.transform.Find("Info").GetComponent<Text>().text);
            var waves = popup.GetComponentInChildren<OfflineWaves>().GetComponent<CanvasRenderer>();
            Assert.IsTrue(waves != null && waves.materialCount > 0, "the waves are drawn");
            popup.okButton.onClick.Invoke();
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<InfoPopup>(), "said once");

            Object.FindFirstObjectByType<StartScreen>().startButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelRunner>());
            Assert.AreEqual(3, LevelSession.CurrentIndex, "level 4 plays offline");
        }

        [UnityTest]
        public IEnumerator Offline_AfterLevelTen_TheNextTenNeedInternetOnce()
        {
            SavedProgress.Pass(9);
            PlayerPrefs.DeleteKey(OfflinePlay.StartedKey);
            LevelSession.CurrentIndex = 9;
            TestScenes.LoadGame();
            yield return null;
            yield return null;
            ConnectionPrompt.DebugOffline = true;
            var runner = Object.FindFirstObjectByType<LevelRunner>();
            DebugSeams.ForcePlayerAt(Object.FindFirstObjectByType<PlayerController>(), runner.Level.Exit.Center.ToUnity());
            yield return null;
            yield return null;
            Assert.IsTrue(runner.Completed);

            GameObject.Find("LevelCompletePanel").GetComponentsInChildren<Button>(true)[0].onClick.Invoke();
            yield return null;
            Assert.AreEqual(9, LevelSession.CurrentIndex);
            var prompt = Object.FindFirstObjectByType<ConnectionPrompt>();
            Assert.IsNotNull(prompt);

            ConnectionPrompt.DebugOffline = false;
            prompt.retryButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(10, LevelSession.CurrentIndex, "level 11 plays");

            ConnectionPrompt.DebugOffline = true;
            Assert.IsTrue(OfflinePlay.CanStart(19), "11-20 play offline from now on");
            Assert.IsFalse(OfflinePlay.CanStart(20));
        }

        // Gor, 23 Dec: the screen froze while levels loaded, and OK did nothing.
        [UnityTest]
        public IEnumerator Download_ShowsItsProgress_AndOkClosesIt()
        {
            // The project's own levels, out today whatever their real day is.
            string server = Path.Combine(_dir, "server");
            Directory.CreateDirectory(server);
            foreach (var file in Directory.GetFiles(new Uri(CloudLevels.BaseUrls[0]).LocalPath, "*.json"))
                File.Copy(file, Path.Combine(server, Path.GetFileName(file)));
            SaveDates(server, 0, null);
            CloudLevels.BaseUrlOverride = new Uri(server + Path.DirectorySeparatorChar).AbsoluteUri;
            PackOwnership.GrantProduct("pack_41_80");
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            var start = Object.FindFirstObjectByType<StartScreen>();
            int firstNew = -1;
            bool stillOpen = true;
            PackOfferPanel.Show(start.transform.parent as RectTransform, start.startButton, (first, open) => (firstNew, stillOpen) = (first, open));
            for (float until = Time.realtimeSinceStartup + 20f; CloudLevels.DownloadedLevels < 5 && Time.realtimeSinceStartup < until;) yield return null;
            Assert.IsNotNull(CloudLevels.Downloading);
            yield return null;
            StringAssert.Contains("OF 40", Panel.transform.Find("Info").GetComponent<Text>().text);
            Assert.Greater(((RectTransform)Panel.transform.Find("BarTrack/BarFill")).sizeDelta.x, 0f);

            Panel.okButton.onClick.Invoke();
            yield return null;
            Assert.IsNull(Panel);
            for (float until = Time.realtimeSinceStartup + 20f; CloudLevels.Busy && Time.realtimeSinceStartup < until;) yield return null;
            Assert.AreEqual(40, firstNew, "the levels still arrive");
            Assert.IsFalse(stillOpen);
            Assert.AreEqual(80, LevelSession.Count);

            // Without the purchase, the levels play by the real rules
            // (Gor, 23 Dec): the ad opens ten levels to play in order, and the
            // next ten offer theirs only once the last of these is passed.
            PackOwnership.ClearForTests();
            for (int block = LevelBlocks.FreeBlocks; block < 4; block++) PackOwnership.GrantBlock(block);
            SavedProgress.Pass(40);
            AssertStates(LevelState.AdLocked, LevelState.Locked, LevelState.Locked, LevelState.Locked);
            PackOwnership.GrantBlock(4);
            AssertStates(LevelState.Open, LevelState.Locked, LevelState.Locked, LevelState.Locked);
            SavedProgress.Pass(49);
            AssertStates(LevelState.Passed, LevelState.Passed, LevelState.Locked, LevelState.Locked);
            SavedProgress.Pass(50);
            AssertStates(LevelState.Passed, LevelState.Passed, LevelState.AdLocked, LevelState.Locked);
            SavedProgress.Pass(0); // SavedProgress doesn't know the downloaded levels
        }

        // Levels 41, 42, 51 and 61.
        private static void AssertStates(params LevelState[] expected) => CollectionAssert.AreEqual(expected,
            new[] { LevelSession.StateOf(40), LevelSession.StateOf(41), LevelSession.StateOf(50), LevelSession.StateOf(60) });

        // Gor, 24 Dec: names each release day by hand, some days before it. Only
        // the files on the server change, never the installed game.
        [UnityTest]
        public IEnumerator DaysNamedByHand_ReachTheGameWithoutAnUpdate()
        {
            string levels = "\"" + string.Join("\", \"", Enumerable.Range(41, 40).Select(n => $"{n}-test")) + "\"";
            string server = Path.Combine(_dir, "server");
            Directory.CreateDirectory(server);
            CloudLevels.BaseUrlOverride = new Uri(server + Path.DirectorySeparatorChar).AbsoluteUri;
            InstallDates.Set(InstallDates.Game, DateTime.UtcNow.AddDays(-4));

            IEnumerator Publish(string firstLevels, int? first, int? second)
            {
                SaveDates(server, first, second);
                File.WriteAllText(Path.Combine(server, "packs.json"),
                    "{ \"format\": 1, \"packs\": [ { \"id\": \"pack-41-80\", \"product\": \"pack_41_80\", \"size\": 40, \"levels\": [" + firstLevels + "] }, "
                    + "{ \"id\": \"pack-81-120\", \"product\": \"pack_81_120\", \"size\": 40, \"levels\": [] } ] }");
                bool arrived = false;
                void Arrived() => arrived = true;
                CloudLevels.RemoteChanged += Arrived;
                CloudLevels.CheckList();
                for (float until = Time.realtimeSinceStartup + 25f; !arrived && Time.realtimeSinceStartup < until;) yield return null;
                CloudLevels.RemoteChanged -= Arrived;
                Assert.IsTrue(arrived);
                TestScenes.LoadMenu();
                yield return null;
                yield return null;
                var start = Object.FindFirstObjectByType<StartScreen>();
                PackOfferPanel.Show(start.transform.parent as RectTransform, start.startButton, null, check: false);
                yield return null;
                ReleaseNotifications.Sync();
            }

            yield return Publish("", null, null);
            StringAssert.Contains("LEVELS 41-80|COMING SOON", Shown);
            Assert.IsNull(_phone.When);

            // The day is named; the levels may be online already, the game waits.
            yield return Publish(levels, 9, null);
            StringAssert.Contains("LEVELS 41-80|COMING " + Day(9), Shown);
            Assert.IsFalse(Panel.actionButton.gameObject.activeSelf);
            Assert.AreEqual(Today.AddDays(9), _phone.When.Value.Date);

            // The day is here; the next pack has no day yet.
            yield return Publish(levels, 0, null);
            StringAssert.Contains("OUT TODAY", Shown);
            StringAssert.Contains("|BUY|", Shown);
            StringAssert.Contains("LEVELS 81-120|COMING SOON", Shown);
            Assert.IsNull(_phone.When);

            yield return Publish(levels, 0, 14);
            StringAssert.Contains("LEVELS 81-120|COMING " + Day(14), Shown);

            // The day came, but the levels are not online: nothing to buy.
            yield return Publish("", 0, null);
            StringAssert.Contains("LEVELS 41-80|COMING SOON", Shown);
            Assert.IsFalse(Panel.actionButton.gameObject.activeSelf);
        }

        // Its week begins only when the levels before it are installed.
        [Test]
        public void PackAfterAMissingOne_IsNotOpenWithAdsYet()
        {
            InstallDates.Set(InstallDates.Game, Today.AddDays(-60));
            SaveList(_dir, -40, -26);
            Assert.AreEqual(PackState.AdUnlock, CloudLevels.StateOf(CloudLevels.Remote[0]));
            Assert.AreEqual(PackState.EarlyAccess, CloudLevels.StateOf(CloudLevels.Remote[1]));
        }

        [UnityTest]
        public IEnumerator MoreLevels_AsksThePhoneOnce_AndPlansTheMessage()
        {
            yield return Open(14);
            Assert.AreEqual(1, _phone.Asked);
            Assert.AreEqual("Levels 41-80 are out!", _phone.Text);
            Assert.AreEqual(Today.AddDays(14), _phone.When.Value.Date);

            Object.DestroyImmediate(Panel.gameObject);
            yield return Open(14);
            Assert.AreEqual(1, _phone.Asked);

            // The day moved while the game was closed.
            SaveList(_dir, 20);
            ReleaseNotifications.Sync();
            Assert.AreEqual(Today.AddDays(20), _phone.When.Value.Date);
        }

        // Gor, 24 Dec: 14, 7, 3 and 1 days before, then the release.
        [Test]
        public void MessagesCountDownToTheRelease()
        {
            SaveList(_dir, 20);
            ReleaseNotifications.Sync();
            CollectionAssert.AreEqual(new[]
            {
                "New levels will be available in 14 days", "New levels will be available in 7 days", "New levels will be available in 3 days",
                "New levels will be available tomorrow", "Levels 41-80 are out!",
            }, _phone.Release.ConvertAll(m => m.Text));
            CollectionAssert.AreEqual(new[] { 6, 13, 17, 19, 20 }, _phone.Release.ConvertAll(m => (m.When.Date - Today).Days));

            // The game learned the day five days before: the earlier ones are not sent late.
            SaveList(_dir, 5);
            ReleaseNotifications.Sync();
            CollectionAssert.AreEqual(new[] { 2, 4, 5 }, _phone.Release.ConvertAll(m => (m.When.Date - Today).Days));
        }

        [Test]
        public void SettingsButton_TurnsTheMessageOffAndOn()
        {
            SaveList(_dir, 14);
            _phone.Permission = NotificationPermission.Allowed;
            Assert.AreEqual("Notifications: On", ReleaseNotifications.Label, "on by default");
            ReleaseNotifications.Sync();
            Assert.IsNotNull(_phone.When);

            ReleaseNotifications.Toggle(null);
            Assert.AreEqual("Notifications: Off", ReleaseNotifications.Label);
            Assert.IsNull(_phone.When);

            ReleaseNotifications.Toggle(null);
            Assert.AreEqual("Notifications: On", ReleaseNotifications.Label);
            Assert.IsNotNull(_phone.When);
        }

        [Test]
        public void SettingsButton_AfterANo_ReadsOff_AndOpensThePhonesSettings()
        {
            _phone.Permission = NotificationPermission.Blocked;
            Assert.AreEqual("Notifications: Off", ReleaseNotifications.Label);
            ReleaseNotifications.Toggle(null);
            Assert.AreEqual(1, _phone.SettingsOpened);
            Assert.AreEqual(0, _phone.Asked);
        }

        // Gor, 24 Dec: someone who stops playing is asked to come back.
        [Test]
        public void ComeBackMessage_EveryThreeDays_NeverOnAReleaseMessagesDay()
        {
            SavedProgress.Pass(13);
            SaveList(_dir);
            ReleaseNotifications.Sync();
            CollectionAssert.AreEqual(new[] { 3, 6, 9, 12, 15, 18, 21, 24, 27, 30 }, _phone.Planned.ConvertAll(m => (m.When.Date - DateTime.Now.Date).Days));
            Assert.AreEqual("Come back! Level 14 is waiting for you", _phone.Planned[0].Text);

            SavedProgress.Pass(40);
            ReleaseNotifications.Sync();
            Assert.IsEmpty(_phone.Planned, "no level left to play");

            SavedProgress.Pass(13);
            SaveList(_dir, 15);
            ReleaseNotifications.Sync();
            Assert.AreEqual(5, _phone.Release.Count);
            CollectionAssert.AllItemsAreUnique(_phone.Planned.ConvertAll(m => m.When.Date), "12 and 15 days ahead are taken");

            ReleaseNotifications.Toggle(null);
            Assert.IsEmpty(_phone.Planned, "switched off in Settings");
        }

        // Gor, 25 Dec: writes a message in the cloud; the game downloads it and the phone shows it on its days.
        [UnityTest]
        public IEnumerator CloudMessage_IsPlanned_OnlyForOlderGames()
        {
            SavedProgress.Pass(13);
            SaveList(_dir);
            string server = Path.Combine(_dir, "server");
            Directory.CreateDirectory(server);
            CloudLevels.BaseUrlOverride = new Uri(server + Path.DirectorySeparatorChar).AbsoluteUri;
            var today = DateTime.Now.Date;

            IEnumerator Publish(string messages)
            {
                File.WriteAllText(Path.Combine(server, CloudMessages.FileName), messages);
                bool answered = false;
                CloudMessages.Check(() => answered = true);
                for (float until = Time.realtimeSinceStartup + 25f; !answered && Time.realtimeSinceStartup < until;) yield return null;
                Assert.IsTrue(answered);
            }

            List<int> Days(string text) => _phone.Planned.FindAll(m => m.Text == text).ConvertAll(m => (m.When.Date - today).Days);

            GameVersion.Code = 17;
            string update = $"{{ \"messages\": [ {{ \"text\": \"Update the game\", \"first\": \"{today.AddDays(3):yyyy-MM-dd}\", \"last\": \"{today.AddDays(7):yyyy-MM-dd}\", \"everyDays\": 2, \"olderThan\": 18 }} ] }}";
            yield return Publish(update);
            CollectionAssert.AreEqual(new[] { 3, 5, 7 }, Days("Update the game"));
            CollectionAssert.DoesNotContain(Days("Come back! Level 14 is waiting for you"), 3, "one message a day");

            yield return Publish("{ \"messages\": [ { \"text\": \"\" } ] }");
            Assert.AreEqual(3, Days("Update the game").Count, "a broken file changes nothing");

            GameVersion.Code = 18;
            ReleaseNotifications.Sync();
            Assert.IsEmpty(Days("Update the game"), "updated already");

            GameVersion.Code = 17;
            ReleaseNotifications.Toggle(null);
            Assert.IsEmpty(_phone.Planned, "switched off in Settings");
            ReleaseNotifications.Toggle(null);
            yield return Publish("{ \"messages\": [] }");
            Assert.IsEmpty(Days("Update the game"), "taken back");
        }

        [UnityTest]
        public IEnumerator StartMenu_AsksOnlyAfterFiveLevels()
        {
            SavedProgress.Pass(4);
            TestScenes.LoadMenu();
            yield return null;
            yield return null;
            Assert.AreEqual(0, _phone.Asked);
            SavedProgress.Pass(5);
            for (int i = 0; i < 2; i++)
            {
                TestScenes.LoadMenu();
                yield return null;
                yield return null;
                Assert.AreEqual(1, _phone.Asked);
            }
        }

        // The popup may have been open for long: BUY looks at a fresh list first.
        [UnityTest]
        public IEnumerator Buy_AsksForAFreshList_AndPaysOnlyForAPackStillForSale()
        {
            var store = new BlockAdTests.FakeStore();
            Monetization.Override(new NullAdService(editor: false), store);
            string server = Path.Combine(_dir, "server");

            IEnumerator PressBuy(string expected, string address, params int[] onServer)
            {
                SaveServer(server, onServer);
                CloudLevels.BaseUrlOverride = address ?? new Uri(server + Path.DirectorySeparatorChar).AbsoluteUri;
                yield return Open(0);
                StringAssert.Contains("|BUY|", Shown);
                Panel.actionButton.onClick.Invoke();
                // A list from a folder can be here at once, before "Loading..." is seen.
                for (float until = Time.realtimeSinceStartup + 25f; Shown.Contains("LOADING") && Time.realtimeSinceStartup < until;) yield return null;
                StringAssert.Contains(expected, Shown);
            }

            yield return PressBuy("COMING " + Day(5), null, 5);
            Assert.IsNull(store.Asked, "moved to a later day");
            yield return PressBuy("TRY AGAIN", "https://127.0.0.1:9/", 0);
            Assert.IsNull(store.Asked, "no connection");
            yield return PressBuy("BUY", null, 0);
            Assert.AreEqual("pack_41_80", store.Asked);
        }

        // The check at every start: the server's list replaces the phone's copy.
        [UnityTest]
        public IEnumerator CheckList_ReplacesAWrongCopy_AndNotesTheInstallDay()
        {
            SaveList(_dir, 3);
            string server = Path.Combine(_dir, "server");
            SaveServer(server, 14);
            CloudLevels.Dir = _dir;
            Assert.AreEqual(Today.AddDays(3), CloudLevels.Remote[0].Release);

            CloudLevels.BaseUrlOverride = new Uri(server + Path.DirectorySeparatorChar).AbsoluteUri;
            CloudLevels.CheckList();
            float until = Time.realtimeSinceStartup + 25f;
            while (CloudLevels.Remote[0].Release != Today.AddDays(14) && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(Today.AddDays(14), CloudLevels.Remote[0].Release);
            Assert.IsTrue(InstallDates.Of(InstallDates.Game).HasValue);
        }
    }
}
