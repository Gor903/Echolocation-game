using System;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // The ad that opens the next ten levels, started by the button itself
    // with no box in between (Gor, 23 Dec): NEXT LEVEL after level 20, START,
    // or the blurred row in the level select. Lives on the line of text that
    // says so ("WATCH TO OPEN 21-30"), which also shows how it is going.
    // No ad to show while online opens the levels for free; offline asks the
    // player to connect (ConnectionPrompt).
    public class BlockAd : MonoBehaviour
    {
        private const float IconSize = 48f;
        private const int RestoreFontSize = 22;

        private int _block;
        private Action _onOpened;
        private RectTransform _parent;
        private Button _template;
        private Text _status;
        private Action _onText;
        private bool _busy;

        public int Block => _block;

        // `parent` and `template` are for the no-connection box; `onText`
        // runs after the line changes.
        public static BlockAd Attach(Text status, RectTransform parent, Button template, int block, Action onOpened, Action onText = null)
        {
            var ad = status.gameObject.AddComponent<BlockAd>();
            ad._status = status;
            ad._parent = parent;
            ad._template = template;
            ad._block = block;
            ad._onOpened = onOpened;
            ad._onText = onText;
            ad.Say(null);
            return ad;
        }

        // Marks a styled button of `parent` as one that plays the ad: a gold
        // ad sign beside its label and the line of text under it. The sign is
        // not a child of the button, so copies of the button don't carry it.
        public static BlockAd Mark(Button button, RectTransform parent, int block, Action onOpened)
        {
            var rect = button.GetComponent<RectTransform>();
            var at = rect.anchoredPosition;
            var line = Sign(button, parent, "AdIcon", ProceduralSprites.AdIcon(), IconSize);
            var ad = Attach(line, parent, button, block, onOpened);
            ad.OfferRestore(parent, at + new Vector2(0f, -150f), rect.sizeDelta.x);
            return ad;
        }

        // The gold sign beside a button's label, and the empty line under it.
        public static Text Sign(Button button, RectTransform parent, string name, Sprite icon, float iconSize)
        {
            var rect = button.GetComponent<RectTransform>();
            var at = rect.anchoredPosition;
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null) ShiftX(label.rectTransform, 32f);
            SonarStyle.MakeImage(parent, name, icon, SonarStyle.Gold, new Vector2(iconSize, iconSize), at + new Vector2(-150f, 0f));
            var line = SonarStyle.MakeText(parent, name + "Line", new Vector2(0.5f, 0.5f), at + new Vector2(0f, -82f), new Vector2(rect.sizeDelta.x, 40f));
            SonarStyle.Label(line, 22, SonarStyle.Gold, 0.12f);
            return line;
        }

        public Button restoreButton;

        // RESTORE PURCHASES beside the ad of a pack that is also sold: after
        // its first week there is no BUY page left to restore it from.
        public void OfferRestore(RectTransform parent, Vector2 position, float width)
        {
            if (!LevelUnlocks.IsSold(_block) || !Monetization.Purchases.CanRestore) return;
            restoreButton = SettingsScreen.Clone(_template, parent, "Restore");
            SonarStyle.StyleButton(restoreButton, SonarStyle.Kind.Plain, Strings.Get(StringKey.RestorePurchases), width, position);
            var label = restoreButton.GetComponentInChildren<Text>(true);
            if (label != null) label.fontSize = RestoreFontSize;
            restoreButton.onClick.AddListener(Restore);
        }

        private void Restore()
        {
            if (_busy) return;
            _busy = true;
            Say(StringKey.LoadingLevels);
            Monetization.Purchases.Restore(ok =>
            {
                if (this == null) return;
                _busy = false;
                if (LevelUnlocks.IsOpen(_block)) _onOpened?.Invoke();
                else Say(ok ? StringKey.NothingToRestore : StringKey.StoreUnavailable);
            });
        }

        // Moves a label that fills its button sideways.
        public static void ShiftX(RectTransform label, float x)
        {
            label.offsetMin = new Vector2(x, 0f);
            label.offsetMax = new Vector2(x, 0f);
        }

        public void Watch()
        {
            if (_busy) return;
            // Opened meanwhile, e.g. a purchase came back from the store.
            if (LevelUnlocks.IsOpen(_block))
            {
                _onOpened?.Invoke();
                return;
            }
            Say(null);
            if (!ConnectionPrompt.HasInternet)
            {
                AskToConnect();
                return;
            }
            _busy = true;
            Say(StringKey.LoadingLevels);
            Monetization.Ads.ShowRewarded(RewardedPlacement.UnlockPack, outcome =>
            {
                // An ad watched to the end counts even if the screen is gone.
                if (outcome == AdOutcome.Earned) LevelUnlocks.Open(_block);
                if (this == null) return;
                switch (outcome)
                {
                    case AdOutcome.Earned:
                        _busy = false;
                        _onOpened?.Invoke();
                        break;
                    case AdOutcome.Dismissed:
                        _busy = false;
                        Say(StringKey.AdNotFinished);
                        break;
                    default:
                        OpenFreeIfOnline();
                        break;
                }
            });
        }

        // Wi-Fi without internet looks connected to the phone, so the
        // game's own server has to answer before levels open without an ad.
        private void OpenFreeIfOnline()
        {
            CloudLevels.CheckOnline(online =>
            {
                if (this == null) return;
                _busy = false;
                if (!online)
                {
                    Say(null);
                    AskToConnect();
                    return;
                }
                LevelUnlocks.Open(_block);
                _onOpened?.Invoke();
            });
        }

        private void AskToConnect() => ConnectionPrompt.Show(_parent, _template, Watch);

        // Null: what the button does.
        private void Say(StringKey? key)
        {
            _status.text = SonarStyle.Caps(key.HasValue
                ? Strings.Get(key.Value)
                : Strings.Format(StringKey.WatchAdToOpen, LevelBlocks.RangeLabel(_block)));
            _onText?.Invoke();
        }
    }
}
