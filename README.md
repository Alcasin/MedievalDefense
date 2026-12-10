# MedievalDefense

An offline portrait medieval fantasy tower defense project for Android / Google Play. The current milestone is **M3.1: release-to-place UX**, following the M3 wave system, economy, and playable vertical slice. Visuals are geometric placeholders.

## Project and architecture

- Unity **6000.3.8f1 LTS**, C#, URP 2D Renderer, Input System, uGUI, Unity Test Framework. Reference Game View: **1080 × 1920 portrait**.
- `Domain` owns routes, placement, enemies, towers, projectiles, and castle health. `Application` owns ScriptableObject data conversion, pools, the wave scheduler, gold wallet, shared simulation clock, and `LevelSession`. `Presentation` owns input, HUD, and placeholder views. `Editor` generates scenes and assets.
- M0, M1, and M2 development scenes remain available. M3 reuses their runtime models, generation-token enemy leases, pooling, placement validation, First targeting, and combat order.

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

Each tick processes scheduled spawns, enemy movement and castle arrivals, tower targeting and attacks, projectile movement and impacts, death rewards, then wave completion and its reward or terminal transition. Castle depletion stops remaining combat work in that tick. Enemy leases include generation tokens, so a pooled enemy reused in a later wave cannot receive a stale projectile hit or duplicate gold. Towers use First targeting and single-target tracking projectiles; already-fired projectiles can finish after a tower sale. The M2 placement and combat rules remain in its development scene.

## Reproducible automated strategy

The PlayMode winning test buys four Archers before wave 1 at world coordinates `(0,-2.5)`, `(-0.9,-2.5)`, `(0.9,-2.5)`, `(0,-1.5)`. It buys another at `(-1.2,1.5)` during wave 2, `(1.9,2.4)` during wave 3, `(-1.5,2.7)` and `(0.9,3.1)` during wave 4, and `(1.6,-0.3)` and `(-1.35,0.5)` during wave 5, as soon as gold permits. It starts each subsequent wave manually. This yields Victory with 88 kills, 0 arrivals, 20 castle health, 690 gold earned, 1,000 spent, and 90 remaining. It is a provisional test strategy, not a final balance recommendation. The no tower PlayMode scenario yields Defeat.

## Verification and limits

Use **Window → General → Test Runner** for EditMode and PlayMode tests. Batch mode supports `-runTests -testPlatform editmode` or `playmode` with `-testResults` paths. The full M3.1 runs passed **37/37 EditMode** and **20/20 PlayMode** tests, including earlier milestone regressions, the winning and losing scenarios, release-to-place pointer gestures, retry, pooled rewards, and a 200-enemy/50-tower 3x lifecycle stress test. The stress fixture is not an Android FPS benchmark.

M3 does not include upgrades, area damage, armor, campaign progression, persistent currency, final art, audio, or Android performance validation. Visual layout at 1080 × 1920 and real touch behavior still require manual Game View and device QA.
