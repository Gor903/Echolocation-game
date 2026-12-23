using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Which blocks of ten levels are open (Core.LevelBlocks): 1-20 always,
    // later ones once their ad was watched, and all of a downloaded pack for
    // a player who bought it.
    public static class LevelUnlocks
    {
        private const string AdsForAllKey = "blocks.adsForAll";

        public static bool IsOpen(int block)
        {
            if (LevelBlocks.IsFree(block) || PackOwnership.OwnsBlock(block)) return true;
            var pack = PackAt(LevelBlocks.FirstLevel(block));
            return pack != null && (!pack.IsPaid || PackOwnership.Owns(pack));
        }

        // Part of a pack sold in the store, so a buyer on a new phone may
        // meet its ad and needs RESTORE PURCHASES beside it.
        public static bool IsSold(int block)
        {
            var pack = PackAt(LevelBlocks.FirstLevel(block));
            return pack != null && pack.IsPaid;
        }

        public static bool IsLevelOpen(int index) => IsOpen(LevelBlocks.Of(index));

        public static void Open(int block) => PackOwnership.GrantBlock(block);

        // Once, on the first start of this version: test versions up to 1.0
        // (12) left ten levels open without an ad where one had been passed
        // before. Every ten asks for its ad now (Gor, 23 Dec). Stars and
        // bought packs stay.
        public static void AskAgainOnce()
        {
            if (PlayerPrefs.GetInt(AdsForAllKey, 0) == 1) return;
            PackOwnership.ForgetBlocks();
            PlayerPrefs.SetInt(AdsForAllKey, 1);
            PlayerPrefs.Save();
        }

        public static void ForgetAskedForTests() => PlayerPrefs.DeleteKey(AdsForAllKey);

        // The downloaded pack a level belongs to, or null for a shipped level.
        private static CloudPack PackAt(int index)
        {
            int first = LevelSession.ShippedOrder.Count;
            if (index < first) return null;
            foreach (var pack in CloudLevels.Installed)
            {
                if (index < first + pack.Levels.Count) return pack;
                first += pack.Levels.Count;
            }
            return null;
        }
    }
}
