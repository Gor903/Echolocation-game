using System;
using System.Collections.Generic;
using System.Globalization;

namespace EchoLocation.Core
{
    public enum PackState
    {
        Free,         // no release date: anyone can download it
        Owned,        // bought and out, or already on the phone
        Upcoming,     // announced; not out yet (or no levels yet)
        EarlyAccess,  // this player's paid week: only buying unlocks it
        AdUnlock,     // after early access: anyone can download it; an ad opens each ten levels (LevelBlocks)
    }

    // Paid early access, then free with ads (Gor, 19 and 22 Dec): a new pack
    // can only be bought for its first EarlyAccessDays; after that anyone can
    // download it and one rewarded ad opens each ten of its levels. "Now" is the server's clock (the Date header
    // of the index download), so changing the phone's clock skips nothing.
    //
    // The paid week is each player's own (Gor, 24 Dec): it starts on the
    // release day, or on the day the levels before the pack were installed
    // (the game itself for 41-80) if that is later. So a player who comes late
    // gets each pack free a week after the one before; one who keeps up
    // follows the release days. Buying is possible from the release day on.
    public static class PackAccess
    {
        public const int DefaultEarlyAccessDays = 7;

        public static PackState StateOf(CloudPack pack, DateTime serverNowUtc, bool owned, DateTime? previousInstalledUtc = null)
        {
            // Not out yet, also for a player who bought it before its day was moved (Gor, 25 Dec).
            if (pack.Levels.Count == 0 || serverNowUtc < pack.Release) return PackState.Upcoming;
            if (owned) return PackState.Owned;
            if (!pack.Release.HasValue) return PackState.Free;
            return serverNowUtc < AdUnlockFrom(pack, previousInstalledUtc) ? PackState.EarlyAccess : PackState.AdUnlock;
        }

        public static DateTime AdUnlockFrom(CloudPack pack, DateTime? previousInstalledUtc = null)
        {
            DateTime from = pack.Release.Value;
            if (previousInstalledUtc > from) from = previousInstalledUtc.Value;
            return from.AddDays(pack.EarlyAccessDays);
        }

        // The next pack to come out: the earliest release day still ahead, or null.
        public static CloudPack NextRelease(IEnumerable<CloudPack> remote, DateTime serverNowUtc)
        {
            CloudPack next = null;
            foreach (var pack in remote)
                if (pack.Release.HasValue && pack.Release.Value > serverNowUtc && (next == null || pack.Release.Value < next.Release.Value))
                    next = pack;
            return next;
        }

        // When the phone tells the player: noon on the release day where they
        // are, or later where the pack isn't out yet at noon (it comes out at
        // midnight UTC, so far east of Greenwich that is after noon).
        public static DateTime NotifyAt(DateTime releaseUtc, TimeSpan utcOffset)
        {
            var noon = DateTime.SpecifyKind(releaseUtc.Date.AddHours(12), DateTimeKind.Unspecified);
            var outAt = DateTime.SpecifyKind(releaseUtc + utcOffset, DateTimeKind.Unspecified);
            return outAt > noon ? outAt : noon;
        }

        // The phone's messages before a release (Gor, 24 Dec): days before it, 0 is the day itself.
        public static readonly int[] MessageDays = { 14, 7, 3, 1, 0 };

        // The packs MORE LEVELS lists under the one it offers: every later
        // pack that is out, and then the next one still to come.
        public static List<CloudPack> ListedAfter(IList<CloudPack> notInstalled, DateTime serverNowUtc)
        {
            var result = new List<CloudPack>();
            if (notInstalled.Count == 0 || IsUpcoming(notInstalled[0], serverNowUtc)) return result;
            for (int i = 1; i < notInstalled.Count; i++)
            {
                result.Add(notInstalled[i]);
                if (IsUpcoming(notInstalled[i], serverNowUtc)) break;
            }
            return result;
        }

        private static bool IsUpcoming(CloudPack pack, DateTime serverNowUtc) =>
            StateOf(pack, serverNowUtc, false) == PackState.Upcoming;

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
