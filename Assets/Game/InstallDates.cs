using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace EchoLocation.Game
{
    // The day (server time) the game and each downloaded pack first were on
    // this phone. The player's paid week for the next pack counts from it
    // (Core.PackAccess). Kept in PlayerPrefs only; installing the game again
    // starts the week again.
    public static class InstallDates
    {
        // The game itself, with levels 1-40.
        public const string Game = "game";
        private const string Key = "installDates";

        public static DateTime? Of(string id) => Read().TryGetValue(id, out var day) ? day : (DateTime?)null;

        // Keeps the first date it is given for an id.
        public static void Note(string id, DateTime utc)
        {
            if (!Of(id).HasValue) Set(id, utc);
        }

        public static void Set(string id, DateTime utc)
        {
            var all = Read();
            all[id] = utc;
            var parts = new List<string>();
            foreach (var kv in all) parts.Add(kv.Key + "=" + kv.Value.Ticks.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(Key, string.Join(",", parts));
            PlayerPrefs.Save();
        }

        public static void ClearForTests() => PlayerPrefs.DeleteKey(Key);

        private static Dictionary<string, DateTime> Read()
        {
            var all = new Dictionary<string, DateTime>();
            foreach (var part in PlayerPrefs.GetString(Key, "").Split(','))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && long.TryParse(part.Substring(eq + 1), NumberStyles.None, CultureInfo.InvariantCulture, out long ticks)
                    && ticks <= DateTime.MaxValue.Ticks)
                    all[part.Substring(0, eq)] = new DateTime(ticks, DateTimeKind.Utc);
            }
            return all;
        }
    }
}
