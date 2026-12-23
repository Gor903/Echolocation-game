using UnityEditor;
using UnityEngine;
using EchoLocation.Core;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // Editor-only shortcuts for trying the downloaded level packs without
    // playing all 40 levels (Gor, 18 Dec). Menu: EchoLocation > Cloud levels.
    public static class CloudLevelsTestMenu
    {
        // The ad step (Gor, 22 Dec): levels 1-20 passed and nothing after them,
        // so START, row 21-30 and NEXT LEVEL after level 20 play the ad.
        [MenuItem("EchoLocation/Ad unlock/Ready for the 21-30 ad (levels 1-20 passed)")]
        public static void ReadyFor21() => PassFirst(20);

        [MenuItem("EchoLocation/Ad unlock/Ready for the 31-40 ad (levels 1-30 passed)")]
        public static void ReadyFor31() => PassFirst(30);

        private static void PassFirst(int levels)
        {
            LevelSession.Refresh();
            PackOwnership.ClearForTests();
            var order = LevelSession.Order;
            for (int i = 0; i < order.Count; i++)
            {
                if (i < levels) LevelSession.RecordStars(order[i], 1);
                else LevelSession.ClearStars(order[i]);
            }
            for (int block = LevelBlocks.FreeBlocks; block < LevelBlocks.Of(levels); block++) LevelUnlocks.Open(block);
            LevelSession.CurrentIndex = levels - 1;
            Debug.Log($"Ad unlock test: levels 1-{levels} passed, level {levels + 1} needs its ad. Press Play, then START.");
        }

        // What the pretend ad does in the editor, until scripts reload.
        [MenuItem("EchoLocation/Ad unlock/Pretend: ad watched to the end")]
        public static void AdWatched() => Pretend(AdOutcome.Earned, false);

        [MenuItem("EchoLocation/Ad unlock/Pretend: ad closed early")]
        public static void AdClosed() => Pretend(AdOutcome.Dismissed, false);

        [MenuItem("EchoLocation/Ad unlock/Pretend: no ad, online")]
        public static void NoAd() => Pretend(AdOutcome.Unavailable, false);

        [MenuItem("EchoLocation/Ad unlock/Pretend: offline")]
        public static void Offline() => Pretend(AdOutcome.Unavailable, true);

        private static void Pretend(AdOutcome outcome, bool offline)
        {
            NullAdService.EditorOutcome = outcome;
            ConnectionPrompt.DebugOffline = offline;
            Debug.Log($"Ad unlock test: the pretend ad ends as {outcome}, the game is {(offline ? "offline" : "online")}.");
        }

        // One star on every level the game has, so the last one is
        // reached: MORE LEVELS shows in the level select, and START plays
        // the last level, whose NEXT LEVEL button becomes MORE LEVELS.
        [MenuItem("EchoLocation/Cloud levels/Pass all levels except the last")]
        public static void PassAllButLast()
        {
            LevelSession.Refresh();
            var order = LevelSession.Order;
            for (int block = LevelBlocks.FreeBlocks; block <= LevelBlocks.Of(order.Count - 1); block++) LevelUnlocks.Open(block);
            for (int i = 0; i < order.Count - 1; i++) LevelSession.RecordStars(order[i], 1);
            LevelSession.CurrentIndex = order.Count - 1;
            Debug.Log($"Cloud levels test: levels 1-{order.Count - 1} passed; level {order.Count} is next.");
        }

        // Forget downloaded packs (they download again on MORE LEVELS) and the
        // install days, so the player's week for 41-80 starts again.
        [MenuItem("EchoLocation/Cloud levels/Delete downloaded levels")]
        public static void DeleteDownloaded()
        {
            CloudLevels.ClearForTests();
            InstallDates.ClearForTests();
            Debug.Log("Cloud levels test: downloaded levels deleted from " + CloudLevels.Dir);
        }
    
        // Paid packs (Gor, 19 Dec): move the pack clock to try early access
        // (BUY, the editor's fake store) and then the free download (an ad opens
        // each ten levels). Resets when Unity reloads scripts.
        [MenuItem("EchoLocation/Cloud levels/Packs: pretend 7 days later")]
        public static void SevenDaysLater() => ShiftDays(7);

        [MenuItem("EchoLocation/Cloud levels/Packs: pretend 1 day later")]
        public static void OneDayLater() => ShiftDays(1);

        [MenuItem("EchoLocation/Cloud levels/Packs: back to today")]
        public static void BackToToday() => ShiftDays(-CloudLevels.DebugDayOffset);

        [MenuItem("EchoLocation/Cloud levels/Packs: forget everything bought or opened with an ad")]
        public static void ForgetUnlocks()
        {
            PackOwnership.ClearForTests();
            Debug.Log("Cloud levels test: nothing is bought or opened with an ad now (downloaded ones stay; delete them too to see the offer).");
        }

        private static void ShiftDays(int days)
        {
            CloudLevels.DebugDayOffset += days;
            Debug.Log($"Cloud levels test: pack clock is {CloudLevels.DebugDayOffset} days ahead ({CloudLevels.ServerNowUtc:yyyy-MM-dd}).");
        }
    }
}
