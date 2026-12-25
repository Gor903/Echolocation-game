using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using EchoLocation.EditorTools;

namespace EchoLocation.Tests
{
    // A bundle that built fine can still carry no ads; the artifact itself is the only proof.
    public class AabCheckTests
    {
        const string ManifestEntry = "base/manifest/AndroidManifest.xml";
        const string DexEntry = "base/dex/classes.dex";
        const string LiveManifest =
            "com.google.android.gms.ads.APPLICATION_ID ca-app-pub-1111111111111111~2222222222 " +
            "com.google.android.gms.permission.AD_ID com.android.vending.BILLING";
        const string FullDex =
            "Lcom/google/android/gms/ads/MobileAds; Lcom/google/android/ump/UserMessagingPlatform; Lcom/google/unity/ads/ Lcom/google/android/gms/internal/ads/zza;";

        const string StoreEntry = "base/assets/bin/Data/0a1b2c";
        const string PlayStore = "BillingMode {\"androidStore\":\"GooglePlay\"}";

        const string IconEntry = "base/res/mipmap-xxxhdpi-v4/ic_launcher_foreground.png";

        string _path;

        [SetUp]
        public void SetUp() => _path = Path.Combine(Path.GetTempPath(), $"aabcheck-{Path.GetRandomFileName()}.aab");

        [TearDown]
        public void TearDown() { if (File.Exists(_path)) File.Delete(_path); }

        void Write(params (string name, string content)[] entries)
        {
            using (var zip = ZipFile.Open(_path, ZipArchiveMode.Create))
                foreach (var (name, content) in entries)
                    using (var stream = zip.CreateEntry(name).Open())
                    {
                        byte[] bytes = Encoding.UTF8.GetBytes(content);
                        stream.Write(bytes, 0, bytes.Length);
                    }
        }

        [Test]
        public void AllPresent_NoProblems()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry, FullDex), (StoreEntry, PlayStore), (IconEntry, "png"));

            Assert.IsEmpty(AabCheck.Problems(_path));
        }

        [Test]
        public void NoStoreChoice_ReportsFakeStore()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry, FullDex));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("fake store"));
        }

        [Test]
        public void NoIconForeground_ReportsUnityLogo()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry, FullDex), (StoreEntry, PlayStore));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("Unity logo"));
        }

        [Test]
        public void NoGmaDex_ReportsMobileAds()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry, "Lcom/unity3d/player/UnityPlayer;"));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("MobileAds"));
        }

        [Test]
        public void BridgeWithoutSdk_ReportsSdkInternals()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry,
                "Lcom/google/android/gms/ads/MobileAds; Lcom/google/android/ump/UserMessagingPlatform; Lcom/google/unity/ads/Banner;"));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("gms/internal/ads"));
        }

        [Test]
        public void NoBillingPermission_ReportsBilling()
        {
            Write((ManifestEntry, LiveManifest.Replace("com.android.vending.BILLING", "")), (DexEntry, FullDex));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("BILLING"));
        }

        [Test]
        public void NoAppIdMeta_ReportsAppId()
        {
            Write((ManifestEntry, "com.google.android.gms.permission.AD_ID ca-app-pub-1~2"), (DexEntry, FullDex));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("APPLICATION_ID"));
        }

        [Test]
        public void TestPublisherId_Reported()
        {
            Write((ManifestEntry, LiveManifest + " ca-app-pub-3940256099942544~3347511713"), (DexEntry, FullDex));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("test"));
        }

        [Test]
        public void MissingManifestEntry_Reported()
        {
            Write((DexEntry, FullDex));

            Assert.That(string.Join("\n", AabCheck.Problems(_path)), Does.Contain("AndroidManifest.xml"));
        }
    }
}
