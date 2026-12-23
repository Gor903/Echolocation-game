using System;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Ten levels can be played without internet; the next ten need it (Gor,
    // 23 Dec). A block of ten (Core.LevelBlocks) is started once with a
    // connection and then plays offline for good; 1-10 always do.
    // It looks at the phone's connection, not at the game's own server: if
    // that is down, players can still play.
    public static class OfflinePlay
    {
        public const string StartedKey = "blocksStartedOnline";

        // Test machines may have no network of their own, so there only DebugOffline counts.
        public static bool IsOffline => ConnectionPrompt.DebugOffline || (!TestRun.Is && !ConnectionPrompt.HasInternet);

        public static bool CanStart(int index) => !IsOffline || WasStarted(LevelBlocks.Of(index));

        // Runs `play`, or asks to connect first. `parent` and `template` are for the popup.
        public static void Start(int index, RectTransform parent, Button template, Action play)
        {
            if (!CanStart(index))
            {
                ConnectionPrompt.Show(parent, template, () => Start(index, parent, template, play));
                return;
            }
            int block = LevelBlocks.Of(index);
            if (!WasStarted(block))
            {
                string started = PlayerPrefs.GetString(StartedKey, "");
                PlayerPrefs.SetString(StartedKey, started.Length == 0 ? $"{block}" : $"{started},{block}");
                PlayerPrefs.Save();
            }
            play();
        }

        private static bool WasStarted(int block)
        {
            if (block == 0) return true;
            // Players from before this rule.
            int first = LevelBlocks.FirstLevel(block);
            for (int i = first; i < first + LevelBlocks.Size; i++)
                if (LevelSession.IsPassed(i)) return true;
            return Array.IndexOf(PlayerPrefs.GetString(StartedKey, "").Split(','), $"{block}") >= 0;
        }
    }
}
