# M14-B.1 · Phone QA and battle UI

## Bonus Next investigation

The phone report describes a visible Victory button whose tap opens no ad. No physical device was connected to ADB and no phone log was supplied. The physical failure has no confirmed root cause. A ready-state tap, a disabled button, failed SDK initialization, and an SDK rejection before fullscreen presentation require different corrections.

The Victory controller registers the button listener when it creates the button. A valid, unlocked next level is required. The button's interactable state follows the service's Ready state, UMP eligibility and foreground state. Its label includes UNAVAILABLE when it is disabled. The adapter checks SDK CanShowAd again before showing. Native callbacks are queued for Unity Update, so campaign and scene operations run on the Unity main thread. Load failures have a bounded retry budget, and a show failure leaves normal navigation available. A confirmed reward plus fullscreen closure and Unity focus are required before the callback can apply a one-time destination authorization. No reward can be inferred from closure.

No speculative reward, ad recovery or navigation change was made. The Android test build adds [RewardedQA] diagnostics. They record pointer-down, click, eligibility, UMP update, SDK initialization, load, show, reward, dismissal, foreground state and destination initialization. The logging includes public level IDs and result codes. It excludes user identifiers and consent payloads. Google documents reward-before-dismissal for directly served ads. [Google Android rewarded ad guidance](https://developers.google.com/admob/android/rewarded)

### Collect a phone trace

1. Install the linked M14-B.1 test APK. Enable Android USB debugging and approve the computer on the phone.
2. In a terminal with Android platform-tools on PATH, run adb devices -l. Copy the phone serial from the device row.
3. Start the following command before launching the game. Replace PHONE_SERIAL with the displayed serial.

~~~powershell
adb -s PHONE_SERIAL logcat -v threadtime Unity:V Ads:V UserMessagingPlatform:V AndroidRuntime:E ActivityTaskManager:I '*:S' > M14B1-phone-logcat.txt
~~~

4. Launch the app, win a level with a valid next level, and tap Bonus Next once. Note whether the label says UNAVAILABLE. Close the ad if it opens. Wait ten seconds and press Ctrl+C in the terminal.
5. Attach the log and include the phone model, Android version, APK filename, and approximate tap time. A screenshot of the result panel helps identify label and layout state.

## UI changes

Campaign and Audio now have larger battle HUD touch targets. The header reserves a row so the larger controls and status text stay readable. The audio panel uses taller slider rows with larger labels.

The tutorial and contextual tips use a single larger SKIP button. On an active teaching step it saves the main tutorial skip. On the closing guidance step it completes the main tutorial. On a standalone tip it dismisses that tip and leaves later tips eligible. With guidance visible, the camera reserves its band above the playable field. Existing map coordinates, input conversion, tutorial events and preferences are retained.

## Validation

- Built the [ARM64 test APK](../M14B1_Results/MedievalDefense-M14-B.1-GLES3-TestAds.apk) with GLES3 first, Vulkan second, API 36, and the existing local debug key. Zero errors and two inherited build warnings about crash symbols and the upstream iOS framework. [Unity build log](../M14B1_Results/Android.log)
- The packaged app uses sample app ID ca-app-pub-3940256099942544~3347511713 and rewarded unit ca-app-pub-3940256099942544/5224354917. The player contains the QA trace and excludes the Editor mock.
- Android 17 emulator testing at 1080 × 2400 verified the fresh campaign, larger Campaign and Audio controls, tutorial SKIP, and touch on both rewarded actions. The UMP sample session reported NotRequired and CanRequestAds true. SDK initialization and ad load succeeded. Both logs show touch, click, SDK show, earned reward, and dismissal before delivery. [Retry 357 gold](../M14B1_Results/retry-357.png) · [Next 550 gold](../M14B1_Results/next-550.png) · [Next trace](../M14B1_Results/next-complete-logcat.txt)
- Offscreen Game View checks at 1080 × 1920, 1080 × 2340 and 1080 × 2400 verified HUD control raycasts, taller sliders, a single SKIP, and the playable field below the tutorial panel. Native-style overlay sort order was applied to the offscreen capture harness. [Portrait gallery](../M14B1_Results/portrait-hud-review.jpg)
- EditMode 141/141 and PlayMode 113/113 passed. All 25 campaign comparison entries and 128 approved asset hashes match M14-B. Tests cover unavailable ads, failed shows, cancellation, duplicate callbacks, navigation safety, ordinary Next, and tutorial preferences. [EditMode XML](../M14B1_Results/EditMode.xml) · [PlayMode XML](../M14B1_Results/FinalPlayMode.xml)
- Physical Bonus Next remains unresolved until a failing phone trace establishes whether the touch reaches the button and where the request stops. The diagnostic APK is ready for that check.

APK path

~~~text
C:\Users\alpr1\Desktop\Unity\MedievalDefense\M14B1_Results\MedievalDefense-M14-B.1-GLES3-TestAds.apk
~~~

Prior M14-B changes, campaign data, Recovery and validation outputs were preserved. The source diff whitespace check passed. The existing ProjectSettings serialization includes unrelated trailing whitespace. No commit or push was made.
