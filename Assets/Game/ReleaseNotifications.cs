using System;
using System.Collections.Generic;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Messages 14, 7, 3 and 1 days before the next levels come out, and on the
    // day: "Levels 41-80 are out!" (Gor, 24 Dec; on by default). The phone
    // shows them by itself, without a server: the game plans them from the pack
    // list and plans them again whenever the list changes. A "come
    // back" message too (Gor, 24 Dec), every three days without playing;
    // leaving the game plans them again. And the messages Gor writes in the
    // cloud (25 Dec, CloudMessages). iPhones and Android 13+ first
    // ask the player, once, when MORE LEVELS first shows a release
    // day, or on the start menu after five levels.
    public static class ReleaseNotifications
    {
        private const string OnKey = "releaseNotifications";
        private const int AskAfterLevels = 5;
        // The phone needs them planned ahead, so they stop after a month.
        private const int ComeBackEveryDays = 3;
        private const int ComeBackLastDay = 30;
        private const int ComeBackHour = 18;
        private const int FirstComeBackId = 10;
        private const int FirstCloudId = 100;

        private static INotificationService _service;

        public static INotificationService Service
        {
            get
            {
                if (_service != null) return _service;
#if UNITY_ANDROID && !UNITY_EDITOR
                _service = new AndroidNotificationService();
#elif UNITY_IOS && !UNITY_EDITOR
                _service = new IosNotificationService();
#else
                _service = new NullNotificationService();
#endif
                return _service;
            }
            set => _service = value; // tests
        }

        // What the player chose in Settings.
        public static bool On
        {
            get => PlayerPrefs.GetInt(OnKey, 1) != 0;
            private set
            {
                PlayerPrefs.SetInt(OnKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private static bool ShownOn => On && Service.Permission != NotificationPermission.Blocked;

        public static string Label =>
            $"{Strings.Get(StringKey.Notifications)}: {Strings.Get(ShownOn ? StringKey.SwitchOn : StringKey.SwitchOff)}";

        // Plans every message, in place of the ones planned before.
        public static void Sync()
        {
            Service.CancelAll();
            if (!On) return;
            var taken = new HashSet<DateTime>();
            PlanRelease(taken);
            PlanCloud(taken);
            PlanComeBack(taken);
        }

        private static void PlanRelease(HashSet<DateTime> taken)
        {
            var next = PackAccess.NextRelease(CloudLevels.Remote, CloudLevels.ServerNowUtc);
            if (next == null) return;
            var release = next.Release.Value;
            string range = PackAccess.RangeLabelAt(LevelSession.ShippedOrder.Count, new List<CloudPack>(CloudLevels.Remote), next.Id);
            var day = PackAccess.NotifyAt(release, TimeZoneInfo.Local.GetUtcOffset(release));
            for (int i = 0; i < PackAccess.MessageDays.Length; i++)
            {
                int days = PackAccess.MessageDays[i];
                var when = day.AddDays(-days);
                // The game learned the day too late for this one.
                if (when <= DateTime.Now) continue;
                string text = days == 0 ? Strings.Format(StringKey.LevelsAreOut, range)
                    : days == 1 ? Strings.Get(StringKey.LevelsOutTomorrow)
                    : Strings.Format(StringKey.LevelsOutInDays, days);
                Service.Schedule(i + 1, when, Strings.Get(StringKey.Title), text);
                taken.Add(when.Date);
            }
        }

        // The messages Gor writes in the cloud, on the days he chose.
        private static void PlanCloud(HashSet<DateTime> taken)
        {
            int id = FirstCloudId;
            foreach (var (when, text) in CloudMessages.Planned(DateTime.Now))
            {
                Service.Schedule(id++, when, Strings.Get(StringKey.Title), text);
                taken.Add(when.Date);
            }
        }

        // Not on a day that already has a message, and not for someone with no level left to play.
        private static void PlanComeBack(HashSet<DateTime> taken)
        {
            int passed = LevelSession.PassedInARow();
            if (passed >= LevelSession.Count) return;
            for (int days = ComeBackEveryDays; days <= ComeBackLastDay; days += ComeBackEveryDays)
            {
                var day = DateTime.Now.Date.AddDays(days);
                if (taken.Contains(day)) continue;
                Service.Schedule(FirstComeBackId + days, day.AddHours(ComeBackHour), Strings.Get(StringKey.Title), Strings.Format(StringKey.ComeBack, passed + 1));
            }
        }

        // The start menu: someone who has played a little may like a reminder.
        public static void AskAfterPlaying()
        {
            if (On && Service.Permission == NotificationPermission.NotAsked && LevelSession.PassedInARow() >= AskAfterLevels) Service.Ask(Sync);
        }

        // The phone's own question, the first time a release day is on screen.
        public static void AskOnce()
        {
            if (!On || Service.Permission != NotificationPermission.NotAsked) return;
            if (PackAccess.NextRelease(CloudLevels.Remote, CloudLevels.ServerNowUtc) == null) return;
            Service.Ask(Sync);
        }

        // The Settings button. `changed` runs when the label may read differently.
        public static void Toggle(Action changed)
        {
            On = !ShownOn;
            Sync();
            if (On && Service.Permission == NotificationPermission.NotAsked)
            {
                Service.Ask(() =>
                {
                    Sync();
                    changed?.Invoke();
                });
            }
            // After a no, only the phone's settings can allow them.
            else if (On && Service.Permission == NotificationPermission.Blocked) Service.OpenSettings();
            changed?.Invoke();
        }

        public static void ClearForTests() => PlayerPrefs.DeleteKey(OnKey);
    }
}
