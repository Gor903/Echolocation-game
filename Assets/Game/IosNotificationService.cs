#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections;
using Unity.Notifications;
using Unity.Notifications.iOS;

namespace EchoLocation.Game
{
    public sealed class IosNotificationService : INotificationService
    {
        private const int Id = 1;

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

        public void Schedule(DateTime when, string title, string text)
        {
            Cancel();
            NotificationCenter.ScheduleNotification(new Notification { Identifier = Id, Title = title, Text = text },
                new NotificationDateTimeSchedule(when));
        }

        public void Cancel() => NotificationCenter.CancelScheduledNotification(Id);

        public void OpenSettings() => NotificationCenter.OpenNotificationSettings();
    }
}
#endif
