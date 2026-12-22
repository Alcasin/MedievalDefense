# M14-B · Android release readiness

This is a technical QA handoff for MedievalDefense. The APK and AAB use Google's test ads and a local QA identity. Release signing, the permanent package, and the final Play Console configuration are owner decisions.

## Initial findings and corrections

The starting commit was **6ff6176** on main. The working tree had no tracked changes. Existing Recovery files and M11–M14 validation outputs were untracked and preserved.

The Android target was API 35. Google Play requires API 36 or higher for new phone apps and updates from August 31, 2026. The project now explicitly targets **36**. API 25 remains the minimum. The existing Android SDK includes API 36. Unity and its dependencies remain at the approved versions. The change leaves authored content and rewarded ad logic intact. [Google Play target API requirement](https://developer.android.com/google/play/requirements/target-sdk)

The initial API 36 APK selected Vulkan on the emulator and crashed after a Vulkan buffer allocation failure. The same APK reached Campaign Selection with Unity forced to OpenGL ES. The Android graphics list now selects OpenGL ES 3 first and retains Vulkan as a secondary API. This correction is based on the observed emulator failure. Physical Vulkan compatibility still needs testing.

Android 16 enforces edge-to-edge for apps targeting 36. The game stays portrait and its HUD, result screen and campaign menu use SafeAreaFitter, which applies Unity's Screen.safeArea to the canvas. Battlefield framing accounts for those boundaries. Emulator results below cover the tested phone viewport. Physical cutouts and larger form factors require separate verification. [Android 16 behavior changes](https://developer.android.com/about/versions/16/behavior-changes-16)

## Android configuration

| Item | Configuration |
| --- | --- |
| Product | MedievalDefense |
| Permanent package | Pending owner decision. The project has no explicit Android ID and uses DefaultCompany. |
| Artifact package | com.medievaldefense.qa.m14b, set only in the isolated build copy |
| Version | 1.0, version code 1. Production build numbering awaits the owner's Play listing history. |
| Unity / render pipeline | 6000.3.8f1, URP 2D |
| Android toolchain | SDK APIs 34–36 installed, build tools 36.0.0, NDK r27c (27.2.12479018), Temurin JDK 17.0.9 |
| System support | Minimum API 25, target API 36 |
| Native backend | IL2CPP, arm64-v8a only |
| Orientation / graphics | Portrait. OpenGL ES 3 first, Vulkan second in the explicit Android graphics API list. |
| Startup / shipped scenes | M7_CampaignSelection and M7_CampaignBattle, in that order. M0–M6 remain Editor fixtures. |
| Build settings | Development Build and script debugging off. APK and AAB built from the same isolated project. |
| Signing | Existing Android debug key for local verification. A release upload key was neither created nor committed. |
| Ads dependencies | Google Mobile Ads Unity 11.7.0, Android Mobile Ads 25.5.0, UMP 4.0.0, Unity EDM 2.1.1 |

## Ads and consent

The application uses Google's Android sample app ID **ca-app-pub-3940256099942544~3347511713** and rewarded unit **ca-app-pub-3940256099942544/5224354917**. The build runner explicitly checks the sample app ID and rejects the live-ad scripting define. Build verification checks the merged manifest and packaged player metadata. The Editor mock is excluded from Android players. No account, production ID or live request was used. [Official rewarded test unit](https://developers.google.com/admob/unity/rewarded)

The SDK adapter updates UMP consent and shows a required form before requesting ads. CanRequestAds gates initialization and loads. The campaign Audio menu exposes Privacy Options when UMP requires it. Offline, no-fill, or denied consent disables only the bonus action. Editor tests exercise denied consent, dismissal, interruptions, duplicate callbacks and stale navigation. A real regional privacy message, applicable consent text and revocation require the release AdMob app and published messages. [Google UMP Unity guide](https://developers.google.com/admob/unity/privacy)

## APK, AAB and native compatibility

| Artifact | Result | File size |
| --- | --- | ---: |
| APK | Succeeded, 0 errors, 2 warnings | 74,532,893 bytes |
| AAB | Succeeded, 0 errors, 2 warnings | 74,139,083 bytes |

- [Test APK](../M14B_Results/MedievalDefense-M14-B-GLES3-TestAds.apk) · C:/Users/alpr1/Desktop/Unity/MedievalDefense/M14B_Results/MedievalDefense-M14-B-GLES3-TestAds.apk
- [Test AAB](../M14B_Results/MedievalDefense-M14-B-GLES3-TestAds.aab) · C:/Users/alpr1/Desktop/Unity/MedievalDefense/M14B_Results/MedievalDefense-M14-B-GLES3-TestAds.aab

The two build warnings concern missing crash-report debug symbols and the upstream Google package's iOS framework on an Android target. The framework did not appear in the APK or AAB. [Final Unity build log](../M14B_Results/Android-final.log)

The merged manifests confirm API 25/36, portrait, the game category, and the sample app ID. The APK is ARM64 and is not marked debuggable. Both contain the official rewarded test unit, Mobile Ads and UMP classes, and the two campaign scenes. The player metadata excludes the Editor reward mock and the production unit lookup branch. The APK declares INTERNET, ACCESS_NETWORK_STATE, SDK AD_ID and AdServices permissions, WAKE_LOCK, FOREGROUND_SERVICE and the generated receiver permission. The final Play disclosures must reflect the actual released configuration. [APK manifest](../M14B_Results/final-apk-manifest.txt) · [AAB manifest](../M14B_Results/bundle-manifest.xml)

Bundletool 1.17.2 validated the base-only AAB and reported PAGE_ALIGNMENT_16K. All seven ARM64 libraries in both archives passed PT_LOAD and GNU_RELRO alignment checks. The APK passed zipalign -c -P 16 -v 4. Its libraries are ZIP-compressed, so their local archive offsets need no 16 KB alignment for extraction. An actual 16 KB device launch remains pending. [Native inventory](../M14B_Results/native-libraries.csv) · [APK alignment](../M14B_Results/final-zipalign-16k.txt) · [Bundle configuration](../M14B_Results/bundle-config.txt)

The archive inventory found two serialized scenes, no Recovery or Validation directories, and no packaged iOS framework. The largest entries include IL2CPP, the Unity library, DEX and Unity content. The archive sizes are local file sizes. Google Play delivery size can differ. [Largest entries](../M14B_Results/largest-entries.csv) · [Hashes and package inventory](../M14B_Results/package-verification.txt)

## Emulator QA

The existing Medium Phone AVD ran Android 17 (API 37), 1080 × 2400 at 420 dpi, with ARM64 translation on x86-64 and 4 KB pages. A read-only session and the isolated QA package protected the prior installation and saves. Functional ad tests ran on the initial API 36 APK using an OpenGL ES launch override. The corrected API 36 APK used its packaged graphics order for the offline Victory, Next Level and cutout checks.

| Check | Emulator result |
| --- | --- |
| Installation and launch | Fresh QA install succeeded. The first unforced Vulkan launch failed. The corrected APK installed over it and reached Campaign Selection on an unforced cold launch with the saved unlock intact. |
| Campaign persistence | Greenlands 1 earned three stars and unlocked Greenlands 2. Both persisted through an offline process restart and the APK update. |
| Tactical Pause, Home and resume | Paused frames before Home and after task return were pixel-identical. Resume continued the wave. |
| Audio preferences | Music and SFX slider fill endpoints matched across Home and a cold restart after changing both. Audio quality or playback volume on a speaker was outside this check. |
| Retry and Return | Regular offline Retry started Greenlands 2 at the authored 500 gold. Campaign Return kept earned stars. |
| Defeat and Bonus Retry | A native Google Test Ad opened from Defeat. Returning to the task after Home resumed or closed the ad and the attempt started at 357 gold, exactly one +32 award. |
| Victory and Bonus Next | Greenlands 1 won using manual touch placements. The ad showed Reward granted. Dismissing it opened Greenlands 2 at 550 gold. |
| Offline | Airplane mode and Wi-Fi disabled. Campaign opened after restart and remained playable. The bonus button showed Unavailable on Defeat and Victory. The corrected APK won Greenlands 1 offline without spending an ad reward. |
| Normal Next Level | The corrected APK launched Greenlands 2 offline with 500 gold through the ordinary Next Level button. |
| Touch and safe area | Shop drag, battle controls, result buttons, and campaign cards accepted touch. On the corrected APK, an emulated tall cutout kept menu and HUD controls inside the inset and a level touch launched Greenlands 1. |
| Early dismissal and duplicate callbacks | Editor automation verifies these. Back during the sampled native creative did not dismiss before Reward granted. Emulator cancellation before reward remains unverified. |
| UMP privacy options | UMP ran on device and Google served eligible test ads. The sample app/session did not require a visible Privacy Options entry. Region-specific consent and revocation remain unverified against a registered release app. |

Android activity first-draw time from adb am start -W was **2,109 ms** for the corrected APK's offline cold launch. This is an activity measurement. The menu was visually confirmed in a later capture. Total emulator PSS was **558,376 KiB** at the corrected idle menu. During the initial forced-GLES run it was 621,833 KiB in paused Greenlands and 664,661 KiB at Victory. These values include the Android runtime, native translation and SDK, and do not estimate physical-device performance.

The corrected app logs show recoverable EGL 3.2/3.1 probe failures, optional Ads/Firebase integration warnings, and offline UMP request failure. Rendering and gameplay proceeded. The initial Vulkan crash is recorded in startup-online-logcat.txt. The corrected startup and observed gameplay log captures contain no fatal app crash or unresolved Unity exception.

Evidence in M14B_Results includes [corrected default launch](../M14B_Results/final-default-menu.png), [tall cutout battle](../M14B_Results/tall-cutout-battle.png), [test ad](../M14B_Results/next-ad-end.png), [Bonus Retry 357 gold](../M14B_Results/ad-after-background.png), [Bonus Next 550 gold](../M14B_Results/bonus-next-550.png), [offline Defeat](../M14B_Results/offline-defeat.png), and [corrected offline Victory](../M14B_Results/final-offline-victory.png).

## Automated regressions

| Regression | Result |
| --- | --- |
| EditMode | 141/141 passed |
| PlayMode | 112/112 passed |
| Campaign | 12/12 victories, 164/164 waves, three bosses, 34/36 stars |
| Baseline comparison | 25/25 exact scenario log entries matched M14-A.1 |
| Stress | 200 enemies and 50 towers. All 200 enemies defeated and none escaped. |
| Asset hashes | 128/128 match the approved audit inventory |
| Tooling | No compiler errors, compiler warnings or unresolved runtime exceptions in the final test logs. Git diff --check passes. |

The full suites ran in the isolated Unity copy. Their consent and reward fault cases use the Editor provider. [EditMode XML](../M14B_Results/EditMode.xml) · [PlayMode XML](../M14B_Results/PlayMode.xml) · [Campaign comparison](../M14B_Results/campaign-comparison.csv)

## Release blockers and owner checklist

- Choose the permanent reverse-DNS Android package ID, display identity, adaptive launcher icon, and initial or next version code before registering the Play listing and AdMob app. The emulator shows the default Unity launcher icon in this QA build.
- Supply access to the owner-managed upload key through an approved local or CI secret store and configure Play App Signing. Use the AAB upload workflow. Keep credentials and passwords out of Git and chat. [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756) · [Android App Bundle](https://developer.android.com/guide/app-bundle/)
- Register the correct AdMob application and rewarded unit, configure audience and regional privacy messages, review the intended test devices, then run the release-specific configuration checks without serving live ads during QA. [Rewarded ad policies](https://support.google.com/admob/answer/7313578)
- Complete the Play Ads declaration, advertising ID declaration as applicable, privacy policy, Data Safety, content rating, store artwork/screenshots, and target audience declarations. Review collection and sharing against the final SDK and settings. [Play App Content](https://support.google.com/googleplay/android-developer/answer/9859455) · [Google Mobile Ads data disclosure](https://developers.google.com/admob/android/privacy/play-data-disclosure)
- Validate the final signed AAB, ARM64 native alignment and runtime on physical devices, including a 16 KB ARM64 Android device, cutouts, graphics API coverage, pause/resume and ad return. Recheck current Play policies when submitting. [16 KB page size guidance](https://developer.android.com/guide/practices/page-sizes)
- For eligible newer personal developer accounts, plan the closed test requirement of at least 12 continuously opted-in testers for 14 days before applying for production access. [Play testing requirements](https://support.google.com/googleplay/android-developer/answer/14151465)

## Git and outputs

Tracked configuration changes are confined to the target API and this report. All production content and prior artifacts were retained. The validation build runner, emulator captures, tests and derived package reports are under M14B_Results. No commit, push, Play upload, account creation or publishing occurred.
