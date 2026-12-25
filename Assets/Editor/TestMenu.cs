using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // The EchoLocation menu at the top of Unity: what Gor needs to try the
    // game by hand, in plain words (23 Dec). Every item works with the game
    // stopped or running. The ones with a check mark stay on until they are
    // chosen again or Unity is closed.
    [InitializeOnLoad]
    public static class TestMenu
    {
        private const string NewPlayer = "EchoLocation/Start as a new player";
        private const string Skip10 = "EchoLocation/Skip to level 10";
        private const string FewStars = "EchoLocation/Skip to level 10 with too few stars";
        private const string Skip20 = "EchoLocation/Skip to level 20";
        private const string Skip40 = "EchoLocation/Skip to level 40";
        private const string Pass40 = "EchoLocation/Level 40 passed (41-80 not loaded)";
        private const string Bought = "EchoLocation/Level 40 passed, 41-80 already bought";
        private const string Skip50 = "EchoLocation/Skip to level 50 (after getting 41-80)";
        private const string NoInternet = "EchoLocation/No internet";
        private const string DayToday = "EchoLocation/Day/Today";
        private const string DayOut41 = "EchoLocation/Day/Release day of 41-80 (BUY)";
        private const string DayWeek41 = "EchoLocation/Day/One week after 41-80 (GET LEVELS)";
        private const string DayOut81 = "EchoLocation/Day/Release day of 81-120";

        private const string NoInternetKey = "EchoLocation.NoInternet";
        private const string DayKey = "EchoLocation.Day";
        private const string ScenePath = "Assets/Scenes/Game.unity";

        // Pressing Play reloads scripts, which would forget the check marks.
        static TestMenu()
        {
            Apply();
        }

        private static void Apply()
        {
            ConnectionPrompt.DebugOffline = SessionState.GetBool(NoInternetKey, false);
            CloudLevels.DebugDayOffset = DaysAhead(SessionState.GetString(DayKey, DayToday)) ?? 0;
            PlayerStories.Apply();
        }

        public static void SetOffline(bool offline)
        {
            SessionState.SetBool(NoInternetKey, offline);
            Apply();
            if (offline) OfflineReminder.ForgetForTests();
        }

        // How far ahead a Day item is; null while its pack has no day ("soon").
        private static int? DaysAhead(string item)
        {
            switch (item)
            {
                case DayOut41: return DaysUntilRelease("pack-41-80");
                case DayWeek41: return DaysUntilRelease("pack-41-80") + PackAccess.DefaultEarlyAccessDays;
                case DayOut81: return DaysUntilRelease("pack-81-120");
                default: return 0;
            }
        }

        // From the project's own cloud/levels, which the game reads in Unity.
        public static int? DaysUntilRelease(string packId)
        {
            string folder = Path.Combine(Application.dataPath, "..", "cloud", "levels");
            var packs = CloudIndex.Parse(File.ReadAllText(Path.Combine(folder, CloudLevels.IndexFile)));
            ReleaseDates.Apply(packs, File.ReadAllText(Path.Combine(folder, CloudLevels.DatesFile)));
            return (CloudPlan.Find(packs, packId)?.Release - DateTime.UtcNow.Date)?.Days;
        }

        [MenuItem(NewPlayer, false, 1)]
        private static void OnNewPlayer()
        {
            if (!EditorUtility.DisplayDialog("Start as a new player",
                    "This clears your stars, opened and downloaded levels, purchases and settings in Unity. The game starts again at level 1.",
                    "Start again", "Cancel")) return;
            ClearEverything();
            OpenStartMenu();
        }

        // Like the first start after installing the game.
        public static void ClearEverything()
        {
            PlayerStories.Leave();
            SessionState.EraseBool(NoInternetKey);
            SessionState.EraseString(DayKey);
            Apply();
            PlayerPrefs.DeleteAll();
            CloudLevels.ClearForTests();
            InstallDates.Set(InstallDates.Game, DateTime.UtcNow);
        }

        [MenuItem(Skip10, false, 21)]
        private static void OnSkip10() => Skip(10);

        [MenuItem(FewStars, false, 22)]
        private static void OnFewStars() => Skip(10, 1);

        [MenuItem(Skip20, false, 23)]
        private static void OnSkip20() => Skip(20);

        [MenuItem(Skip40, false, 24)]
        private static void OnSkip40() => Skip(40);

        [MenuItem(Pass40, false, 25)]
        private static void OnPass40()
        {
            PassLevel40();
            OpenStartMenu();
        }

        // The store gives a purchase back after the game's data is deleted (Gor, 25 Dec).
        [MenuItem(Bought, false, 26)]
        private static void OnBought()
        {
            PassLevel40();
            PackOwnership.GrantProduct("pack_41_80");
            OpenStartMenu();
        }

        [MenuItem(Skip50, false, 27)]
        private static void OnSkip50() => Skip(50);

        [MenuItem(Skip50, true)]
        private static bool CanSkip50() => LevelSession.Count >= 50;

        private static void Skip(int level, int stars = 2)
        {
            LeaveStory();
            SkipTo(level, stars);
            OpenStartMenu();
        }

        // Ready for MORE LEVELS (Gor, 24 Dec): what it shows depends on the Day
        // items. Forgets 41-80, so they can be loaded again every time.
        public static void PassLevel40()
        {
            LeaveStory();
            CloudLevels.ClearForTests();
            InstallDates.ClearForTests();
            InstallDates.Set(InstallDates.Game, DateTime.UtcNow);
            SkipTo(LevelSession.Count + 1);
        }

        // START plays this level next: the ones before it are passed, it and
        // the ones after are not, and the next ten were never opened. Two
        // stars in each are enough for every tenth level (StarGate).
        public static void SkipTo(int level, int stars = 2)
        {
            LevelSession.Refresh();
            PackOwnership.ClearForTests();
            PlayerPrefs.DeleteKey(OfflinePlay.StartedKey);
            var order = LevelSession.Order;
            for (int i = 0; i < order.Count; i++)
            {
                LevelSession.ClearStars(order[i]);
                if (i < level - 1) LevelSession.RecordStars(order[i], stars);
            }
            for (int block = LevelBlocks.FreeBlocks; block <= LevelBlocks.Of(Math.Max(0, level - 2)); block++) LevelUnlocks.Open(block);
            LevelSession.CurrentIndex = Math.Min(level, order.Count) - 1;
        }

        [MenuItem(NoInternet, false, 41)]
        private static void OnNoInternet()
        {
            Toggle(NoInternetKey);
            // The reminder shows once each time the game is opened; here, each time this is turned on.
            OfflineReminder.ForgetForTests();
        }

        [MenuItem(NoInternet, true)]
        private static bool CheckNoInternet() => Check(NoInternet, SessionState.GetBool(NoInternetKey, false));

        // MORE LEVELS as it will be on that day (Gor, 25 Dec). The days come from
        // release-dates.json; one without a day can't be chosen.
        [MenuItem(DayToday, false, 43)]
        private static void OnToday() => GoTo(DayToday);

        [MenuItem(DayToday, true)]
        private static bool CheckToday() => CheckDay(DayToday);

        [MenuItem(DayOut41, false, 44)]
        private static void OnOut41() => GoTo(DayOut41);

        [MenuItem(DayOut41, true)]
        private static bool CheckOut41() => CheckDay(DayOut41);

        [MenuItem(DayWeek41, false, 45)]
        private static void OnWeek41() => GoTo(DayWeek41);

        [MenuItem(DayWeek41, true)]
        private static bool CheckWeek41() => CheckDay(DayWeek41);

        [MenuItem(DayOut81, false, 46)]
        private static void OnOut81() => GoTo(DayOut81);

        [MenuItem(DayOut81, true)]
        private static bool CheckOut81() => CheckDay(DayOut81);

        private static void GoTo(string day)
        {
            SessionState.SetString(DayKey, day);
            LeaveStory();
            // MORE LEVELS shows it when opened again.
            if (EditorApplication.isPlaying) GameBootstrap.ShowMenu();
        }

        private static bool CheckDay(string day)
        {
            Menu.SetChecked(day, SessionState.GetString(DayKey, DayToday) == day);
            return DaysAhead(day).HasValue;
        }

        private static void Toggle(string key)
        {
            SessionState.SetBool(key, !SessionState.GetBool(key, false));
            Apply();
        }

        private static bool Check(string item, bool on)
        {
            Menu.SetChecked(item, on);
            return true;
        }

        // The other items are about the real levels and days.
        private static void LeaveStory()
        {
            PlayerStories.Leave();
            Apply();
        }

        public static void OpenStartMenu()
        {
            if (EditorApplication.isPlaying)
            {
                GameBootstrap.ShowMenu();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
