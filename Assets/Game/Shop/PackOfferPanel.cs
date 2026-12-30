using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // What MORE LEVELS opens, always the same popup (InfoPopup; Gor, 23 Dec).
    // It asks the server for the pack list, then shows the next pack:
    //  - not out yet: its release day;
    //  - in the player's paid week: BUY $2.99 and how many days are left;
    //  - after it: GET LEVELS 41-80 downloads it free, and each ten levels
    //    open with an ad (BlockAd). Until the last level before the pack is
    //    passed, it stays BUY: money loads a pack at any time, the free way
    //    waits (Gor, 23 Dec).
    // Until then a row also says "Pass level 40 to start this pack": bought
    // levels open in order too.
    // RESTORE PURCHASES is under the button, for sale or not. A row each for the pack after it
    // if that is out, and for the next release day. A free or bought pack
    // downloads at once, with a progress bar; OK closes the popup and the
    // download goes on. No internet and other news use the same popup.
    // The first time a release day shows here, the phone asks whether the game
    // may send notifications (ReleaseNotifications).
    // BUY asks for the list once more, since the popup may have been open for
    // long, and pays only for a pack that is still for sale.
    public class PackOfferPanel : MonoBehaviour
    {
        public Button actionButton;
        public Button okButton;
        public Button restoreButton;

        private InfoPopup _popup;
        private CloudPack _next;
        private PackState _state;
        private bool _forSale; // BUY is on the button
        private Action<int, bool> _onInstalled;
        private bool _busy;

        // `onInstalled` gets the first new level's index, and false if the
        // player closed the popup while the levels were downloading. `check`
        // false shows the list already on the phone (tests).
        public static PackOfferPanel Show(RectTransform parent, Button template, Action<int, bool> onInstalled, bool check = true)
        {
            if (parent == null || template == null) return null;
            var existing = parent.GetComponentInChildren<PackOfferPanel>();
            if (existing != null) return existing;

            var popup = InfoPopup.Open(parent, template, "PackOffer", StringKey.MoreLevels);
            var panel = popup.gameObject.AddComponent<PackOfferPanel>();
            panel._popup = popup;
            panel._onInstalled = onInstalled;
            panel.actionButton = popup.mainButton;
            panel.okButton = popup.okButton;
            panel.restoreButton = popup.smallButton;
            Monetization.Purchases.Changed += panel.Refresh;
            CloudLevels.RemoteChanged += panel.Refresh;
            if (check) panel.Load(false);
            else panel.ShowPacks();
            return panel;
        }

        private void OnDestroy()
        {
            if (_popup == null) return;
            Monetization.Purchases.Changed -= Refresh;
            CloudLevels.RemoteChanged -= Refresh;
        }

        private void ShowPacks()
        {
            _busy = false;
            Refresh();
            ReleaseNotifications.AskOnce();
        }

        // Fetches the pack list and what may be downloaded; `fromOffer` also
        // downloads a pack that opens with ads (its own button was tapped).
        private void Load(bool fromOffer)
        {
            _busy = true;
            if (OfflinePlay.IsOffline)
            {
                SayOffline(fromOffer);
                return;
            }
            _popup.Say(Strings.Get(StringKey.LoadingLevels), "");
            // A download from a popup closed before is still running.
            if (CloudLevels.Busy)
            {
                StartCoroutine(LoadLater(fromOffer));
                return;
            }
            int firstNew = LevelSession.Count;
            CloudLevels.Fetch(true, (outcome, added) =>
            {
                bool open = this != null;
                if (outcome == CloudLevels.Outcome.Added)
                {
                    if (open) _popup.Close();
                    _onInstalled?.Invoke(firstNew, open);
                    return;
                }
                if (!open) return;
                switch (outcome)
                {
                    case CloudLevels.Outcome.Offline:
                        SayOffline(fromOffer);
                        break;
                    case CloudLevels.Outcome.Locked:
                        ShowPacks();
                        break;
                    default:
                        // Bought or free, but the download failed: it stays
                        // unlocked, so the pack's button can try again.
                        if (fromOffer && outcome != CloudLevels.Outcome.NeedsUpdate)
                        {
                            ShowPacks();
                            Warn(MessageFor(outcome));
                        }
                        else
                        {
                            _popup.Say(Strings.Get(MessageFor(outcome)), "");
                            OfferRestore();
                        }
                        break;
                }
            }, fromOffer);
        }

        private int _shownLevels = -1;

        // The bar while levels download (Gor, 23 Dec).
        private void Update()
        {
            var pack = CloudLevels.Downloading;
            if (!_busy || pack == null)
            {
                _shownLevels = -1;
                return;
            }
            if (_shownLevels == CloudLevels.DownloadedLevels) return;
            _shownLevels = CloudLevels.DownloadedLevels;
            _popup.Say(Strings.Format(StringKey.PackLevels, RangeOf(pack)),
                Strings.Format(StringKey.DownloadingLevels, _shownLevels, pack.Levels.Count));
            _popup.SetProgress(_shownLevels / (float)pack.Levels.Count);
        }

        private IEnumerator LoadLater(bool fromOffer)
        {
            while (CloudLevels.Busy) yield return null;
            Load(fromOffer);
        }

        private void LoadOffer() => Load(true);

        private void SayOffline(bool fromOffer) =>
            ConnectionPrompt.Fill(_popup, StringKey.ConnectToDownload, () => Load(fromOffer));

        private static StringKey MessageFor(CloudLevels.Outcome outcome) =>
            outcome == CloudLevels.Outcome.NeedsUpdate ? StringKey.NeedsGameUpdate : StringKey.NoNewLevels;

        private void Warn(StringKey key) => _popup.SayInfo(Strings.Get(key), SonarStyle.Gold);

        // Fills the popup from the pack list, the server's clock and what the
        // player owns (also when a purchase comes through or a release day moved).
        public void Refresh()
        {
            if (this == null || _busy) return;
            _forSale = false;
            var packs = CloudLevels.NotInstalled();
            if (packs.Count == 0)
            {
                _next = null;
                _popup.Say(Strings.Get(StringKey.NoNewLevels), "");
                OfferRestore();
                return;
            }
            _next = packs[0];
            _state = CloudLevels.StateOf(_next);
            bool upcoming = _state == PackState.Upcoming;
            string range = RangeOf(_next);
            bool ready = LevelSession.ReadyForNextPack;
            bool freeLater = _state == PackState.AdUnlock && !ready;
            _popup.Say(Strings.Format(StringKey.PackLevels, range),
                freeLater ? Strings.Format(StringKey.PackFreeAfterLevel, OutText(_next), LevelSession.Count) : StatusText(_next, _state),
                upcoming ? SonarStyle.Echo : SonarStyle.Muted);
            OfferRestore();

            var later = PackAccess.ListedAfter(packs, CloudLevels.ServerNowUtc);
            int row = 0;
            if (!upcoming && !ready)
                _popup.SetRow(row++, Strings.Format(StringKey.PassLevelToStart, LevelSession.Count),
                    Strings.Format(StringKey.PassedOf, LevelSession.PassedInARow(), LevelSession.Count), SonarStyle.Gold);
            // A row for each other pack that is out (Gor, 24 Dec), and the last
            // one for the next release day. Packs that don't fit show up once
            // the ones before them are loaded.
            var coming = later.Find(p => CloudLevels.StateOf(p) == PackState.Upcoming);
            later.Remove(coming);
            int rowsForOut = InfoPopup.MaxRows - (coming != null ? 1 : 0);
            string before = range;
            for (int i = 0; i < later.Count && row < rowsForOut; i++)
            {
                string laterRange = RangeOf(later[i]);
                _popup.SetRow(row++, Strings.Format(StringKey.PackLevels, laterRange), Strings.Format(StringKey.PackOutAfter, before), SonarStyle.Ink);
                before = laterRange;
            }
            if (coming != null)
                _popup.SetRow(row, Strings.Format(StringKey.PackLevels, RangeOf(coming)), ComingText(coming), SonarStyle.Echo);

            if (upcoming) return;
            if (_state == PackState.EarlyAccess || freeLater)
            {
                // Not sold to a game too old to play it.
                if (_next.Format > LevelData.FormatVersion)
                {
                    Warn(StringKey.NeedsGameUpdate);
                    return;
                }
                _forSale = true;
                string price = Monetization.Purchases.PriceOf(_next.Product);
                _popup.SetMain(price != null ? Strings.Format(StringKey.BuyPack, price) : Strings.Get(StringKey.BuyPackNoPrice), Buy);
            }
            else _popup.SetMain(Strings.Format(StringKey.GetLevels, range), LoadOffer);
        }

        // Apple wants it wherever packs are listed, also before any is for sale.
        private void OfferRestore()
        {
            if (Monetization.Purchases.CanRestore) _popup.SetSmall(Strings.Get(StringKey.RestorePurchases), Restore);
        }

        private static string RangeOf(CloudPack pack) =>
            PackAccess.RangeLabelAt(LevelSession.ShippedOrder.Count, new List<CloudPack>(CloudLevels.Remote), pack.Id)
            ?? PackAccess.RangeLabel(LevelSession.Count, pack);

        // The line under the pack's name; "[ad]" marks the ad sign's place.
        private static string StatusText(CloudPack pack, PackState state)
        {
            switch (state)
            {
                case PackState.Upcoming:
                    return ComingText(pack);
                case PackState.EarlyAccess:
                    int days = PackAccess.DaysUntil(PackAccess.AdUnlockFrom(pack, CloudLevels.PreviousInstalled(pack)), CloudLevels.ServerNowUtc);
                    return days <= 1 ? Strings.Format(StringKey.PackEarlyAccessLastDay, OutText(pack))
                        : Strings.Format(StringKey.PackEarlyAccess, OutText(pack), days);
                case PackState.AdUnlock:
                    return Strings.Format(StringKey.PackFreeWithAd, OutText(pack));
                default:
                    return pack.Release.HasValue ? OutText(pack) : Strings.Get(StringKey.PackFree);
            }
        }

        private static string ComingText(CloudPack pack) =>
            pack.Release.HasValue && pack.Release.Value > CloudLevels.ServerNowUtc
                ? Strings.Format(StringKey.PackComingOn, Day(pack))
                : Strings.Get(StringKey.PackComingSoon);

        private static string OutText(CloudPack pack) =>
            CloudLevels.ServerNowUtc < pack.Release.Value.AddDays(1)
                ? Strings.Get(StringKey.PackOutToday)
                : Strings.Format(StringKey.PackOutSince, Day(pack));

        private static string Day(CloudPack pack) => pack.Release.Value.ToString("d MMM", CultureInfo.InvariantCulture);

        private void Buy()
        {
            if (_busy || _next == null) return;
            _busy = true;
            if (OfflinePlay.IsOffline)
            {
                SayOffline(false);
                return;
            }
            string product = _next.Product;
            _popup.Say(Strings.Get(StringKey.LoadingLevels), "");
            CloudLevels.CheckList(outcome =>
            {
                // Closed while it was asking: nothing to pay for.
                if (this == null) return;
                if (outcome == CloudLevels.Outcome.Offline)
                {
                    SayOffline(false);
                    return;
                }
                _busy = false;
                Refresh();
                if (outcome != CloudLevels.Outcome.NothingNew) Warn(StringKey.StoreUnavailable);
                else if (_forSale && _next.Product == product) Pay();
            });
        }

        private void Pay()
        {
            _busy = true;
            Monetization.Purchases.Buy(_next.Product, outcome =>
            {
                if (this == null) return;
                if (outcome == PurchaseOutcome.Bought)
                {
                    Load(true);
                    return;
                }
                _busy = false;
                Refresh();
                switch (outcome)
                {
                    case PurchaseOutcome.Pending: Warn(StringKey.PurchasePending); break;
                    case PurchaseOutcome.Unavailable: Warn(StringKey.StoreUnavailable); break;
                    case PurchaseOutcome.Failed: Warn(StringKey.PurchaseFailed); break;
                }
            });
        }

        private void Restore()
        {
            if (_busy) return;
            _busy = true;
            Monetization.Purchases.Restore(ok =>
            {
                _busy = false;
                if (this == null) return;
                Refresh();
                bool owned = CloudLevels.NotInstalled().Exists(PackOwnership.Owns);
                // A closed Apple sign-in ends here too: the store may be fine.
                Warn(!ok ? StringKey.RestoreFailed : owned ? StringKey.PurchasesRestored : StringKey.NothingToRestore);
            });
        }
    }
}
