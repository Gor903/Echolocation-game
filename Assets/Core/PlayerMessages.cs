using System;
using System.Collections.Generic;

namespace EchoLocation.Core
{
    // A notification Gor writes in the cloud (25 Dec), for the days he chooses.
    public sealed class PlayerMessage
    {
        public string Text;
        // The player's own calendar days, both included.
        public DateTime First, Last;
        public int EveryDays = 1;
        public int Hour = PlayerMessages.DefaultHour;
        // Only for games with a lower version code; 0 is everyone.
        public int OlderThan;
    }

    // Reads cloud/levels/messages.json and works out what a phone should plan.
    public static class PlayerMessages
    {
        public const int FormatVersion = 1;
        public const int DefaultHour = 18;
        // An iPhone keeps 64 planned notifications for a game; the other messages need some.
        public const int MostPlanned = 30;

        public static List<PlayerMessage> Parse(string json, string where = "messages")
        {
            object root;
            try
            {
                root = JsonLite.Parse(json);
            }
            catch (JsonParseException e)
            {
                throw new LevelFormatException($"{where}: {e.Message}");
            }
            var obj = root as Dictionary<string, object>;
            if (obj == null) throw new LevelFormatException($"{where}: must be one {{ ... }} object");
            if (obj.TryGetValue("format", out var f) && f is double fd && fd > FormatVersion)
                throw new LevelFormatException($"{where}: format {fd} is newer than this game understands");
            if (!obj.TryGetValue("messages", out var raw) || !(raw is List<object> list))
                throw new LevelFormatException($"{where}: \"messages\" list is missing");

            var result = new List<PlayerMessage>();
            foreach (var item in list)
            {
                var m = item as Dictionary<string, object>;
                if (m == null) throw new LevelFormatException($"{where}: each message must be a {{ ... }} object");
                var message = new PlayerMessage { Text = m.TryGetValue("text", out var t) ? t as string : null };
                if (string.IsNullOrWhiteSpace(message.Text)) throw new LevelFormatException($"{where}: a message has no \"text\"");
                message.First = Day(m, "first", null, message.Text, where);
                message.Last = Day(m, "last", message.First, message.Text, where);
                if (message.Last < message.First) throw new LevelFormatException($"{where}: \"{message.Text}\" ends before it starts");
                message.EveryDays = Whole(m, "everyDays", 1, 1, 365, message.Text, where);
                message.Hour = Whole(m, "hour", DefaultHour, 0, 23, message.Text, where);
                message.OlderThan = Whole(m, "olderThan", 0, 1, int.MaxValue, message.Text, where);
                result.Add(message);
            }
            return result;
        }

        // Every showing still to come for this game, the soonest first. `now` is the phone's local time.
        public static List<(DateTime When, string Text)> Plan(IEnumerable<PlayerMessage> messages, DateTime now, int versionCode)
        {
            var result = new List<(DateTime When, string Text)>();
            foreach (var message in messages)
            {
                // A game that doesn't know its version is not told to update.
                if (message.OlderThan > 0 && (versionCode <= 0 || versionCode >= message.OlderThan)) continue;
                int count = 0;
                for (var day = message.First; day <= message.Last && count < MostPlanned; day = day.AddDays(message.EveryDays))
                {
                    var when = day.AddHours(message.Hour);
                    if (when <= now) continue;
                    result.Add((when, message.Text));
                    count++;
                }
            }
            result.Sort((a, b) => a.When.CompareTo(b.When));
            if (result.Count > MostPlanned) result.RemoveRange(MostPlanned, result.Count - MostPlanned);
            return result;
        }

        private static DateTime Day(Dictionary<string, object> m, string key, DateTime? missing, string text, string where)
        {
            if (!m.TryGetValue(key, out var value) && missing.HasValue) return missing.Value;
            if (!(value is string s) || !CloudIndex.TryParseDay(s, out var day))
                throw new LevelFormatException($"{where}: \"{text}\": \"{key}\" must be a \"YYYY-MM-DD\" date");
            return DateTime.SpecifyKind(day, DateTimeKind.Unspecified);
        }

        private static int Whole(Dictionary<string, object> m, string key, int missing, int least, int most, string text, string where)
        {
            if (!m.TryGetValue(key, out var value)) return missing;
            if (!(value is double d) || d != Math.Floor(d) || d < least || d > most)
                throw new LevelFormatException($"{where}: \"{text}\": \"{key}\" must be a whole number from {least} to {most}");
            return (int)d;
        }
    }
}
