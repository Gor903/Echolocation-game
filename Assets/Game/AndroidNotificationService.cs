#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using Unity.Notifications.Android;

namespace EchoLocation.Game
{
    public sealed class AndroidNotificationService : INotificationService
    {
        private const string Channel = "releases";
        // Added to the app by Editor/NotificationsBuildStep.
        private const string Icon = "release_star";

        public AndroidNotificationService()
        {
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel,
                Strings.Get(StringKey.NotificationChannel), Strings.Get(StringKey.NotificationChannelAbout), Importance.Default));
        }

        // Before Android 13 there is no question and this says Allowed.
        public NotificationPermission Permission
        {
            get
            {
                switch (AndroidNotificationCenter.UserPermissionToPost)
                {
                    case PermissionStatus.Allowed: return NotificationPermission.Allowed;
                    case PermissionStatus.NotRequested:
                    case PermissionStatus.RequestPending: return NotificationPermission.NotAsked;
                    default: return NotificationPermission.Blocked;
                }
            }
        }

        public void Ask(Action done) => ReleaseWatch.Run(Asking(done));

        private static IEnumerator Asking(Action done)
        {
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending) yield return null;
            done?.Invoke();
        }

        public void Schedule(int id, DateTime when, string title, string text)
        {
            var notification = new AndroidNotification(title, text, when) { SmallIcon = Icon, Color = SonarStyle.Echo, ShouldAutoCancel = true };
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, Channel, id);
        }

        public void CancelAll() => AndroidNotificationCenter.CancelAllScheduledNotifications();

        public void OpenSettings() => AndroidNotificationCenter.OpenNotificationSettings();
    }
}
#endif
