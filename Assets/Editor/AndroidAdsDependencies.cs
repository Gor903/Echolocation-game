using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace EchoLocation.EditorTools
{
    // GMA only reaches the bundle through gradle dependencies, so a build with none still succeeds and ships no ads.
    public static class AndroidAdsDependencies
    {
        public static readonly string[] RequiredArtifacts =
        {
            "com.google.android.gms:play-services-ads:",
            "com.google.android.ump:user-messaging-platform:"
        };

        public const string MainTemplatePath = "Assets/Plugins/Android/mainTemplate.gradle";
        const string AppIdMetaName = "com.google.android.gms.ads.APPLICATION_ID";
        const string PluginsAndroid = "Assets/Plugins/Android";
        static readonly string[] TemplateFiles = { "mainTemplate.gradle", "gradleTemplate.properties" };

        public static List<string> MissingArtifacts(string gradleText) =>
            RequiredArtifacts.Where(a => gradleText == null || !gradleText.Contains(a)).ToList();

        public static bool DeclaresAppId(string manifestXml)
        {
            XNamespace android = "http://schemas.android.com/apk/res/android";
            try
            {
                return XDocument.Parse(manifestXml).Descendants("meta-data").Any(e =>
                    (string)e.Attribute(android + "name") == AppIdMetaName &&
                    !string.IsNullOrWhiteSpace((string)e.Attribute(android + "value")));
            }
            catch (System.Xml.XmlException)
            {
                return false;
            }
        }

        public static void CIResolve()
        {
            string error = Resolve();
            if (error != null)
            {
                Debug.LogError($"[Echolocation] RESOLVE: {error}");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[Echolocation] RESOLVE OK");
            EditorApplication.Exit(0);
        }

        static string Resolve()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                return $"active build target is {EditorUserBuildSettings.activeBuildTarget}; launch Unity with -buildTarget Android";

            MethodInfo resolveSync = FindResolveSync();
            if (resolveSync == null)
                return "EDM not loaded: GooglePlayServices.PlayServicesResolver.ResolveSync(bool) not found";

            CopyMissingTemplates();

            bool resolved;
            try
            {
                resolved = (bool)resolveSync.Invoke(null, new object[] { true });
            }
            catch (TargetInvocationException e)
            {
                return $"ResolveSync threw {e.InnerException}";
            }
            if (!resolved)
                return "ResolveSync(true) returned false";

            AssetDatabase.Refresh();
            string gradle = File.Exists(MainTemplatePath) ? File.ReadAllText(MainTemplatePath) : null;
            List<string> missing = MissingArtifacts(gradle);
            return missing.Count == 0
                ? null
                : $"{MainTemplatePath} lacks {string.Join(", ", missing)} after resolving";
        }

        static MethodInfo FindResolveSync()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType("GooglePlayServices.PlayServicesResolver", false);
                MethodInfo method = type?.GetMethod("ResolveSync", BindingFlags.Public | BindingFlags.Static,
                    null, new[] { typeof(bool) }, null);
                if (method != null) return method;
            }
            return null;
        }

        // Unity only ships these under the Android playback engine, and EDM patches them in place.
        static void CopyMissingTemplates()
        {
            string source = Path.Combine(
                BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None),
                "Tools", "GradleTemplates");
            Directory.CreateDirectory(PluginsAndroid);
            foreach (string name in TemplateFiles)
            {
                string from = Path.Combine(source, name);
                string to = Path.Combine(PluginsAndroid, name);
                if (!File.Exists(to) && File.Exists(from)) File.Copy(from, to);
            }
            AssetDatabase.Refresh();
        }
    }
}
