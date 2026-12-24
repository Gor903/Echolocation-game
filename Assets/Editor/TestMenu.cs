using System;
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
        private const string Skip50 = "EchoLocation/Skip to level 50 (after getting 41-80)";
        private const string NoInternet = "EchoLocation/No internet";
        private const string WeekLater = "EchoLocation/One week later";

        private const string NoInternetKey = "EchoLocation.NoInternet";
        private const string WeekLaterKey = "EchoLocation.WeekLater";
        private const string ScenePath = "Assets/Scenes/Game.unity";

        // Pressing Play reloads scripts, which would forget the check marks.
        static TestMenu()
        {
            // Unlike on a phone: Gor plays the levels in order, with their
            // padlocks, signs and stars (23 Dec).
            LevelSession.TestModeOpensLevels = false;
            // Left on by the old "Levels 41-80 are out" item.
            if (CloudLevels.TestMode) CloudLevels.TestMode = false;
            Apply();
        }

        private static void Apply()
        {
            ConnectionPrompt.DebugOffline = SessionState.GetBool(NoInternetKey, false);
            CloudLevels.DebugDayOffset = SessionState.GetBool(WeekLaterKey, false) ? 7 : 0;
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
            SessionState.EraseBool(NoInternetKey);
            SessionState.EraseBool(WeekLaterKey);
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

        [MenuItem(Skip50, false, 26)]
        private static void OnSkip50() => Skip(50);

        [MenuItem(Skip50, true)]
        private static bool CanSkip50() => LevelSession.Count >= 50;

        private static void Skip(int level, int stars = 2)
        {
            SkipTo(level, stars);
            OpenStartMenu();
        }

        // Ready for MORE LEVELS (Gor, 24 Dec): BUY, or GET LEVELS with "One week
        // later". Forgets 41-80, so they can be loaded again every time.
        public static void PassLevel40()
        {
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

        // The week after installing is over: once level 40 is passed,
        // MORE LEVELS has GET LEVELS instead of BUY.
        [MenuItem(WeekLater, false, 43)]
        private static void OnWeekLater()
        {
            Toggle(WeekLaterKey);
            // MORE LEVELS shows it when opened again.
            if (EditorApplication.isPlaying) GameBootstrap.ShowMenu();
        }

        [MenuItem(WeekLater, true)]
        private static bool CheckWeekLater() => Check(WeekLater, SessionState.GetBool(WeekLaterKey, false));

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

        private static void OpenStartMenu()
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
