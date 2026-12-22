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
    }

    // The single ad seam (as in Gor's 2048), so the game builds, runs and tests with no ad SDK.
    public interface IAdService
    {
        void Init();

        // Loads an ad first if none is ready, so the answer can take several seconds.
        void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done);

        void ShowPrivacyOptions();
    }
}
