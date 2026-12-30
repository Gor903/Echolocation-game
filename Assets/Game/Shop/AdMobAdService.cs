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
        readonly Dictionary<string, RewardedAd> rewarded = new Dictionary<string, RewardedAd>();
        readonly HashSet<string> loading = new HashSet<string>();
        readonly WaitingAd waiting = new WaitingAd();
        Action<bool> onConsent;
        Action onLoaded;
        bool askingConsent, started;

        // The consent form and Apple's tracking question open over the menu, or
        // right after an ad button was tapped; never over a level being played.
        bool MayInterrupt => GameBootstrap.OnMenu || (onConsent != null && waiting.StillWanted);

        public void Init()
        {
            MobileAdsEventExecutor.Initialize();
            GameBootstrap.MenuOpened += OnMenuOpened;
            AskConsent();
            // Consent given in an earlier session already allows requests, so ads need not wait for the round-trip.
            StartIfAllowed();
        }

        // What was put off because a level had started.
        void OnMenuOpened()
        {
            if (started) return;
            AskConsent();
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
                if (ConsentInformation.ConsentStatus != ConsentStatus.Required)
                {
                    ConsentDone();
                    return;
                }
                ShowConsentForm();
            }));
        }

        // Loading takes a moment too, so it asks again whether the form may open.
        void ShowConsentForm()
        {
            if (!MayInterrupt)
            {
                askingConsent = false;
                return;
            }
            ConsentForm.Load((form, loadError) => OnMain(() =>
            {
                if (loadError != null)
                {
                    Debug.LogWarning($"Consent form failed to load: {loadError.Message}");
                    ConsentDone();
                    return;
                }
                if (!MayInterrupt)
                {
                    askingConsent = false;
                    return;
                }
                form.Show(showError => OnMain(() =>
                {
                    if (showError != null) Debug.LogWarning($"Consent form failed: {showError.Message}");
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

        string UnitFor(RewardedPlacement placement) => settings.RewardedId(placement);

        void StartIfAllowed()
        {
            if (started || !ConsentInformation.CanRequestAds() || !MayInterrupt) return;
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

        public void ShowRewarded(RewardedPlacement placement, Action<AdOutcome> done, Func<bool> stillWanted = null)
        {
            string unit = UnitFor(placement);
            int ticket = waiting.Begin(done, stillWanted);
            // Started offline, the game has no consent answer yet: ask again now that an ad is wanted.
            if (!started)
            {
                onConsent = ok =>
                {
                    if (ok) ShowOrLoad(unit, ticket);
                    else waiting.Take(ticket)?.Invoke(AdOutcome.Unavailable);
                };
                AskConsent();
                StartIfAllowed();
                return;
            }
            ShowOrLoad(unit, ticket);
        }

        void ShowOrLoad(string unit, int ticket)
        {
            if (!waiting.IsWaiting(ticket)) return;
            if (Ready(unit))
            {
                Show(unit, ticket);
                return;
            }

            void Loaded()
            {
                if (waiting.IsWaiting(ticket) && loading.Contains(unit)) return;
                onLoaded -= Loaded;
                if (!waiting.IsWaiting(ticket)) return;
                if (Ready(unit)) Show(unit, ticket);
                else waiting.Take(ticket)?.Invoke(AdOutcome.Unavailable);
            }

            onLoaded += Loaded;
            Load(unit);
            GiveUpLater();

            async void GiveUpLater()
            {
                await Task.Delay(LoadTimeoutMs);
                if (!waiting.IsWaiting(ticket)) return;
                onLoaded -= Loaded;
                Debug.LogWarning("Rewarded ad took too long to load");
                waiting.Take(ticket)?.Invoke(AdOutcome.Unavailable);
            }
        }

        bool Ready(string unit)
        {
            if (!rewarded.TryGetValue(unit, out RewardedAd ad)) return false;
            if (ad.CanShowAd()) return true;
            // Expired.
            rewarded.Remove(unit);
            ad.Destroy();
            return false;
        }

        void Show(string unit, int ticket)
        {
            Action<AdOutcome> done = waiting.Take(ticket);
            if (done == null) return;
            RewardedAd ad = rewarded[unit];
            rewarded.Remove(unit);

            bool earned = false, finished = false;

            // Close and fail can both arrive for one ad, and the reward lands before either.
            void Finish(AdOutcome otherwise)
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                done(earned ? AdOutcome.Earned : otherwise);
                Load(unit);
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(() => Finish(AdOutcome.Dismissed));
            ad.OnAdFullScreenContentFailed += _ => OnMain(() => Finish(AdOutcome.Unavailable));
            ad.Show(_ => OnMain(() => earned = true));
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
