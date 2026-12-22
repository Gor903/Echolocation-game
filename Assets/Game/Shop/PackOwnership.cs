using System.Collections.Generic;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // What this player has unlocked, kept in PlayerPrefs so it plays offline:
    // blocks of ten levels opened with an ad (by first level number),
    // products bought in the store (by product id; the store also restores
    // them), and whole packs from before blocks existed (by pack id).
    public static class PackOwnership
    {
        private const string PacksKey = "packsUnlockedByAd";
        private const string ProductsKey = "productsBought";
        private const string BlocksKey = "blocksUnlockedByAd";

        public static bool Owns(CloudPack pack) =>
            Read(PacksKey).Contains(pack.Id) || (pack.Product != null && Read(ProductsKey).Contains(pack.Product));

        public static bool GrantPack(string packId) => Add(PacksKey, packId);

        public static bool OwnsBlock(int block) => Read(BlocksKey).Contains(BlockId(block));

        public static bool GrantBlock(int block) => Add(BlocksKey, BlockId(block));

        private static string BlockId(int block) =>
            (LevelBlocks.FirstLevel(block) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static bool GrantProduct(string productId) => Add(ProductsKey, productId);

        public static void ClearForTests()
        {
            PlayerPrefs.DeleteKey(PacksKey);
            PlayerPrefs.DeleteKey(ProductsKey);
            PlayerPrefs.DeleteKey(BlocksKey);
            PlayerPrefs.Save();
        }

        private static bool Add(string key, string id)
        {
            var set = Read(key);
            if (!set.Add(id)) return false;
            PlayerPrefs.SetString(key, string.Join(",", set));
            PlayerPrefs.Save();
            return true;
        }

        private static HashSet<string> Read(string key)
        {
            var set = new HashSet<string>();
            foreach (var id in PlayerPrefs.GetString(key, "").Split(','))
                if (id.Length > 0) set.Add(id);
            return set;
        }
    }
}
