using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace EchoLocation.EditorTools
{
    // Reads the finished bundle; the manifest is protobuf there, but its strings are still raw UTF-8.
    public static class AabCheck
    {
        const string ManifestEntry = "base/manifest/AndroidManifest.xml";
        const string DexPrefix = "base/dex/";
        const string DataPrefix = "base/assets/bin/Data/";
        // Unity's own foreground, the Unity logo, comes only in mdpi; ours comes in every size.
        const string IconForeground = "base/res/mipmap-xxxhdpi-v4/ic_launcher_foreground.png";
        const string TestPublisher = "ca-app-pub-3940256099942544";

        static readonly string[] ManifestMarkers =
        {
            "com.google.android.gms.ads.APPLICATION_ID",
            "com.google.android.gms.permission.AD_ID",
            "ca-app-pub-",
            "com.android.vending.BILLING"
        };

        static readonly string[] DexMarkers =
        {
            "Lcom/google/android/gms/ads/MobileAds;",
            "Lcom/google/android/ump/UserMessagingPlatform;",
            "Lcom/google/unity/ads/",
            // The Unity bridge alone references MobileAds; only the SDK itself carries its internals.
            "Lcom/google/android/gms/internal/ads/"
        };

        public static List<string> Problems(string aabPath)
        {
            var problems = new List<string>();
            if (!File.Exists(aabPath))
            {
                problems.Add($"Bundle not found at {aabPath}.");
                return problems;
            }

            using (ZipArchive zip = ZipFile.OpenRead(aabPath))
            {
                ZipArchiveEntry manifestEntry = zip.GetEntry(ManifestEntry);
                if (manifestEntry == null)
                    problems.Add($"Bundle has no {ManifestEntry}.");
                else
                {
                    string manifest = Read(manifestEntry);
                    foreach (string marker in ManifestMarkers.Where(m => !manifest.Contains(m)))
                        problems.Add($"Bundle manifest lacks {marker}.");
                    if (manifest.Contains(TestPublisher))
                        problems.Add("Bundle manifest carries Google's test AdMob id.");
                }

                var dex = new StringBuilder();
                foreach (ZipArchiveEntry entry in zip.Entries.Where(e =>
                             e.FullName.StartsWith(DexPrefix) && e.FullName.EndsWith(".dex")))
                    dex.Append(Read(entry));

                string dexText = dex.ToString();
                foreach (string marker in DexMarkers.Where(m => !dexText.Contains(m)))
                    problems.Add($"Bundle dex lacks {marker}.");

                if (!zip.Entries.Any(e => e.FullName.StartsWith(DataPrefix) && Read(e).Contains(BillingStoreBuildStep.Content)))
                    problems.Add("Bundle does not choose Google Play as its store (BillingMode.json); purchases would go to Unity's fake store.");

                if (zip.GetEntry(IconForeground) == null)
                    problems.Add($"Bundle has no {IconForeground}; the app icon would show the Unity logo.");
            }

            return problems;
        }

        // Latin1 maps every byte to one char, so ASCII markers survive in binary data.
        static string Read(ZipArchiveEntry entry)
        {
            using (Stream stream = entry.Open())
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                return Encoding.GetEncoding("ISO-8859-1").GetString(buffer.ToArray());
            }
        }
    }
}
