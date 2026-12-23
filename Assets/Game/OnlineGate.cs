using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // The game needs internet to be opened (Gor, 23 Dec). On the menu, with
    // everything that opens over it, a popup covers the screen while the phone
    // has no connection and goes away by itself once it has one. A level
    // being played is never stopped; NEXT LEVEL asks again (LevelRunner).
    // It looks at the phone's connection, not at the game's own server: if
    // that is down, players can still play.
    public class OnlineGate : MonoBehaviour
    {
        private const float LookEverySeconds = 0.5f;

        private RectTransform _parent;
        private Button _template;
        private InfoPopup _popup;
        private float _nextLook;

        public bool Closed => _popup != null;

        // `parent` is the canvas the menu's screens open on.
        public static OnlineGate On(GameObject menu, RectTransform parent, Button template)
        {
            var gate = menu.AddComponent<OnlineGate>();
            gate._parent = parent;
            gate._template = template;
            gate.Look();
            return gate;
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextLook) Look();
        }

        private void Look()
        {
            _nextLook = Time.unscaledTime + LookEverySeconds;
            if (ConnectionPrompt.BlocksPlay)
            {
                if (_popup == null) Show();
                // Over a screen that opened meanwhile.
                else _popup.transform.SetAsLastSibling();
                return;
            }
            if (_popup == null) return;
            _popup.Close();
            _popup = null;
            // The check at launch had no connection.
            ReleaseWatch.CheckNow();
        }

        private void Show()
        {
            _popup = InfoPopup.Open(_parent, _template, "OnlineGate", StringKey.Title, canClose: false);
            _popup.Say(Strings.Get(StringKey.NoConnection), Strings.Get(StringKey.ConnectToPlay));
            _popup.SetMain(Strings.Get(StringKey.TryAgain), () =>
            {
                _popup.SayInfo(Strings.Get(StringKey.ConnectToPlay), SonarStyle.Gold);
                Look();
            });
            // Apple doesn't let apps close themselves.
            if (Application.platform != RuntimePlatform.IPhonePlayer)
                _popup.SetOk(Strings.Get(StringKey.QuitGame), Application.Quit);
        }

        private void OnDestroy()
        {
            if (_popup != null) _popup.Close();
        }
    }
}
