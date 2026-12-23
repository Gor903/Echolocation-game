using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // The screen MORE LEVELS opens when the next pack isn't free (Gor, 19 Dec):
    // the next pack ("LEVELS 41-80", "EARLY ACCESS · FREE WITH ADS IN 5 DAYS")
    // with its button, BUY $2.99 in early access, and RESTORE PURCHASES; then
    // a line per later pack. After it the pack downloads free and each ten levels open
    // with an ad (BlockAd). Unlocking downloads the pack at once
    // and hands its first level index to `onInstalled`.
    public class PackOfferPanel : MonoBehaviour
    {
        private const int MaxLaterPacks = 2;
        private const float LinePitch = 55f;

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
        private readonly List<Text> _later = new List<Text>();
        private bool _busy;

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
            return panel;
        }

        private void OnDestroy()
        {
            if (_template != null) Monetization.Purchases.Changed -= Refresh;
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

            _range = MakeLine(rect, "Pack", 175f);
            SonarStyle.Label(_range, 44, SonarStyle.Ink);
            _status = MakeLine(rect, "PackStatus", 95f);
            SonarStyle.Label(_status, SonarStyle.LabelFontSize, SonarStyle.Muted);
            _message = MakeLine(rect, "Message", 32f);
            SonarStyle.Label(_message, SonarStyle.LabelFontSize, SonarStyle.Gold);

            actionButton = SettingsScreen.Clone(_template, rect, "PackAction");
            SonarStyle.StyleButton(actionButton, SonarStyle.Kind.Primary, Strings.Get(StringKey.MoreLevels), 520f, new Vector2(0f, -55f));
            _actionLabel = actionButton.GetComponentInChildren<Text>(true);
            actionButton.onClick.AddListener(OnAction);

            if (Monetization.Purchases.CanRestore)
            {
                restoreButton = SettingsScreen.Clone(_template, rect, "Restore");
                SonarStyle.StyleButton(restoreButton, SonarStyle.Kind.Plain, Strings.Get(StringKey.RestorePurchases), 520f, new Vector2(0f, -180f));
                restoreButton.onClick.AddListener(OnRestore);
            }

            for (int i = 0; i < MaxLaterPacks; i++)
            {
                var line = MakeLine(rect, $"LaterPack{i}", -280f - i * LinePitch);
                SonarStyle.Label(line, SonarStyle.LabelFontSize, SonarStyle.Muted);
                _later.Add(line);
            }

            Refresh();
        }

        private static Text MakeLine(RectTransform rect, string name, float y) =>
            SonarStyle.MakeText(rect, name, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1600f, 56f));

        // Rebuilds the lines and the button from the pack list, the server's
        // clock and what the player owns (also when a purchase comes through).
        public void Refresh()
        {
            if (this == null || _busy) return;
            var packs = CloudLevels.NotInstalled();
            var remote = new List<CloudPack>(CloudLevels.Remote);
            int shipped = LevelSession.ShippedOrder.Count;
            _range.text = _status.text = "";
            foreach (var line in _later) line.text = "";
            for (int i = 0; i < packs.Count && i <= _later.Count; i++)
            {
                var pack = packs[i];
                var state = CloudLevels.StateOf(pack);
                string status = SonarStyle.Caps(i == 0 || state == PackState.Upcoming ? StatusText(pack, state) : Strings.Get(StringKey.PackAfterPrevious));
                string range = SonarStyle.Caps(Strings.Format(StringKey.PackLevels,
                    PackAccess.RangeLabelAt(shipped, remote, pack.Id) ?? PackAccess.RangeLabel(LevelSession.Count, pack)));
                if (i == 0)
                {
                    _range.text = range;
                    _status.text = status;
                }
                else _later[i - 1].text = range + " · " + status;
            }

            _next = packs.Count > 0 ? packs[0] : null;
            _state = _next != null ? CloudLevels.StateOf(_next) : PackState.Upcoming;
            switch (_state)
            {
                case PackState.EarlyAccess:
                    string price = Monetization.Purchases.PriceOf(_next.Product);
                    SetAction(price != null ? Strings.Format(StringKey.BuyPack, price) : Strings.Get(StringKey.BuyPackNoPrice));
                    break;
                case PackState.AdUnlock:
                case PackState.Free:
                case PackState.Owned:
                    SetAction(Strings.Get(StringKey.MoreLevels));
                    break;
                default:
                    actionButton.gameObject.SetActive(false);
                    break;
            }
        }

        public static string StatusText(CloudPack pack, PackState state)
        {
            switch (state)
            {
                case PackState.Upcoming:
                    return pack.Release.HasValue && pack.Release.Value > CloudLevels.ServerNowUtc
                        ? Strings.Format(StringKey.PackComingOn, pack.Release.Value.ToString("d MMM", CultureInfo.InvariantCulture))
                        : Strings.Get(StringKey.PackComingSoon);
                case PackState.EarlyAccess:
                    int days = PackAccess.DaysUntil(PackAccess.AdUnlockFrom(pack), CloudLevels.ServerNowUtc);
                    return days <= 1 ? Strings.Get(StringKey.PackEarlyAccessLastDay) : Strings.Format(StringKey.PackEarlyAccess, days);
                case PackState.AdUnlock:
                    return Strings.Get(StringKey.PackFreeWithAd);
                default:
                    return Strings.Get(StringKey.PackFree);
            }
        }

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
            });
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
