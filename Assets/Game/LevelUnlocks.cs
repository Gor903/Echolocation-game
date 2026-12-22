using System;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Which blocks of ten levels are open (Core.LevelBlocks): 1-20 always,
    // later ones once their ad was watched, and all of a downloaded pack for
    // a player who bought it.
    public static class LevelUnlocks
    {
        private const string KeptEarlierKey = "blocks.keptEarlier";

        public static bool IsOpen(int block)
        {
            if (LevelBlocks.IsFree(block) || PackOwnership.OwnsBlock(block)) return true;
            var pack = PackAt(LevelBlocks.FirstLevel(block));
            return pack != null && (!pack.IsPaid || PackOwnership.Owns(pack));
        }

        public static bool IsLevelOpen(int index) => IsOpen(LevelBlocks.Of(index));

        public static void Open(int block) => PackOwnership.GrantBlock(block);

        // Once, on the first start of a version with ad-opened blocks: packs
        // already on the phone stay whole, and blocks the player has passed a
        // level in stay open.
        public static void KeepEarlier()
        {
            if (PlayerPrefs.GetInt(KeptEarlierKey, 0) == 1) return;
            foreach (var pack in CloudLevels.Installed) PackOwnership.GrantPack(pack.Id);
            for (int i = 0; i < LevelSession.Count; i++)
                if (LevelSession.IsPassed(i) && !IsLevelOpen(i)) Open(LevelBlocks.Of(i));
            PlayerPrefs.SetInt(KeptEarlierKey, 1);
            PlayerPrefs.Save();
        }

        public static void ForgetKeptForTests() => PlayerPrefs.DeleteKey(KeptEarlierKey);

        // Runs `play` if the level's block is open; otherwise offers the ad
        // over `parent` and runs it once the block opens.
        public static void PlayOrOffer(int index, RectTransform parent, UnityEngine.UI.Button template, Action play)
        {
            if (IsLevelOpen(index)) play();
            else BlockOfferPanel.Show(parent, template, LevelBlocks.Of(index), play);
        }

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
