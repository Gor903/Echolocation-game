#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections;
using Unity.Notifications;
using Unity.Notifications.iOS;

namespace EchoLocation.Game
{
    public sealed class IosNotificationService : INotificationService
    {
        public IosNotificationService()
        {
            var args = NotificationCenterArgs.Default;
            args.AndroidChannelId = "releases"; // required, unused on iOS
            NotificationCenter.Initialize(args);
        }

        public NotificationPermission Permission
        {
            get
            {
                switch (iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus)
                {
                    case AuthorizationStatus.NotDetermined: return NotificationPermission.NotAsked;
                    case AuthorizationStatus.Denied: return NotificationPermission.Blocked;
                    default: return NotificationPermission.Allowed;
                }
            }
        }

        public void Ask(Action done) => ReleaseWatch.Run(Asking(done));

        private static IEnumerator Asking(Action done)
        {
            yield return NotificationCenter.RequestPermission();
            done?.Invoke();
        }

        public void Schedule(int id, DateTime when, string title, string text)
        {
            NotificationCenter.ScheduleNotification(new Notification { Identifier = id, Title = title, Text = text },
                new NotificationDateTimeSchedule(when));
        }

        public void CancelAll() => NotificationCenter.CancelAllScheduledNotifications();

        public void OpenSettings() => NotificationCenter.OpenNotificationSettings();
    }
}
#endif
