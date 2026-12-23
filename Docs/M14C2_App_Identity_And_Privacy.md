# M14-C.2 · App identity and privacy preparation

## App identity

| Field | Value |
| --- | --- |
| Unity product and generated Android label source | Bastionbound: Tower Defense |
| Campaign menu brand | BASTIONBOUND |
| Android application ID | `com.alcasin.bastionbound` |
| Version name and Android version code | `1.0.0` and `1` |
| Developer and privacy contact | Alper Kirca (Alcasin), `alcasindev@gmail.com` |
| Intended audience and policy language | Ages 13+, English |
| Owner-approved Play Console age groups | 13–15, 16–17 and 18+ |

Neon Grid’s published policy names Alcasin and identifies `alcasindev@gmail.com` as the privacy contact. Google Play lists Alcasin as the developer brand and ALPER KIRCA under About the developer, with the same address. The policy uses the published privacy address. The customer-support field in the Play listing uses a separate address. [Neon Grid privacy policy](https://alcasin.github.io/NeonGridPrivacy/) · [Neon Grid on Google Play](https://play.google.com/store/apps/details?id=com.alcasin.neongrid)

The campaign selection scene and its builder use the same title. The project folder, repository, namespaces, assemblies and historical docs retain their existing names. The campaign scenes have no separate credits or product-information screen that requires renaming.

Checkpoint `130d144` had no explicit Android application ID. The previous QA APK used `com.medievaldefense.qa.m14b`, version `1.0`, code `1`. Repository history showed no earlier use of the new ID or higher version code. The public Play listing URL for the new ID returned HTTP 404. This leaves private Play Console upload history unverified. If any artifact for this ID was previously uploaded, use a version code greater than the highest previously used code before uploading another artifact.

Android gives the new package a separate app sandbox. The legacy QA installation and its data can remain on the phone, and the new application normally starts with fresh progression and preferences. Unity may also resolve a new desktop persistent-data and PlayerPrefs path from the product name. No migration is included. The campaign JSON schema, filenames, backup handling and preference keys are preserved.

## Privacy audit

| Area | Evidence and behavior |
| --- | --- |
| Local campaign data | `CampaignRuntime` points `CampaignSaveStore` at Unity's persistent-data directory. The app saves unlocks and best results in `medieval_defense_campaign.json` and retains a local `.bak` recovery file. Local data remains until the app or user removes it. Android backup and restore may depend on platform settings. |
| Preferences | `GameAudio` stores Music and SFX volume in PlayerPrefs. `TutorialPreferences` stores tutorial and contextual-tip state there. Project code has no account creation, authentication, developer API, cloud save or upload of these files or preferences. |
| Ads and messaging | The package manifest pins Google Mobile Ads Unity 11.7.0. Gradle's offline `releaseRuntimeClasspath` report from the approved Android build resolves `play-services-ads:25.5.0`, `user-messaging-platform:4.0.0` and transitive `play-services-measurement-sdk-api` and `measurement-base:20.1.2`. It contains no standalone Firebase Analytics, Crashlytics or mediation adapter dependency. |
| Network and consent | The rewarded provider updates UMP, checks and presents required forms, and gates SDK requests using `CanRequestAds()`. The campaign Audio menu exposes UMP Privacy Options when required. The SDK contacts Google for consent and preloading before a player opts to watch. The player's choice to decline a rewarded placement leaves ordinary campaign actions available. Android network capability checks are local. |
| Android permissions | The approved M14-C.1 merge and APK contain `INTERNET`, `ACCESS_NETWORK_STATE`, Google `AD_ID`, and AdServices permissions for advertising ID, attribution and topics. They also contain `WAKE_LOCK`, `FOREGROUND_SERVICE` and a package-scoped receiver permission. There are no location, contacts, camera or microphone permissions in that inspected APK. Advertising permissions permit access subject to device configuration and SDK behavior. Approximate location can be inferred from IP independently of location permission. |
| Google processing | Google's Android SDK disclosure describes IP, app and ad interactions, diagnostic or performance signals and applicable device or account identifiers as collected and shared for advertising, analytics and fraud prevention, with TLS in transit. The current disclosure describes 25.6.0, one version above the resolved 25.5.0. It informs the draft conservatively. Actual transmission, consent effects, regional behavior and Google's retention for this configuration were not measured. |
| Engine and cloud services | Unity Connect and legacy Cloud Diagnostics, Analytics, Ads, Purchasing and performance reporting are disabled in `UnityConnectSettings.asset`. The engine diagnostics flag is enabled and the player settings include `submitAnalytics: 1` and a cloud project ID. A previous Android build also logged the diagnostic-symbol warning. Unity runtime diagnostics may process player or device information. Verify the effective release build profile and Unity Dashboard settings before completing Data safety. Disabling legacy settings alone does not establish absence of runtime collection. |
| QA diagnostics | The panel keeps the latest 32 ad lifecycle entries in memory. QA Android builds write sanitized entries to the app log and expose a user-initiated copy action. Device model, connectivity and SDK state can appear in the report. The project does not automatically send these reports to the developer. The production build guard excludes the panel. The owner must confirm retention for any reports voluntarily provided to support. |

[Google Android SDK disclosure](https://developers.google.com/admob/android/privacy/play-data-disclosure) · [Google UMP for Unity](https://developers.google.com/admob/unity/privacy) · [Google Play User Data policy](https://support.google.com/googleplay/android-developer/answer/10144311) · [Unity Diagnostics privacy overview](https://docs.unity.com/en-us/cloud/developer-data/privacy-overview)

## Policy and developer website

The [English privacy policy](Privacy/bastionbound/privacy-policy.html) is a standalone HTML file with no login, JavaScript, embedded ads or tracker. It uses the verified Neon Grid publishing identity and the approved 13+ audience. The unpublished file retains `noindex` and defines its effective date as the date of first publication. During the authorized publication, replace that wording with the actual calendar date of first public posting. In-game Audio settings provide a **Privacy Policy** row once the single `PrivacyPolicyUrl` setting in `AudioSettingsUi.cs` contains the verified public HTTPS URL. The row is omitted while the setting is blank. UMP Privacy Options and AD DEBUG keep their existing conditions.

The repository origin is `Alcasin/MedievalDefense`. Neon Grid’s existing policy is live at `https://alcasin.github.io/NeonGridPrivacy/`. Earlier checks returned HTTP 404 for the account hostname root, its root `/app-ads.txt` and the public API for `Alcasin/alcasin.github.io`. The live project subpath does not establish a root publishing source. Owner access to Pages settings and any custom domain remains unverified.

1. Confirm the owner-approved developer hostname and its Pages publishing source. Reuse the existing source if it serves NeonGrid. Preserve its home page, NeonGrid paths, existing seller records and domain settings.
2. With an account-root Pages site as the approved host, place the finalized file at `bastionbound/privacy-policy.html` relative to the publishing root. The intended URL on that host is `https://alcasin.github.io/bastionbound/privacy-policy.html`. If there is an existing custom host, substitute that verified hostname. A project Pages site may serve the policy under a repository subpath, but the seller file still needs to be reachable at the hostname root.
3. In AdMob, retrieve the account-generated app-ads.txt seller entry after confirming the publisher. Add the verified entry to `app-ads.txt` at the publishing root, preserving valid existing lines. The intended URL on the candidate host is `https://alcasin.github.io/app-ads.txt`. The project contains only Google's sample identifiers, so no seller template or placeholder record has been created.
4. After owner authorization to publish, confirm both exact URLs work from a signed-out session, with an HTML policy page and plain-text seller file. Use the verified developer website in Play Console and confirm the seller file in AdMob. Set `PrivacyPolicyUrl` in the game and check it opens the same policy URL used in Play Console.

[GitHub Pages setup](https://docs.github.com/en/pages/getting-started-with-github-pages/creating-a-github-pages-site) · [Google app-ads.txt setup](https://developers.google.com/admob/android/app-ads)

## Advertising audit for minors

The intended 13+ audience includes teenagers. Google Play notes that the 13–15 and 16–17 groups can include children in some locales. Confirm launch markets and applicable treatment before enabling live ads. The Play Console audience selection is distinct from the app’s IARC rating and does not provide the Unity ad request code with a player age. [Play target audience guidance](https://support.google.com/googleplay/android-developer/answer/9867159)

| Control | Current implementation and open issue |
| --- | --- |
| Age determination | Gameplay has no age prompt, birth date, account or app-side age classification. A release serving mixed ages needs an approved approach for minors and unknown-age users before any applicable SDK initialization, UMP update or ad preload. If Families requirements apply, evaluate whether to use a neutral age screen or apply child-safe treatment or suppress ads where required. |
| UMP TFUA | `ConsentInformation.Update(new ConsentRequestParameters(), …)` does not set `TagForUnderAgeOfConsent`. The existing flow checks required forms and `CanRequestAds()` and exposes Privacy Options when UMP requires it. The owner’s regional message configuration and under-age consent handling were not tested. Google documents that UMP TFUA suppresses consent solicitation for the tagged user and does not propagate to ad requests. |
| Ads TFUA and TFCD | `RewardedAd.Load` receives a default `AdRequest`. No publisher `SetRequestConfiguration` call sets TFUA for users below the applicable digital age of consent or TFCD for child-directed treatment. Google now documents age-restricted treatment (TFAT) as the successor to these legacy ad request controls. The installed 11.7.0 managed assemblies contain the age-treatment and legacy symbols. Their presence does not configure a request. |
| Teen protections | No app-supplied teen treatment is configured. Google describes restrictions on personalization and sensitive categories for Google Accounts it identifies as above the local digital age of consent and under 18. Those account-level protections do not establish coverage for every teen using this app. The policy makes no promise about personalization or restrictions based on age. |
| Maximum ad content rating | There is no app-side `MaxAdContentRating`. The private app- and account-level settings and exclusions are unverified. Approve a cap consistent with the final store content rating, audience and Families applicability. Google documents that an SDK cap can override a console cap, and that Families can impose stricter limits. |
| Families ad handling, if applicable | Google lists the resolved AdMob artifact family among its self-certified SDKs. Verify the exact release SDK and all ad sources, restriction of identifiers, non-personalized treatment for children and unknown-age users, creative suitability and rewarded-ad dismissal timing as applicable. The manifest includes `AD_ID`. Sample ad QA does not demonstrate suppression of identifier transmission or Families-compliant dismissal timing. |

[Google UMP under-age consent guidance](https://developers.google.com/admob/unity/privacy/gdpr) · [Unity ad targeting and age treatment](https://developers.google.com/admob/unity/targeting) · [Google teen ad protections](https://support.google.com/admob/answer/12171027) · [AdMob content-rating controls](https://support.google.com/admob/answer/7562142) · [Google Play Families requirements](https://support.google.com/googleplay/android-developer/answer/9893335) · [Families self-certified ads SDKs](https://support.google.com/googleplay/android-developer/answer/12955712)

## Owner confirmation before publication

- Enter the actual calendar date of first public posting when publishing. Review the policy against the release configuration if any processing changes before then.
- Confirm the Bastionbound publishing source and supply the AdMob-generated seller line for the developer hostname. Preserve the live Neon Grid Pages subpath.
- Check the Play Console artifact history for the final package ID and confirm its assigned version code.
- Approve the release ad handling for minors and unknown-age users, the maximum content rating and appropriate ad categories, and verify account-level settings and region-specific consent flows before live ads. Confirm Unity diagnostics, support data handling and Play Data safety answers against the release build.

## Validation

- Unity 6000.3.8f1 EditMode passed 145/145 and PlayMode passed 129/129, with no skipped tests. The isolated validation project used a different company name to keep development saves separate.
- The new PlayMode test rendered the campaign title at 1080 × 1920, 1080 × 2340 and 1080 × 2400, checked title bounds and clearance from Audio, and verified that the unpublished Privacy Policy row is absent. The existing suites exercised default, invalid and backed-up saves, ad configuration and simulated reward, consent and recovery paths.
- All 25 campaign comparison records matched the approved SHA-256 values. The campaign produced 12 victories, 164 completed waves, three boss defeats and 34/36 stars.
- The finalized policy passes a strict local HTML5 parse. Source checks verify a single main landmark and heading, a mobile viewport, the verified privacy link, the 13+ disclosure and publication-date wording, and the absence of scripts, forms, embedded media and remote assets.
- The isolated Android Gradle export and offline manifest merge verified the generated label, package, version, SDK 36, Google sample app ID and permissions. The existing Android player build guard verified the compiled sample rewarded unit and QA panel. A second Gradle dependency report confirmed the resolved advertising versions in the new export. The export reported zero errors and two inherited warnings for engine diagnostic symbols and an iOS plugin on the Android target. The Gradle merge succeeded. No APK was produced.
- Evidence is available locally under `Library/M14C2ValidationEvidence`. Native ad playback, visual launcher rendering and save behavior across Android package IDs were not retested on a handset in this milestone.
- `git diff --check` passed. M14-C.2 remains uncommitted on `main` at `130d144`.
- This follow-up changed only the HTML and this report. The Unity test and build results above are from the app-identity pass. No new APK, live ad traffic, publication or dashboard change was part of this review.
