using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace EchoLocation.EditorTools
{
    // Unity IAP sells through its fake store on a phone unless this file is in the build. The package writes it
    // in a delayed editor call that never runs in a batch build, so version 13 gave the pack away for free.
    public sealed class BillingStoreBuildStep : IPreprocessBuildWithReport
    {
        public const string Content = "{\"androidStore\":\"GooglePlay\"}";
        const string FilePath = "Assets/Resources/BillingMode.json";

        public int callbackOrder => -10;

        public void OnPreprocessBuild(BuildReport report)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, Content);
            AssetDatabase.ImportAsset(FilePath);
        }
    }
}
