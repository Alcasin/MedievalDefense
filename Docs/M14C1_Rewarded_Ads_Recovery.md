# M14-C.1 · Android rewarded ad recovery

## Physical phone check

Install the M14-C.1 QA APK over the previous QA build using the same package and test signature. Keep the existing app data. Open **Audio → AD DEBUG** from the campaign menu or battle, including on the result screen. The banner identifies the current blocker. Scroll for consent, load results and recent events. The report updates every second. **REFRESH** reads the current report, **RETRY LOAD** asks the same scheduler to check for eligible work, **COPY DIAGNOSTICS** copies the text to the device clipboard, and **CLOSE** returns to the current scene.

1. Capture a report after startup and again while Bonus Next shows a disabled state. Include the label, approximate time, and whether the phone was using Wi-Fi or mobile data.
2. Keep the result screen open through the displayed retry countdown. If possible switch networks, briefly background and resume, then capture another report. Verify normal Next Level is still available.
3. If the Google test ad loads, complete and close one Bonus Next from Greenlands 1. Greenlands 2 should start with 550 gold. Defeat on Greenlands 1 followed by an earned Bonus Retry should give 357. Dismissing before the SDK confirms a reward must leave the original result usable.
4. Share the copied reports if the problem persists. ADB is optional. Existing Android traces can also be read with `adb -s PHONE_SERIAL logcat -d -v threadtime Unity:I '*:S' | Select-String -SimpleMatch '[RewardedQA]'`.

## What the evidence establishes

The owner observed an unavailable Bonus Next on a phone. The previous result UI disabled its button whenever the service could not show an ad. It used the same message for loading, consent, network, and SDK failures. Touch alone could never activate that disabled button. The supplied emulator evidence records successful UMP, SDK initialization, loads and both reward paths. ADB listed no physical phone during this investigation, so the original phone-specific trigger is unresolved.

The previous service stopped retrying after three failed loads. An ineligible UMP update failure or an unsuccessful initialization could also set the next attempt to infinity. The provider discarded consent form errors. Resume and entry into a result screen did not restart these paths. The UI relied on a cached state until the final show check. The prior adapter rejected reward callbacks received after dismissal.

The phone could have experienced a transport or DNS failure, filtering of ad requests, a UMP error, SDK initialization failure, or a different ad response. No specific cause has been established on that device. The registered app's GDPR message is still a draft. This QA APK uses Google's sample app, so it cannot verify the owner's regional messages or live inventory.

## Lifecycle and recovery

- One persistent service serializes UMP, SDK initialization, loading, privacy choices and presentation. Unity processes posted callbacks in the foreground. Result entry, resume and manual retry use the same gates. No scene change or simulation tick is required.
- Android's active network and internet capability inform offline detection. The report also shows transport, validation and Unity reachability. Unity's offline hint is the fallback when native capabilities are unavailable. A connected transport never establishes that the ad endpoint works.
- Temporary failures wait 5, 15, 30, 60 and then 120 seconds between attempts, on Unity's realtime clock. A successful load resets the failure count. Focus, connectivity and result changes preserve any remaining cooldown. Invalid Google requests and UMP invalid-operation errors stop automatic retries for configuration review. A completed but ineligible consent check waits for eligibility or privacy changes.
- While offline the service defers new work. Foreground checks run at one-second intervals, and resume and result entry request an immediate check. The SDK does not expose cancellation of an in-flight rewarded load. A missing callback is reported with elapsed time, with the button switching to unavailable after 90 seconds. The service waits for completion to avoid concurrent requests. A native operation that never returns still requires a fresh app launch.
- UMP updates at eligible startup and shows required forms. The SDK's current `CanRequestAds()` result gates requests, including after an update or form error when UMP may still have valid prior consent. Consent status and eligibility are reported independently. Campaign Audio retains Privacy Options when required. [Google UMP guide](https://developers.google.com/admob/unity/privacy)
- A ready ad is checked again before presentation, replaced after 55 minutes and destroyed after consumption. The next ad is preloaded after close or after a short delay on show failure. Stale operations and repeated callbacks cannot complete a later transaction. Confirmed reward and successful closure are both required. The service allows up to half a second after closure for an out-of-order earned callback. Later events are ignored. A presentation missing its close expires after ten minutes. Navigation invalidates the pending grant. [Google rewarded ads](https://developers.google.com/admob/unity/rewarded) · [Android callback order](https://developers.google.com/admob/android/rewarded)
- The existing campaign rules calculate the bonus from the destination's authored starting gold using integer division by ten. Bonus Retry uses the current level and Bonus Next uses the next unlocked level. Only these optional result actions can show an ad. Standard actions remain independent.

## QA and release separation

QA requires the sample app `ca-app-pub-3940256099942544~3347511713` and unit `ca-app-pub-3940256099942544/5224354917`. The Android build guard checks settings, the compiled selection method and panel inclusion. Production requires the explicit `MEDIEVAL_DEFENSE_LIVE_ADS` symbol, a non-development Android build, matching non-sample publisher IDs, the production unit resource and no consent debug overrides. Production configuration remains inactive. No account changes, messages or releases were published.

The QA-only panel reports Android version and device model, consent and ad progress, sanitized SDK errors, adapter response counts and the latest 32 events in UTC. Response IDs, extras, adapter credentials, advertising identifiers and consent strings are excluded. Error fields retain the last failure even after a successful recovery. Check the current banner and timestamps first. [Google load errors](https://developers.google.com/admob/unity/ad-load-errors) · [ResponseInfo fields](https://developers.google.com/admob/unity/response-info)

## Reading a disabled offer

| Result label | What to check in AD DEBUG |
| --- | --- |
| OFFLINE | Check the active Android network. Once it reconnects, leave the result screen open for automatic recovery. |
| LOADING AD... | The banner names the pending consent, SDK or load callback and shows elapsed time. After a failed presentation it identifies the five-second wait before the next preload. |
| AD UNAVAILABLE | Check request eligibility, the last error, the retry countdown and any outstanding callback. A configuration stop requires investigation. RETRY LOAD cannot override one. |
| WATCH AD with the gold amount and no status suffix | The current ad is ready. The game checks eligibility and readiness again on tap. |

The amount in the offer is a preview. The normal Retry, Next Level and Return controls remain independent. Reconnecting, refreshing the panel, requesting a load, and dismissing an ad without an earned callback grant no gold.

## Final regression evidence

Unity 6000.3.8f1 ran both complete suites in the isolated validation project. After the failed-presentation banner correction, all 19 new or changed files under `Assets/_Project` matched the working tree byte for byte.

| Check | Outcome |
| --- | --- |
| [EditMode](../M14C1_Results/Verified-EditMode.xml) | 145/145 passed |
| [PlayMode](../M14C1_Results/Verified-PlayMode.xml) | 128/128 passed |
| [Campaign comparison](../M14C1_Results/Verified-campaign.csv) | 25/25 identical SHA-256 values, 12 wins, 164 waves, three boss kills and 34/36 stars |
| [Compile-time separation](../M14C1_Results/Verified-exclusion.txt) | A separate Android C# compilation excluded the QA panel, copy label, QA log tag and sample publisher. The production resource selector remained. No production APK or live request was made. |

The [test summary](../M14C1_Results/Verified-summary.txt) records no skipped or failed cases. The final test logs contain no C# compiler warnings or errors and no unhandled runtime exceptions. Controlled time and providers exercise repeated transient failures through the 120-second cap, consent recovery, duplicate and stale callbacks, expired or stalled ads, foreground state, pause and simulation speeds. They also exercise cancellation, callback order, exact-once grants and invalidated navigation. Panel layout and touch tests cover campaign and battle at 1080 × 1920, 1080 × 2340 and 1080 × 2400. These Editor tests cannot reproduce a specific carrier, handset or UMP deployment.

## Android QA build

Install [MedievalDefense-M14-C.1-GLES3-TestAds.apk](../M14C1_Results/MedievalDefense-M14-C.1-GLES3-TestAds.apk) from the following location.

```text
C:\Users\alpr1\Desktop\Unity\MedievalDefense\M14C1_Results\MedievalDefense-M14-C.1-GLES3-TestAds.apk
```

- The [final Unity build](../M14C1_Results/Verified-Android.log) succeeded with zero errors and two warnings. The crash reporting setting lacks detailed debug symbols, and Google includes an iOS framework unsupported on Android. The framework was absent from the APK. Gradle finished successfully while its daemon logged Kotlin 2.3.0 metadata against a 2.1.0 reader in the ads dependencies. No dependency versions changed.
- The [package checks](../M14C1_Results/APK-verification.txt) cover 74,553,397 bytes, ZIP integrity and SHA-256 `cfc15d857edf4d17304d0df0f2879a78bffb0e48644d9838f6abfae43af15b20`. The [v2 signature](../M14C1_Results/APK-signature.txt) verifies and the [test certificate](../M14C1_Results/Signing-continuity.txt) matches M14-B.2.1.
- Package `com.medievaldefense.qa.m14b`, version 1.0 (1), minimum API 25, target 36, ARM64 IL2CPP, portrait, OpenGLES3 first and Vulkan fallback. The merged and [packaged manifests](../M14C1_Results/APK-manifest.txt) contain the sample app ID, AdActivity, INTERNET and ACCESS_NETWORK_STATE. DEX includes Google rewarded and UMP classes. IL2CPP metadata contains the sample rewarded unit, AD DEBUG, COPY DIAGNOSTICS and RewardedQA. It excludes the Editor provider and the production unit selector.

## Android emulator evidence

The [run log](../M14C1_Results/AndroidQA/run.txt) records the installed APK hash and actions on a disposable read-only API 37 emulator at 1080 × 2400. The emulator uses ARM translation. The test used real Android SDK callbacks and Google's sample inventory.

- **Offline startup** — [Audio settings](../M14C1_Results/AndroidQA/settings.png) opened the [offline report](../M14C1_Results/AndroidQA/debug-offline.png). Refresh and Retry Load caused no offline request. Copy showed [COPIED](../M14C1_Results/AndroidQA/copy-report.png). No other app read the clipboard during this check.
- **Recovery** — [Defeat while offline](../M14C1_Results/AndroidQA/offline-defeat.png) retained normal Retry and Return. The disabled bonus tap was logged. Without navigating, reconnection triggered UMP, form check, SDK initialization and a single load. UMP returned NotRequired and allowed requests. The offer changed through [loading](../M14C1_Results/AndroidQA/online-defeat.png) to [ready](../M14C1_Results/AndroidQA/ready-defeat.png) about 17 seconds after reconnection. The [ready panel](../M14C1_Results/AndroidQA/debug-ready.png) and [scrolled event history](../M14C1_Results/AndroidQA/debug-events.png) were readable with the banner and actions fixed in place.
- **Bonus Retry** — The ad stayed ready through [background and resume](../M14C1_Results/AndroidQA/resumed-defeat.png). The [native sample ad](../M14C1_Results/AndroidQA/retry-ad.png) showed [Reward granted](../M14C1_Results/AndroidQA/retry-close.png). After SDK confirmation and close, [Greenlands 1 restarted with 357 gold](../M14C1_Results/AndroidQA/retry-357.png), and the next ad preloaded. Ordinary tower placement and 3× gameplay produced a five-wave, three-star [Victory](../M14C1_Results/AndroidQA/level1-combat.png).
- **Bonus Next** — Disconnecting at [Victory](../M14C1_Results/AndroidQA/offline-victory.png) disabled the cached offer and left normal Next Level visible. An offline tap produced no show or grant. Reconnecting while backgrounded and resuming restored the [50-gold offer](../M14C1_Results/AndroidQA/ready-victory.png). The second [native sample ad](../M14C1_Results/AndroidQA/next-ad.png) reached [Reward granted](../M14C1_Results/AndroidQA/next-close.png). [Greenlands 2 opened with 550 gold](../M14C1_Results/AndroidQA/next-550.png).
- The [filtered trace](../M14C1_Results/AndroidQA/RewardedQA-3456.txt) and [post-navigation history](../M14C1_Results/AndroidQA/after-next-events.png) show two confirmed presentations, one grant per destination and a replacement load after each close. The process remained alive throughout. The captured app log contained no fatal crash or unhandled exception. Google logged optional Firebase integration and app-settings warnings. Both rewarded placements succeeded.

The original phone was absent from ADB. No physical-device logs were collected. This emulator session did not require a consent form, produce a live carrier failure or exercise early dismissal on a device. Form errors, extended failures and cancellation were tested with controlled providers. Clipboard confirmation was visible, but pasting the report into another app is still a phone check. Test the actual handset using the steps at the top before marking the original report resolved.
