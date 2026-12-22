using System;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // The box shown when the player reaches ten levels that need an ad
    // (Gor, 22 Dec): "LEVELS 21-30 / Watch one ad to open these levels for
    // good", WATCH AD and CLOSE. No ad to show while online opens them for
    // free; offline asks the player to connect (ConnectionPrompt).
    public class BlockOfferPanel : MonoBehaviour
    {
        public Button watchButton;
        public Button closeButton;

        private int _block;
        private Action _onOpened;
        private Button _template;
        private Text _message;
        private Text _watchLabel;
        private bool _busy;

        public static BlockOfferPanel Show(RectTransform parent, Button template, int block, Action onOpened)
        {
            if (parent == null || template == null) return null;
            var existing = parent.GetComponentInChildren<BlockOfferPanel>();
            if (existing != null) return existing;

            var rect = SonarStyle.MakePanel(parent, "BlockOffer", SonarStyle.Overlay);
            var panel = rect.gameObject.AddComponent<BlockOfferPanel>();
            panel._block = block;
            panel._onOpened = onOpened;
            panel._template = template;
            panel.Build(rect);
            return panel;
        }

        private void Build(RectTransform rect)
        {
            var box = SonarStyle.MakeImage(rect, "Box", ProceduralSprites.Frame(0.08f), SonarStyle.Line, new Vector2(1300f, 540f), Vector2.zero);
            box.type = Image.Type.Sliced;

            var title = SonarStyle.MakeText(rect, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, 175f), new Vector2(1200f, 80f));
            SonarStyle.Title(title, 48, SonarStyle.Ink);
            title.text = SonarStyle.Caps(Strings.Format(StringKey.PackLevels, LevelBlocks.RangeLabel(_block)));

            var body = SonarStyle.MakeText(rect, "Body", new Vector2(0.5f, 0.5f), new Vector2(0f, 85f), new Vector2(1240f, 56f));
            SonarStyle.Label(body, SonarStyle.LabelFontSize, SonarStyle.Muted);
            body.text = SonarStyle.Caps(Strings.Get(StringKey.BlockOffer));

            _message = SonarStyle.MakeText(rect, "Message", new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(1240f, 56f));
            SonarStyle.Label(_message, SonarStyle.LabelFontSize, SonarStyle.Gold);
            _message.text = "";

            watchButton = Clone(rect, "WatchAd");
            SonarStyle.StyleButton(watchButton, SonarStyle.Kind.Primary, Strings.Get(StringKey.WatchAd), 520f, new Vector2(-150f, -130f));
            _watchLabel = watchButton.GetComponentInChildren<Text>(true);
            watchButton.onClick.AddListener(Watch);

            closeButton = Clone(rect, "Close");
            SonarStyle.StyleButton(closeButton, SonarStyle.Kind.Secondary, Strings.Get(StringKey.Close), 260f, new Vector2(280f, -130f));
            closeButton.onClick.AddListener(() => Destroy(gameObject));
        }

        private void Watch()
        {
            if (_busy) return;
            _message.text = "";
            // Opened meanwhile, e.g. a purchase came back from the store.
            if (LevelUnlocks.IsOpen(_block))
            {
                Finish();
                return;
            }
            if (!ConnectionPrompt.HasInternet)
            {
                AskToConnect();
                return;
            }
            SetBusy(true);
            Monetization.Ads.ShowRewarded(RewardedPlacement.UnlockPack, outcome =>
            {
                // An ad watched to the end counts even if the box is gone.
                if (outcome == AdOutcome.Earned) LevelUnlocks.Open(_block);
                if (this == null) return;
                switch (outcome)
                {
                    case AdOutcome.Earned:
                        Finish();
                        break;
                    case AdOutcome.Dismissed:
                        SetBusy(false);
                        _message.text = SonarStyle.Caps(Strings.Get(StringKey.AdNotFinished));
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
                SetBusy(false);
                if (!online)
                {
                    AskToConnect();
                    return;
                }
                LevelUnlocks.Open(_block);
                Finish();
            });
        }

        private void AskToConnect() =>
            ConnectionPrompt.Show(transform as RectTransform, _template, Watch, StringKey.ConnectToOpen);

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (_watchLabel != null) _watchLabel.text = SonarStyle.Caps(Strings.Get(busy ? StringKey.LoadingLevels : StringKey.WatchAd));
        }

        private void Finish()
        {
            var opened = _onOpened;
            Destroy(gameObject);
            opened?.Invoke();
        }

        private Button Clone(RectTransform parent, string name)
        {
            var go = Instantiate(_template.gameObject, parent, false);
            go.name = name;
            go.SetActive(true);
            // The template may carry the LEVEL / SOUND / SETTINGS buttons' own behaviour.
            SettingsScreen.StripMenuBehaviour(go);
            var button = go.GetComponent<Button>();
            button.interactable = true;
            button.onClick.RemoveAllListeners();
            return button;
        }
    }
}
