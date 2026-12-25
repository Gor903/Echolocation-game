using Unity.Notifications;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EchoLocation.EditorTools
{
    // The notification package's project settings, set by each build.
    public sealed class NotificationsBuildStep : IPreprocessBuildWithReport
    {
        // Android draws the small icon in one colour from its alpha, so it can't be the app icon.
        const string IconPath = "Assets/Icons/notification-waves.png";
        const string IconId = "release_star"; // AndroidNotificationService

        public int callbackOrder => -10;

        public void OnPreprocessBuild(BuildReport report)
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) throw new BuildFailedException($"{IconPath} is missing.");

            // A planned message outlives a restart of the phone.
            NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
            NotificationSettings.AndroidSettings.ClearDrawableResources();
            NotificationSettings.AndroidSettings.AddDrawableResource(IconId, icon, NotificationIconType.Small);
            // MORE LEVELS asks, not the first launch.
            NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;
        }
    }
}
