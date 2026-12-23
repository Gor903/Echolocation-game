using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // The level select screen, opened from the start menu's LEVEL button.
    // All levels in a grid, ten to a row (one row per pack):
    //  - passed levels: white frame, the number and the best stars in gold;
    //  - the next level to play: cyan frame, no stars yet;
    //  - ten levels that need an ad, once the levels before are passed: the
    //    whole row under a light blur; tapping it plays the ad (BlockAd);
    //  - locked levels: dim frame, dim number and a padlock; not tappable.
    // Every tenth level (Core.Boss: harder, limited waves) has a red tile
    // in all three states: light red fill once passed, strong red fill when
    // it is next, dim red when locked. No tag or name says so (Gor, 22 Dec).
    // Tapping a passed or open level plays it at once.
    // Forty levels to a page; < and > at the sides turn pages once packs
    // were downloaded. MORE LEVELS (top right, always there) downloads any
    // new packs (CloudLevels), or shows the packs to come and how to unlock
    // the next one (PackOfferPanel).
    //
    // Built at runtime over the start menu (no scene of its own); the
    // back arrow closes it again. Sized to fit beside an iPhone's camera
    // cutout, whose safe area is about 1650 x 795 canvas units.
    public class LevelSelect : MonoBehaviour
    {
        public const int Columns = 10;
        public const int PageSize = 40;
        private const float ArrowX = 775f;
        private const float ArrowWidth = 97f;
        private const float TileSize = 122f;
        private const float PitchX = 146f;
        private const float PitchY = 157f;
        private const float TopRowY = 190f;
        private const float CoverWidth = 1456f;
        private const float CoverHeight = 138f;
        private const float MoreWidth = 360f;
        private const float MoreInset = 14f;     // off the screen's corner on phones with no cutout
        private const float CoverIcon = 52f;
        private static readonly Color CoverHaze = new Color(0.56f, 0.75f, 0.78f, 0.07f);
        private static readonly Color CoverPressed = new Color(0.56f, 0.75f, 0.78f, 0.2f);
        private const float RedFill = 0.2f;
        private const float RedFillNext = 0.55f;
        private const float RedFillPressed = 0.75f;

        public Button backButton;
        public Button[] tiles;
        // Over each row that needs an ad, by block number.
        public readonly Dictionary<int, Button> covers = new Dictionary<int, Button>();
        public Button prevButton;
        public Button nextButton;
        public Button moreButton;
        public int Page { get; private set; }

        private System.Action _onClose;
        private RectTransform _canvas;
        private Button _template;
        private Text _title;

        public static int PageCount => Mathf.Max(1, (LevelSession.Count + PageSize - 1) / PageSize);

        public static LevelSelect Open(RectTransform canvas, Button template, System.Action onClose, int page = -1)
        {
            if (canvas == null || template == null) return null;
            var rect = SonarStyle.MakePanel(canvas, "LevelSelect", SonarStyle.Ground);
            var select = rect.gameObject.AddComponent<LevelSelect>();
            select._onClose = onClose;
            select._canvas = canvas;
            select._template = template;
            select.Build(rect, template);
            // Start on the page of the chosen level.
            select.ShowPage(page >= 0 ? page : LevelSession.CurrentIndex / PageSize);
            return select;
        }

        private void Build(RectTransform rect, Button template)
        {
            SonarStyle.Rings(rect, new Vector2(0f, 0f), 6, 91f, 0.08f);
            SonarStyle.Bleed(rect);

            var title = SonarStyle.MakeText(rect, "Title", new Vector2(0.5f, 1f), new Vector2(0f, SonarStyle.HeaderY), new Vector2(1000f, 90f));
            title.text = SonarStyle.Caps(Strings.Get(StringKey.ChooseLevel));
            title.alignment = TextAnchor.MiddleCenter;
            SonarStyle.Title(title, 44, SonarStyle.Ink);
            _title = title;

            backButton = SonarStyle.BackArrow(rect, Close);

            int count = LevelSession.Count;
            tiles = new Button[count];
            for (int i = 0; i < count; i++)
            {
                int slot = i % PageSize;
                int row = slot / Columns, col = slot % Columns;
                var position = new Vector2((col - (Columns - 1) * 0.5f) * PitchX, TopRowY - row * PitchY);
                tiles[i] = MakeTile(rect, template, i, LevelSession.StateOf(i), position);
            }

            for (int i = 0; i < count; i += LevelBlocks.Size)
                if (LevelSession.StateOf(i) == LevelState.AdLocked) CoverRow(rect, template, LevelBlocks.Of(i));

            float arrowY = TopRowY - 1.5f * PitchY;
            prevButton = Clone(template, rect, "PrevPage");
            SonarStyle.StyleButton(prevButton, SonarStyle.Kind.Plain, Strings.Get(StringKey.PagePrev), ArrowWidth, new Vector2(-ArrowX, arrowY));
            prevButton.onClick.AddListener(() => ShowPage(Page - 1));
            nextButton = Clone(template, rect, "NextPage");
            SonarStyle.StyleButton(nextButton, SonarStyle.Kind.Plain, Strings.Get(StringKey.PageNext), ArrowWidth, new Vector2(ArrowX, arrowY));
            nextButton.onClick.AddListener(() => ShowPage(Page + 1));

            moreButton = Clone(template, rect, "MoreLevels");
            SonarStyle.StyleButton(moreButton, SonarStyle.Kind.Primary, Strings.Get(StringKey.MoreLevels), MoreWidth, Vector2.zero);
            var more = moreButton.GetComponent<RectTransform>();
            more.anchorMin = more.anchorMax = new Vector2(1f, 1f);
            more.anchoredPosition = new Vector2(-MoreWidth * 0.5f - MoreInset, SonarStyle.HeaderY - 3f - MoreInset);
            moreButton.onClick.AddListener(LoadMore);
        }

        public void ShowPage(int page)
        {
            Page = Mathf.Clamp(page, 0, PageCount - 1);
            for (int i = 0; i < tiles.Length; i++) tiles[i].gameObject.SetActive(i / PageSize == Page);
            foreach (var cover in covers) cover.Value.gameObject.SetActive(LevelBlocks.FirstLevel(cover.Key) / PageSize == Page);
            prevButton.gameObject.SetActive(Page > 0);
            nextButton.gameObject.SetActive(Page < PageCount - 1);
            if (_title != null)
            {
                string text = Strings.Get(StringKey.ChooseLevel);
                if (PageCount > 1)
                    text += $"  {Page * PageSize + 1}-{Mathf.Min(LevelSession.Count, (Page + 1) * PageSize)}";
                _title.text = SonarStyle.Caps(text);
            }
        }

        // MORE LEVELS: download the next pack, then reopen on its first page.
        private void LoadMore()
        {
            if (CloudLevels.Busy) return;
            if (!ConnectionPrompt.HasInternet)
            {
                SetMoreLabel(StringKey.MoreLevels);
                ConnectionPrompt.Show(transform as RectTransform, _template, LoadMore);
                return;
            }
            SetMoreLabel(StringKey.LoadingLevels);
            int firstNew = LevelSession.Count;
            CloudLevels.Fetch(true, (outcome, added) =>
            {
                if (this == null) return; // closed while loading
                if (outcome == CloudLevels.Outcome.Added)
                {
                    Reopen(firstNew);
                    return;
                }
                if (outcome == CloudLevels.Outcome.Offline)
                {
                    SetMoreLabel(StringKey.MoreLevels);
                    ConnectionPrompt.Show(transform as RectTransform, _template, LoadMore);
                    return;
                }
                if (outcome == CloudLevels.Outcome.Locked)
                {
                    SetMoreLabel(StringKey.MoreLevels);
                    PackOfferPanel.Show(transform as RectTransform, _template, Reopen);
                    return;
                }
                SetMoreLabel(MessageFor(outcome));
            });
        }

        // Rebuilt with the new levels, on the page of the first new one.
        private void Reopen(int firstNew)
        {
            if (this == null) return;
            var canvas = _canvas;
            var template = _template;
            var onClose = _onClose;
            _onClose = null;
            Destroy(gameObject);
            Open(canvas, template, onClose, firstNew / PageSize);
        }

        public static StringKey MessageFor(CloudLevels.Outcome outcome)
        {
            switch (outcome)
            {
                case CloudLevels.Outcome.Offline: return StringKey.NoConnection;
                case CloudLevels.Outcome.NeedsUpdate: return StringKey.NeedsGameUpdate;
                case CloudLevels.Outcome.Added: return StringKey.MoreLevels;
                default: return StringKey.NoNewLevels;
            }
        }

        private void SetMoreLabel(StringKey key)
        {
            var label = moreButton != null ? moreButton.GetComponentInChildren<Text>(true) : null;
            if (label != null) label.text = SonarStyle.Caps(Strings.Get(key));
        }

        private Button MakeTile(RectTransform parent, Button template, int index, LevelState state, Vector2 position)
        {
            var button = Clone(template, parent, $"Level{index + 1:00}");
            // Under the blur a level looks as it will once the ad was watched.
            bool next = state == LevelState.Open || state == LevelState.AdLocked;
            var kind = next ? SonarStyle.Kind.Primary : SonarStyle.Kind.Secondary;
            SonarStyle.StyleButton(button, kind, Strings.Format(StringKey.LevelTileNumber, index + 1), TileSize, position);
            var rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(TileSize, TileSize);

            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.fontSize = 35;
                // Number in the upper part; stars or the lock go below it.
                label.rectTransform.offsetMin = new Vector2(0f, 40f);
                label.rectTransform.offsetMax = new Vector2(0f, -5f);
            }

            bool red = Boss.IsBossLevel(index + 1);
            var img = button.GetComponent<Image>();
            if (red)
            {
                if (img != null)
                {
                    img.sprite = ProceduralSprites.Frame(next ? RedFillNext : RedFill);
                    img.color = SonarStyle.Red;
                }
                button.spriteState = new SpriteState { pressedSprite = ProceduralSprites.Frame(RedFillPressed) };
                if (label != null) label.color = SonarStyle.Ink;
            }

            switch (state)
            {
                case LevelState.Passed:
                    SonarStyle.Stars(rect, new Vector2(0f, -31f), LevelSession.BestStars(LevelSession.Order[index]), 26f, 31f);
                    break;
                case LevelState.Locked:
                    var line = red ? SonarStyle.Red : SonarStyle.Ink;
                    if (img != null) img.color = new Color(line.r, line.g, line.b, red ? 0.4f : 0.12f);
                    if (label != null) label.color = new Color(SonarStyle.Muted.r, SonarStyle.Muted.g, SonarStyle.Muted.b, 0.45f);
                    SonarStyle.MakeImage(rect, "Lock", ProceduralSprites.LockIcon(),
                        new Color(SonarStyle.Muted.r, SonarStyle.Muted.g, SonarStyle.Muted.b, 0.55f), new Vector2(24f, 24f), new Vector2(0f, -31f));
                    // Not tappable, and no pressed look.
                    button.interactable = false;
                    button.transition = Selectable.Transition.None;
                    break;
            }

            if (state != LevelState.Locked)
            {
                int i = index;
                button.onClick.AddListener(() =>
                {
                    if (covers.TryGetValue(LevelBlocks.Of(i), out var cover)) cover.onClick.Invoke();
                    else Play(i);
                });
            }
            return button;
        }

        // Ten levels that need an ad (Gor, 23 Dec): their tiles blurred, and
        // over them one wide button that plays it. Watched: the screen opens
        // again without the blur.
        private void CoverRow(RectTransform parent, Button template, int block)
        {
            int first = LevelBlocks.FirstLevel(block);
            for (int i = first; i < first + LevelBlocks.Size && i < tiles.Length; i++) UiBlur.AddTo(tiles[i].gameObject);

            float y = TopRowY - first % PageSize / Columns * PitchY;
            var cover = Clone(template, parent, $"AdCover{first + 1}");
            SonarStyle.StyleButton(cover, SonarStyle.Kind.Plain, "", CoverWidth, new Vector2(0f, y));
            var rect = cover.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(CoverWidth, CoverHeight);
            var colors = cover.colors;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = CoverHaze;
            colors.pressedColor = CoverPressed;
            cover.colors = colors;

            // Darker in the middle, so the line reads over the numbers.
            var shade = SonarStyle.MakeImage(rect, "Shade", ProceduralSprites.SoftDot(),
                new Color(SonarStyle.Ground.r, SonarStyle.Ground.g, SonarStyle.Ground.b, 0.6f), new Vector2(900f, 130f), Vector2.zero);
            shade.transform.SetAsFirstSibling();
            var frame = SonarStyle.MakeImage(rect, "Frame", ProceduralSprites.Frame(0f),
                new Color(SonarStyle.Gold.r, SonarStyle.Gold.g, SonarStyle.Gold.b, 0.3f), rect.sizeDelta, Vector2.zero);
            frame.type = Image.Type.Sliced;

            var icon = SonarStyle.MakeImage(rect, "AdIcon", ProceduralSprites.AdIcon(), SonarStyle.Gold, new Vector2(CoverIcon, CoverIcon), Vector2.zero);
            var line = cover.GetComponentInChildren<Text>(true);
            line.color = SonarStyle.Gold;
            var ad = BlockAd.Attach(line, transform as RectTransform, _template, block, () => Reopen(first), () =>
            {
                // The sign and the line together sit in the middle.
                float width = line.preferredWidth + SonarStyle.ButtonSpacing * line.fontSize * (line.text.Length - 1);
                float half = (width + CoverIcon * 1.5f) * 0.5f;
                icon.rectTransform.anchoredPosition = new Vector2(CoverIcon * 0.5f - half, 0f);
                BlockAd.ShiftX(line.rectTransform, half - width * 0.5f);
            });
            cover.onClick.AddListener(ad.Watch);
            ad.OfferRestore(rect, new Vector2(CoverWidth * 0.5f - 210f, 0f), 400f);
            covers[block] = cover;
        }

        private static Button Clone(Button template, RectTransform parent, string name)
        {
            var go = Instantiate(template.gameObject, parent, false);
            go.name = name;
            go.SetActive(true);
            // The template may carry the LEVEL button's own behaviour.
            var choice = go.GetComponent<LevelChoiceButton>();
            if (choice != null) Destroy(choice);
            var button = go.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            return button;
        }

        private static void Play(int index)
        {
            LevelSession.CurrentIndex = index;
            GameBootstrap.Play();
        }

        public void Close()
        {
            _onClose?.Invoke();
            Destroy(gameObject);
        }
    }
}
