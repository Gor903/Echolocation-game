using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // The settings screen (Gor, 19 Dec), opened by the SETTINGS button on
    // the start menu and in the pause menu:
    //  - SOUND: <name>: the player's call/echo sound; each tap moves to the
    //    next one and plays it (SoundChoiceButton, saved in SoundSettings);
    //  - EXIT TWINKLE: ON/OFF: the exit's twinkle every 2.5 s. Off silences
    //    only the sound; the hint light and the exit's waves stay;
    //  - NOTIFICATIONS: ON/OFF: the message on the day new levels come out
    //    (ReleaseNotifications); OFF too when the phone blocks them;
    //  - PRIVACY: the ad consent form (or the privacy policy).
    // RESTORE PURCHASES is only where packs are sold or opened with an ad
    // (Gor, 23 Dec). The back arrow closes it. Built at runtime over whatever opened it,
    // like LevelSelect: no scene of its own.
    public class SettingsScreen : MonoBehaviour
    {
        public Button backButton;
        public Button soundButton;
        public Button exitTwinkleButton;
        public Button notificationsButton;
        public Button privacyButton;

        private const float ButtonWidth = 760f;
        private const float ButtonPitch = 135f;

        private System.Action _onClose;
        private Text _twinkleLabel;
        private Text _notificationsLabel;

        public static SettingsScreen Open(RectTransform parent, Button template, System.Action onClose)
        {
            if (parent == null || template == null) return null;
            var rect = SonarStyle.MakePanel(parent, "Settings", SonarStyle.Ground);
            var screen = rect.gameObject.AddComponent<SettingsScreen>();
            screen._onClose = onClose;
            screen.Build(rect, template);
            return screen;
        }

        private void Build(RectTransform rect, Button template)
        {
            SonarStyle.Rings(rect, new Vector2(0f, 0f), 6, 91f, 0.08f);
            SonarStyle.Bleed(rect);

            var title = SonarStyle.MakeText(rect, "Title", new Vector2(0.5f, 1f), new Vector2(0f, SonarStyle.HeaderY), new Vector2(1000f, 90f));
            title.text = SonarStyle.Caps(Strings.Get(StringKey.Settings));
            title.alignment = TextAnchor.MiddleCenter;
            SonarStyle.Title(title, 56, SonarStyle.Ink);

            // A plain copy of the button that opened us, to clone from.
            var clean = Clone(template, rect, "Template");
            clean.gameObject.SetActive(false);

            backButton = SonarStyle.BackArrow(rect, Close);

            var sound = SoundChoiceButton.CreateFrom(clean, Vector2.zero, rect);
            if (sound != null)
            {
                soundButton = sound.GetComponent<Button>();
                soundButton.gameObject.SetActive(true);
                SonarStyle.StyleButton(soundButton, SonarStyle.Kind.Secondary, null, ButtonWidth, new Vector2(0f, ButtonPitch));
            }

            exitTwinkleButton = Clone(clean, rect, "ExitTwinkleButton");
            SonarStyle.StyleButton(exitTwinkleButton, SonarStyle.Kind.Secondary, SoundSettings.ExitTwinkleLabel(SoundSettings.ExitTwinkle),
                ButtonWidth, Vector2.zero);
            _twinkleLabel = exitTwinkleButton.GetComponentInChildren<Text>(true);
            exitTwinkleButton.onClick.AddListener(ToggleExitTwinkle);

            notificationsButton = Clone(clean, rect, "NotificationsButton");
            SonarStyle.StyleButton(notificationsButton, SonarStyle.Kind.Secondary, ReleaseNotifications.Label, ButtonWidth, new Vector2(0f, -ButtonPitch));
            _notificationsLabel = notificationsButton.GetComponentInChildren<Text>(true);
            notificationsButton.onClick.AddListener(() => ReleaseNotifications.Toggle(ShowNotifications));

            // Ad consent can be changed at any time (UMP); without a form it opens the privacy policy.
            privacyButton = Clone(clean, rect, "PrivacyButton");
            SonarStyle.StyleButton(privacyButton, SonarStyle.Kind.Secondary, Strings.Get(StringKey.Privacy), ButtonWidth, new Vector2(0f, -2f * ButtonPitch));
            privacyButton.onClick.AddListener(() => Monetization.Ads.ShowPrivacyOptions());
        }

        private void ToggleExitTwinkle()
        {
            SoundSettings.ExitTwinkle = !SoundSettings.ExitTwinkle;
            if (_twinkleLabel != null) _twinkleLabel.text = SonarStyle.Caps(SoundSettings.ExitTwinkleLabel(SoundSettings.ExitTwinkle));
        }

        private void ShowNotifications()
        {
            if (this != null && _notificationsLabel != null) _notificationsLabel.text = SonarStyle.Caps(ReleaseNotifications.Label);
        }

        // Back from the phone's own settings, where they may have been allowed.
        private void OnApplicationFocus(bool focused)
        {
            if (focused) ShowNotifications();
        }

        public void Close()
        {
            var onClose = _onClose;
            _onClose = null;
            Destroy(gameObject);
            onClose?.Invoke();
        }

        // A copy of a menu button with none of the menu buttons' own
        // behaviour (LEVEL / SOUND / SETTINGS) and no listeners.
        public static Button Clone(Button template, RectTransform parent, string name)
        {
            var go = Instantiate(template.gameObject, parent, false);
            go.name = name;
            go.SetActive(true);
            StripMenuBehaviour(go);
            var button = go.GetComponent<Button>();
            button.interactable = true;
            button.onClick.RemoveAllListeners();
            return button;
        }

        // Immediate, so a copy made from this one right away is clean too.
        public static void StripMenuBehaviour(GameObject go)
        {
            var level = go.GetComponent<LevelChoiceButton>();
            if (level != null) DestroyImmediate(level);
            var sound = go.GetComponent<SoundChoiceButton>();
            if (sound != null) DestroyImmediate(sound);
            var settings = go.GetComponent<SettingsButton>();
            if (settings != null) DestroyImmediate(settings);
        }
    }
}
