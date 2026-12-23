using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Without internet the menu says once each time the game is opened how
    // far the player can go (Gor, 23 Dec: "just reminder"); OK closes it.
    // The connection itself is asked for by OfflinePlay.
    public class OfflineReminder : MonoBehaviour
    {
        private const float LookEverySeconds = 0.5f;

        private static bool _shown;

        private RectTransform _parent;
        private Button _template;
        private InfoPopup _popup;
        private float _nextLook;
        private bool _wasOffline;

        // `parent` is the canvas the menu's screens open on.
        public static void On(GameObject menu, RectTransform parent, Button template)
        {
            var reminder = menu.AddComponent<OfflineReminder>();
            reminder._parent = parent;
            reminder._template = template;
            reminder.Look();
        }

        public static void ForgetForTests() => _shown = false;

        private void Update()
        {
            if (Time.unscaledTime >= _nextLook) Look();
        }

        private void Look()
        {
            _nextLook = Time.unscaledTime + LookEverySeconds;
            if (OfflinePlay.IsOffline)
            {
                _wasOffline = true;
                if (!_shown) Show();
                return;
            }
            if (!_wasOffline) return;
            _wasOffline = false;
            if (_popup != null) _popup.Close();
            // The check at launch had no connection.
            ReleaseWatch.CheckNow();
        }

        private void Show()
        {
            _shown = true;
            _popup = InfoPopup.Open(_parent, _template, "OfflineReminder", StringKey.Title);
            _popup.Say(Strings.Get(StringKey.NoConnection), Message());
        }

        // "Play up to level 10 offline · 11-20 need internet"
        private static string Message()
        {
            int next = LevelSession.FirstUnpassed();
            int block = LevelBlocks.Of(next);
            if (!OfflinePlay.CanStart(next))
                return Strings.Format(StringKey.NeedInternet, LevelBlocks.RangeLabel(block));
            int after = block + 1;
            return LevelBlocks.FirstLevel(after) < LevelSession.Count
                ? Strings.Format(StringKey.PlayOfflineUpTo, LevelBlocks.FirstLevel(after), LevelBlocks.RangeLabel(after))
                : Strings.Get(StringKey.NewLevelsNeedInternet);
        }
    }
}
