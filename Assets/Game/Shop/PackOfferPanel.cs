using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // The screen MORE LEVELS opens (Gor, 19 and 23 Dec). The next pack:
    //  - not out yet: its release day and nothing else;
    //  - in the player's paid week: BUY $2.99 and how many days are left;
    //  - after it: GET LEVELS 41-80 downloads it free, and each ten levels
    //    open with an ad (BlockAd).
    // RESTORE PURCHASES is under the button. Below, a line for the pack after
    // it if that is out, and one for the next release day. Unlocking downloads
    // the pack at once and hands its first level index to `onInstalled`.
    // The first time a release day shows here, the phone asks whether the game
    // may send notifications (ReleaseNotifications).
    public class PackOfferPanel : MonoBehaviour
    {
        private const int LaterRows = 2;
        private const float RowPitch = 64f;
        private const float RowWidth = 1160f;
        private const float RowSpacing = 0.18f;

        public Button actionButton;
        public Button backButton;
        public Button restoreButton;

        private CloudPack _next;
        private PackState _state;
        private Action<int> _onInstalled;
        private Button _template;
        private Text _message;
        private Text _actionLabel;
        private Text _range;
        private Text _status;
        private AdSign _statusSign;
        private readonly List<Row> _later = new List<Row>();
        private bool _busy;

        private sealed class Row
        {
            public Image Line;
            public Text Range;
            public Text Status;

            public void Show(bool on)
            {
                Line.gameObject.SetActive(on);
                Range.gameObject.SetActive(on);
                Status.gameObject.SetActive(on);
            }
        }

        public static PackOfferPanel Show(RectTransform parent, Button template, Action<int> onInstalled)
        {
            if (parent == null || template == null) return null;
            var existing = parent.GetComponentInChildren<PackOfferPanel>();
            if (existing != null) return existing;

            var rect = SonarStyle.MakePanel(parent, "PackOffer", SonarStyle.Ground);
            var panel = rect.gameObject.AddComponent<PackOfferPanel>();
            panel._onInstalled = onInstalled;
            panel._template = template;
            panel.Build(rect);
            Monetization.Purchases.Changed += panel.Refresh;
            CloudLevels.RemoteChanged += panel.Refresh;
            ReleaseNotifications.AskOnce();
            return panel;
        }

        private void OnDestroy()
        {
            if (_template == null) return;
            Monetization.Purchases.Changed -= Refresh;
            CloudLevels.RemoteChanged -= Refresh;
        }

        private void Build(RectTransform rect)
        {
            SonarStyle.Rings(rect, Vector2.zero, 6, 91f, 0.08f);
            SonarStyle.Bleed(rect);

            var title = MakeLine(rect, "Title", 0f);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, SonarStyle.HeaderY);
            SonarStyle.Title(title, 48, SonarStyle.Ink);
            title.text = SonarStyle.Caps(Strings.Get(StringKey.MoreLevels));
            backButton = SonarStyle.BackArrow(rect, () => Destroy(gameObject));

            _range = MakeLine(rect, "Pack", 219f);
            SonarStyle.Label(_range, 44, SonarStyle.Ink);
            _status = MakeLine(rect, "PackStatus", 141f);
            SonarStyle.Label(_status, SonarStyle.LabelFontSize, SonarStyle.Muted);
            _statusSign = AdSign.On(_status);
            _message = MakeLine(rect, "Message", -156f);
            SonarStyle.Label(_message, SonarStyle.LabelFontSize, SonarStyle.Gold);

            actionButton = SettingsScreen.Clone(_template, rect, "PackAction");
            SonarStyle.StyleButton(actionButton, SonarStyle.Kind.Primary, Strings.Get(StringKey.MoreLevels), 620f, new Vector2(0f, 29f));
            _actionLabel = actionButton.GetComponentInChildren<Text>(true);
            actionButton.onClick.AddListener(OnAction);

            if (Monetization.Purchases.CanRestore)
            {
                restoreButton = SettingsScreen.Clone(_template, rect, "Restore");
                SonarStyle.StyleButton(restoreButton, SonarStyle.Kind.Plain, Strings.Get(StringKey.RestorePurchases), 520f, new Vector2(0f, -88f));
                restoreButton.onClick.AddListener(OnRestore);
            }

            for (int i = 0; i < LaterRows; i++) _later.Add(MakeRow(rect, i));

            Refresh();
        }

        private static Text MakeLine(RectTransform rect, string name, float y) =>
            SonarStyle.MakeText(rect, name, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1600f, 56f));

        private static Row MakeRow(RectTransform rect, int i)
        {
            var row = new Row
            {
                Line = SonarStyle.MakeImage(rect, $"LaterLine{i}", ProceduralSprites.White(),
                    new Color(SonarStyle.Ink.r, SonarStyle.Ink.g, SonarStyle.Ink.b, 0.15f), new Vector2(RowWidth, 2f), Vector2.zero),
                Range = SonarStyle.MakeText(rect, $"LaterPack{i}", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RowWidth * 0.5f, 56f), TextAnchor.MiddleLeft),
                Status = SonarStyle.MakeText(rect, $"LaterStatus{i}", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RowWidth * 0.5f, 56f), TextAnchor.MiddleRight),
            };
            SonarStyle.Label(row.Range, SonarStyle.LabelFontSize, SonarStyle.Ink, RowSpacing);
            SonarStyle.Label(row.Status, SonarStyle.LabelFontSize, SonarStyle.Muted, RowSpacing);
            return row;
        }

        // Rebuilds the lines and the button from the pack list, the server's
        // clock and what the player owns (also when a purchase comes through
        // or a release day moved).
        public void Refresh()
        {
            if (this == null || _busy) return;
            var packs = CloudLevels.NotInstalled();
            var later = PackAccess.ListedAfter(packs, CloudLevels.ServerNowUtc);
            string before = packs.Count > 0 ? RangeOf(packs[0]) : "";
            for (int i = 0; i < _later.Count; i++)
            {
                var row = _later[i];
                row.Show(i < later.Count);
                if (i >= later.Count) continue;
                float y = -198f - i * RowPitch + (later.Count - 1) * 10f;
                row.Line.rectTransform.anchoredPosition = new Vector2(0f, y);
                row.Range.rectTransform.anchoredPosition = new Vector2(-RowWidth * 0.5f, y - 32f);
                row.Status.rectTransform.anchoredPosition = new Vector2(RowWidth * 0.5f, y - 32f);
                bool upcoming = CloudLevels.StateOf(later[i]) == PackState.Upcoming;
                row.Range.text = SonarStyle.Caps(Strings.Format(StringKey.PackLevels, RangeOf(later[i])));
                row.Status.text = SonarStyle.Caps(upcoming ? ComingText(later[i])
                    : later[i].Release.HasValue ? Strings.Format(StringKey.PackAfterPrevious, OutText(later[i]), before)
                    : Strings.Get(StringKey.PackFree));
                row.Status.color = upcoming ? SonarStyle.Echo : SonarStyle.Muted;
            }

            _next = packs.Count > 0 ? packs[0] : null;
            _state = _next != null ? CloudLevels.StateOf(_next) : PackState.Upcoming;
            bool waiting = _state == PackState.Upcoming;
            _range.text = _next != null ? SonarStyle.Caps(Strings.Format(StringKey.PackLevels, before)) : "";
            _status.fontSize = waiting ? 38 : SonarStyle.LabelFontSize;
            _statusSign.Set(_next != null ? SonarStyle.Caps(StatusText(_next, _state)) : "");
            _status.color = waiting ? SonarStyle.Echo : SonarStyle.Muted;
            // A release day alone sits in the middle of the screen.
            _range.rectTransform.anchoredPosition = new Vector2(0f, waiting ? 71f : 219f);
            _status.rectTransform.anchoredPosition = new Vector2(0f, waiting ? -15f : 141f);
            if (restoreButton != null) restoreButton.gameObject.SetActive(!waiting);
            switch (_state)
            {
                case PackState.EarlyAccess:
                    string price = Monetization.Purchases.PriceOf(_next.Product);
                    SetAction(price != null ? Strings.Format(StringKey.BuyPack, price) : Strings.Get(StringKey.BuyPackNoPrice));
                    break;
                case PackState.AdUnlock:
                case PackState.Free:
                case PackState.Owned:
                    SetAction(Strings.Format(StringKey.GetLevels, before));
                    break;
                default:
                    actionButton.gameObject.SetActive(false);
                    break;
            }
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

        private void SetAction(string label)
        {
            actionButton.gameObject.SetActive(true);
            if (_actionLabel != null) _actionLabel.text = SonarStyle.Caps(label);
        }

        private void SetMessage(StringKey key) => _message.text = SonarStyle.Caps(Strings.Get(key));

        private void OnAction()
        {
            if (_busy || _next == null) return;
            _message.text = "";
            var pack = _next;
            switch (_state)
            {
                case PackState.EarlyAccess:
                    _busy = true;
                    Monetization.Purchases.Buy(pack.Product, outcome =>
                    {
                        _busy = false;
                        if (this == null) return;
                        switch (outcome)
                        {
                            case PurchaseOutcome.Bought: Install(); return;
                            case PurchaseOutcome.Pending: SetMessage(StringKey.PurchasePending); break;
                            case PurchaseOutcome.Unavailable: SetMessage(StringKey.StoreUnavailable); break;
                            case PurchaseOutcome.Failed: SetMessage(StringKey.PurchaseFailed); break;
                        }
                        Refresh();
                    });
                    break;
                case PackState.AdUnlock:
                case PackState.Free:
                case PackState.Owned:
                    Install();
                    break;
            }
        }

        private void Install()
        {
            if (!ConnectionPrompt.HasInternet)
            {
                ConnectionPrompt.Show(transform as RectTransform, _template, Install);
                return;
            }
            _busy = true;
            SetAction(Strings.Get(StringKey.LoadingLevels));
            int firstNew = LevelSession.Count;
            CloudLevels.Fetch(true, (outcome, added) =>
            {
                _busy = false;
                if (this == null) return;
                if (outcome == CloudLevels.Outcome.Added)
                {
                    var done = _onInstalled;
                    Destroy(gameObject);
                    done?.Invoke(firstNew);
                    return;
                }
                if (outcome == CloudLevels.Outcome.Offline)
                {
                    Refresh();
                    ConnectionPrompt.Show(transform as RectTransform, _template, Install);
                    return;
                }
                // Unlocked, but the download failed: it stays unlocked, so a retry needs no new ad or purchase.
                SetMessage(LevelSelect.MessageFor(outcome));
                Refresh();
            }, fromOffer: true);
        }

        private void OnRestore()
        {
            if (_busy) return;
            _busy = true;
            Monetization.Purchases.Restore(ok =>
            {
                _busy = false;
                if (this == null) return;
                Refresh();
                bool owned = _next != null && PackOwnership.Owns(_next);
                SetMessage(!ok ? StringKey.StoreUnavailable : owned ? StringKey.PurchasesRestored : StringKey.NothingToRestore);
            });
        }
    }
}
