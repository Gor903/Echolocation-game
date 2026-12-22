using System;
using System.Collections.Generic;
using System.Globalization;

namespace EchoLocation.Core
{
    public enum PackState
    {
        Free,         // no release date: anyone can download it
        Owned,        // bought, or already on the phone
        Upcoming,     // announced; not out yet (or no levels yet)
        EarlyAccess,  // its first days out: only buying unlocks it
        AdUnlock,     // after early access: anyone can download it; an ad opens each ten levels (LevelBlocks)
    }

    // Paid early access, then free with ads (Gor, 19 and 22 Dec): a new pack
    // can only be bought for its first EarlyAccessDays; after that anyone can
    // download it and one rewarded ad opens each ten of its levels. "Now" is the server's clock (the Date header
    // of the index download), so changing the phone's clock skips nothing.
    public static class PackAccess
    {
        public const int DefaultEarlyAccessDays = 7;

        public static PackState StateOf(CloudPack pack, DateTime serverNowUtc, bool owned)
        {
            if (owned) return PackState.Owned;
            if (!pack.Release.HasValue) return pack.Levels.Count > 0 ? PackState.Free : PackState.Upcoming;
            if (pack.Levels.Count == 0 || serverNowUtc < pack.Release.Value) return PackState.Upcoming;
            return serverNowUtc < AdUnlockFrom(pack) ? PackState.EarlyAccess : PackState.AdUnlock;
        }

        public static DateTime AdUnlockFrom(CloudPack pack) =>
            pack.Release.Value.AddDays(pack.EarlyAccessDays);

        // Whole days left until `when`, counting a part day as one (shown as "in 3 days").
        public static int DaysUntil(DateTime when, DateTime serverNowUtc)
        {
            double days = (when - serverNowUtc).TotalDays;
            return days <= 0 ? 0 : (int)Math.Ceiling(days);
        }

        public static bool MayInstall(PackState state) => state == PackState.Free || state == PackState.Owned || state == PackState.AdUnlock;

        // The packs the player doesn't have yet, in order: the first one is
        // the only one that can be unlocked now, because level numbers follow
        // the pack order and a pack can't come after a missing one.
        public static List<CloudPack> NotInstalled(IList<CloudPack> remote, IList<CloudPack> installed)
        {
            var result = new List<CloudPack>();
            foreach (var pack in remote)
                if (CloudPlan.Find(installed, pack.Id) == null) result.Add(pack);
            return result;
        }

        // Level numbers a pack will get, given how many levels come before it
        // ("41-80"); a pack still being written shows its planned size.
        public static string RangeLabel(int levelsBefore, CloudPack pack)
        {
            int size = Math.Max(1, Math.Max(pack.Levels.Count, pack.Size));
            return $"{levelsBefore + 1}-{levelsBefore + size}";
        }

        // Packs are fixed blocks of level numbers (Gor, 20 Dec: "1-40,
        // 41-80, 81-120"), so a pack's range comes from where it sits in the
        // server's list, not from how many levels the phone has: a phone
        // with an early, partly written 41-80 (41-43) still shows the next
        // pack as 81-120, not 44-83.
        public static string RangeLabelAt(int shippedCount, IList<CloudPack> remote, string packId)
        {
            int before = shippedCount;
            foreach (var pack in remote)
            {
                if (pack.Id == packId) return RangeLabel(before, pack);
                before += Math.Max(1, Math.Max(pack.Levels.Count, pack.Size));
            }
            return null;
        }

        // The HTTP Date header ("Sat, 19 Dec 2026 11:30:47 GMT") as UTC.
        public static bool TryParseHttpDate(string header, out DateTime utc)
        {
            utc = default;
            if (string.IsNullOrEmpty(header)) return false;
            return DateTime.TryParseExact(header.Trim(), "r", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out utc);
        }
    }
}
