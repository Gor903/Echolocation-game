using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // Puts the game into a StoryStep: a pretend cloud and a pretend phone in
    // Library (never in the project, a build or online), the day, the store
    // and the ads. The packs after 41-80 are copies of it.
    public static class PlayerStories
    {
        private const string Key = "EchoLocation.Story";
        private const int PackSize = 40;
        private const int CutOffAt = 60;

        public static readonly StoryStore Store = new StoryStore();
        public static readonly StoryAds Ads = new StoryAds();

        private static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "PlayerStories"));
        private static string Cloud => Path.Combine(Folder, "cloud");
        private static string Phone => Path.Combine(Folder, "phone");

        // The story and step being played, or null.
        public static (int Story, int Step)? Current
        {
            get
            {
                int n = SessionState.GetInt(Key, -1);
                return n < 0 ? ((int, int)?)null : (n / 100, n % 100);
            }
            private set => SessionState.SetInt(Key, value.HasValue ? value.Value.Story * 100 + value.Value.Step : -1);
        }

        public static StoryStep CurrentStep => Current is (int story, int step) ? StoryList.All[story].Steps[step] : null;

        // `keepScreen`: the game is running and only the cloud changes.
        public static void Begin(int story, int step, bool keepScreen = false)
        {
            Current = (story, step);
            var s = CurrentStep;
            WriteCloud(s);
            if (keepScreen)
            {
                Apply();
                return;
            }
            WritePhone(s);
            Apply();
            WritePlayer(s);
        }

        // Back to the real files and phone. What the player had stays as the story left it.
        public static void Leave()
        {
            if (Current == null) return;
            Current = null;
            CloudLevels.BaseUrlOverride = null;
            CloudLevels.Dir = null;
            CloudLevels.DebugLostAt = null;
            Monetization.Override(null, null);
            if (Application.isPlaying) Monetization.Init();
            LevelSession.Refresh();
        }

        // From the window: the list of stories again, and a clean start.
        public static void Stop()
        {
            Leave();
            TestMenu.ClearEverything();
            if (EditorApplication.isPlaying) GameBootstrap.ShowMenu();
        }

        // Also after the script reload that pressing Play causes (TestMenu.Apply).
        public static void Apply()
        {
            var s = CurrentStep;
            if (s == null) return;
            CloudLevels.BaseUrlOverride = new Uri(Cloud + Path.DirectorySeparatorChar).AbsoluteUri;
            if (CloudLevels.Dir != Phone) CloudLevels.Dir = Phone;
            CloudLevels.DebugDayOffset = (Date(s.Day) - DateTime.UtcNow.Date).Days;
            CloudLevels.DebugLostAt = s.CutOff ? Originals()[CutOffAt - 41] + ".json" : null;
            Store.Outcome = s.Payment;
            Ads.Outcome = s.Ad;
            Monetization.Override(Ads, Store);
        }

        public static DateTime Date(string day) =>
            DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

        public static string RangeOf(int pack) => $"{41 + pack * PackSize}-{80 + pack * PackSize}";

        private static string LevelId(int pack, string original) =>
            pack == 0 ? original : $"{int.Parse(original.Substring(0, 2), CultureInfo.InvariantCulture) + pack * PackSize}-test";

        private static List<string> Originals()
        {
            var packs = CloudIndex.Parse(File.ReadAllText(Path.Combine(Project, CloudLevels.IndexFile)));
            return packs[0].Levels;
        }

        private static string Project => Path.Combine(Application.dataPath, "..", "cloud", "levels");

        private static CloudPack Pack(int pack, string day) => new CloudPack
        {
            Id = "pack-" + RangeOf(pack),
            Product = "pack_" + RangeOf(pack).Replace('-', '_'),
            Size = PackSize,
            Release = day == null ? (DateTime?)null : Date(day),
            Levels = Originals().ConvertAll(id => LevelId(pack, id)),
        };

        private static void WriteCloud(StoryStep s)
        {
            Empty(Cloud);
            var packs = new List<CloudPack>();
            var dates = new List<string>();
            for (int i = 0; i < s.Days.Length; i++)
            {
                var pack = Pack(i, s.Days[i]);
                dates.Add($"\"{RangeOf(i)}\": \"{s.Days[i] ?? "soon"}\"");
                pack.Release = null;
                if (s.Days[i] == null || s.LevelsMissing) pack.Levels.Clear();
                else CopyLevels(i, Cloud);
                if (i == 0 && s.NeedsNewerGame) pack.Format = LevelData.FormatVersion + 1;
                if (i == 0 && s.FixedPack) pack.Version++;
                packs.Add(pack);
            }
            File.WriteAllText(Path.Combine(Cloud, CloudLevels.IndexFile), CloudIndex.Write(packs));
            File.WriteAllText(Path.Combine(Cloud, CloudLevels.DatesFile),
                s.BrokenDates ? "{ \"dates\": { \"41-80\": \"15 Jan\" } }" : "{ \"format\": 1, \"dates\": { " + string.Join(", ", dates) + " } }");

            var ids = Originals();
            if (s.BrokenLevel) File.WriteAllText(LevelFile(Cloud, ids[4]), "{ \"name\": ");
            if (s.FixedPack)
            {
                string file = LevelFile(Cloud, ids[0]);
                File.WriteAllText(file, new Regex("\"name\": \"[^\"]*\"").Replace(File.ReadAllText(file), "\"name\": \"Fixed level\"", 1));
            }
        }

        private static void WritePhone(StoryStep s)
        {
            Empty(Phone);
            var packs = new List<CloudPack>();
            for (int i = 0; i < s.Loaded.Length; i++)
            {
                packs.Add(Pack(i, s.Days[i]));
                CopyLevels(i, Phone);
            }
            if (packs.Count > 0) File.WriteAllText(Path.Combine(Phone, "installed.json"), CloudIndex.Write(packs));
            CloudLevels.Dir = Phone; // forgets what it had read
        }

        private static void WritePlayer(StoryStep s)
        {
            // It happens once on a phone, and would take back the ads watched below.
            LevelUnlocks.AskAgainOnce();
            for (int i = 0; i < StoryPacks; i++)
                foreach (var id in Originals()) LevelSession.ClearStars(LevelId(i, id));
            TestMenu.SkipTo(s.Passed + 1);
            for (int i = 0; i < s.Bought; i++) PackOwnership.GrantProduct(Pack(i, null).Product);
            InstallDates.ClearForTests();
            InstallDates.Set(InstallDates.Game, Date(s.Joined));
            for (int i = 0; i < s.Loaded.Length; i++) InstallDates.Set("pack-" + RangeOf(i), Date(s.Loaded[i]));
            TestMenu.SetOffline(s.Offline);
        }

        private const int StoryPacks = 5;

        private static void CopyLevels(int pack, string to)
        {
            foreach (var id in Originals()) File.Copy(LevelFile(Project, id), LevelFile(to, LevelId(pack, id)));
        }

        private static string LevelFile(string folder, string id) => Path.Combine(folder, id + ".json");

        private static void Empty(string folder)
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
        }
    }
}
