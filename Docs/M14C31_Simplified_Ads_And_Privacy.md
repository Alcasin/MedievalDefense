# M14-C.3.1 · Simplified advertising and privacy

Bastionbound: Tower Defense opens directly to the campaign menu. The intended audience remains 13+, with owner-approved Play groups 13–15, 16–17 and 18+. There is no custom age question or replacement onboarding. Required UMP prompts remain part of the original advertising flow.

On startup, the migration deletes only the former `ad-age-category` file in Android's no-backup app directory or the former `bastionbound.adAgeCategory` PlayerPrefs key on other platforms. It does not read or repurpose the value. Android retries cleanup on the next launch if deletion raises an error. Repeated startup cleanup is safe when the file is already absent. The app does not change game save locations, audio preferences, or tutorial preferences.

## Advertising and privacy decisions

Google Mobile Ads Unity 11.7.0 exposes `AgeRestrictedTreatment` and `PublisherPrivacyPersonalizationState`. This milestone uses Google's official test app and rewarded unit, leaves TFAT unspecified, and sets publisher personalization to Disabled and maximum ad content rating to T before explicit SDK initialization. Ad requests still require UMP eligibility. The existing Privacy Options entry, ad retry scheduler, offline recovery and reward-plus-close validation remain. Neither the optional rewarded buttons nor the ordinary actions use the former age-category value. [Google Unity targeting](https://developers.google.com/admob/unity/targeting) · [Google UMP under-age consent guidance](https://developers.google.com/admob/unity/privacy/gdpr)

| Question | Finding and scope |
| --- | --- |
| Teen and unknown-age handling | An unspecified age signal makes no claim that the player is an adult, child or teen. Google's protections for recognized teen accounts do not identify every teen or resolve unknown-age handling for publishers. [Teen ad protections](https://support.google.com/admob/answer/12171027) |
| Restricted advertising | The publisher opt-out disables personalization in the configured Google flow. Non-personalized ads can still use identifiers or storage for frequency capping and reporting. The opt-out does not automatically select Google's limited-ads mode, establish an age category, or satisfy a separate consent requirement. [Google ad serving modes](https://developers.google.com/admob/unity/privacy/ad-serving-modes) |
| UMP and regional consent | `CanRequestAds()` continues to control QA requests. It does not establish a user's age. UMP's under-age flag and the ad request's age-treatment settings serve different purposes. The app has no reliable way to choose a region-specific under-age path without classifying the user. The QA path does not add a false age signal or force UMP permission. [Google UMP guidance](https://developers.google.com/admob/unity/privacy/gdpr) |
| Families and live rollout | If the target ages include children in a release locale, evaluate Families rules and local digital consent limits. Rating T is separate from those restrictions. The code keeps live providers and offers disabled and the Android build guard rejects live-ad builds for this milestone. A future live rollout needs an approved, verifiable strategy for the target countries and unknown-age users. [Play audience settings](https://support.google.com/googleplay/android-developer/answer/9867159) · [Google Play Families policy](https://support.google.com/googleplay/android-developer/answer/9893335) |
| Startup | The Android manifest keeps removal of `MobileAdsInitProvider` and measurement-delay metadata. Unity diagnostics remain separately enabled. These controls do not establish complete native network isolation. |

The [unpublished English policy](Privacy/bastionbound/privacy-policy.html) now describes the consent-gated test ads, personalization setting, local game data and separate Unity diagnostics. It preserves Alper Kirca (Alcasin), `alcasindev@gmail.com`, the 13+ intended audience, and `com.alcasin.bastionbound`. Its effective date remains the date of first publication.

## Automated validation

- Full [EditMode](../M14C31_Results/EditMode.xml) passed 145/145 and full [PlayMode](../M14C31_Results/PlayMode.xml) passed 130/130. No tests were skipped. The final suite logs contain no C# compilation errors, compiler warnings or unresolved exceptions.
- The campaign screen test verifies direct access and title layout at 1080 × 1920, 1080 × 2340 and 1080 × 2400. The cleanup test verifies that only the obsolete file is deleted and that running cleanup again is safe. Existing coverage verifies consent denial, offline and transient recovery, ordinary progression, dismissal and duplicate reward handling.
- All [25 campaign hashes](../M14C31_Results/campaign-comparison.csv) matched. The full campaign recorded 12 wins, 164 waves, three boss defeats and 34/36 stars.
- The policy passed the [local strict HTML5 check](../M14C31_Results/Privacy-HTML.txt).
- A separate [production-symbol compile](../M14C31_Results/Production-exclusion.txt) verified that the rewarded-offer gate resolves to false and excludes AD DEBUG, Editor simulation and the sample publisher. The Android build callback separately rejects live mode.

## Android QA build

```text
C:\Users\alpr1\Desktop\Unity\MedievalDefense\M14C31_Results\Bastionbound-M14-C.3.1-GLES3-TestAds.apk
```

Unity built the [signed QA APK](../M14C31_Results/Bastionbound-M14-C.3.1-GLES3-TestAds.apk), 74,553,437 bytes, with zero errors and two inherited warnings about missing diagnostic debug symbols and an iOS plugin on Android. The [package inspection](../M14C31_Results/APK-verification.txt) verified the signing certificate matches M14-C.3, package `com.alcasin.bastionbound`, version 1.0.0 (code 1), ARM64, target API 36, portrait, OpenGLES3 followed by Vulkan, both sample IDs, QA-only AD DEBUG and the retained startup controls.

## Emulator validation

Tested on a disposable read-only Android 17 emulator (API 37) at 1080 × 2400. The preserved M14-C.3 APK recorded an Under 18 selection, modified Music and SFX volumes, a skipped tutorial and a [three-star Greenlands 1 victory](../M14C31_Results/Emulator/old-victory.png). An in-place update opened [directly to the campaign](../M14C31_Results/Emulator/upgraded-menu.png) with Greenlands 2 still unlocked. The [audio slider comparison](../M14C31_Results/Emulator/audio-migration.txt) found identical values in the rendered fills. Reopening Greenlands 1 showed the [tutorial remained skipped](../M14C31_Results/Emulator/upgraded-tutorial-retained.png). The app trace recorded deletion of the obsolete category.

At Defeat, the [offline reward offer](../M14C31_Results/Emulator/upgraded-offline-defeat.png) became [ready on reconnection](../M14C31_Results/Emulator/upgraded-ready-defeat.png) without navigation. The emulator received UMP status `NotRequired` and `CanRequestAds=True`. The trace recorded unspecified age, disabled personalization and a T maximum rating before successful Mobile Ads initialization.

Native Google test ads yielded [357 starting gold on Bonus Retry](../M14C31_Results/Emulator/retry-357.png) and [550 on Bonus Next](../M14C31_Results/Emulator/next-550.png). The SDK reported both rewards and both closes, with one delivery and one replacement preload after each. The [native trace check](../M14C31_Results/Emulator/native-check.txt) matched the APK hash. A separate clean installation of the same signed APK opened directly to the [fresh campaign menu](../M14C31_Results/Emulator/fresh-menu.png) offline. No age screen appeared.

Physical-device testing, UMP forms for other regions, live advert eligibility and native network isolation remain unverified. The completed test-ad views do not verify production personalization enforcement. The production gate stays closed until an appropriate eligibility policy is verified.

`git diff --check` passed. Changes remain uncommitted on `main` at `130d144`. Existing saves, Recovery files and earlier QA artifacts were preserved.
