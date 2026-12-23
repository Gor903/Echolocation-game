using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace EchoLocation.Game
{
    // AdMob behind the seam, as in Gor's 2048: one rewarded unit per placement (no banner: the game is played by ear), held until UMP allows ad requests.
    public sealed class AdMobAdService : IAdService
    {
        // How long a player who tapped an ad button waits for one to load.
        const int LoadTimeoutMs = 12000;

        readonly AdSettings settings = AdSettings.Load();
        // By ad unit, so switching test mode never shows an ad loaded from the other unit.
        readonly Dictionary<string, RewardedAd> rewarded = new Dictionary<string, RewardedAd>();
        readonly HashSet<string> loading = new HashSet<string>();
        Action<bool> onConsent;
        Action onLoaded;
        bool askingConsent, started;

        public void Init()
        {
            MobileAdsEventExecutor.Initialize();
            AskConsent();
            // Consent given in an earlier session already allows requests, so ads need not wait for the round-trip.
            StartIfAllowed();
        }

        void AskConsent()
        {
            if (askingConsent) return;
            askingConsent = true;
            ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning($"Consent update failed: {updateError.Message}");
                    ConsentDone();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    if (formError != null) Debug.LogWarning($"Consent form failed: {formError.Message}");
                    ConsentDone();
                }));
            }));
        }

        void ConsentDone()
        {
            askingConsent = false;
            StartIfAllowed();
            var waiting = onConsent;
            onConsent = null;
            waiting?.Invoke(started);
        }

        // The SDK calls back on its own threads; the game's UI and state are main-thread only.
        static void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

        string UnitFor(RewardedPlacement placement) => settings.RewardedId(placement, CloudLevels.TestMode);

        void StartIfAllowed()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            // Between the consent form and the first ad request, as Apple asks.
            TrackingPrompt.Ask(() => OnMain(() => MobileAds.Initialize(_ => OnMain(() =>
            {
                foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                    Load(UnitFor(placement));
            }))));
        }

        void Load(string unit)
        {
            if (!started || rewarded.ContainsKey(unit) || !loading.Add(unit)) return;
            RewardedAd.Load(unit, new AdRequest(), (ad, error) => OnMain(() =>
            {
                loading.Remove(unit);
                if (error != null) Debug.LogWarning($"Rewarded ad failed to load: {error.GetMessage()}");
                if (ad != null) rewarded[unit] = ad;
                onLoaded?.Invoke();
            }));
        }

        public void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done)
        {
            // Started offline, the game has no consent answer yet: ask again now that an ad is wanted.
            if (!started)
            {
                onConsent += ok =>
                {
                    if (ok) ShowOrLoad(UnitFor(placement), done);
                    else done?.Invoke(AdOutcome.Unavailable);
                };
                AskConsent();
                return;
            }
            ShowOrLoad(UnitFor(placement), done);
        }

        void ShowOrLoad(string unit, Action<AdOutcome> done)
        {
            if (TryShow(unit, done)) return;

            bool waiting = true;
            void Loaded()
            {
                if (!waiting || loading.Contains(unit)) return;
                waiting = false;
                onLoaded -= Loaded;
                if (!TryShow(unit, done)) done?.Invoke(AdOutcome.Unavailable);
            }

            onLoaded += Loaded;
            Load(unit);
            GiveUpLater();

            async void GiveUpLater()
            {
                await Task.Delay(LoadTimeoutMs);
                if (!waiting) return;
                waiting = false;
                onLoaded -= Loaded;
                Debug.LogWarning("Rewarded ad took too long to load");
                done?.Invoke(AdOutcome.Unavailable);
            }
        }

        // False when no ad is ready to show.
        bool TryShow(string unit, Action<AdOutcome> done)
        {
            if (!rewarded.TryGetValue(unit, out RewardedAd ad)) return false;
            rewarded.Remove(unit);
            if (!ad.CanShowAd())
            {
                // Expired.
                ad.Destroy();
                return false;
            }

            bool earned = false, finished = false;

            // Close and fail can both arrive for one ad, and the reward lands before either.
            void Finish(AdOutcome otherwise)
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                done?.Invoke(earned ? AdOutcome.Earned : otherwise);
                Load(unit);
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(() => Finish(AdOutcome.Dismissed));
            ad.OnAdFullScreenContentFailed += _ => OnMain(() => Finish(AdOutcome.Unavailable));
            ad.Show(_ => OnMain(() => earned = true));
            return true;
        }

        public void ShowPrivacyOptions()
        {
            if (ConsentInformation.PrivacyOptionsRequirementStatus != PrivacyOptionsRequirementStatus.Required)
            {
                Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                return;
            }

            ConsentForm.ShowPrivacyOptionsForm(error => OnMain(() =>
            {
                if (error != null) Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                StartIfAllowed();
            }));
        }
    }
}
