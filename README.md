# MedievalDefense

An offline portrait medieval fantasy tower defense project for Android / Google Play. The current milestone is **M4.1: combat VFX lifecycle**, following M4's advanced combat and seven base towers. Visuals are geometric placeholders.

## Project and architecture

- Unity **6000.3.8f1 LTS**, C#, URP 2D Renderer, Input System, uGUI, Unity Test Framework. Reference Game View: **1080 × 1920 portrait**.
- `Domain` owns routes, placement, enemies, towers, projectiles, and castle health. `Application` owns ScriptableObject data conversion, pools, the wave scheduler, gold wallet, shared simulation clock, and `LevelSession`. `Presentation` owns input, HUD, and placeholder views. `Editor` generates scenes and assets.
- M0–M3 development scenes remain available. M4 reuses their runtime models, generation-token enemy leases, pooling, placement validation, First targeting, economy, fixed clock, and release-to-place input.

## Play the M3 level

Open [M3_WavesEconomyVerticalSlice.unity](Assets/_Project/Scenes/M3_WavesEconomyVerticalSlice.unity) in Unity at 1080 × 1920 portrait and press Play. The M3 scene has two fixed routes, marked spawns, a shared castle, an obstacle, safe area Canvas, Input System EventSystem, and no debug spawn or damage controls. [M3_ProvisionalLevel.asset](Assets/_Project/Data/M3_ProvisionalLevel.asset) and the five [wave assets](Assets/_Project/Data/Waves) hold the provisional level data. `M3SceneBuilder` can regenerate the scene and data from the Unity Editor.

Tap **ARCHER** or **CANNON** to select a tower, then press the battlefield, adjust its position while held, and release to place it. You can also drag directly from a shop tile onto the battlefield and release. A green preview means the complete circular footprint is valid; red means invalid. Selection, preview, and cancellation are free. Release charges the price and creates one tower only if the final position is valid and gold is sufficient. Invalid or unaffordable release clears the gesture preview but keeps the tower type selected. Tap a placed tower to see its range and sale refund, then **SELL** to remove it. Purchases and sales work during Preparation, Combat, and Tactical Pause.

Press **START WAVE** to launch wave 1. Between waves, Preparation lasts until Start Wave is pressed. **AUTO** starts waves 2–5 on the next rendered frame after the previous wave is fully resolved and rewarded; wave 1 always needs manual start. **SPEED** cycles 1x, 2x, 3x. **PAUSE** stops gameplay simulation while tower management and UI continue. **WAVE PREVIEW** shows upcoming enemy types and counts. Victory and Defeat show statistics and **RETRY** starts a fresh attempt.

## Provisional rules and balance

| Item | Value |
| --- | ---: |
| Starting gold / castle health | 400 / 20 |
| Goblin | 30 health, 1.4 world units/s, 1 castle damage, 5 kill gold |
| Archer | 100 gold, 8 damage, 0.5 s attack interval, 2.5 range, 12 projectile speed, 0.35 footprint radius |
| Cannon | 180 gold, 24 damage, 1.5 s attack interval, 3.0 range, 8 projectile speed, 0.45 footprint radius |
| Sale refund | Floor of 70% of recorded purchase investment: Archer 70, Cannon 126 |
| Wave reward | 50 gold per completed wave, including the final wave |

| Wave | Route A | Route B | Spawn timing |
| --- | ---: | ---: | --- |
| 1 | 8 | 0 | A: 1.1 s interval |
| 2 | 0 | 12 | B: 0.95 s interval |
| 3 | 8 | 8 | A: 0.85 s; B: 0.85 s after 0.4 s delay |
| 4 | 12 | 10 | A: 0.7 s; B: 0.7 s after 1.1 s delay |
| 5 | 15 | 15 | A: 0.6 s; B: 0.6 s after 0.3 s delay |

Waves cannot overlap. A wave completes after its last scheduled spawn and after every enemy from that wave dies or reaches the castle. Kill gold is awarded once on death; arrivals give none. Wave gold is awarded once when the castle survives. Depletion immediately enters Defeat and takes precedence over completion. Terminal states stop spawning, combat, purchases, and sales. Retry resets gold, castle, waves, towers, enemies, projectiles, leases, selection, preview, statistics, speed to 1x, and Auto to off.

## Clock and combat order

Gameplay runs at a fixed **30 ticks per simulation second** using `Time.unscaledDeltaTime`; UI and rendering continue independently of speed and Tactical Pause. At 2x and 3x, the clock executes more fixed ticks, preserving the same per-tick attack timing. It executes at most 12 ticks per render frame and retains ordinary backlog. Exceptional frame deltas above 0.25 seconds are clamped and the simulation backlog is capped at 2 seconds. Focus loss and application suspension clear the accumulator to avoid a resume jump. Pausing freezes the clock while retaining tower cooldown progress and selected speed.

Each tick processes scheduled spawns, enemy movement and castle arrivals, tower targeting and attacks, projectile movement and impacts, death rewards, then wave completion and its reward or terminal transition. Castle depletion stops remaining combat work in that tick. Enemy leases include generation tokens, so a pooled enemy reused in a later wave cannot receive a stale projectile hit or duplicate gold. M3 Archer and Cannon retain First targeting and single-target tracking projectiles; already-fired projectiles can finish after a tower sale. The M2 placement and combat rules remain in its development scene.

## Reproducible automated strategy

The M3 PlayMode winning test buys four Archers before wave 1 at world coordinates `(0,-2.5)`, `(-0.9,-2.5)`, `(0.9,-2.5)`, `(0,-1.5)`. It buys another at `(-1.2,1.5)` during wave 2, `(1.9,2.4)` during wave 3, `(-1.5,2.7)` and `(0.9,3.1)` during wave 4, and `(1.6,-0.3)` and `(-1.35,0.5)` during wave 5, as soon as gold permits. It starts each subsequent wave manually. This yields Victory with 88 kills, 0 arrivals, 20 castle health, 690 gold earned, 1,000 spent, and 90 remaining. It is a provisional test strategy, not a final balance recommendation. The no tower PlayMode scenario yields Defeat.

## M4 advanced combat level

Open [M4_AdvancedCombat.unity](Assets/_Project/Scenes/M4_AdvancedCombat.unity) at 1080 × 1920 portrait. It uses the production level session, Release-to-Place, economy, two routes, speed, Tactical Pause, Auto Start, Victory, Defeat, and Retry. The bottom shop displays Archer, Cannon, Bomb, Frost, Tesla, Ballista, and Inferno across two rows; a third row holds wave and speed controls. Tap or drag a tower from the shop, release on a valid battlefield spot to buy it, or tap an existing tower to inspect and sell it. [M4_ProvisionalLevel.asset](Assets/_Project/Data/M4_ProvisionalLevel.asset), the [M4 wave assets](Assets/_Project/Data/M4_Waves), and the [new tower assets](Assets/_Project/Data/M4_Towers) are separate from approved M3 data. `M4SceneBuilder` regenerates them.

M4 starts with **1,700 gold** and **30 castle health**. Each completed wave awards **100 gold**; Goblins retain 30 health, 1.4 speed, 1 castle damage, and 5 kill gold. Goblins have zero physical armor and a 0.2 world-unit collision radius. Sale refunds remain 70% of each tower's recorded investment.

| Tower | Price | Base damage | Interval | Range | Footprint | Attack |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Archer | 100 | 8 physical | 0.5 s | 2.5 | 0.35 | Tracking projectile, speed 12 |
| Cannon | 180 | 24 physical | 1.5 s | 3.0 | 0.45 | Tracking projectile, speed 8 |
| Bomb | 220 | 18 physical | 1.8 s | 2.8 | 0.45 | Fixed-point projectile, speed 7, blast radius 0.9 |
| Frost | 150 | 4 magical | 1.2 s | 2.4 | 0.35 | Immediate burst radius 0.8; 30% slow for 2 s |
| Tesla | 300 | 16 magical | 1.3 s | 2.7 | 0.45 | Up to 4 targets, 1.2 jump, 0.75 damage multiplier per jump |
| Ballista | 280 | 22 physical | 2.0 s | 4.0 | 0.55 | Straight bolt, speed 12, up to 4 hits, 5 travel, 0.08 bolt radius |
| Inferno | 350 | 8/20/40 magical DPS | 0.2 s damage tick | 2.8 | 0.45 | Locked beam; stages at 2 s and 4 s |

| Wave | Route A | Route B | Spawn intervals |
| --- | ---: | ---: | --- |
| 1 | 6 | 0 | 1.0 s |
| 2 | 0 | 8 | 1.0 s |
| 3 | 6 | 6 | 0.7 s; B starts 0.25 s later |
| 4 | 8 | 8 | 0.7 s; B starts 0.25 s later |
| 5 | 10 | 10 | 0.5 s; B starts 0.25 s later |
| 6 | 12 | 12 | 0.5 s; B starts 0.25 s later |

Physical hits resolve as `max(raw × 0.20, raw − armor)`; magical hits ignore physical armor. Health and damage attribution use floating-point values, so fractional damage is retained and overkill is excluded from statistics. The strongest active slow sets movement reduction; different slows do not add or multiply. Each source refreshes its own duration, effects expire on simulation ticks, and enemy pool reuse clears them.

Bomb aims at a captured point and explodes there even if its original target moves or dies. Frost bursts around the acquired enemy and can affect secondary enemies beyond the tower's acquisition range. Tesla chooses the nearest unhit enemy for each jump, with stable identity tie-breaking. Ballista uses swept segment/circle collision after enemies move each tick, sorts intersections by travel distance, and hits each lease once. Inferno keeps a valid target lock, applies damage every 0.2 simulation seconds, and changes its procedural inner and outer Line Renderers with its actual ramp stage. Projectiles already launched by a sold tower remain valid; their later damage still contributes to level statistics. All effects follow the shared 30 Hz clock, pause, speed, and Retry rules.

Tesla arcs, Frost bursts, and Bomb explosion rings have short simulation-time lifetimes during Combat. Tactical Pause holds them in place. Wave completion immediately hides and retires any remaining transient effects before Preparation, because the simulation clock stops there; Victory, Defeat, and Retry also clear them. In-flight Bomb and Ballista projectiles remain gameplay entities and continue when combat resumes. Inferno beams stay tied to their tower and valid lock, hide outside Combat and Tactical Pause, and are removed on sale or reset.

The automated M4 winning scenario buys ten Archers before wave 1 at `(0,-2.5)`, `(-0.9,-2.5)`, `(0.9,-2.5)`, `(0,-1.5)`, `(-1.2,1.5)`, `(1.9,2.4)`, `(-1.5,2.7)`, `(0.9,3.1)`, `(1.6,-0.3)`, and `(-1.35,0.5)`, then starts each wave manually. It achieves Victory with 86 kills, no escapes, and 30 castle health. The M4 no-tower scenario reaches Defeat. These are provisional balance fixtures; the seven-tower shop is intended for experimentation.

## Verification and limits

Use **Window → General → Test Runner** for EditMode and PlayMode tests. Batch mode supports `-runTests -testPlatform editmode` or `playmode` with `-testResults` paths. The full M4.1 runs passed **56/56 EditMode** and **30/30 PlayMode** tests, including M0–M3.1 regressions, new attack behaviors, armor, status and lease safety, M4 gameplay, VFX lifecycle regressions, and a 200-enemy/50-tower mixed-combat 3x fixture. The stress fixture is not an Android FPS benchmark.

M4 does not include upgrades, specializations, new production enemies, campaign progression, persistent currency, final art, audio, or Android performance validation. Visual layout at 1080 × 1920 and real touch behavior still require manual Game View and device QA.
