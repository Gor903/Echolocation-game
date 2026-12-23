using System;
using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // Gor (18 Dec): without internet a popup reminds the player to connect:
    // NO CONNECTION / "Turn on Wi-Fi or mobile data to ...", with TRY AGAIN
    // and OK. Here for opening ten levels with an ad and for NEXT
    // LEVEL; MORE LEVELS says the
    // same inside its own popup (PackOfferPanel). Both are an InfoPopup.
    public class ConnectionPrompt : MonoBehaviour
    {
        public Button retryButton;
        public Button okButton;

        // Editor menu: pretend the phone is offline.
        public static bool DebugOffline;

        public static bool HasInternet => !DebugOffline && Application.internetReachability != NetworkReachability.NotReachable;

        // Whether to stop the player from starting to play. Test machines may
        // have no network of their own, so there only DebugOffline counts.
        public static bool BlocksPlay => DebugOffline || (!TestRun.Is && !HasInternet);

        // `template` is any menu button to copy; `retry` runs after the popup
        // closes from TRY AGAIN.
        public static ConnectionPrompt Show(RectTransform parent, Button template, Action retry, StringKey message = StringKey.ConnectToOpen)
        {
            if (parent == null || template == null) return null;
            var existing = parent.GetComponentInChildren<ConnectionPrompt>();
            if (existing != null) return existing;

            var popup = InfoPopup.Open(parent, template, "ConnectionPrompt", StringKey.MoreLevels);
            var prompt = popup.gameObject.AddComponent<ConnectionPrompt>();
            Fill(popup, message, () =>
            {
                popup.Close();
                retry?.Invoke();
            });
            prompt.retryButton = popup.mainButton;
            prompt.okButton = popup.okButton;
            return prompt;
        }

        public static void Fill(InfoPopup popup, StringKey message, Action retry)
        {
            popup.Say(Strings.Get(StringKey.NoConnection), Strings.Get(message));
            popup.SetMain(Strings.Get(StringKey.TryAgain), retry);
        }
    }
}
