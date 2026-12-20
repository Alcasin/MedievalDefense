# M14-A · Rewarded ads

## Player flow

Defeat offers **Bonus Retry** for the same level. Victory offers **Bonus Next** when progression permits a destination. Both buttons show the actual destination bonus, such as **WATCH AD · +50 GOLD**. M14-A.1 uses a larger stone-and-bronze bonus button in a separate row above the standard actions. They display **Unavailable** while loading, offline, ineligible or otherwise unable to show an ad. Retry, Next Level and Return keep their original actions. The final level has no Bonus Next. The normal campaign runs offline.

The destination wallet starts with authored gold plus integer division by ten. Greenlands 1 starts with 357 gold on a bonus attempt and 325 on a subsequent ordinary retry. A bonus does not increment gold earned or write to the save. Stars are evaluated by the existing campaign rules.

## SDK and configuration

Google Mobile Ads Unity 11.7.0 is pinned via OpenUPM. The official release and package were inspected before import. The package declares Unity 2022.3 as its minimum, below the project's Unity 6000.3.8f1. Standard GMA Android 25.5.0 and UMP 4.0.0 are declared by the package. Unity's public package registry provides External Dependency Manager 2.1.1. Only the Google Ads package is routed to OpenUPM. Android minimum API remains 25, and target API is pinned to 35 for the current SDK validation. Review the applicable Play target API when preparing a release. [Official release](https://github.com/googleads/googleads-mobile-unity/releases/tag/v11.7.0) · [Google setup guide](https://developers.google.com/admob/unity/quick-start)

The checked-in Android SDK configuration uses Google's sample app ID **ca-app-pub-3940256099942544~3347511713**. The default unit is Google's rewarded sample **ca-app-pub-3940256099942544/5224354917**. The SDK build processor injects the app ID into Android manifest metadata. No other ad format is requested. [Google test app ID](https://developers.google.com/admob/android/quick-start) · [Official rewarded test unit](https://developers.google.com/admob/unity/rewarded)

For release, set the registered Android app ID in Google Mobile Ads Settings. Add a TextAsset named AdMobProductionRewardedUnit in a Resources folder containing the real rewarded unit ID. Enable MEDIEVAL_DEFENSE_LIVE_ADS only for the release configuration. The live branch requires a non-development Android player and an explicit nonempty unit. Editor and development players use the mock or Google's test unit respectively. Keep the live configuration separate from QA builds.

## Architecture and lifecycle

Campaign Selection creates one persistent RewardedAds service. The provider contract exposes eligibility, privacy options, initialization, load, reward and presentation completion. The AdMob provider queues SDK callbacks for the Unity main thread. The service owns Uninitialized, Loading, Ready, Showing, Unavailable and Failed states, one cached ad and one presentation at a time. It refreshes loaded ads after 55 minutes, reloads on consumption and retries failed loads after 10 and 20 seconds before leaving the button unavailable for that session. A successful load resets the retry budget.

Only the earned callback can mark a presentation as rewarded. The service waits for the fullscreen close and active Unity focus before invoking the campaign callback, and ignores repeated callbacks. Application interruption without a close has a ten-minute expiry while active. The campaign validates the original attempt, terminal state and destination again. Normal Retry, Return, Next and scene destruction invalidate pending callbacks. Successful Bonus Next stores a memory-only authorization alongside the selected level. Battle initialization takes it out of the slot and consumes it only for the matching level and attempt. Bonus Retry consumes the same type of authorization when it resets the session in place. The SDK stays outside the application and simulation assemblies.

The game audio listener pauses during the fullscreen ad and restores its previous state before delivery. Audio crossfade progression pauses with it. The gameplay session is already terminal. Reward navigation uses the existing scene or Retry lifecycle.

## Consent and release review

The adapter calls UMP ConsentInformation.Update at launch, then loads and shows the required message. AdMob initializes and loads only if UMP CanRequestAds permits it. On update failure, UMP can report valid prior-session eligibility. The campaign Audio panel shows **Privacy Options** when UMP requires that entry point. Returning from the form invalidates the loaded ad and checks eligibility again. UMP manages consent separately from progress. [UMP Unity guide](https://developers.google.com/admob/unity/privacy)

Before release, configure the AdMob privacy messages and countries for the registered app, establish audience and any child-directed or under-age settings, and review the privacy policy, Ads declaration and Play Data Safety disclosures against the final SDK and configuration. Confirm the opt-in, dismissal, and non-transferable in-game reward against the applicable AdMob rules. [Rewarded-ad policies](https://support.google.com/admob/answer/7313578) · [Google Play data disclosure](https://developers.google.com/admob/android/privacy/play-data-disclosure)

## Editor and device QA

In Editor Play Mode, use **Medieval Defense → Rewarded Ads** to simulate a reward, dismissal, or unavailability. The default is unavailable. Automated tests use SetEditorScenario for deterministic delay, load and show failure, repeated callbacks, interruption, consent denied and delayed callbacks after a scene change. The mock and its configuration API compile only in the Editor.

On an authorized Android test device, use the default test IDs. Check UMP consent, privacy options and eligibility with the app's intended regional configuration. Watch a test ad from Defeat and Victory, dismiss one early, then try backgrounding and resuming with an ad open. Check audio restoration, correct starting balance, ordinary Retry restoring base gold, and normal navigation in airplane mode. Inspect cutout safe areas and verify Campaign Complete lacks Bonus Next.

## Validation

| Suite | Passed |
| --- | ---: |
| EditMode | 141/141 |
| PlayMode | 112/112 |
| Total | 253/253 |

Both suites ran in an isolated copy with a different company name and temporary campaign save directories. The full PlayMode suite used the Editor mock for reward scenarios. It verified bonus accounting across the twelve authored gold values, normal Retry restoring base gold, destination gold, late and duplicate callbacks, retry failure paths, consent gating, audio pause and restoration, and portrait layout and raycast safety. Final Unity test logs have no C# compiler errors, compiler warnings, or unresolved runtime exceptions.

The non-ad replay matched all 25 M13-B comparison entries. It completed 12 levels and 164 waves with three boss kills and 34/36 stars. The 200-enemy, 50-tower stress fixture killed all 200 enemies with zero arrivals. All 128 approved asset hashes matched the M13-A inventory. Git diff --check passed.

Reviewed 18 offscreen Unity captures at 1080 × 1920, 1080 × 2340 and 1080 × 2400. They show available and unavailable states for both bonus buttons, the Campaign Complete actions, and the 357-gold starting HUD. An initial label anchor clipped the disclosure. The final captures and test bounds checks verify the correction. [Portrait comparison](../M14A_Results/portrait-comparison.jpg)

The local Android IL2CPP test APK built successfully for ARM64 in Unity 6000.3.8f1. The build reported zero errors and two warnings about crash-report symbols and an iOS framework in the upstream package. The merged APK manifest confirms minimum API 25, target API 35, Google's sample application ID and the Google fullscreen ad activity. Both Google RewardedAd and UMP classes are present in the packaged DEX. The compiled Android presentation assembly contains the official rewarded test unit ID and excludes the Editor mock. [Build log](../M14A_Results/Android.log) · [Android configuration](../M14A_Results/Android-configuration.txt) · [Merged manifest](../M14A_Results/Android-merged-manifest.txt)

ADB listed no connected device. Real test-ad playback, native consent forms, device audio and focus behavior, and physical safe areas remain unverified. Desktop reward flows and screenshots used the Editor mock. Release policy and privacy disclosures still require review against the production configuration.

## Changed files and Git

- AdMob SDK registry and lock entries in Packages. Android target API and SDK settings under ProjectSettings and Assets/GoogleMobileAds.
- RewardedAds, AdMobRewardedAds, EditorRewardedAds and BattleBonusAuthorization in Presentation. CampaignBattleController, CampaignRuntime, CampaignSelectionController, M3GameController, AudioSettingsUi and GameAudio integration.
- LevelDefinition, LevelSession and GoldWallet for authored and per-attempt balances. Focused EditMode tests and additions to CampaignPlayModeTests.
- README and this report. Local validation artifacts are under M14A_Results.

The branch started at 799c38f with M13 committed. The M14 changes are unstaged. Existing saves, preferences, Recovery and prior validation files were preserved. No commit, push, or publishing action was taken.
