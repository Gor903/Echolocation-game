using System;
using System.Collections.Generic;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // A store whose next payment goes the way the story says.
    public sealed class StoryStore : IPurchaseService
    {
        public PurchaseOutcome Outcome;
        public int Paid;

        public event Action Changed;

        public bool CanRestore => true;

        public void Init() { }

        public void SetProducts(IEnumerable<string> productIds) { }

        public string PriceOf(string productId) => "$2.99";

        public void Buy(string productId, Action<PurchaseOutcome> done)
        {
            if (Outcome == PurchaseOutcome.Bought)
            {
                Paid++;
                PackOwnership.GrantProduct(productId);
                Changed?.Invoke();
            }
            done?.Invoke(Outcome);
        }

        public void Restore(Action<bool> done) => done?.Invoke(true);
    }

    public sealed class StoryAds : IAdService
    {
        public AdOutcome Outcome;

        public void Init() { }

        public void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done, Func<bool> stillWanted = null) => done?.Invoke(Outcome);

        public void ShowPrivacyOptions() { }
    }
}
