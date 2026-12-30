using System;
using UnityEngine;

namespace EchoLocation.Game
{
    // No SDK, no network. In the editor a rewarded "ad" counts as watched at
    // once, so the unlock flow can be tried by hand; elsewhere it fails like a no-fill.
    public sealed class NullAdService : IAdService
    {
        private readonly bool _editor;

        public NullAdService(bool editor) => _editor = editor;

        public void Init() { }

        public void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done, Func<bool> stillWanted = null)
        {
            var outcome = _editor ? AdOutcome.Earned : AdOutcome.Unavailable;
            if (_editor) Debug.Log($"Ads: pretend rewarded ad for {placement}: {outcome} (editor)");
            done?.Invoke(outcome);
        }

        public void ShowPrivacyOptions() => Application.OpenURL(AdSettings.PrivacyPolicyUrl);
    }
}
