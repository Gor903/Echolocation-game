using NUnit.Framework;
using EchoLocation.EditorTools;

namespace EchoLocation.Tests
{
    // An .aab without the ads libraries still builds, so the gradle template and manifest are checked as text.
    public class AndroidAdsDependenciesTests
    {
        const string Both =
            "dependencies {\n" +
            "    // Android Resolver Dependencies Start\n" +
            "    implementation 'com.google.android.gms:play-services-ads:24.0.0'\n" +
            "    implementation 'com.google.android.ump:user-messaging-platform:3.0.0'\n" +
            "    // Android Resolver Dependencies End\n" +
            "}\n";

        const string AppIdKey = "com.google.android.gms.ads.APPLICATION_ID";

        static string Manifest(string value) =>
            "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><application>" +
            $"<meta-data android:name=\"{AppIdKey}\" android:value=\"{value}\"/>" +
            "</application></manifest>";

        [Test]
        public void BothArtifactsPresent_NothingMissing()
        {
            Assert.IsEmpty(AndroidAdsDependencies.MissingArtifacts(Both));
        }

        [Test]
        public void UnityDefaultTemplateWithDepsPlaceholder_ReportsBoth()
        {
            string template = "dependencies {\n    implementation fileTree(dir: 'libs', include: ['*.jar'])\n**DEPS**}\n";

            Assert.AreEqual(AndroidAdsDependencies.RequiredArtifacts,
                AndroidAdsDependencies.MissingArtifacts(template));
        }

        [Test]
        public void MissingUmp_ReportsOnlyUmp()
        {
            string text = Both.Replace("com.google.android.ump:user-messaging-platform:", "other:lib:");

            CollectionAssert.AreEqual(new[] { "com.google.android.ump:user-messaging-platform:" },
                AndroidAdsDependencies.MissingArtifacts(text));
        }

        [Test]
        public void ManifestWithAppId_Detected()
        {
            Assert.IsTrue(AndroidAdsDependencies.DeclaresAppId(Manifest("ca-app-pub-1~2")));
        }

        [Test]
        public void ManifestWithoutAppId_NotDetected()
        {
            Assert.IsFalse(AndroidAdsDependencies.DeclaresAppId(
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><application/></manifest>"));
        }

        [Test]
        public void ManifestWithBlankAppId_NotDetected()
        {
            Assert.IsFalse(AndroidAdsDependencies.DeclaresAppId(Manifest("  ")));
        }
    }
}
