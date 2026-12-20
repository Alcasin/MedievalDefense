# M13-A · Performance profiling and optimization audit

## 1. Executive summary

The strongest recurring cost with an easy validation target is HUD allocation. An idle Greenlands update allocated an estimated **3,626 bytes**. HUD refresh contributed 3,442 bytes and the seven shop cards alone contributed 2,406. The simulation had no work during this sample. Start with dirty-state updates if optimization is approved.

The most important correctness check is portrait framing. At 1080 × 2400 the camera shows 4.95 world units across a 5.10-unit battlefield. On Ashlands 04, 52 of 2,892 sampled legal Archer positions had partially cropped footprints. All centers remained accessible. The configured build also starts with a development scene. Confirm release intent before packaging.

No campaign outcome drift or progressive object growth was observed. **242/242 baseline tests passed.** The worst synthetic load amplified target and aura scans. Campaign timings give no reason to replace the 30 Hz simulation or introduce a spatial index now. All changes in this milestone are audit material.

## 2. Environment and methodology

- Checkpoint `e50cc3f`, Unity 6000.3.8f1 Editor on Windows 11 10.0.26300, i5-13500H, 16 logical processors reported, 16,176 MB RAM, RTX 4060 Laptop GPU with 7,956 MB reported VRAM. Direct3D 11 level 11.1, 48 kHz output. See [hardware](M13/hardware.csv).
- Copied tracked Assets, Packages and ProjectSettings into an isolated Unity project under Library. Only its company name changed for preference isolation. Campaign tests use temporary directories and an in-memory tutorial store. Ran both existing suites first with batch mode and no graphics. Then installed temporary timing probes exclusively into the copy. No live gameplay or user save was used.
- **Script timings** use main-thread Stopwatch at 10 MHz around production SimulateFrame. Includes simulation, synchronous event subscribers, feedback, view sync and HUD. The existing M6 fixture calls LevelSession directly and excludes presentation. The Editor reported 640 × 480 for its batch surface. These tight loops have no per-step rendering, yield, normal audio clock advance or deferred destruction sweep. Durations are supplied input time. No FPS is inferred.
- **Rendered samples** use separate Editor iterations, a 1080 × 1920 offscreen URP camera, camera-space canvas, forced canvas update and explicit Camera.Render per iteration. ProfilerRecorder sampled Main Thread, whole-frame GC, batches and draws. Each series has 20 warm-up iterations followed by 120 samples. The harness includes test runner work, boxed data capture and possible extra Editor rendering. Recorder counters describe completed frames and can lag the sampled state. Submission time includes synchronization and is not GPU execution time.
- **Allocation isolation** uses five repeated batches inside the Editor frame loop with automatic gameplay Update disabled in Greenlands 01. Subtract the mean of adjacent frames, divide by calls, and take the median of the last four rounds. Empty control measured 0 B and a 4,096-byte array measured 4,128 B including overhead. Reject the per-thread Mono counter and direct GC.Alloc event counter because both also returned zero for the array. Blank or removed columns are unavailable. Use [allocation estimates](M13/alloc_summary.csv) and [raw brackets](M13/rates.csv).
- **Memory** uses Unity Profiler Mono used, total allocated and runtime sizes, with managed collection before snapshots and object enumeration outside timed scopes. The measures have different coverage and must not be summed. Tests use seeded progress and extra funds only where indicated. No performance threshold was used as a test assertion.
- **Interpretation** uses arithmetic means, conventional medians and nearest-rank p95/p99. Nested probes include child costs and their overhead. Never sum inclusive scopes. At 60 Hz the reference is 16.67 ms. Desktop Editor tests cannot establish a phone frame budget.

## 3. CPU and simulation

Domain holds runtime leases, route evaluation, statuses and targeting. Application owns the bounded-step clock, level, wave, enemy, wallet and combat sessions. Presentation synchronizes Unity views and UI, and consumes event notifications. Infrastructure handles persistence. A 30 Hz tick can run zero or multiple times per update, with at most 12 ticks per call. Pause stops the clock. UI and purchase responses continue on unscaled time.

### Controlled update cost

All times in ms per call. Counts are sampled after each call. Warm-up and measured durations use input seconds. Campaign samples use 1/60 s inputs. The stress fixture uses 1/30 s. See [summary](M13/summary.csv), [frames](M13/frames.csv) and [inclusive scopes](M13/scopes.csv).

| Scenario | Speed | Warm / measured s | Calls / ticks | Peak enemies / towers / shots | Mean | Median | p95 | p99 |
|---|---|---|---|---|---|---|---|---|
| Greenlands 03 empty | 1× | 2 / 10 | 600 / 0 | 0 / 0 / 0 | .030 | .026 | .047 | .118 |
| Greenlands 03 first wave | 1× | 2 / 8.07 | 484 / 242 | 5 / 4 / 3 | .055 | .038 | .093 | .462 |
| Ashlands 04 wave 17 | 1× | .5 / 15.77 | 946 / 473 | 8 / 12 / 4 | .096 | .062 | .214 | .772 |
| Wave 18 | 2× | .5 / 6.78 | 407 / 407 | 8 / 12 / 3 | .125 | .069 | .200 | 1.831 |
| Wave 19 | 3× | .5 / 5.95 | 357 / 535 | 11 / 12 / 3 | .156 | .088 | .545 | 1.389 |
| Wave 20 with boss | 3× | .5 / 6.78 | 407 / 610 | 14 / 12 / 3 | .152 | .110 | .257 | .669 |
| Injected dense group | 3× | .133 / 3.88 | 233 / 349 | 56 / 7 / 4 | .227 | .118 | .604 | 1.398 |
| M6 simulation stress | 3× | 0 / 4.20 | 126 / 377 | 200 at spawn, 168 sampled / 50 / 10 | .486 | .249 | .942 | 6.245 |

Greenlands and late waves used the campaign test purchase strategies. The late waves have different compositions, so the rows cannot isolate speed alone. Dense added twelve of each nonboss family and one Ogre to a live wave with seven funded L5A towers, recording two phase changes and support healing. The separate rendered dense case used L5B. Stress reproduced the existing two-route, mixed L4/L5 fixture including cold first tick. Its 7.24 ms maximum and p99 are sensitive to a few initial ticks.

### Where the time went

- **Idle.** Refresh used 17.39 of 18.18 ms over 600 calls. RefreshShopCards used 14.41 ms within that. On a stable screen it still traverses the hierarchy and regenerates text every frame.
- **Boss wave.** Over 407 calls, AdvanceFrame took 26.45 ms, SyncViews 15.91 ms, Refresh 17.59 ms and AnimateFeedback 2.57 ms. Refresh also ran from callbacks. WaveScheduler.Tick took 2.59 ms including 63 spawns costing 2.51 ms. The 4,738 enemy movement/status calls took .88 ms, 910 heals .065 ms and 801 projectile updates .126 ms.
- **Queries.** Wave 20 made 1,972 First selections in 1.08 ms, 495 radius scans in .38 ms, 238 Ballista sweeps in .26 ms, 13 Tesla nearest searches in .016 ms, 63 area damage operations in .65 ms and 1,220 Inferno updates in 2.98 ms. A cooldown-ready tower that finds nothing retries next tick. An eligible Inferno lock avoids reacquisition. These costs include any synchronous damage or visuals nested inside the operation.
- **Stress.** FirstTargeting.Select took 26.09 ms across 9,806 calls, about 43% of the 61.25 ms simulation sample. EvaluateSupport took 13.63 ms across 782 calls, including aura scans. It samples before and after movement and on some support removals. Radius scans cost 10.09 ms, area damage 8.82 ms, Inferno management 10.29 ms and 444 segment sweeps 2.05 ms. These overlap.
- **Scaling probe.** With 10 warm-up calls and 300 timed queries on stationary, coincident enemies, nearest searches grew from .38 ms at 20 to 3.59 ms at 200. Sorted segment hits grew from 1.10 to 10.43 ms. First scans grew from .47 to 5.44 ms. Linear candidate traversal, Position route evaluation and hit sorting explain this sensitivity. Aura work scales with support count times active enemies. This is a deliberately adverse microbenchmark outside a wave. See [operation timings](M13/alloc.csv).

## 4. Allocation findings

The frame-counter controls were stable. These are estimates of incremental managed bytes including any work triggered in that Editor frame. The [rates run](M13/rates.csv) used a separate Greenlands 01 session, the default 1× speed and a 640 × 480 batch surface. Each batch ran in one frame bracketed by controls, with three yielded frames before sampling. Fixed-input combat batches simulate two seconds each. Audio calls use the existing throttle.

| Operation | Calls per batch | Warm B/call | Interpretation |
|---|---:|---:|---|
| Idle SimulateFrame | 60 | 3,626 | 217,560 B/s at a hypothetical 60 updates/s |
| Refresh including cards | 60 | 3,442 | 95% of idle bytes |
| RefreshShopCards alone | 60 | 2,406 | 144,360 B/s at 60 updates/s |
| SyncViews, empty or 20 enemies | 60 | 184 | Small fixed overhead in this test |
| AnimateFeedback, empty or reward active | 60 | 0 detected | Repeated drawing, no new reward |
| Play UI, mostly throttled | 60 | 0 median | Does not price a distinct audible cue per call |
| Spawn 20 identical enemies | 20 | 0 detected | First group about 3,033 B per spawn including view creation |
| First targeting against 20 | 300 | 0 detected | CPU grows with enemies |
| Spawn and kill in Preparation | 20 | 48 | No paid reward |
| Combat AdvanceFrame, 1/30 s | 60 | 460 | About 13.8 kB/s at 30 ticks/s with events |
| Combat SimulateFrame, 1/60 s | 120 | 4,295 | About 257.7 kB/s at 60 calls/s |
| Kill with credit | 1 | 318 | Includes death handling, credit key and label |
| Retry after buying and starting | 1 | 13,548 | Occasional session reset |

The combat rows use three Archer purchases via the normal opening strategy. They include spawned enemies, projectile callbacks and view updates where applicable. Per-projectile, single accepted audio event, and compiler-generated delegate allocations were not independently resolved. No evidence warrants changing all initialization code.

`M3GameController.Refresh` formats HUD, state, wave, count and control strings even when stable. `RefreshShopCards` requests a child array, queries components, rebuilds names, prices and roles, and writes styles every call. `SyncViews` enumerates read-only lists and repeatedly looks up components. `LevelSession.AdvanceFrame` passes a method group and `FixedTick` passes instance-capturing callbacks. These are candidate allocation sites, not stack-attributed byte counts. No hot LINQ pipeline was found in the sampled query code. Lists and hit sets are reused. The source of every boxed enumerator or closure needs allocation stacks before editing it.

## 5. Memory, pools and stability

[Snapshot data](M13/memory.csv) includes Editor infrastructure and test references. Before the first battle the menu had 177 textures, 16 materials and 121 active objects. The reference photo and graphics harness also create temporary textures. At the dense pre-yield snapshot Unity reported 392.93 MB allocated. Temporary screenshot textures awaiting deferred destruction inflate this reading. It is unsuitable as a gameplay peak.

After warming campaign, art, audio and shaders, six identical Greenlands 01 → Retry → normal win → Greenlands 02 → menu loops produced the following. Each checkpoint followed two yields and managed collection. Battle samples followed 45 × .1 s input with three towers at 1×. Results are decimal MB.

| State | Active objects | Textures / materials | Mono used MB | Unity allocated MB |
|---|---:|---:|---:|---:|
| Battle | 90 | 235 / 70 | 663.99–664.28 | 250.57–250.70 |
| Retry | 85 | 235 / 70 | 663.82–664.18 | 250.39–250.63 |
| Next | 85 | 235 / 70 | 664.10–664.27 | 250.45–250.58 |
| Return | 66 | 238 / 68 | 664.13–664.32 | 269.16–269.29 |

First to sixth warm menu changed by −81,920 Mono bytes and +38,986 Unity allocated bytes. There was one persistent manager, 12 bounded SFX sources and two music sources throughout. Every menu had zero gameplay controllers, bridges, live world sprites, lines or Inferno loops. Stable counts support legitimate warm caches. Six repetitions cannot exclude very slow leaks.

- Runtime enemy and projectile pools grow on demand. Normal late waves stayed at 24 and 32 slots, with up to 14 live enemies and four shots. Dense reached capacity 75 and 32. Stress was preallocated at 200 and 100 with ten concurrent shots. Growth follows high-water demand, without a universal hard cap.
- Enemy views return to family-specific stacks. Dense reached 76 idle enemy views across families, four idle projectile views, nine idle impacts and 17 active timed visuals. The split visual pools can exceed the runtime pool's peak. No assumption of equal sizes is required.
- The death pool has seven ordinary slots and a reserved boss slot. The highest sampled active count was seven. Three gold slots and three contact rings are hard limits. Gold reached three. Lease state is removed at retirement. Silhouettes copy sprite state. Arrival grants no reward. See [view peaks](M13/view_peaks.csv).
- `TowerVisualCatalog`, `EnemyCombatVisualCatalog` and `RegionalEnvironmentCatalog` retain reusable resources. `CampaignMapView.Clear` destroys its own materials and root. Shared circle, clipping and phase materials have bounded static lifetimes. Repeated transitions did not accumulate materials.

## 6. Rendering and GPU

[Raw frame data](M13/stream.csv) and [timing distributions](M13/render_summary.csv) cover separate short Editor samples. Tick progression uses actual unscaled Editor deltas. The dense and late runs used real source playback, but scripted setup and earlier fast-forwarded waves compress audio timing. No subjective listening claim is made.

| 1080 × 1920 offscreen | Measured s | Enemies / towers / peak shots | Main mean / median / p95 / p99 ms | Mean batches / draws | Avg GC B/frame | Mean canvas / camera ms |
|---|---:|---|---|---|---:|---|
| Idle 1× | .398 | 0 / 0 / 0 | 3.31 / 2.77 / 5.79 / 11.42 | 44 / 44 | 13,659 | .164 / 1.179 |
| Ashlands 04 wave 19, 3× | .342 | 4–5 / 12 / 2 | 2.85 / 2.32 / 5.27 / 8.38 | 158 / 162 | 14,130 | .134 / 1.092 |
| Injected dense B, 3× | .683 | 19–47 / 7 / 4 | 5.69 / 5.32 / 7.69 / 23.62 | 239 / 257 | 14,745 | .294 / 1.997 |

The iteration rates were roughly 301, 350 and 176 per second respectively. **Displayed FPS is unavailable.** Variance between short runs makes the idle/late inversion inconclusive. Two dense main-thread samples exceeded 16.67 ms. Dense peaked at 330 batches and 358 draws. GPU timestamps, actual texture bind count, fragment overdraw, and isolated native Canvas rebuild time are unavailable. Camera submission peaked at 19.49 ms. Neither the source of the spike nor GPU saturation was established.

- In the rendered dense sample, 120 SyncViews calls took 50.59 ms, refresh 16.89 ms, simulation 12.44 ms and feedback 4.46 ms. Playback invoked Play 183 times including rejected attempts. MixEffects took 1.36 ms across 131 calls and the audio bridge took 1.72 ms. SFX ranged from 9 to 12. The normal late sample ranged from 8 to 12.
- In the [boss snapshot](M13/layout.csv), 154 active sprite renderer components, 12 line renderers, 24 unique enabled world sprite textures and four world materials were observed. Counts exclude UI textures from the world texture set and do not indicate actual bind changes. Same-frame UnityStats reads were stale across screenshots, so only yielded stream counters are reported.
- URP uses 1× render scale, 1× MSAA and one global 2D light in the battle scene. Two overlapping terrain layers, transparent roads, enemy overlays, range and effect lines, paired Inferno lines and translucent UI create potential overdraw. `BattlefieldClippedRange.shader` clips in world space. Bomb/Frost rings and Tesla lines create GameObjects per trigger. Timed sprite impacts reuse a stack, while line roots are destroyed. Wave 20 had 63 area events and 13 chain jumps. No measured GPU cost justifies removing these effects.

## 7. Asset and build-size audit

[Inventory with hashes](M13/assets.csv) covers 92 project PNGs and 36 WAVs. Total source size 60,752,395 bytes. Resources contains 83 PNGs and 36 WAVs totaling 45,381,974 source bytes. Eight source sheets and a 91-byte placeholder are outside Resources. No exact duplicate SHA-256 among the 128 files. No Sprite Atlas assets were found.

| Group | Count | Source MB | Default max texture side or audio mode |
|---|---:|---:|---|
| Greenlands / Frostlands / Ashlands | 7 / 10 / 14 | 2.75 / 2.94 / 4.06 | 512 |
| Prototype shared art | 10 | 3.46 | 512 |
| Tower and detail sprites | 24 | 9.52 | 512 |
| Enemy and combat effects | 12 | 4.53 | 512 |
| Campaign menu | 4 | 9.91 | 2048 |
| Battle UI | 2 | 4.51 | 2048 |
| Source sheets | 8 | 15.37 | 2048 |
| Music | 5 | 2.65 | Compressed in memory |
| SFX | 31 | 1.05 | Decompress on load |

All surveyed textures disable mipmaps, use default importer compression setting 1 and have no enabled Android override. Desktop formats vary. The [loaded asset snapshot](M13/loaded.csv) after dense Ashlands had 68.82 MB of project textures by Unity's Editor object counter. StonePanel and StoneButton alone reported **25.16 MB** combined at 1254 × 1254 and 1261 × 1247 RGBA32. Most sampled tower and enemy sprites were DXT5. The menu added about 43.69 MB of texture object sizes versus the warm battle snapshot. Different loaded sets confound exact attribution. These are Editor measurements with possible CPU copies. Mobile residency, final APK/AAB size and download size remain unknown.

Music is mono 22,050 Hz Vorbis, quality .45, preload off. Effects are mono 24,000 Hz PCM, preload on. Background loading is disabled. The object snapshot showed 31 effects at 1.08 MB and four loaded music clips at .057 MB. Clip object size does not establish decoder or buffer memory.

`ProjectSettings/EditorBuildSettings.asset` enables nine scenes, with M0 first and M1–M6 before the two campaign scenes. A build using this unmodified list would start in development content. The eight source-sheet GUIDs had no references in 324 scanned non-Recovery scene, prefab, asset, material and animation files. They are outside Resources. Docs comparisons and audit templates sit outside Assets. Tests use test assemblies. Verify with a real release BuildReport, especially if a build profile overrides this list.

## 8. Lifecycle and stability

- **Preparation, combat and pause.** StartWave creates the schedule. The clock advances at 1×–3×. A paused test held SimulationTime unchanged for 120 calls at 1/60 s input, taking 5.46 ms total for presentation. Purchase and upgrade responses use unscaled time. Pause is distinct from wave-end cleanup.
- **Wave and terminal states.** Wave completion cancels pending clusters and clears temporary effects before credit. Victory and Defeat clear beam locks and cancel projectiles. Defeat retained five live enemies in the frozen battlefield snapshot but zero projectiles. Victory had no active enemies or shots. Campaign Complete showed the existing final result. Persistent result and navigation controls remained available. Normal nonterminal wave completion is not a general projectile purge.
- **Retry and audio.** Reset removes tower state, active leases, projectiles, contact, reward and silhouette activity. The camera and scene remain. The dedicated [audio trace](M13/tails.csv) found **10 one-shots still playing two yields after combat Retry**, zero after 1.5 s. In a separate immediate retry after forced Defeat the Defeat clip was still playing alongside regional music one frame later and gone within 3 s. The bridge stops Inferno on exit from combat. Preparation does not stop outstanding one-shots. This is a bounded stale cue, not growing voice count. Return and Next cleared old SFX and started navigation. Brief outgoing music is consistent with the .55 s crossfade.
- **Destruction.** Campaign reloads use SceneManager.LoadScene. M3 unsubscribes its presentation and feedback handlers, BattleAudioBridge detaches its session events, and CampaignBattleController releases map references. Prior gameplay object destruction was asserted after each Next/Return sequence. No accumulating subscriptions were evident from counts or behavior. No managed reference graph was captured.

After one warm loop, [five repeats](M13/loops.csv) measured time from each request to two yielded frames, including Editor scene import/integration, callbacks, scheduling and test bookkeeping. The operation itself can return before activation.

| Change | Median ms | Min–max ms | Separate two-frame allocation sample |
|---|---:|---:|---:|
| Menu → Greenlands 01 | 257.0 | 214.6–346.3 | 943,070 B |
| Retry | 5.2 | 3.6–7.4 | 42,608 B in Ashlands |
| Next Level | 374.3 | 322.5–433.9 | 970,652 B |
| Return | 410.6 | 303.2–654.6 | 912,896 B from Ashlands |

The separate graphics-enabled run recorded 1,349,656 B for the first Ashlands launch. [Whole-frame transition totals](M13/scene_gc.csv) include unrelated Editor work and use a single observation. They do not measure exact loading-screen latency or retained bytes.

## 9. Portrait layout and input

Inspected 33 offscreen Unity captures at 1080 × 1920, 1080 × 2340 and 1080 × 2400. For each height the camera used the target aspect, the canvas used the project's 0.5 width/height match formula and a high sort order, and center rays used the capture camera. Production uses overlay mode. The batch surface stayed 640 × 480. This models full safe rectangles, not device insets or the interactive Game View.

- Selection, tutorial, battle HUD, shop, management, both Level 3 choices, audio sliders, boss health, preview, Victory, Defeat and Campaign Complete were visible. No obvious text truncation or stacked management/shop panels in these samples. The Greenlands victory screenshot follows seeded completion and also shows the completion message. A separate normal victory input pass preceded final campaign completion.
- All seven shop drag centers, both sliders, branch controls and result buttons passed the [center checks](M13/input.csv). The same fractional center of Level 03 at 2340 missed before and after Return. All 24 tested offsets around it hit, including one-pixel offsets. RectangleContainsScreenPoint returned false at the exact center while the Graphic filter accepted it. [Offset probes](M13/offsets.csv) show no blocking graphic. Confirm using overlay touch before treating this as a broken button.
- The fixed 5.5 orthographic half-height in M7_CampaignBattle produces widths 6.188, 5.077 and 4.950. The 5.10-unit field loses about 2.5 pixels per side at 2340 and 16.4 at 2400. The sampled 0.05-unit grid on empty Ashlands 04 yielded 2,892 legal Archer centers per height. Every center ray reached the battlefield. At 2400, 52 footprints crossed the camera edge. The tower art can be wider than the footprint. The red preview and yellow selected ranges were visibly clipped at the reference bounds. Tall edge loss follows camera coverage. There was no evidence of a range shader regression.
- The production SafeAreaFitter sets normalized anchors from Screen.safeArea. Cutouts, gesture bars, real fingers and native orientation changes remain unverified.

Local comparison sheets in M13A_Results are `sheet-menu.jpg`, `sheet-shop.jpg`, `sheet-audio.jpg` and `sheet-victory.jpg`. Columns increase in height from left to right.

## 10. Measurement index and reproduction

[CSV summaries](M13/summary.csv), [all per-call measurements](M13/frames.csv), [render loop](M13/stream.csv), [warm allocation summaries](M13/alloc_summary.csv), [loaded object data](M13/loaded.csv), [source inventory](M13/assets.csv) and [test suite metadata](M13/suites.csv) accompany this report. The `init0–5` records represent the first explicit zero-delta refresh after two yields, not total startup time. The ready-state division and sample identifiers above apply throughout the exports.

To reproduce, use a disposable copy of the tracked checkpoint under `Library/M13Audit`, with companyName set to M13AuditIsolated only in that copy. Use fresh output paths or archive the existing evidence before a repeat. Run the stock suites before probes. From the clean source root, `python Docs/M13/instrument.py` installs test templates and nested Stopwatch scopes into the isolated project. Create the root M13A_Results directory. Launch separate Unity Editor PlayMode batch runs with graphics enabled, filtering CampaignPlayModeTests.M13Audit, M13Verify, M13Rates and M13Late in that order, using the full class prefix for each. The late run appends to the stream and scope exports. Run `inventory.py` and `export.py` under Docs/M13 from the project root. Original suite XML and log comparison summaries are provided separately. No test harness is included in Assets.

## 11. Ranked proposals

Priority indicates action order within the relevant release or performance track. Cost and risk are relative engineering estimates. Benefits are hypotheses until measured again.

| Rank and severity | File or subsystem, evidence and root cause | Proposed action and expected benefit | Complexity / risk | Acceptance check |
|---|---|---|---|---|
| P0 high, release configuration | ProjectSettings/EditorBuildSettings.asset enables M0 first and seven development scenes | Validate a release-only scene list starting at Campaign Selection. Avoid a development entry point and unnecessary dependencies. Keep test scenes intact | Low / medium | Cold launch a release build and inspect BuildReport, navigation and test profile |
| P0 low, lifecycle | Presentation/BattleAudioBridge.OnState and CampaignBattleController.Retry leave Defeat and short combat sounds playing after reset | At explicit Retry, clear obsolete result and combat voices without cutting normal wave tails or duplicating sounds | Low / medium | Repeat immediate Retry from combat and both results, inspect sources and listen through crossfades |
| P1 high, recurring allocation | Presentation/M3GameController.Refresh and RefreshShopCards spend 3,442 B per idle call, including repeated queries and unchanged string generation | Cache component references and update by changed values. The measured HUD portion represents up to about 207 kB/s of work at 60 calls/s | Medium / medium | Repeat bracketed tests. Verify gold, selected and locked state, tutorial, pause, prices, wave and management refresh |
| P1 medium, portrait correctness | M7_CampaignBattle camera and SafeAreaFitter leave 52 legal footprint edges cropped at 2400 | Confirm in a real overlay build, then fit full battlefield width within available portrait space if confirmed | Medium / high | Repeat the grid on all maps with HUD, placement drag, range clipping, tall aspect and notch checks |
| P2 medium, rendering | M3GameController.SyncViews, EnemyVisualCues.Render and campaign sprite composition. Dense view sync averaged .422 ms and peak draws reached 358 | Profile target GPU and Frame Debugger first. Cache hot view components or avoid unchanged cue writes if supported. Evaluate atlas grouping only with binding evidence | Medium / medium | Compare identical dense frames, draw order, renderer counts and device CPU/GPU p95 |
| P2 medium, transitions | CampaignSelectionController.Launch, CampaignBattleController and CampaignMapView.Show reconstruct scenes. Editor medians 257–411 ms | Separate asset load, map generation and activation in a player trace before considering preloading. Potentially shorten waits | Low for tracing / low | Cold and warm device transitions, memory and cleanup checks |
| P2 medium, textures | BattleUI/Resources/BattleUI StonePanel and StoneButton report 25.16 MB together, both RGBA32 in Editor | Check actual Android format and residency before any platform-specific import experiment. Potential memory saving remains unquantified | Low for inspection / high if changing art | Compare BuildReport, device memory and nine-slice details at all three sizes |
| P2 low, effects | M3GameController.OnAreaTriggered, OnChainJumped and RetireTimedVisual allocate and destroy transient lines | Only trial bounded reuse if a player allocation trace confirms spikes. Reduce native object churn | Medium / medium | Compare ring and arc counts, reset color, width and material, test wave cleanup and retry |
| P2 low, simulation | LevelSession.FixedTick, AdvanceFrame and SyncViews use callbacks and interface enumeration. Mixed ticks measured 460 B and empty sync 184 B | Capture allocation stacks before caching delegates or revising enumeration. Potential small recurring reduction | Low / low | Compare same tick, empty sync and 25 campaign log entries |
| P2 low, input verification | M7_CampaignSelection Level 03 center miss at one camera-space coordinate only | Recheck integer and fractional taps in a native overlay. No production patch on present evidence | Low / low | Repeat exact and neighboring positions on a 2340 display |
| P3 optional, scaling | FirstTargeting.Select, EnemyQueries, EnemySession.EvaluateSupport and CombatSession.TickInferno scan candidates. Synthetic First cost 26.09 ms total versus 1.08 ms in the boss wave | Preserve simple queries. Consider profiling a position cache only if future populations materially increase | Medium / high | Verify deterministic tie order, aura boundaries, piercing order, ramp and campaign outcomes |

## 12. Systems to retain

Keep the 30 Hz clock, targeting rules, bounded presentation effects, enemy and projectile leases, wave scheduling, existing audio pool and music crossfade, approved sprites and effects, tutorial and save architecture. There is no evidence for a Jobs, Burst, ECS, spatial partitioning or global pooling rewrite. Avoid reducing resolution or stripping effects as a default response to batch counts.

## 13. Regression validation

| Clean checkpoint suite | Passed | Failed | Skipped |
|---|---:|---:|---:|
| EditMode | 139 | 0 | 0 |
| PlayMode | 103 | 0 | 0 |
| Total | 242 | 0 | 0 |

The 12 normal victories, 12 undefended losses and full-campaign summary matched all 25 prior M12-B log lines, including recorded purchase actions. Greenlands cleared 35 waves, Frostlands 57 and Ashlands 72, for 164 waves, three boss kills and 34/36 stars. See [outcomes](M13/outcomes.csv). The standard stress run killed 200, allowed zero arrivals, peaked at ten projectiles and five pending clusters and finished in Victory. The separate timing fixture also finished with zero active enemies. The measured late campaign run reached Victory.

All five additional test invocations passed, including a repeated diagnostic with calibration. Their counts are excluded from the 242. No compiler errors, compiler warnings or unresolved runtime exceptions were found. Unity logged an unavailable licensing access token on startup. All runners exited with code 0.

## 14. Limitations

No Android player, built package, interactive Game View, hardware touch, actual display FPS, GPU trace, memory snapshot dominator analysis, long-duration soak or audible review. Short Editor samples cannot estimate sustained thermals or battery use. Setup includes rendering, asset loads and scene integration that differ from a player. The artificial dense case is intentionally more concentrated than the campaign. Memory and allocation readings apply to this Editor configuration only.

## 15. Proposed M13-B scope

Start with the verified HUD and shop allocation work. Keep release scene selection and explicit Retry audio cleanup as separately testable correctness items. Reproduce tall-screen coverage on a device before changing camera framing. Re-run the same probes and all 242 tests with exact outcome comparisons. Defer larger rendering, texture or query changes pending player traces. No proposal has been implemented.

## 16. Git and evidence

Main at `e50cc3f`. New files are this report and the Docs/M13 audit templates, tools and CSVs. Local M13A_Results contains the new logs, XML, raw measurements and portrait captures. The 2.05 GiB disposable copy was removed after validation. Existing untracked Recovery files, M11/M12 outputs and Validation remain untouched. README is unchanged because product behavior and usage are unchanged. No tracked production change, commit or push.
