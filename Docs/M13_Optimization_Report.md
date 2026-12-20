# M13-B · Targeted optimization and technical QA

The production scene list now opens Campaign Selection. Retry clears stale battle sounds, the complete idle update allocates **94.9% less** after warm-up, and all 252 map, tower and portrait combinations fit. Timed lines reuse scene-owned renderers. **247/247 tests passed** and the full campaign matched M12-B. The trial texture imports were rejected to preserve fine bronze detail. A fractional menu probe remains reproducible in the offscreen harness.

## Production and lifecycle

The old list enabled nine scenes and development builders could replace the list. M7 now generates the checked-in list with M7_CampaignSelection first and M7_CampaignBattle second. M0–M6 remain on disk and disabled in the build list and their builders leave registration alone. Tests compare the generation function with Build Settings and load the historical scenes through the Editor scene API. No scene was deleted or regenerated. A future custom build profile must respect the global list. No player build was made.

Retry resets the existing session without loading a scene. Scene cleanup consequently missed the playing Defeat cue. The battle bridge now observes Retry before reset, stops battle voices and clears their throttles while retaining UI, navigation and both music sources. The bridge unsubscribes on destruction. Terminal cues still play while results are open. [Source snapshots](M13/Optimization/audio.csv) show Defeat still active after immediate Retry before the fix and zero remaining effects afterward with Ashlands music restored. Victory to Next retained navigation with one controller and one bridge. Returning during Defeat left only menu music and Navigate. Retrying during Victory left only Greenlands music. Existing Inferno tests exercise pause, resume, sale, defeat, Retry and Return. No subjective audio review was required. All 128 audited file hashes matched, including 31 effects and five music tracks.

## Measurement design

The [original audit](M13_Performance_Audit.md) and its raw files are unchanged. Unity 6000.3.8f1, Windows 11, i5-13500H, 16 GB, RTX 4060 Laptop, D3D11. Test saves used temporary directories in a project copy with a separate company name. Full suites ran without active probes. Temporary instrumentation used the [audit templates](M13/instrument.py) in that copy only. The fresh comparison pools two runs per side. The first baseline used the original project. The repeat used checkpoint runtime sources with the new scene test loader and extra line counters. Both final runs used the same production changes. Capture probes outside measured windows add some Editor overhead. An initial escaped output path and an invalid temporary tower null check were corrected before collecting results. Failed harness attempts are excluded.

### Allocation and CPU work

The original controller formatted changing and static data together and rebuilt shop presentation each update. Separate display keys now cover counters, emphasis, preview, contextual details, management, control states and boss values. Card names, prices, roles and UI references are cached. Only changed card states are applied. A new wallet invalidates the display on Retry. New scenes get new controller caches.

Greenlands 01 used five batches with automatic gameplay Update disabled. Subtract the average of the adjacent frames from the sampled Editor frame and divide by calls. Take the median of the four warm rounds. An empty batch measured 0 B/call and a 4,096-byte array measured 4,128 B/call. Mono's zero-reporting per-thread counter was excluded. The complete update includes HUD, which includes shop. These measurements cannot be summed.

| Warm operation | Audit B/call | Final B/call | Reduction |
| --- | ---: | ---: | ---: |
| Idle update | 3,626 | 184 | 94.93% |
| HUD | 3,442 | 0 | 100% |
| Shop | 2,406 | 0 | 100% |
| View synchronization | 184 | 184 | 0% |
| Combat update | 4,294.95 | 579.72 | 86.50% |

[Allocation batches](M13/Optimization/allocations.csv) use 60 calls for idle and 120 for combat. [Inclusive timings](M13/Optimization/scopes.csv) for idle HUD and shop averaged 28.98 and 24.01 µs in the audit and 0.901 and 0.057 µs across the final runs. The measured idle residual matches view synchronization.

### Timing results

All times are milliseconds. Each cell lists mean / median / P95 / P99. The final column counts samples over 16.67 ms for fresh baseline and final. See [comparison](M13/Optimization/comparison.csv) for sample counts and percentage changes against both baselines and [individual runs](M13/Optimization/runs.csv) for peak populations, voice counts and whole-frame GC bytes.

| Scenario | Audit | Fresh | Final | Mean vs fresh | >16.67 fresh / final |
| --- | --- | --- | --- | ---: | ---: |
| idleRender | 3.309 / 2.769 / 5.793 / 11.418 | 2.335 / 1.994 / 4.133 / 10.245 | 2.621 / 2.290 / 4.898 / 6.980 | 12.24% | 1 / 0 |
| lateRender | 2.849 / 2.319 / 5.270 / 8.376 | 3.063 / 2.797 / 4.882 / 7.585 | 2.595 / 2.325 / 4.631 / 6.462 | -15.3% | 0 / 0 |
| denseRender | 5.693 / 5.324 / 7.691 / 23.616 | 3.678 / 3.138 / 6.311 / 20.564 | 3.541 / 3.261 / 5.470 / 7.994 | -3.73% | 3 / 0 |
| idle | 0.0303 / 0.0256 / 0.0466 / 0.1177 | 0.0271 / 0.0250 / 0.0364 / 0.0759 | 0.0021 / 0.0013 / 0.0018 / 0.0053 | -92.33% | 0 / 0 |
| early | 0.0554 / 0.0377 / 0.0933 / 0.4620 | 0.0559 / 0.0370 / 0.0890 / 0.5126 | 0.0344 / 0.0109 / 0.0622 / 0.6251 | -38.56% | 0 / 0 |
| wave17 | 0.096 / 0.062 / 0.214 / 0.772 | 0.081 / 0.051 / 0.153 / 0.947 | 0.044 / 0.024 / 0.092 / 0.370 | -45.75% | 0 / 0 |
| wave18 | 0.125 / 0.069 / 0.200 / 1.831 | 0.111 / 0.069 / 0.211 / 1.204 | 0.064 / 0.047 / 0.151 / 0.269 | -41.93% | 0 / 0 |
| wave19 | 0.156 / 0.088 / 0.545 / 1.389 | 0.105 / 0.081 / 0.226 / 0.496 | 0.079 / 0.052 / 0.155 / 0.646 | -25.13% | 0 / 0 |
| wave20 | 0.152 / 0.110 / 0.257 / 0.669 | 0.148 / 0.099 / 0.233 / 0.873 | 0.134 / 0.079 / 0.252 / 0.803 | -9.46% | 0 / 0 |
| dense | 0.227 / 0.118 / 0.604 / 1.398 | 0.235 / 0.128 / 0.706 / 2.196 | 0.169 / 0.073 / 0.534 / 1.883 | -28.28% | 0 / 0 |
| stress | 0.486 / 0.249 / 0.942 / 6.245 | 0.453 / 0.248 / 1.108 / 5.061 | 0.511 / 0.254 / 1.532 / 5.325 | 12.79% | 0 / 0 |
| launch | 276.281 / 280.709 / 346.319 / 346.319 | 230.149 / 226.853 / 259.334 / 259.334 | 251.903 / 255.811 / 287.719 / 287.719 | 9.45% | 12 / 12 |
| retry | 6.290 / 5.523 / 10.825 / 10.825 | 5.203 / 3.939 / 12.378 / 12.378 | 4.806 / 4.736 / 6.534 / 6.534 | -7.64% | 0 / 0 |
| next | 351.679 / 351.969 / 433.880 / 433.880 | 243.289 / 242.437 / 292.514 / 292.514 | 246.508 / 240.243 / 310.873 / 310.873 | 1.32% | 12 / 12 |
| return | 386.448 / 363.016 / 654.566 / 654.566 | 250.890 / 252.895 / 288.884 / 288.884 | 252.276 / 248.374 / 326.627 / 326.627 | 0.55% | 12 / 12 |

The first three rows measure Editor main-thread frames with explicit 1080 × 1920 URP rendering, canvas synchronization and recorder overhead. Each run discarded 20 warm-up iterations then sampled 120. Recorders may lag one frame. Dense and late combat advance with wall time so population varies. These are neither GPU timings nor device FPS. The final idle mean was 20.79% below the audit but 12.24% higher than the fresh baseline. The simulation-only stress mean also rose 12.79% against fresh, with a 0.0062 ms median increase. No consistent end-to-end speedup can be inferred from two runs. None of the 720 final rendered samples exceeded 16.67 ms.

The following rows time synchronous calls with the original fixed input deltas and stopping rules. Idle and early used 120 warm-up frames then 600 or 484 samples. Ashlands 17–20 used 30 warm-up frames per wave and 1×, 2×, 3× and 3×. Dense used eight warm-up frames and 233 samples. Stress ran the original simulation alone at 3× with no warm-up. Its variability cannot be attributed to presentation changes. The last four rows measure requests through two Editor yields over six cycles per run. Their threshold counts represent transitions, not individual slow frames.

GC.CollectionCount(0) did not advance in any of the three rendered windows or the sampled controller loops in the instrumented repeat and both finals. This says nothing about incremental work between collections. Full-frame allocation measurements include Editor and test code. [Navigation snapshots](M13/Optimization/memory.csv) in final run one went from 267.14 to 267.09 MB allocated by Unity between menu returns 1 and 6, compared with 267.20 to 267.25 MB in the first fresh baseline. Both had 66 active objects, one manager, 14 audio sources and zero battle bridges on return. Loaded materials went from 68 on baseline returns to 66 on final returns. Snapshot stability cannot exclude every long-session leak.

## Temporary combat renderers

Tesla arcs, Bomb and Cluster explosions, Frost rings and physical hit rings previously created a line root on each trigger. A shared free stack now rents lines per battle. Lines retain the original shape, radii, width, color and simulation expiry. Release disables the root and clears geometry, loop, space, position, sorting, width and colors. Materials are shared within the scene and destroyed with the controller. Inferno beams and gameplay projectiles remain separate.

[Matched line counts](M13/Optimization/lines.csv) cover the measured windows only. The six active windows requested 580 lines per run. The old path created 580. The final path created one during those windows, plus warm-up and intervening allocations outside sampling. Ashlands had eight lines available by wave 17 and grew to nine in dense combat. Peak active counts were 1 early, 3/4/4/4 in waves 17–20 and 9 dense. All nine were free at dense completion. The cap of 48 leaves room above the audit peak of 17 mixed timed effects. Excess requests skip only the cosmetic line. A forced overflow regression verified the bound, cross-type reuse, pause, expiration, terminal and Retry cleanup, material disposal and Return. Other tests cover wave completion, victory and subsequent scene loads.

## Portrait framing and raycasts

Fixed orthographic sizing narrowed the visible world on tall screens. The campaign camera now fits the field with a small world margin using aspect, safe-area anchors, canvas scale and the reserved controls and boss bands. It shifts only enough to keep the field visible. Rendering and pointer unprojection share the camera. All maps and placement rules remain unchanged.

The test sampled legal centers on a 0.05-unit grid for seven definitions on each of twelve maps. It checked footprint containment in the field, then projected the full field inside the reserved viewport at 1080 × 1920, 2340 and 2400. Orthographic projection covers intermediate points too. Each map and height exercised Archer releases and selection at four legal extremes, shared clipping shader, sale and invalid placement. Existing tests cover tap, drag, tutorial, management, boss and terminal flows. At each height 2,892 legal Ashlands Archer points yielded zero cropped centers, cropped radii or blocked input probes. The 2400-height baseline had 52 partial radii.

Level 03 missed again before and after menu navigation only at the exact computed center near (281.671, 1650.019) at height 2340. Unity RectangleContainsScreenPoint returned false while Graphic.Raycast accepted it. No competing hit appeared. All 24 neighboring probes, the rounded pixel (282, 1650) and ±0.01 horizontal offsets worked. Plane distances 1 and 10 agreed. The evidence isolates a fractional hit-test sensitivity in the offscreen camera setup. It does not establish a production overlay or device input defect. No hit area or input code was changed.

## Visual and import review

Reviewed offscreen renders at all three heights for the campaign menu, Greenlands tutorial, Frostlands edge selection and Retry, Ashlands shop, management, branches, preview, audio settings, boss bar, dense effects, simultaneous Tesla and Inferno, Victory, Defeat and Campaign Complete. The field fit the controls, clipped selection stayed within the map and the original button artwork remained visible. The tutorial overlay intentionally occupies part of the upper field. This review used saved renders rather than an interactive Game View. Safe-area cutouts and physical touch behavior remain device checks.

StonePanel and StoneButton use 400 PPU, 120-pixel sliced borders, automatic format, normal compression, 2048 limit, no read/write, mipmaps or enabled platform overrides. Original Editor readings were 12,581,024 and 12,580,632 bytes for 1254² and 1261 × 1247 RGBA32. A disposable 1024 high-quality trial produced 1024² BC7 and 1024 × 1013 RGBA32, totaling 10,397,440 bytes. The 14.76 MB potential saving came with softer bronze detail in native-scale comparisons. **Production saving is zero.** Both original imports and source images remain intact. Local captures and logs are under M13B_Results, including trial.png and final1.png comparisons.

## Regression and repository state

- EditMode **140/140**, PlayMode **107/107**, no skips or failures. The 242 prior checks are covered alongside five additional tests. See local CheckEditMode.xml and CheckPlayMode.xml. Final logs had no C# warnings, compilation errors or runtime exceptions. Unity Licensing logged an unavailable access token on startup and both test processes exited successfully.
- [25/25 exact campaign log matches](M13/Optimization/campaign.csv) against M12-B including victory and loss controls. Twelve victories, 164 waves, three bosses and 34/36 stars. Stress reached 200 simultaneous enemies, 50 towers, ten projectiles and five clusters. All 200 were killed with no arrivals.
- Main at e50cc3f, unstaged. ProjectSettings/EditorBuildSettings.asset, FoundationSceneBuilder and M1–M7 builders, GameAudio, BattleAudioBridge, M3GameController, FoundationSceneTests and its assembly definition, twelve PlayMode fixture files including CampaignPlayModeTests, new DevelopmentScenes.cs and metadata, README, this report and [comparison CSVs](M13/Optimization/). [File inventory](M13/Optimization/files.csv) lists paths.
- New local M13B_Results artifacts are untracked. Prior M13-A docs and results, M11/M12 artifacts, Validation, Recovery and its metadata remain untracked and untouched. No changes to saves, player preferences, simulation, content, packages or engine version. Git whitespace checks passed. No commit, push or Android build.
