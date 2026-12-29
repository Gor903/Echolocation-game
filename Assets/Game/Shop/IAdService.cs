using System;

namespace EchoLocation.Game
{
    public enum RewardedPlacement
    {
        UnlockPack,
    }

    public enum AdOutcome
    {
        Earned,       // watched to the end
        Dismissed,    // closed early: no reward
        Unavailable,  // no ad could be loaded or shown
        Cancelled,    // the player left, or asked for another ad: nothing to say or open
    }

    // The single ad seam (as in Gor's 2048), so the game builds, runs and tests with no ad SDK.
    public interface IAdService
    {
        void Init();

        // Loads an ad first if none is ready, so the answer can take several seconds.
        // Only one request waits at a time, and an ad that arrives when
        // `stillWanted` says no is not shown: both answer Cancelled.
        void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done, Func<bool> stillWanted = null);

        void ShowPrivacyOptions();
    }
}
