using System.Collections.Generic;
using UnityEngine;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // The player's saved stars, chosen level and opened levels, taken before a
    // test that changes them and put back after it: PlayerPrefs outlive a test.
    public sealed class SavedProgress
    {
        private static readonly string[] OwnershipKeys = { "productsBought", "blocksUnlockedByAd", "installDates", OfflinePlay.StartedKey };

        private readonly Dictionary<string, int> _stars = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>();
        private readonly int _index;

        public SavedProgress()
        {
            _index = LevelSession.CurrentIndex;
            foreach (var id in LevelSession.Order) _stars[id] = LevelSession.BestStars(id);
            foreach (var key in OwnershipKeys) _keys[key] = PlayerPrefs.GetString(key, "");
        }

        public void Restore()
        {
            foreach (var kv in _keys) PlayerPrefs.SetString(kv.Key, kv.Value);
            foreach (var kv in _stars)
            {
                LevelSession.ClearStars(kv.Key);
                if (kv.Value > 0) LevelSession.RecordStars(kv.Key, kv.Value);
            }
            LevelSession.CurrentIndex = _index;
        }

        // The first `levels` levels passed, the rest not. Two stars each are
        // just enough for every tenth level (StarGate).
        public static void Pass(int levels, int stars = 2)
        {
            for (int i = 0; i < LevelSession.Count; i++)
            {
                LevelSession.ClearStars(LevelSession.Order[i]);
                if (i < levels) LevelSession.RecordStars(LevelSession.Order[i], stars);
            }
        }
    }
}
