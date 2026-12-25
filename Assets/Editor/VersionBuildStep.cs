using System.IO;
using EchoLocation.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace EchoLocation.EditorTools
{
    // Tells the built game its version code (GameVersion), for messages meant for older games.
    public sealed class VersionBuildStep : IPreprocessBuildWithReport
    {
        const string FilePath = "Assets/Resources/" + GameVersion.ResourceName + ".txt";

        public int callbackOrder => -10;

        public void OnPreprocessBuild(BuildReport report)
        {
            File.WriteAllText(FilePath, PlayerSettings.Android.bundleVersionCode.ToString());
            AssetDatabase.ImportAsset(FilePath);
        }
    }
}
