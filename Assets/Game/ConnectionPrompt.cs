using System;
using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // Gor (18 Dec): without internet a popup reminds the player to connect:
    // NO CONNECTION / "Turn on Wi-Fi or mobile data to ...", with TRY AGAIN
    // and OK. Here for opening ten levels with an ad
    // and for starting ten new ones (OfflinePlay); MORE LEVELS says the
    // same inside its own popup (PackOfferPanel). Both are an InfoPopup.
    public class ConnectionPrompt : MonoBehaviour
    {
        public Button retryButton;
        public Button okButton;

        // Editor menu: pretend the phone is offline.
        public static bool DebugOffline;

        public static bool HasInternet => !DebugOffline && Application.internetReachability != NetworkReachability.NotReachable;

        // `template` is any menu button to copy; `retry` runs after the popup
        // closes from TRY AGAIN.
        public static ConnectionPrompt Show(RectTransform parent, Button template, Action retry)
        {
            if (parent == null || template == null) return null;
            var existing = parent.GetComponentInChildren<ConnectionPrompt>();
            if (existing != null) return existing;

            var popup = InfoPopup.Open(parent, template, "ConnectionPrompt", StringKey.MoreLevels);
            var prompt = popup.gameObject.AddComponent<ConnectionPrompt>();
            Fill(popup, StringKey.ConnectToOpen, () =>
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
            popup.SayOffline(Strings.Get(StringKey.NoConnection), Strings.Get(message));
            popup.SetMain(Strings.Get(StringKey.TryAgain), retry);
        }
    }
}
