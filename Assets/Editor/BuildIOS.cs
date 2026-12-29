using System;
using System.Collections.Generic;
using System.IO;
using EchoLocation.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace EchoLocation.EditorTools
{
    // Exports the Xcode project. ECHOLOCATION_IOS_SIMULATOR=1 exports a simulator
    // build with Google's test ads; without it, a device build that needs live ad IDs.
    public static class BuildIOS
    {
        const string ApplicationId = "com.gor903.echolocation";
        const string IconPath = "Assets/Icons/ios-icon-1024.png";
        const string EnvSimulator = "ECHOLOCATION_IOS_SIMULATOR";
        const string EnvOutput = "ECHOLOCATION_IOS_OUTPUT";
        // TestFlight refuses a build number it has seen; CI passes its run number.
        const string EnvBuildNumber = "ECHOLOCATION_IOS_BUILD";

        public static void CIExport() => EditorApplication.Exit(Export() ? 0 : 1);

        static bool Export()
        {
            bool simulator = Environment.GetEnvironmentVariable(EnvSimulator) == "1";
            string output = Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(output)) output = ".artifacts/builds/ios";

            Apply(simulator);

            List<string> problems = Verify(simulator);
            if (problems.Count > 0)
            {
                Debug.LogError("Echolocation iOS preflight:\n  - " + string.Join("\n  - ", problems));
                return false;
            }

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = output,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"Echolocation iOS: build {report.summary.result}, {report.summary.totalErrors} error(s)");
                return false;
            }

            return DeclareEncryption(output);
        }

        static void Apply(bool simulator)
        {
            NamedBuildTarget ios = NamedBuildTarget.iOS;
            PlayerSettings.companyName = "Gor903";
            PlayerSettings.productName = "Echolocation";
            PlayerSettings.SetApplicationIdentifier(ios, ApplicationId);
            PlayerSettings.bundleVersion = "1.0";

            string number = Environment.GetEnvironmentVariable(EnvBuildNumber);
            if (!string.IsNullOrEmpty(number)) PlayerSettings.iOS.buildNumber = number;

            PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            // A landscape-only app on iPad is refused at upload unless it asks for the full screen.
            PlayerSettings.iOS.requiresFullScreen = true;
            // Both landscapes: an iPad or a foldable held the other way must not show the game upside down.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.development = false;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(ios))
                {
                    PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(ios, kind);
                    foreach (PlatformIcon slot in slots) slot.SetTextures(icon);
                    PlayerSettings.SetPlatformIcons(ios, kind, slots);
                }

            AssetDatabase.SaveAssets();
        }

        static List<string> Verify(bool simulator)
        {
            var problems = new List<string>();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                problems.Add($"editor scripts are compiled for {EditorUserBuildSettings.activeBuildTarget}; launch Unity with -buildTarget iOS");

            // Test IDs in a store build would serve no paid ads.
            if (!simulator && !AdSettings.HasLiveIds(Environment.GetEnvironmentVariable, AdSettings.IosVars))
                problems.Add($"AdMob iOS IDs are not set: {string.Join(", ", AdSettings.IosVars)}");

            if (!File.Exists(IconPath))
                problems.Add($"icon missing at {IconPath}");

            return problems;
        }

        // The game only uses the system's HTTPS; without this key every upload waits for an answer by hand.
        static bool DeclareEncryption(string output)
        {
#if UNITY_IOS
            string path = Path.Combine(output, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(path);
            return true;
#else
            return false;
#endif
        }
    }
}
