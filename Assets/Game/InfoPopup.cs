using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // The one popup for everything about new levels (Gor, 23 Dec: "any kind
    // of information should look the same"): buying, waiting, downloading, no
    // internet. The box and the places in it never change, only the words and
    // which buttons show: title, headline, a line under it, up to three rows,
    // one main button beside OK, and a small button under them.
    public class InfoPopup : MonoBehaviour
    {
        public const int MaxRows = 3;
        private const float BoxWidth = 1240f;
        private const float BoxHeight = 660f;
        private const float RowWidth = 1040f;
        private const float RowPitch = 52f;
        private const float RowSpacing = 0.18f;
        private const float ButtonsY = -180f;
        private const float HeadlineY = 160f;
        private const float StarSize = 44f;
        private const float StarGap = 26f;
        private const float BarWidth = 840f;
        private const float BarHeight = 10f;
        private const float BarY = 0f;
        private const float MainWidth = 540f;
        private const float OkWidth = 340f;
        private const float ButtonGap = 30f;
        private static readonly Color BoxColor = new Color(7f / 255f, 12f / 255f, 17f / 255f, 1f);

        public Button mainButton;
        public Button okButton;
        public Button smallButton;

        private Text _headline;
        private Text _info;
        private AdSign _infoSign;
        private Text _title;
        private OfflineWaves _waves;
        private RectTransform _barTrack;
        private Image _barFill;
        private Image _star;
        private Action _onMain;
        private Action _onSmall;
        private readonly List<Row> _rows = new List<Row>();

        private sealed class Row
        {
            public Image Line;
            public Text Left;
            public Text Right;
        }

        // `template` is any menu button to copy. OK and Android's back close it.
        public static InfoPopup Open(RectTransform parent, Button template, string name, StringKey title)
        {
            var rect = SonarStyle.MakePanel(parent, name, SonarStyle.Overlay);
            var popup = rect.gameObject.AddComponent<InfoPopup>();
            popup.Build(rect, template, title);
            return popup;
        }

        private void Build(RectTransform rect, Button template, StringKey title)
        {
            SonarStyle.Bleed(rect);
            BackKey.On(rect.gameObject, Close);
            var size = new Vector2(BoxWidth, BoxHeight);
            SonarStyle.MakeImage(rect, "Box", ProceduralSprites.White(), BoxColor, size, Vector2.zero);
            SonarStyle.MakeImage(rect, "BoxFrame", ProceduralSprites.Frame(0f), SonarStyle.Line, size, Vector2.zero).type = Image.Type.Sliced;

            var top = Line(rect, "Title", 260f);
            SonarStyle.Title(top, 48, SonarStyle.Ink);
            top.text = SonarStyle.Caps(Strings.Get(title));
            _title = top;
            _headline = Line(rect, "Headline", HeadlineY);
            SonarStyle.Label(_headline, 44, SonarStyle.Ink);
            _info = Line(rect, "Info", 88f);
            SonarStyle.Label(_info, SonarStyle.LabelFontSize, SonarStyle.Muted);
            _infoSign = AdSign.On(_info);

            for (int i = 0; i < MaxRows; i++)
            {
                float y = 49f - i * RowPitch;
                var half = new Vector2(RowWidth * 0.5f, RowPitch);
                var row = new Row
                {
                    Line = SonarStyle.MakeImage(rect, $"RowLine{i}", ProceduralSprites.White(),
                        new Color(SonarStyle.Ink.r, SonarStyle.Ink.g, SonarStyle.Ink.b, 0.15f), new Vector2(RowWidth, 2f), new Vector2(0f, y)),
                    Left = SonarStyle.MakeText(rect, $"RowLeft{i}", new Vector2(0.5f, 0.5f), new Vector2(-half.x, y - RowPitch * 0.5f), half, TextAnchor.MiddleLeft),
                    Right = SonarStyle.MakeText(rect, $"RowRight{i}", new Vector2(0.5f, 0.5f), new Vector2(half.x, y - RowPitch * 0.5f), half, TextAnchor.MiddleRight),
                };
                SonarStyle.Label(row.Left, SonarStyle.LabelFontSize, SonarStyle.Ink, RowSpacing);
                SonarStyle.Label(row.Right, SonarStyle.LabelFontSize, SonarStyle.Muted, RowSpacing);
                _rows.Add(row);
            }

            mainButton = SettingsScreen.Clone(template, rect, "Main");
            SonarStyle.StyleButton(mainButton, SonarStyle.Kind.Primary, "", MainWidth, new Vector2(-(OkWidth + ButtonGap) * 0.5f, ButtonsY));
            mainButton.onClick.AddListener(() => _onMain?.Invoke());
            okButton = SettingsScreen.Clone(template, rect, "Ok");
            SonarStyle.StyleButton(okButton, SonarStyle.Kind.Secondary, Strings.Get(StringKey.Ok), OkWidth, new Vector2(0f, ButtonsY));
            okButton.onClick.AddListener(Close);
            smallButton = SettingsScreen.Clone(template, rect, "Small");
            SonarStyle.StyleButton(smallButton, SonarStyle.Kind.Plain, "", MainWidth, new Vector2(0f, -270f));
            smallButton.GetComponent<RectTransform>().sizeDelta = new Vector2(MainWidth, 74f);
            smallButton.onClick.AddListener(() => _onSmall?.Invoke());

            Say("", "");
        }

        private static Text Line(RectTransform rect, string name, float y) =>
            SonarStyle.MakeText(rect, name, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(BoxWidth, 60f));

        // The headline and the line under it, with no rows and only OK;
        // "[ad]" in the line becomes the gold ad sign.
        public void Say(string headline, string info, Color? infoColor = null)
        {
            _headline.text = SonarStyle.Caps(headline);
            _headline.rectTransform.anchoredPosition = new Vector2(0f, HeadlineY);
            if (_star != null) _star.gameObject.SetActive(false);
            SayInfo(info, infoColor ?? SonarStyle.Muted);
            for (int i = 0; i < MaxRows; i++) SetRow(i, null, null, SonarStyle.Muted);
            SetMain(null, null);
            SetSmall(null, null);
            if (_waves != null) _waves.gameObject.SetActive(false);
            if (_barTrack != null) _barTrack.gameObject.SetActive(false);
        }

        public void SetTitle(string title) => _title.text = SonarStyle.Caps(title);

        // Say with a gold star before the headline.
        public void SayStars(string headline, string info)
        {
            Say(headline, info);
            if (_star == null) _star = SonarStyle.MakeImage(transform as RectTransform, "Star", ProceduralSprites.Star4(), SonarStyle.Gold, new Vector2(StarSize, StarSize), Vector2.zero);
            _star.gameObject.SetActive(true);
            // The star and the words together sit in the middle.
            float width = _headline.preferredWidth + SonarStyle.LabelSpacing * _headline.fontSize * _headline.text.Replace(" ", "").Length;
            _headline.rectTransform.anchoredPosition = new Vector2((StarSize + StarGap) * 0.5f, HeadlineY);
            _star.rectTransform.anchoredPosition = new Vector2(-(width + StarGap) * 0.5f, HeadlineY);
        }

        // After Say: a bar in the place of the rows, filled from 0 to 1.
        public void SetProgress(float done, Color? color = null)
        {
            if (_barTrack == null)
            {
                var ink = SonarStyle.Ink;
                _barTrack = SonarStyle.MakeImage(transform as RectTransform, "BarTrack", ProceduralSprites.White(),
                    new Color(ink.r, ink.g, ink.b, 0.15f), new Vector2(BarWidth, BarHeight), new Vector2(0f, BarY)).rectTransform;
                _barFill = SonarStyle.MakeImage(_barTrack, "BarFill", ProceduralSprites.White(), SonarStyle.Echo, Vector2.zero, Vector2.zero);
                var fill = _barFill.rectTransform;
                fill.pivot = fill.anchorMin = fill.anchorMax = new Vector2(0f, 0.5f);
                fill.anchoredPosition = Vector2.zero;
            }
            _barTrack.gameObject.SetActive(true);
            _barFill.color = color ?? SonarStyle.Echo;
            _barFill.rectTransform.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(done), BarHeight);
        }

        // No internet: the same places, with waves behind the words.
        public void SayOffline(string headline, string info)
        {
            Say(headline, info);
            if (_waves == null) _waves = OfflineWaves.Make(transform as RectTransform, new Vector2(BoxWidth, BoxHeight), _title.transform.GetSiblingIndex());
            _waves.gameObject.SetActive(true);
            _waves.KeepClear(_title, _headline, _info);
        }

        public void SayInfo(string info, Color color)
        {
            _infoSign.Set(SonarStyle.Caps(info));
            _info.color = color;
        }

        // Null texts hide the row.
        public void SetRow(int i, string left, string right, Color rightColor)
        {
            var row = _rows[i];
            row.Line.gameObject.SetActive(left != null);
            row.Left.gameObject.SetActive(left != null);
            row.Right.gameObject.SetActive(left != null);
            if (left == null) return;
            row.Left.text = SonarStyle.Caps(left);
            row.Right.text = SonarStyle.Caps(right);
            row.Right.color = rightColor;
        }

        // Null hides the button; OK alone sits in the middle.
        public void SetMain(string label, Action onTap)
        {
            Set(mainButton, label);
            _onMain = onTap;
            okButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(label != null ? (MainWidth + ButtonGap) * 0.5f : 0f, ButtonsY);
        }

        public void SetSmall(string label, Action onTap)
        {
            Set(smallButton, label);
            _onSmall = onTap;
        }

        private static void Set(Button button, string label)
        {
            button.gameObject.SetActive(label != null);
            var text = button.GetComponentInChildren<Text>(true);
            if (label != null && text != null) text.text = SonarStyle.Caps(label);
        }

        public void Close() => Destroy(gameObject);
    }
}
