# Console form answers

> Template. Every answer here must follow from what the build actually
> does. An answer copied from another game is a false declaration, and
> Data safety is the form that gets apps removed.

If what the build does stops being true — an ad network appears,
analytics go in, a leaderboard is added — these answers change and Data
safety has to be resubmitted.

## Basis

Checked against the code on 19 Dec 2026 (build 1.0 (9), the first with ads
and purchases). Re-check against the bundle (`bundletool dump manifest`)
before each upload.

| Fact | Where |
| --- | --- |
| `INTERNET` and `ACCESS_NETWORK_STATE` are requested | `Assets/Plugins/Android/AndroidManifest.xml`: level packs download from GitHub Pages (`CloudLevels.DefaultBaseUrls`), `ConnectionPrompt` reads reachability |
| Google Mobile Ads SDK (AdMob) + UMP consent | `Packages/manifest.json` `com.google.ads.mobile` 11.7.0; `Assets/Game/Shop/AdMobAdService.cs`. One rewarded unit, shown only when the player taps a button marked WATCH AD TO OPEN. No banners, no interstitials |
| `com.google.android.gms.permission.AD_ID` | merged in by the ads SDK (play-services-ads-identifier) |
| Google Play Billing through Unity IAP 5.3.1 | `Assets/Game/Shop/UnityIapPurchaseService.cs`; one-time product per pack (e.g. `pack_41_80`, $2.99) |
| No analytics, no crash reporting of our own | Unity Analytics, Cloud Diagnostics and Performance Reporting are off in `ProjectSettings/UnityConnectSettings.asset`; no Firebase |
| What stays on the device | PlayerPrefs: stars per level, chosen level, sound and exit-twinkle settings, unlocked packs and bought products (`LevelSession`, `SoundSettings`, `PackOwnership`); downloaded packs |
| No account, no sign-in | none in the code |

## Store listing

- **Category:** Games → Puzzle
- **Tags:** puzzle, exploration, relaxing, audio
- **Contains ads:** **Yes** — rewarded ads only, played when the player chooses to open the next ten levels
- **In-app purchases:** **Yes** — level packs, one-time, $2.99 during a pack's first week
- **Free or paid:** **Free**

## App access

**All functionality is available without special access.** No login and
no credentials. Levels 1–20 are open from a clean install (each unlocks when the one
before is passed). After level 20, and again after every ten levels, one
rewarded ad opens the next ten for good; if no ad is available they open
without one. A downloaded level pack can be bought during its first week,
which opens all of it with no ads; after that week it downloads free and
opens ten levels per ad. With nothing on sale, MORE LEVELS shows COMING
SOON.

## Ads

**Yes, the app contains ads.** Google AdMob rewarded video, shown only
after the player taps a button marked WATCH AD TO OPEN (the next ten levels).

**Advertising ID:** **Yes**, used. Purpose: **Advertising or marketing**
(and Analytics, Fraud prevention, as the ads SDK does).

## Data safety

All data below is collected by the Google Mobile Ads SDK
([Google's guidance](https://developers.google.com/admob/android/privacy/play-data-disclosure)).
The game itself sends nothing about the player anywhere.

- **Does the app collect or share any of the required user data types?** **Yes**
- **Is all of the user data encrypted in transit?** **Yes**
- **Account creation:** the app has no accounts (answer "My app does not allow users to create an account")
- **Way to request data deletion:** **No** (we hold no data; Google's own controls apply)

| Data type | Collected | Shared | Ephemeral | Required | Purposes |
| --- | --- | --- | --- | --- | --- |
| Location → Approximate location (from IP) | Yes | Yes | No | Required | Advertising or marketing, Analytics, Fraud prevention, security and compliance |
| App activity → App interactions | Yes | Yes | No | Required | Advertising or marketing, Analytics, Fraud prevention, security and compliance |
| App info and performance → Crash logs | Yes | Yes | No | Required | Analytics, Fraud prevention, security and compliance |
| App info and performance → Diagnostics | Yes | Yes | No | Required | Analytics, Fraud prevention, security and compliance |
| Device or other IDs | Yes | Yes | No | Required | Advertising or marketing, Analytics, Fraud prevention, security and compliance |

Not declared, and why:

- **Purchase history / financial info:** payment is handled by Google Play;
  the app keeps the bought product id on the device only.
- **Level downloads:** plain file downloads from GitHub Pages with no
  identifier sent; GitHub sees the IP as any web server does, which is not
  collection by the app in this form's terms. (If Play review disagrees,
  this is the line to revisit.)

Expected result on the listing: "Data shared with third parties:
Location, App activity, App info and performance, Device or other IDs" and
the same under "Data collected"; "Data is encrypted in transit"; "You
can't request that data be deleted".

## Content rating questionnaire

Questionnaire email: the support address (see Developer contacts).
Category: **Game**.

| Question | Answer |
| --- | --- |
| Violence, blood, fear | None — no combat, no characters at risk; the dark setting is a game mechanic (echolocation), not a horror theme |
| Sexual content, nudity | None |
| Profanity | None — UI strings only (`Strings.cs`) |
| Drugs, alcohol, tobacco | None |
| Gambling and simulated gambling | None |
| Real-money purchases | Yes — digital purchases (level packs) |
| Data sharing, location | No location sharing with other users; the ads SDK derives approximate location from IP (declared in Data safety) |
| User interaction, user-generated content | None — single-player, no chat, no UGC, no multiplayer |

Expected result: **Everyone (PEGI 3 / equivalent)**. The
rating is not applied until the questionnaire is submitted.

## Target audience and content

- **Age groups:** 13–15, 16–17, 18+ (house default, see `ACCOUNT.md`) — 13 and under deliberately excluded
- **Appeals to children by design:** No

Dark abstract palette (cyan outlines on black), no characters, no mascots, no reward loops or collection mechanics aimed at children — the whole design is built around spatial/audio reasoning, not child-oriented engagement. Selecting any under-13 age group would trigger the Families policy and a stricter SDK/ads regime that this build does not need.

> Draw the reason from the actual art and copy — palette, characters,
> reward loops, language. Selecting any group under 13 brings the
> Families policy, a stricter ads and SDK regime, and a separate content
> review.

## Declarations

| Declaration | Answer |
| --- | --- |
| Contains ads | Yes |
| Advertising ID | Yes — used for advertising, analytics and fraud prevention by the AdMob SDK |
| Restricted permissions | None. `INTERNET`, `ACCESS_NETWORK_STATE`, `AD_ID` and the billing permission are normal permissions |
| Background location | No |
| Health, finance, government, news | No |

## Privacy policy

- **URL:** `https://gor903.github.io/Echolocation/privacy/` — in both
  **Store settings → Privacy policy** and **App content → Privacy policy**,
  and opened by Settings → PRIVACY in the game when no consent form applies
  (`AdSettings.PrivacyPolicyUrl`)
- **Source:** `docs/publishing/privacy/index.html` + `style.css`
- **Host:** GitHub Pages, published by `.github/workflows/pages.yml` on
  every push to main that touches `docs/publishing/privacy/` — so a merged
  edit is live within minutes. Same site as the level packs, free.
- The old Cloudflare page (`echolocation-privacy.gor-beglaryan-rw.workers.dev`)
  still shows the Nov 2026 text ("no ads"). Nothing links to it any more;
  delete it in the Cloudflare dashboard or leave it.

## Developer contacts

- **Support email:** `gor.beglaryan.rw@gmail.com` (same address used across
  the catalogue for Console login, public support, and IARC — `ACCOUNT.md`
  flags this as worth splitting eventually, but splitting it is a
  cross-game decision, not scoped to this game alone)

It is publicly visible on the listing, must match the contact in the
privacy policy, and is best kept distinct from the Console account
address.
