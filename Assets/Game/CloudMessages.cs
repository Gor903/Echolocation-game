using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // The phone's copy of messages.json (Core.PlayerMessages), refreshed when
    // the game opens. Shown only as notifications, never inside the game (Gor, 25 Dec).
    public static class CloudMessages
    {
        public const string FileName = "messages.json";

        private static string Kept => Path.Combine(CloudLevels.Dir, "remote-messages.json");

        // No answer or a broken file: the old copy stays.
        public static void Check(Action done = null) =>
            CloudLevels.GetText(FileName, text =>
            {
                if (text != null && Keep(text)) ReleaseNotifications.Sync();
                done?.Invoke();
            });

        private static bool Keep(string text)
        {
            try
            {
                PlayerMessages.Parse(text, "cloud " + FileName);
                Directory.CreateDirectory(CloudLevels.Dir);
                File.WriteAllText(Kept, text);
                return true;
            }
            catch (Exception e) when (e is LevelFormatException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Cloud messages: " + e.Message);
                return false;
            }
        }

        public static List<(DateTime When, string Text)> Planned(DateTime now)
        {
            try
            {
                if (File.Exists(Kept)) return PlayerMessages.Plan(PlayerMessages.Parse(File.ReadAllText(Kept)), now, GameVersion.Code);
            }
            catch (Exception e) when (e is LevelFormatException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Cloud messages: " + e.Message);
            }
            return new List<(DateTime When, string Text)>();
        }
    }
}
