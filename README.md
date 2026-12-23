# Bastionbound: Tower Defense

A portrait tower defense game for Android with a twelve-map medieval fantasy campaign. The Unity project and repository retain the internal name MedievalDefense.

## Optional rewarded ads

Campaign results offer **Bonus Retry** or **Bonus Next** when a rewarded ad is ready. A completed ad adds 10% of the destination level’s authored starting gold for one attempt. The ordinary campaign remains playable offline. See the [M14 rewarded ads guide](Docs/M14_Rewarded_Ads.md) for setup, consent, test IDs and device QA.

## Campaign startup and M13-B validation

Open [Campaign Selection](Assets/_Project/Scenes/M7_CampaignSelection.unity) to play. The production scene list starts there and includes only the reusable Campaign Battle scene alongside it. M0 through M6 remain available as Editor fixtures. Run their PlayMode tests in the Unity Editor.

See the [performance audit](Docs/M13_Performance_Audit.md) and [optimization report](Docs/M13_Optimization_Report.md) for the profiling method, portrait checks, audio and effect lifecycles, and [comparison data](Docs/M13/Optimization). Editor measurements do not predict device frame rates.

An offline portrait medieval fantasy tower defense project for Android / Google Play. The campaign content is complete through M8-C; **M9-C applies the approved regional boss health values**. Visuals are geometric placeholders.

## Balance audit

[Docs/M9_Balance_Audit.md](Docs/M9_Balance_Audit.md) documents the current 49 tower configurations, 14 specializations, seven enemies, twelve level economies and map coverage, three boss encounters, and 937 production-combat controlled runs. [Docs/Balance](Docs/Balance) contains the machine-readable extracts. The audit records candidate adjustments for later review; current gameplay data remains unchanged. From the Unity Editor, **Medieval Defense → Run M9 Balance Audit** regenerates the extracts without touching campaign saves.

[Docs/M9_Balance_Trials.md](Docs/M9_Balance_Trials.md) reports 92 historical pre-change candidate trials, including boss health, level economy, alternative tower strategies, and combinations. **Medieval Defense → Run M9-B Balance Trials** regenerates its compact CSV results using in-memory plans and normal gameplay transactions.

[Docs/M9_Final_Balance.md](Docs/M9_Final_Balance.md) records the approved production result: Greenlands Level 4 Ogre Warlord **1,500 HP**, Frostlands Level 8 **2,500 HP**, and Ashlands Level 12 **3,000 HP**. The original shared boss asset and all other balance values remain unchanged. The M9-A and M9-B reports and exports remain historical pre-change evidence. **Medieval Defense → Run M9-C Production Validation** regenerates the actual-content campaign results without accessing player saves.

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

## M5 enemy roster development level

Open [M5_EnemyRoster.unity](Assets/_Project/Scenes/M5_EnemyRoster.unity) at 1080 × 1920 portrait. It reuses the seven-tower shop, two routes and shared castle, Release-to-Place, economy, wave preview, manual and Auto Start, 1x–3x speed, Tactical Pause, tower sale, Victory, Defeat, and Retry. [M5_ProvisionalLevel.asset](Assets/_Project/Data/M5_ProvisionalLevel.asset), [wave assets](Assets/_Project/Data/M5_Waves), [enemy definitions](Assets/_Project/Data/M5_Enemies), and six replaceable enemy prefabs are separate from M0–M4 data. `MedievalDefense.Editor.M5SceneBuilder.Build` regenerates M5 assets and the scene. The M5 scene adds a short bend to route A near the castle to let a normal defense sustain damage through the boss's final phase.

| Enemy | Health | Speed | Armor | Kill gold | Castle damage | Radius | Behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Goblin | 30 | 1.4 | 0 | 5 | 1 | 0.20 | Existing approved baseline |
| Skeleton | 12 | 1.6 | 0 | 2 | 1 | 0.16 | Dense wave groups; no special movement |
| Armored Orc | 100 | 1.0 | 12 | 12 | 2 | 0.27 | Shared physical armor formula |
| Stone Golem | 300 | 0.65 | 4 | 25 | 4 | 0.38 | High-health tank; ordinary Slow applies |
| Troll | 160 | 0.9 | 0 | 16 | 3 | 0.30 | 8 HP/s after 2 damage-free simulation seconds |
| Dark Shaman | 80 | 1.2 | 0 | 18 | 2 | 0.23 | 1.8 radius; 5 HP/s heal and 20% Haste |
| Ogre Warlord | 1500 | 0.55 | 10 | 100 | 20 | 0.50 | Boss phases; 50% Slow resistance |

Healing accepts a living, current-generation lease, rejects invalid amounts, and clamps to configured maximum health. It grants no gold and never reverses damage already attributed to a tower. Effective damage restarts Troll's 2-second regeneration delay; Shaman healing does not. Regeneration and healing use fixed simulation ticks, so Tactical Pause and Preparation freeze them. A Shaman supports nearby living non-Shaman enemies but never itself or another Shaman. Multiple auras use the strongest healing rate and strongest Haste independently; they never add. Leaving range, death, arrival, Retry, and pool release clear support. Auras use the shared radius query and do not create repeated combat VFX.

Movement uses `BaseSpeed × PhaseMultiplier × (1 + Haste) × (1 − StrongestSlow × (1 − SlowResistance))`. Ordinary enemies have zero resistance. The Ogre's Normal, Enraged (at or below 50% health), and Berserk (at or below 25%) multipliers are 1, 1.4, and 1.8. Phase progression is irreversible for one lease, even after healing, and resets when pooled. The boss HUD bar shows current health and phase while an active boss exists; the lowest runtime ID is shown if a test creates several bosses. Enemy view pools are separated by definition, while runtime leases safely reuse objects across definitions. Views, aura circles, Haste and regeneration tints, boss bar, phase colors, and timed combat effects clear or hide on their corresponding lifecycle transitions.

Each 30 Hz tick processes scheduled spawning; aura membership from a pre-movement position snapshot; Slow duration and damage-free timer progression; Haste-modified movement and castle arrival; a fresh aura snapshot; survivor regeneration and one strongest-rate Shaman heal; tower targeting and attacks; projectile movement and impacts; immediate boss-phase, death, and reward callbacks; then wave completion or terminal transition. A Shaman arriving in a movement phase can contribute to that tick's pre-movement Haste, but cannot heal afterward. A Shaman killed by tower damage removes its Haste immediately; healing has already run for that tick. Castle depletion stops further combat work. Tactical Pause runs none of these phases. No new gameplay clock is used.

M5 starts with **1,700 gold** and **30 castle health**. Each completed wave awards **300 gold**. This M5-only increase from the suggested 100 supports purchasing sustained damage for the 1,500-health boss without changing approved tower or enemy statistics. `A` and `B` below are route IDs; `+` denotes a group's initial delay in seconds.

| Wave | Route A groups | Route B groups |
| --- | --- | --- |
| 1 | 6 Goblins, 0.8 s | 6 Goblins, 0.8 s, +0.3 |
| 2 | 18 Skeletons, 0.22 s | 18 Skeletons, 0.22 s, +0.12 |
| 3 | 2 Armored Orcs, 1.4 s; 6 Goblins, 0.45 s, +0.5 | 2 Armored Orcs, 1.4 s, +0.35 |
| 4 | 1 Stone Golem | 1 Stone Golem, +0.5 |
| 5 | 2 Trolls, 2.2 s; 6 Goblins, 0.55 s, +0.4 | 2 Trolls, 2.2 s, +0.7 |
| 6 | 1 Dark Shaman, +0.2; 2 Armored Orcs, 1.2 s | 1 Dark Shaman, +0.5; 2 Trolls, 1.8 s |
| 7 | 10 Skeletons, 0.28 s; 1 Stone Golem, +0.8 | 2 Armored Orcs, 1.4 s, +0.3; 2 Dark Shamans, 3 s, +0.5; 1 Troll, +1.5 |
| 8 | 1 Ogre Warlord | 1 Dark Shaman, +0.4; 2 Armored Orcs, 1.2 s, +0.4; 8 Skeletons, 0.3 s, +0.8 |

The deterministic normal-play test starts with six Archers at `(0,-2.5)`, `(-0.9,-2.5)`, `(0.9,-2.5)`, `(0,-1.5)`, `(-1.2,1.5)`, `(1.9,2.4)`, plus Bomb and two Infernos near the routes. It purchases Tesla after wave 1, Frost after wave 2, and Infernos before waves 4 and 6. Before wave 8 it sells the six Archers, Bomb, Tesla, and earlier Frost, then buys two Frost towers and six Infernos along route A. It uses only the normal shop and sale rules. The automated result was **Victory, 8/8 waves, 101 kills, 3 arrivals, 25 castle health, 3,982 gold earned (including refunds), 5,070 spent, 612 remaining, and the Ogre killed after Enraged and Berserk**. A separate no-tower run reaches Defeat through enemy arrivals.

## M5.1 layout and terminal cleanup

The boss health bar occupies the serialized **Boss Health Area** inside the Canvas Safe Area, 11 reference UI units below the 285-unit upper HUD. It stretches from 8% to 92% of Safe Area width and is 30 reference UI units tall. It remains hidden without a living boss. The M5 scene builder recreates this slot; the bar keeps its name, health, phase, and phase colors. At the 1080 × 1920 Canvas reference resolution, automated RectTransform bounds checks confirm that the bar does not intersect the header, its status/details/preview text, or the bottom controls. Rendered Game View and device appearance still need manual inspection.

Victory and Defeat now cancel any remaining Archer, Cannon, Bomb, and Ballista projectiles through `CombatSession.CancelProjectiles`. Cancellation removes each active lease from the registry, emits the existing cancelled removal event to hide its view, and returns it to the projectile pool. It cannot inflict damage, trigger a Bomb blast, grant gold, or change the finalized result. Repeated cancellation and subsequent Retry are safe. A cancellation requested during projectile iteration is deferred until the iteration exits, preventing collection mutation during traversal. The HUD reads zero active shots when the terminal result appears. Inferno locks and M4.1 temporary effects already had terminal cleanup and retain it. Preparation, Tactical Pause, tower sale, and ordinary wave transitions still preserve valid in-flight projectiles.

## M6 tower upgrades and specializations

Open [M6_TowerUpgrades.unity](Assets/_Project/Scenes/M6_TowerUpgrades.unity) at the 1080 × 1920 portrait reference resolution. It retains all seven tower shop tiles, both routes, seven enemy types, Release-to-Place, Start Wave, Auto, Speed, Tactical Pause, Preview, Sell, boss HUD, Victory, Defeat, and Retry. It starts with **3,500 gold**, **30 castle health**, and awards **500 gold** on each completed wave. The [M6 level](Assets/_Project/Data/M6_TowerUpgrades.asset), [10 wave assets](Assets/_Project/Data/M6_Waves), and [42 upgrade assets](Assets/_Project/Data/M6_Upgrades) are separate from earlier levels. `MedievalDefense.Editor.M6SceneBuilder.Build` regenerates the assets, scene, and statistics document.

Every tower starts at Level 1. The graph is **1 → 2 → 3 → 4A → 5A** or **1 → 2 → 3 → 4B → 5B**, with 7 valid configurations per tower and 49 across the roster. Level 4 selects one permanent branch for that attempt. The costs stored in each upgrade asset are 80%, 120%, 200%, and 350% of its base purchase price for Levels 2–5. The [complete 49-row effective statistics and cost table](Assets/_Project/M6UpgradeStatistics.md) lists actual damage or DPS, interval, range, and special mechanics for every configuration. Level 1 values and earlier level assets are unchanged.

| Tower | Path A | Path B |
| --- | --- | --- |
| Archer | Rapid Archer: frequent tracking shots | Marksman: long range, every fifth launched shot has a deterministic 1.75× or 2× critical multiplier |
| Cannon | Siege Cannon: heavy single-target shots | Armor Breaker: 30% for 3 s or 45% for 4 s after a surviving hit |
| Bomb | Mega Bomb: larger fixed-point explosion | Cluster Bomb: 3 or 5 deterministic delayed secondary explosions |
| Frost | Blizzard: broad Slow coverage | Deep Freeze: stronger Slow plus 0.6 s or 0.9 s Freeze |
| Tesla | Chain Storm: 6 or 8 targets | Thunder Strike: stronger 3-target chain |
| Ballista | Heavy Ballista: 6 or 8 pierces | Multi-Bolt: three independent piercing bolts at −12°, 0°, +12° |
| Inferno | Focused Inferno: 24/60/120 or 36/90/180 ramp DPS | Multi Inferno: three independent 24 or 36 DPS locks |

The lower reserved area shows the seven-tower Shop until a placed tower is selected. It then shows a mutually exclusive Management panel in the same space with current level, path name, damage or DPS, interval, range, mechanic, actual damage, sale refund, upgrades, Close, and Sell. Close or an empty battlefield tap returns to Shop. The global Auto, Speed, Pause, Preview, and Start Wave controls remain visible in either mode. Management offers one upgrade at Levels 1, 2, and 4; Level 3 offers both named specialization choices, prices, descriptions, and resulting key statistics. Unaffordable choices are disabled. Level 5 displays **MAX LEVEL**. A small world-space level and branch marker changes text and accent by path; critical projectiles have a larger magenta placeholder. Armor Break and Freeze tint enemies. The selected range ring is rebuilt with the upgraded range. UI buttons sit within the Safe Area and are above the battlefield input surface.

Upgrade requests carry the expected source level and path plus a stable upgrade ID. The session checks tower ownership and activity, state, graph edge, configuration, affordability, and investment overflow before mutation. Successful upgrades charge once through the existing wallet, increment `UpgradesPurchased` and total spent, and add the actual paid cost to that tower's investment. Repeated stale or cross-path requests do nothing. Sale returns `floor(70% × recorded investment)`: a fully upgraded Archer costs 100 + 80 + 120 + 200 + 350 = **850** and refunds **595**. Upgrades work during Preparation, Combat, and Tactical Pause; terminal states reject them. Retry restores Level 1 purchases and clears transaction state.

The tower object, position, footprint, cumulative damage, and historical shots survive an upgrade. Cooldown is rescaled by `new interval / old interval`; an upgrade gives no free attack. Marksman's critical sequence begins when Path B is selected and continues through Level 5. Fired projectiles snapshot damage and attack parameters, including bomb radius and cluster count, piercing capacity and travel, Armor Break, damage type, and critical multiplier result. Their payloads, trajectories, and source attribution survive upgrades or source sales. Cluster effects spawned by a fired bomb also survive source sale, use deterministic offsets and simulation-time delay, and cannot recursively cluster. Each explosion can hit an enemy once; separate overlapping explosions may each hit it. Ballista bolts keep independent swept collision and per-lease hit histories, so different bolts can hit the same enemy if they intersect it.

Armor Break changes **effective Physical armor** only: the strongest unexpired effect wins, each source expires independently, armor stays nonnegative, and Magical damage still bypasses it. The triggering shot resolves against preexisting armor; a surviving target receives the new effect for later hits. Bosses are eligible. Freeze sets movement speed to zero while its timer runs, without stopping damage, healing, regeneration, Haste, or other timers. Normal enemies gain 2 s Freeze immunity after thaw; bosses receive only 25% of configured Freeze duration and gain 4 s immunity. Slow can still apply during immunity. All status state is generation-safe and clears on pool release or Retry.

Focused Inferno retains its existing lock, timer, and ramp when upgraded along Path A. Conversion from the base beam to Multi Inferno retains the first valid lock and damage timer; additional distinct locks start with fresh timers on the next simulation tick. Multi Inferno does not inherit ramp damage or concentrate unused beams. Sale, terminal states, and Retry clear all beam locks and lines. Combat-to-Preparation clears obsolete transient rings and arcs; pending cluster bursts are cancelled once the wave is fully resolved. Tactical Pause freezes gameplay timers and preserves valid linked visuals. Victory, Defeat, and Retry cancel projectiles, clusters, beams, and transient views.

| Wave | Route A | Route B |
| --- | --- | --- |
| 1 | 12 Goblins, 0.55 s | 12 Goblins, 0.55 s, +0.2 s |
| 2 | 20 Skeletons, 0.18 s | 20 Skeletons, 0.18 s, +0.15 s |
| 3 | 5 Armored Orcs, 0.9 s | 5 Armored Orcs, 0.9 s, +0.4 s |
| 4 | 3 Stone Golems, 1.8 s | 3 Stone Golems, 1.8 s, +0.5 s |
| 5 | 4 Trolls, 1.2 s; 10 Goblins, 0.4 s, +0.3 s | 4 Trolls, 1.2 s, +0.5 s |
| 6 | 3 Dark Shamans, 2 s; 6 Armored Orcs, 0.8 s, +0.2 s | 3 Dark Shamans, 2 s, +0.5 s |
| 7 | 20 Skeletons, 0.22 s; 2 Stone Golems, 2 s, +0.5 s | 5 Armored Orcs, 1 s, +0.2 s |
| 8 | 6 Trolls, 1 s | 3 Stone Golems, 1.6 s, +0.4 s; 2 Dark Shamans, 2 s, +0.7 s |
| 9 | 30 Skeletons, 0.15 s; 4 Dark Shamans, 1.5 s, +0.5 s | 20 Goblins, 0.2 s, +0.2 s |
| 10 | 1 Ogre Warlord | 2 Dark Shamans, 2 s, +0.4 s; 6 Armored Orcs, 0.8 s, +0.5 s; 16 Skeletons, 0.22 s, +1 s |

The deterministic normal-play test uses Tesla A at `(-1.30, 0.10)`, Multi Inferno B at `(1.50, -0.50)`, Frost at `(-0.10, -2.10)`, then Siege Cannon A at `(-1.30, 1.10)` and Focused Inferno A at `(1.50, 0.50)` as gold permits. It buys and upgrades through the real session at preparation boundaries, starts waves manually at 3x, and reaches **Victory, 10/10 waves, 227 kills, 0 arrivals, 30 castle health, 6,657 earned, 8,955 spent, 1,202 remaining, and 15 upgrades**. The boss dies; no free damage or health changes are used. The no-defense scenario reaches **Defeat** after 1 completed wave and 30 arrivals, with 0 kills and 0 castle health.

The PlayMode stress fixture creates **200 enemies** across all seven types and **50 normally purchased towers** across all seven types and both specialization paths at 3x. It observed 200 simultaneous spawned enemies, 10 peak active projectiles, 5 pending cluster bursts, Freeze and Armor Break activity, 200 kills, no arrivals, and a clean Retry with zero active pool leases. This is a robustness fixture, not an Android frame-rate measurement.

## M7 provisional campaign

Open [M7_CampaignSelection.unity](Assets/_Project/Scenes/M7_CampaignSelection.unity). The campaign has Greenlands (levels 1–4), Frostlands (5–8), and Ashlands (9–12). Only level 1 is initially unlocked. A victory unlocks the immediate next level; levels 5 and 9 open their regions after levels 4 and 8. Stars are not required to unlock. Completed levels remain replayable. The same [M7_CampaignBattle.unity](Assets/_Project/Scenes/M7_CampaignBattle.unity) scene runs all twelve configurations, using the M6.1 battle controller and contextual UI. Opening the battle scene directly without a valid selection returns to campaign selection.

The [campaign definition](Assets/_Project/Data/M7_Campaign/M7_Campaign.asset) references three region assets and twelve ordered level entries with stable IDs (`greenlands_01` through `ashlands_04`). Each entry references its own provisional `LevelDefinition`, which carries the authored tower roster, upgrade definitions, starting resources, and two waves. The campaign validates identities, order, prerequisites, missing battle content, and tower references before use. `LevelSession` enforces tower availability in purchase transactions; unavailable shop tiles are hidden. Archer is available in level 1, then Cannon, Bomb, Frost, Tesla, Ballista, and Inferno are added one per level through level 7. Replays use the earlier level's roster. Existing development scenes retain all seven towers.

The temporary battles reuse the approved routes. Each has 20 castle health and two Goblin waves: wave 1 sends 12/14/16 Goblins on route A in Greenlands/Frostlands/Ashlands, and wave 2 sends 14/16/18 on route B. Spawn intervals are 0.8 s and 0.7 s. Starting gold is 1,000/1,200/1,400 by region and each completed wave rewards 150. These short configurations exercise campaign systems; they are not the final twelve maps, enemy compositions, 164 waves, or final balance. `MedievalDefense.Editor.M7CampaignBuilder.Build` regenerates only M7 assets and scenes.

A valid victory earns 1 star below half castle health, 2 stars at or above half, or 3 stars at full health. Defeat earns none. Each level keeps its best star rating; equal-star replays replace the best record only when their exact remaining/maximum health ratio is higher. Total stars are derived from level records, with a maximum of 36. Retry starts a fresh attempt of the same level. Return during battle abandons that attempt without progression; terminal Return shows updated locks and stars. Next Level is available after a nonfinal victory; level 12 displays Campaign Complete instead.

The version 1 JSON save is `medieval_defense_campaign.json` under `Application.persistentDataPath`, with a `.bak` backup and `.tmp` write file. It stores only schema version, campaign ID, and completed level records (stable ID, stars, and best remaining/maximum health). Each successful victory writes a temporary file, then attempts atomic replacement with a backup. When replacement is unsupported, the fallback copies the prior primary to backup before replacing it. If the primary is corrupt, a valid backup loads. Unsupported newer schemas and unrecoverable saves remain untouched and read-only; a visible warning is shown. A failed write leaves in-memory progression active and displays a failure warning, never a false saved claim. Automated tests use isolated temporary directories.

## Verification and limits

Use **Window → General → Test Runner** for EditMode and PlayMode tests. Batch mode supports `-runTests -testPlatform editmode` or `playmode` with `-testResults` paths; omit `-quit` so Unity Test Runner completes. The full M7 run passed **102/102 EditMode** and **62/62 PlayMode** tests, preserving the M6.1 baseline of 90/56. [EditMode M6 tests](Assets/_Project/Tests/EditMode/TowerUpgradeTests.cs) cover graph, transactions, statuses, cooldowns, projectile snapshots, and observable specialization combat. [PlayMode M6 tests](Assets/_Project/Tests/PlayMode/TowerUpgradesPlayModeTests.cs) cover scene wiring and bounds, UI upgrades, Release-to-Place, live attacks, pause and Retry, normal-play win/loss, and the 200-enemy/50-tower stress fixture. [M6.1 PlayMode tests](Assets/_Project/Tests/PlayMode/ContextualTowerUiPlayModeTests.cs) cover seven shop tiles, tap and drag placement, management actions, level choices, panel transitions, terminal states, and Retry. [M7 EditMode tests](Assets/_Project/Tests/EditMode/CampaignProgressionTests.cs) cover authored structure, progression, stars, save recovery, and failure handling. [M7 PlayMode tests](Assets/_Project/Tests/PlayMode/CampaignPlayModeTests.cs) cover selection, locked UI input, all twelve provisional battles reaching normal Victory, defeat, Retry, Next Level, replay, persistence, tower management, and scene exit cleanup. Headless batch mode gives overlay graphics a depth of -1, so pointer tests use GraphicRegistry hit ordering plus Unity pointer handlers when GraphicRaycaster returns no hits. The suites are not an Android FPS benchmark.

M7 does not include final twelve unique maps, the 164-wave campaign, final balancing, flying or hidden enemies, tower-targeting enemies, permanent upgrades or currency, final art, audio, or Android performance validation. Device touch behavior still requires manual QA.

## M8-A authored Greenlands

Greenlands 1–4 now use four distinct data-driven maps and exactly 35 authored waves (5, 8, 10, and 12). The reusable campaign battle scene loads each map's routes, road visuals, placement exclusions, spawn markers, and castle before creating its level session. Greenlands 4 has two entrances and one Ogre Warlord in its final wave. Existing campaign save IDs and progression remain unchanged; Frostlands and Ashlands retain their M7 provisional battles. See [Greenlands level design](Docs/Greenlands_Level_Design.md) for the complete wave composition, map coordinates, resources, and validation results. The authored content is playable but its economy and difficulty remain provisional.

The final M8-A validation passed **106/106 EditMode** and **64/64 PlayMode** tests. Focused PlayMode scenarios reached normal Victory and normal no-defense Defeat on each Greenlands map; the Level 4 boss was killed before reaching the castle. The portrait Game View was inspected at 1080 × 1920 for the campaign selection and Greenlands 1–3; Greenlands 4's road and placement geometry were checked in automated tests but its rendered Game View has not been inspected with the current locked player save.

## M8-B authored Frostlands

Frostlands 1–4 use four new `MapDefinition` assets and 57 individually authored waves (12, 14, 15, and 16). Their maps are a long-lane passage, an inward winding route, a two-entrance crossing with a later merge, and a split boss siege. Stone Golem, Troll, and Dark Shaman enter in levels 5, 6, and 7. The Level 8 final wave contains one Ogre Warlord. The existing tower rosters, upgrades, campaign scene, save identifiers, and 20-point castle health are preserved. Ashlands remains provisional. See [Frostlands level design](Docs/Frostlands_Level_Design.md) for route coordinates, every spawn group and reward, and provisional economy.

Run `MedievalDefense.Editor.M8FrostlandsBuilder.Build` to regenerate Frostlands content; `M7CampaignBuilder.Build` now preserves map-backed levels 1–8. Automated tests use isolated campaign save directories. Final M8-B validation passed **108/108 EditMode** and **66/66 PlayMode** tests. The 1080 × 1920 Game View was inspected for campaign selection and Frostlands 1. Touch-device behavior and rendered Frostlands 2–4 remain unverified.

## M8-C complete authored campaign

Ashlands 1–4 add four distinct maps and 72 authored waves (16, 18, 18, and 20), completing twelve authored campaign maps and 164 waves. Ashen Crossing has asymmetric entrances; Molten Fortress uses two visible placement obstacles; Obsidian Labyrinth has different left and right route lengths; Final Siege has separated routes and a central placement exclusion. All seven towers and approved upgrade paths remain available. The final wave contains one Ogre Warlord. See [Ashlands level design](Docs/Ashlands_Level_Design.md) for exact routes, obstacle rectangles, all 72 spawn compositions and rewards, strategies, results, and a twelve-level campaign summary.

`MedievalDefense.Editor.M8AshlandsBuilder.Build` regenerates Ashlands data. The M7 campaign builder preserves all twelve map-backed levels. Greenlands and Frostlands content, combat statistics, and the save schema are unchanged. The authored campaign is playable; its difficulty and economy remain provisional.

Final M8-C validation passed **110/110 EditMode** and **68/68 PlayMode** tests. An isolated full-campaign scenario completed all 164 waves, killed all three bosses, and displayed Campaign Complete with 34 stars. Each Ashlands level also reached normal Victory and no-defense Defeat. Final Siege was won with an Inferno-led build and with a separate no-Inferno composition. Rendered Ashlands Game View checks remain unverified; automated map and obstacle geometry checks passed.

## M10-A functional UI/UX foundation

The battle UI now shows locked and affordable tower cards with strategic roles, simplified tower management and specialization choices, validator-backed placement reasons, route-aware wave previews, and a smaller tower level marker. The HUD and result copy have clearer priorities. Campaign selection cards use text and color to distinguish locked, available, and completed levels. The shared presentation code and scene builders retain the changes after regeneration. No gameplay, balance, campaign data, or save schema changed. See [M10 UI/UX foundation](Docs/M10_UI_UX_Foundation.md) for design decisions and manual QA.

Full Unity 6000.3.8f1 batch suites passed **112/112 EditMode** and **71/71 PlayMode** tests after M10-A.2. PlayMode includes focused shop and tower-management checks across all fourteen specializations. Batch tests used `-nographics`; rendered portrait inspection and device safe-area checks remain outstanding.

## M10-B interactive tutorial and onboarding

The existing Greenlands 1 campaign battle now offers a short, skippable tutorial driven by successful shop selection, tower purchase, wave start, enemy death, tower management, and upgrade events. It supports both tap and direct drag placement without changing combat or economy. Contextual one-time tips introduce unlocked towers, upcoming enemies and bosses, obstacles, specializations, and battle controls. Campaign Selection offers **REPLAY TUTORIAL** without resetting stars or unlocks. Tutorial completion, skip state, and tip history use separate versioned preferences; the campaign save schema remains unchanged. See [M10 tutorial onboarding](Docs/M10_Tutorial_Onboarding.md) for the exact copy, triggers, validation, and manual QA.

Final M10-B Unity 6000.3.8f1 batch suites passed **115/115 EditMode** and **80/80 PlayMode** tests. Rendered Game View and Android touch validation remain outstanding.

M10-B.1 makes tutorial highlights hollow 4-unit golden borders so shop and control labels remain visible. Final batch suites passed **115/115 EditMode** and **82/82 PlayMode** tests; rendered portrait inspection remains outstanding.

## M11-A Greenlands visual prototype

Greenlands Level 1 now loads original prototype terrain, road, castle, entrance, small edge decorations, Archer tower, Goblin, and arrow artwork. The visuals bind at runtime to the existing authored map and combat views; other maps retain their fallback presentation. Gameplay geometry, balance, saves, UI, and tutorial behavior remain unchanged. See [M11 art direction](Docs/M11_Art_Direction.md) for the palette, asset standards, sorting, and manual visual checklist. Rendered Game View and final art approval remain outstanding.

Final Unity 6000.3.8f1 batch suites passed **117/117 EditMode** and **85/85 PlayMode** tests. The graphics-enabled batch capture produced no Game View screenshots, so portrait visual review remains outstanding.

M11-A.1 adds view-only Goblin route interpolation, restrained distance-driven walking motion, and horizontal facing for Greenlands 1. Pool reuse and Tactical Pause reset or hold cosmetic state without changing enemy simulation. Full batch suites passed **120/120 EditMode** and **86/86 PlayMode** tests. Rendered movement smoothness still requires manual review.

## M11-B tower artwork

All seven tower families now have painterly base art, fourteen specialization sprites, and modular visual details covering the 49 valid Level 1–5 configurations. Placed towers and previews use the art on every campaign map, while the existing tower stats and input remain authoritative. The Greenlands grass tiling mesh warning is fixed at import. See [M11 tower visuals](Docs/M11_Tower_Visuals.md) and the [comparison sheet](Docs/M11_Tower_Comparison.png). Final suite and rendered validation status are recorded in the milestone report.

M11-B.2 removes floating level and path labels from placed towers. The selected tower's level and specialization remain in the existing management panel and refresh after upgrades. Selection range and placement indicators remain available. See [M11 tower visuals](Docs/M11_Tower_Visuals.md) for the visual cleanup and validation limits.

## M11-D.1 regional battlefield environments

The reusable campaign battle scene now presents all twelve authored maps with
region-specific painterly ground, roads, castles, and entrances. Castle-side
decorations are placed only where their full sprite bounds fit safely; the
current twelve maps omit them to preserve castle clearance. Greenlands retains its approved structures and gains a subdued ground
tile; Frostlands and Ashlands have original environment sets. Roads, spawns,
castles, and static obstacles still follow the existing `MapDefinition` geometry.
M11-D.1.1 replaces the small decorative cutouts and the repeated Ashlands
obstacle rock grids with cohesive regional art.
See [regional environment documentation](Docs/M11_Regional_Environments.md)
and the [decoration comparison](Docs/M11_Decoration_Before_After.png). Final rendered
art approval and Android device performance review remain separate.

M11-D.2 gives Campaign Selection a medieval stone and timber background,
three regional panorama cards, and reusable level, star, and lock states while
retaining the twelve-level progression and Replay Tutorial. See the
[campaign artwork notes](Docs/M11_Campaign_Artwork.md).

M11-D.3 brings the same stone, timber, and bronze styling to the battle HUD, shop, management, controls, tutorial, and results. The seven shop icons reuse production tower art; all interaction and gameplay state remain in the existing controllers. See [battle UI artwork](Docs/M11_Battle_UI_Artwork.md) for assets, integration, validation, and visual review limits.

## M12-A audio prototype

Campaign selection and battles now use a bounded audio manager with original procedural menu, regional, and boss loops; seven tower cue mappings; event-driven combat and result feedback; and independent Music/SFX sliders. The loops are functional placeholders pending final music production and audible approval. See [M12 audio system](Docs/M12_Audio_System.md) for asset provenance, limits, and validation.

The M12-A full Unity suites passed **139/139 EditMode** and **97/97 PlayMode** tests. The settings panel and independent volume controls were verified by PlayMode tests; audible sound quality and device playback remain for manual review.

M12-A.1 replaces the shared hit sound with 31 original effects. Open the [offline sound comparison](Docs/M12_Sound_Review.html) in a browser for individual old and new previews. Full suites passed 139/139 EditMode and 99/99 PlayMode. Listening approval is pending.

## M12-B game feel

Campaign battles now show placement and upgrade responses, tower-specific firing cues, enemy hit and death feedback, credited gold, and short boss and result transitions. Combat feedback follows simulation time. Purchases and upgrades remain responsive during Tactical Pause.

All 139 EditMode and 103 PlayMode tests passed. The normal campaign replay matched the previous 164-wave result. See [game feel and final gameplay polish](Docs/M12_Game_Feel_Polish.md) for timing, limits, portrait review and device QA.
