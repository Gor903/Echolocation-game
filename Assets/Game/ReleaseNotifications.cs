using System;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // One message on the day the next levels come out: "Levels 41-80 are
    // out!" (Gor, 23 Dec: release days only, on by default). The phone shows
    // it by itself, without a server: the game plans it from the pack list and
    // plans it again whenever the list changes. iPhones and Android 13+ first
    // ask the player, once, when MORE LEVELS first shows a release day.
    public static class ReleaseNotifications
    {
        private const string OnKey = "releaseNotifications";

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

        // Plans the message for the next release day, in place of the one planned before.
        public static void Sync()
        {
            var next = On ? PackAccess.NextRelease(CloudLevels.Remote, CloudLevels.ServerNowUtc) : null;
            if (next == null)
            {
                Service.Cancel();
                return;
            }
            var release = next.Release.Value;
            string range = PackAccess.RangeLabelAt(LevelSession.ShippedOrder.Count, new System.Collections.Generic.List<CloudPack>(CloudLevels.Remote), next.Id);
            Service.Schedule(PackAccess.NotifyAt(release, TimeZoneInfo.Local.GetUtcOffset(release)),
                Strings.Get(StringKey.Title), Strings.Format(StringKey.LevelsAreOut, range));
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
