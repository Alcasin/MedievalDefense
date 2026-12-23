# M14-C.3 · Age eligibility and ad privacy

Bastionbound: Tower Defense is intended for ages 13 and older. The approved Google Play audience groups are 13–15, 16–17 and 18+. The first campaign screen offers three equally styled choices, **Under 18**, **18 or older** and **Prefer not to say**. It gives no reward or advertising prompt as a reason to select an age. The saved value is the eligibility category. Android stores it in the app's no-backup directory. The game does not ask for birth dates, verify identity, or send the chosen category to a service.

Missing or invalid storage leaves ads disabled and shows the choice screen. Under-18 and declined choices stay in effect when the app relaunches. An Android write failure leaves ads disabled for that run and allows ordinary play. No existing save, level, wallet formula or campaign progression code was migrated.

## Advertising behavior

| Situation | Result |
| --- | --- |
| Age unknown, under 18 or declined | No provider activation, UMP advertising consent request, explicit Google Ads initialization, preload, retry or show. Both rewarded actions are hidden. Standard Retry and Next Level use the same campaign actions. The QA panel can still explain the blocker without querying native ads or UMP status. |
| Adult with UMP permission | The existing UMP flow runs first. The app sets `MaxAdContentRating.T` before `MobileAds.Initialize`. The same scheduler handles connectivity, foreground checks and recovery. Only a confirmed reward plus successful close authorizes the one-time 10% starting gold bonus. |
| Adult with UMP denial or an ad failure | The existing eligibility, retry and unavailable states apply. Ordinary campaign actions remain available. |

The Android Gradle postprocessor removes the Google Mobile Ads eager-start provider and adds the measurement-delay manifest setting. The Google sample app metadata and rewarded ad activity remain. No dependency or service was added. The delay flag is supplemental and is not evidence of a complete data-collection switch. Native library and AndroidX components can be present even when the managed provider is dormant. Unity engine diagnostics are separately enabled, and Android, Google Play or device services may process data independently. The age screen does not establish the absence of all pre-selection data processing or certify legal compliance.

Before authorizing a live release, verify the final manifest, ad content and age/consent behavior in applicable markets, including treatment of unknown age, and confirm Unity diagnostics and Play Data safety disclosures. The adult eligibility condition is a local self-declaration. The SDK network was not exhaustively traced at the transport level. UMP privacy options remain conditional on Google's response. [Google Unity targeting](https://developers.google.com/admob/unity/targeting) · [Google SDK setup](https://developers.google.com/admob/unity/quick-start) · [Google Play Families policy](https://support.google.com/googleplay/android-developer/answer/9893335)

The [English privacy policy](Privacy/bastionbound/privacy-policy.html) describes the local category, adult-only ad path and separate Unity diagnostics. It retains Alper Kirca (Alcasin), `alcasindev@gmail.com` and `com.alcasin.bastionbound`. The effective date remains the date of first publication. The policy is unpublished.

## Automated validation

- [EditMode](../M14C3_Results/EditMode.xml) passed 145/145 and [PlayMode](../M14C3_Results/PlayMode.xml) passed 135/135. No test was skipped. Neither Unity test log reported a C# compiler warning, compiler error or unhandled exception.
- The age screen has equal choices and passed rendering, label fit and touch hit tests at 1080 × 1920, 1080 × 2340 and 1080 × 2400. Selecting Prefer not to say dismisses it and scene reentry leaves it hidden. Unknown, under-18, declined and invalid stored values produced zero provider consent, SDK initialization, load and show calls in the controlled tests.
- Declaring under 18 hides the bonus offer at Defeat and Victory. The ordinary Retry started Greenlands 1 at 325 and ordinary Next opened Greenlands 2 at 500. The existing ad tests covered eligible adult rewards, denied consent, offline recovery, timeouts, stale callbacks, cancellation and duplicate reward prevention.
- All [25 campaign comparisons](../M14C3_Results/campaign-comparison.csv) match the approved hashes. The campaign finished with 12 victories, 164 waves, three boss defeats and 34/36 stars.
- The policy passed [strict HTML5 structural checks](../M14C3_Results/Privacy-HTML.txt).
- An [isolated production-symbol compile](../M14C3_Results/Production-exclusion.txt) used the final Android player compiler input. Assembly inspection confirmed that AD DEBUG, the Editor ad simulator, sample identifiers and UMP debug references were absent. The production unit selector and adult age gate remained present. The EditMode guard tests also reject development or consent debug overrides for production. No production package was built.

## Android QA APK

```text
C:\Users\alpr1\Desktop\Unity\MedievalDefense\M14C3_Results\Bastionbound-M14-C.3-GLES3-TestAds.apk
```

The [APK](../M14C3_Results/Bastionbound-M14-C.3-GLES3-TestAds.apk) is 74,560,737 bytes. The build succeeded with zero errors and two inherited Unity warnings about diagnostic debug symbols and an iOS framework on Android. The [signed-package inspection](../M14C3_Results/APK-verification.txt) verified the existing Bastionbound identity, version 1.0.0 (code 1), portrait, ARM64, target API 36, OpenGLES3 followed by Vulkan, both official Google sample IDs, the QA panel, the ad activity and startup manifest controls.

## Emulator evidence

The signed APK was freshly installed on a disposable read-only Android 17 (API 37) emulator using ARM translation at 1080 × 2400. The [age screen](../M14C3_Results/Emulator/age-fresh.png) rendered clearly. The unanswered screen stayed in place when Wi-Fi was restored, and its trace contained no consent, initialization or ad load calls.

Under 18 persisted after a process restart and reached a [Defeat screen with Retry and Return only](../M14C3_Results/Emulator/minor-result.png). A normal Retry returned to 325 starting gold. [AD DEBUG](../M14C3_Results/Emulator/minor-disabled.png) showed an uninitialized SDK and no scheduled retry. Its Retry Load control caused no ad work. Prefer not to say also persisted across a [cold restart](../M14C3_Results/Emulator/decline-restart.png) with no advertising startup in the captured trace.

For an adult selection, the already-open [Defeat screen](../M14C3_Results/Emulator/adult-offline-result.png) recovered when Wi-Fi returned and [enabled Bonus Retry](../M14C3_Results/Emulator/adult-online-result.png). UMP returned `NotRequired` and permitted requests in this emulator session. The trace records the T rating before SDK initialization and loading. The native Google test ads credited [357 starting gold on Bonus Retry](../M14C3_Results/Emulator/adult-retry-357.png) and [550 on Bonus Next in Greenlands 2](../M14C3_Results/Emulator/adult-next-550.png). Each earned presentation closed before delivery, produced exactly one delivery event, and was followed by a successful replacement preload. The [adult cold restart](../M14C3_Results/Emulator/adult-restart.png) returned directly to the campaign, retained the campaign unlock, and preloaded an ad with no extra grant. The [adult trace](../M14C3_Results/Emulator/RewardedQA-6533.txt), [restart trace](../M14C3_Results/Emulator/RewardedQA-8185.txt), and [runtime check](../M14C3_Results/Emulator/runtime-check.txt) record these outcomes and show no native app exception, fatal signal or ANR in the available logs.

The final APK hash matches the one recorded at emulator install. The tested source matches the working tree, so the final evidence check did not rerun the suites or rebuild the APK. `git diff --check` passed. The work remains uncommitted on `main` at `130d144`. Existing saves, Recovery files and historical validation artifacts were preserved. The disposable emulator was closed.

## Physical QA

No physical phone was connected during final validation. Regional consent forms, real-device behavior and pre-eligibility native network traffic remain unverified. The emulator did not present a UMP form because consent was not required in that session. Automated provider tests cover consent denial, cancellation and duplicate callbacks.

Use a spare Android profile or device for fresh scenarios so existing saves stay intact. On first launch, check all three choices are readable and look equally available. Before choosing, verify the app remains at the prompt with no ad interaction. Select **Under 18** or **Prefer not to say**, restart, then try a Defeat and a Victory. Confirm no bonus buttons appear and normal Retry and Next Level work. Open **AUDIO → AD DEBUG** and check the age eligibility blocker.

Use a separate fresh install/profile for **18 or older**. Verify any required UMP prompts are honored, then check AD DEBUG and the native **Test Ad** banner. An earned Bonus Retry for Greenlands 1 should start at 357 gold. An earned Bonus Next from Greenlands 1 should start Greenlands 2 at 550. For offline QA, leave the result open, restore connectivity, and confirm readiness returns automatically when eligible. Close a test ad before reward if the creative allows it and check that no bonus is applied. Use **COPY DIAGNOSTICS** for feedback.
