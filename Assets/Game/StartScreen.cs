using UnityEngine;
using EchoLocation.Core;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // Start screen in the Sonar look: rings behind a star and the spaced
    // title, the headphones line, then START / LEVEL / SETTINGS in one row
    // (a second row would fall off a wide phone's screen: the canvas
    // matches width, so the visible height can be ~860 units), and the
    // stars earned so far in the top-right corner. (The CONNECTED / NO
    // CONNECTION line was removed, Gor 19 Dec; MORE LEVELS still says so.)
    //
    // Built at runtime inside Game.unity's canvas by GameBootstrap when the
    // scene opens on the menu (there is no separate Start scene): the START
    // button is a copy of the pause menu's Resume button.
    public class StartScreen : MonoBehaviour
    {
        public Button startButton;
        public Text titleText;
        public Text headphonesText;
        public LevelChoiceButton levelButton;
        public SettingsButton settingsButton;

        private const float RowY = -190f;
        // START, LEVEL and SETTINGS are all this wide (Gor, 19 Dec: equal
        // sizes), spanning the same row as before.
        private const float RowButtonWidth = 450f;
        private const float RowPitch = 482f;

        public static StartScreen Build(RectTransform canvas, Button template)
        {
            if (canvas == null) return null;
            var go = new GameObject("StartMenu", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();

            var screen = go.AddComponent<StartScreen>();
            screen.titleText = SonarStyle.MakeText(rect, "Title", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 150f));
            screen.headphonesText = SonarStyle.MakeText(rect, "Headphones", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 150f));
            if (template != null)
            {
                var button = Instantiate(template.gameObject, rect, false);
                button.name = "StartButton";
                button.SetActive(true);
                screen.startButton = button.GetComponent<Button>();
                screen.startButton.onClick.RemoveAllListeners();
            }
            screen.Layout();
            if (screen.startButton != null) OfflineReminder.On(go, canvas, screen.startButton);
            ReleaseNotifications.AskAfterPlaying();
            return screen;
        }

        private void Layout()
        {
            if (Camera.main != null) Camera.main.backgroundColor = SonarStyle.Ground;
            LevelSession.EnsurePlayable();

            var parent = transform as RectTransform;
            if (parent != null)
            {
                SonarStyle.Rings(parent, new Vector2(0f, 100f), 6, 91f, 0.16f);
                SonarStyle.MakeImage(parent, "TitleStar", ProceduralSprites.Star4(), Color.white, new Vector2(56f, 56f), new Vector2(0f, 215f));
                ShowStarTotal(parent);
            }

            if (titleText != null)
            {
                titleText.text = SonarStyle.Caps(Strings.Get(StringKey.Title));
                SonarStyle.Title(titleText, 78, SonarStyle.Ink);
                Place(titleText.rectTransform, new Vector2(0f, 95f), new Vector2(1800f, 130f));
                // Seven taps on the title switch test mode on or off
                // (CloudLevels.TestMode: every level open, Google's test ads).
                var taps = titleText.gameObject.AddComponent<Button>();
                taps.transition = Selectable.Transition.None;
                titleText.raycastTarget = true;
                taps.onClick.AddListener(OnTitleTapped);
            }
            if (parent != null)
            {
                _testLabel = SonarStyle.MakeText(parent, "TestMode", new Vector2(0f, 1f), new Vector2(50f, -50f), new Vector2(600f, 50f), TextAnchor.MiddleLeft);
                SonarStyle.Label(_testLabel, SonarStyle.LabelFontSize, SonarStyle.Gold);
                ShowTestLabel();
            }
            if (headphonesText != null)
            {
                headphonesText.text = SonarStyle.Caps(Strings.Get(StringKey.HeadphonesNotice));
                headphonesText.alignment = TextAnchor.MiddleCenter;
                SonarStyle.Label(headphonesText, SonarStyle.LabelFontSize, SonarStyle.Muted);
                Place(headphonesText.rectTransform, new Vector2(0f, -35f), new Vector2(1600f, 60f));
            }

            if (startButton == null) return;
            // Clone first, then style: the clones are copies of Start.
            // Settings opens over the whole start menu (the canvas).
            var canvas = transform.parent as RectTransform;
            var settings = SettingsButton.CreateFrom(startButton, canvas);
            settingsButton = settings;
            var level = LevelChoiceButton.CreateFrom(startButton, Vector2.zero);
            levelButton = level;
            SonarStyle.StyleButton(startButton, SonarStyle.Kind.Primary, Strings.Get(StringKey.StartButton), RowButtonWidth, new Vector2(-RowPitch, RowY));
            if (level != null) SonarStyle.StyleButton(level.GetComponent<Button>(), SonarStyle.Kind.Secondary, null, RowButtonWidth, new Vector2(0f, RowY));
            if (settings != null) SonarStyle.StyleButton(settings.GetComponent<Button>(), SonarStyle.Kind.Secondary, Strings.Get(StringKey.Settings), RowButtonWidth, new Vector2(RowPitch, RowY));

            // QUIT under the row (Gor, 20 Dec). Not on iOS: Apple doesn't
            // let apps close themselves; players leave with the home gesture.
            if (Application.platform != RuntimePlatform.IPhonePlayer)
            {
                var quitGo = Instantiate(startButton.gameObject, startButton.transform.parent, false);
                quitGo.name = "QuitButton";
                var quit = quitGo.GetComponent<Button>();
                quit.onClick.RemoveAllListeners();
                SonarStyle.StyleButton(quit, SonarStyle.Kind.Plain, Strings.Get(StringKey.QuitGame), 300f, new Vector2(0f, RowY - 150f));
                quit.onClick.AddListener(QuitGame);
                quitButton = quit;
            }

            // Marked last: the other buttons are copies of START.
            startButton.onClick.AddListener(OnStartClicked);
            int next = LevelSession.FirstUnpassed();
            if (parent != null && !LevelUnlocks.IsLevelOpen(next))
                startAd = BlockAd.Mark(startButton, parent, LevelBlocks.Of(next), () => Play(next));
            else if (parent != null && LevelSession.NeedsStars(next)) StarPopup.Mark(startButton, parent, next);
        }

        // Opens the level select once the menu is up (GameBootstrap.ShowLevels).
        public static bool OpenLevels;

        private void Start()
        {
            if (!OpenLevels) return;
            OpenLevels = false;
            if (levelButton != null) levelButton.ShowSelect();
        }

        public Button quitButton;
        public BlockAd startAd;

        private Text _testLabel;
        private int _titleTaps;
        private float _lastTitleTap;

        private void OnTitleTapped()
        {
            _titleTaps = Time.unscaledTime - _lastTitleTap < 1f ? _titleTaps + 1 : 1;
            _lastTitleTap = Time.unscaledTime;
            if (_titleTaps < 7) return;
            _titleTaps = 0;
            CloudLevels.TestMode = !CloudLevels.TestMode;
            ShowTestLabel();
        }

        private void ShowTestLabel()
        {
            if (_testLabel != null) _testLabel.text = CloudLevels.TestMode ? "TEST MODE ON" : "";
        }

        // Closes the game on the phone; does nothing in the Unity editor.
        private static void QuitGame() => Application.Quit();

        private static void ShowStarTotal(RectTransform parent)
        {
            int earned = 0;
            foreach (var id in LevelSession.Order) earned += LevelSession.BestStars(id);
            int possible = 3 * LevelSession.Count;
            if (possible == 0) return;
            var text = SonarStyle.MakeText(parent, "StarTotal", new Vector2(1f, 1f), new Vector2(-50f, -50f), new Vector2(300f, 50f), TextAnchor.MiddleRight);
            SonarStyle.Label(text, SonarStyle.LabelFontSize, SonarStyle.Gold);
            text.text = Strings.Format(StringKey.StarTotal, earned, possible);
            var star = SonarStyle.MakeImage(parent, "StarTotalIcon", ProceduralSprites.Star4(), SonarStyle.Gold, new Vector2(30f, 30f), Vector2.zero);
            var r = star.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
            r.anchoredPosition = new Vector2(-50f - text.preferredWidth - 0.22f * SonarStyle.LabelFontSize * text.text.Length - 28f, -50f);
        }

        private static void Place(RectTransform r, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = position;
            r.sizeDelta = size;
        }

        // START continues the run: the first level not yet passed (level 1
        // in a new game), after the ad if its ten levels need one. Any other level
        // is picked in the level select.
        private void OnStartClicked()
        {
            int next = LevelSession.FirstUnpassed();
            if (LevelSession.NeedsStars(next)) StarPopup.Show(transform.parent as RectTransform, startButton, next, levelButton.ShowSelect);
            else if (startAd != null && !LevelUnlocks.IsLevelOpen(next)) startAd.Watch();
            else Play(next);
        }

        private void Play(int index) => OfflinePlay.Start(index, transform.parent as RectTransform, startButton, () =>
        {
            LevelSession.CurrentIndex = index;
            GameBootstrap.Play();
        });
    }
}
