# M9-A — balance audit

## Executive summary

This milestone audits the shipped M8-C data without changing gameplay values. Seven base towers, 42 upgrade assets, 49 resulting configurations, seven enemies, twelve authored maps, 164 waves, and the three existing boss encounters were inspected. The development-only Unity runner executed **833 single-tower combat cases and 104 matched-composition cases** through the production `CombatSession` and `EnemySession`. Existing campaign test runs establish that all twelve levels are winnable; they do not establish human difficulty. The strongest current concerns are short late boss lifetimes, large resource surplus in selected winning strategies, high-value coverage locations, and potential Tesla/Inferno composition concentration. The evidence does not justify an immediate global tower nerf.

## Method and interpretation

The Editor-only [audit runner](../Assets/_Project/Editor/M9BalanceAuditRunner.cs) loads serialized tower, upgrade, enemy, map, wave, and campaign assets. It builds effective `TowerStats` from the real upgrade assets, places towers using production placement validation, and ticks production combat at 30 Hz. No player save or production asset is written. Exported data:

| File | Rows | Meaning |
|---|---:|---|
| [tower_configurations.csv](Balance/tower_configurations.csv) | 49 | Effective values and cumulative purchase plus upgrade cost; all mechanics columns |
| [enemy_definitions.csv](Balance/enemy_definitions.csv) | 7 | Serialized enemy statistics |
| [controlled_combat.csv](Balance/controlled_combat.csv) | 833 | 49 configurations × 17 controlled scenarios |
| [matched_compositions.csv](Balance/matched_compositions.csv) | 104 | 13 three-tower builds × 8 scenarios |
| [campaign_economy.csv](Balance/campaign_economy.csv) | 12 | Potential income by authored level |
| [boss_encounters.csv](Balance/boss_encounters.csv) | 3 | Boss route and pre-wave maximum income |
| [map_coverage.csv](Balance/map_coverage.csv) | 84 | Seven base tower footprints on twelve maps |

The 17 cases cover stationary Goblin, Armored Orc, Golem, Troll, and Warlord; moving Skeleton/Goblin/mixed swarms; armored and durable groups; three Shaman-supported groups; close and separated dual routes; short exposure; and a sharp turn. Stationary enemies are advanced to center and speed-frozen as a **test condition**. Mobile enemies use real route movement. Results are deterministic at 30 Hz, but are synthetic combat fixtures, not authored-level victories. `actual_damage` is actual health removed, including renewed health due to healing; damage is capped by remaining health at impact. `damage_per_second` divides by the whole 20/25-second fixture, so it is **not sustained DPS** where a target dies early. `shots` counts attacks fired, not confirmed impacts. Direct overkill, hit count, healing volume, boss phase times, and per-tower boss contribution in campaign runs are not instrumented; do not infer them from these columns. Theoretical DPS is a configured ceiling for a continuously available target, and chain/area/beam potential requires suitable geometry and targets.

## Complete effective tower statistics

The table below lists every valid configuration. `Damage` is attack damage except Inferno, where it is initial beam DPS; `Nominal` is damage/interval except Inferno initial DPS. Price and upgrade cost are explicit in the linked CSV, along with projectile speed, area radius, target cap or pierce count, chain retention, all status parameters, ramp, critical hit, clusters, bolts, and beams. Level 1 price is the base purchase; cumulative includes all prior upgrades on that branch. All level 2/3/4/5 upgrades cost 80%/120%/200%/350% of base price respectively.

| Config | Buy / upgrade / total gold | Damage / nominal DPS | Type | Interval / range | Key mechanics |
|---|---:|---:|---|---:|---|
| archer_L1 | 100/0/100 | 8/16 | Physical | 0.5/2.5 | proj 12 |
| archer_L2 | 100/80/180 | 11.6/25.77778 | Physical | 0.45/2.62 | proj 12 |
| archer_L3 | 100/120/300 | 16/40 | Physical | 0.4/2.75 | proj 12 |
| archer_L4A | 100/200/500 | 18/72 | Physical | 0.25/2.9 | proj 12 |
| archer_L5A | 100/350/850 | 25/125 | Physical | 0.2/3 | proj 12 |
| archer_L4B | 100/200/500 | 48/48 | Physical | 1/4 | proj 12, crit every 5 |
| archer_L5B | 100/350/850 | 68/75.55556 | Physical | 0.9/4.5 | proj 12, crit every 5 |
| cannon_L1 | 180/0/180 | 24/16 | Physical | 1.5/3 | proj 8 |
| cannon_L2 | 180/144/324 | 34.8/25.77778 | Physical | 1.35/3.15 | proj 8 |
| cannon_L3 | 180/216/540 | 48/40 | Physical | 1.2/3.3 | proj 8 |
| cannon_L4A | 180/360/900 | 90/45 | Physical | 2/3.5 | proj 8 |
| cannon_L5A | 180/630/1530 | 130/68.42105 | Physical | 1.9/3.7 | proj 8 |
| cannon_L4B | 180/360/900 | 50/50 | Physical | 1/3.4 | proj 8, armor break 0.3 |
| cannon_L5B | 180/630/1530 | 70/77.77778 | Physical | 0.9/3.6 | proj 8, armor break 0.45 |
| bomb_L1 | 220/0/220 | 18/10 | Physical | 1.8/2.8 | proj 7, radius 0.9 |
| bomb_L2 | 220/176/396 | 26.1/16.11111 | Physical | 1.62/2.94 | proj 7, radius 1 |
| bomb_L3 | 220/264/660 | 36/25 | Physical | 1.44/3.08 | proj 7, radius 1.1 |
| bomb_L4A | 220/440/1100 | 50/25 | Physical | 2/3.2 | proj 7, radius 1.35 |
| bomb_L5A | 220/770/1870 | 72/37.89474 | Physical | 1.9/3.4 | proj 7, radius 1.6 |
| bomb_L4B | 220/440/1100 | 34/21.25 | Physical | 1.6/3 | proj 7, radius 0.9, clusters 3 |
| bomb_L5B | 220/770/1870 | 45/32.14286 | Physical | 1.4/3.2 | proj 7, radius 1, clusters 5 |
| frost_L1 | 150/0/150 | 4/3.333333 | Magical | 1.2/2.4 | proj 1, radius 0.8, slow 0.3 |
| frost_L2 | 150/120/270 | 5.8/5.37037 | Magical | 1.08/2.52 | proj 1, radius 0.9, slow 0.35 |
| frost_L3 | 150/180/450 | 8/8.333334 | Magical | 0.96/2.64 | proj 1, radius 1, slow 0.4 |
| frost_L4A | 150/300/750 | 7/6.363636 | Magical | 1.1/3 | proj 1, radius 1.4, slow 0.4 |
| frost_L5A | 150/525/1275 | 9/9 | Magical | 1/3.2 | proj 1, radius 1.65, slow 0.45 |
| frost_L4B | 150/300/750 | 9/9 | Magical | 1/2.8 | proj 1, radius 0.85, freeze 0.6, slow 0.5 |
| frost_L5B | 150/525/1275 | 12/13.33333 | Magical | 0.9/3 | proj 1, radius 0.95, freeze 0.9, slow 0.6 |
| tesla_L1 | 300/0/300 | 16/12.30769 | Magical | 1.3/2.7 | proj 1, targets 4, jump 1.2, retention 0.75 |
| tesla_L2 | 300/240/540 | 23.2/19.82906 | Magical | 1.17/2.84 | proj 1, targets 4, jump 1.3, retention 0.75 |
| tesla_L3 | 300/360/900 | 32/30.76923 | Magical | 1.04/2.97 | proj 1, targets 5, jump 1.4, retention 0.75 |
| tesla_L4A | 300/600/1500 | 32/29.09091 | Magical | 1.1/3.1 | proj 1, targets 6, jump 1.6, retention 0.8 |
| tesla_L5A | 300/1050/2550 | 45/45 | Magical | 1/3.4 | proj 1, targets 8, jump 1.8, retention 0.85 |
| tesla_L4B | 300/600/1500 | 65/52 | Magical | 1.25/3 | proj 1, targets 3, jump 1.3, retention 0.9 |
| tesla_L5B | 300/1050/2550 | 90/81.81818 | Magical | 1.1/3.2 | proj 1, targets 3, jump 1.4, retention 0.92 |
| ballista_L1 | 280/0/280 | 22/11 | Physical | 2/4 | proj 12, targets 4 |
| ballista_L2 | 280/224/504 | 31.9/17.72222 | Physical | 1.8/4.2 | proj 12, targets 4 |
| ballista_L3 | 280/336/840 | 44/27.5 | Physical | 1.6/4.4 | proj 12, targets 5 |
| ballista_L4A | 280/560/1400 | 70/38.88889 | Physical | 1.8/4.5 | proj 12, targets 6 |
| ballista_L5A | 280/980/2380 | 100/62.5 | Physical | 1.6/4.8 | proj 12, targets 8 |
| ballista_L4B | 280/560/1400 | 32/18.82353 | Physical | 1.7/4.2 | proj 12, targets 2, bolts 3 |
| ballista_L5B | 280/980/2380 | 42/28 | Physical | 1.5/4.5 | proj 12, targets 3, bolts 3 |
| inferno_L1 | 350/0/350 | 8/8 | Magical | 0.2/2.8 | proj 1, ramp2 20, ramp3 40 |
| inferno_L2 | 350/280/630 | 11.6/11.6 | Magical | 0.2/2.94 | proj 1, ramp2 29, ramp3 58 |
| inferno_L3 | 350/420/1050 | 16/16 | Magical | 0.2/3.08 | proj 1, ramp2 40, ramp3 80 |
| inferno_L4A | 350/700/1750 | 24/24 | Magical | 0.2/3 | proj 1, ramp2 60, ramp3 120 |
| inferno_L5A | 350/1225/2975 | 36/36 | Magical | 0.2/3.2 | proj 1, ramp2 90, ramp3 180 |
| inferno_L4B | 350/700/1750 | 24/24 | Magical | 0.2/3 | proj 1, beams 3, ramp2 24, ramp3 24 |
| inferno_L5B | 350/1225/2975 | 36/36 | Magical | 0.2/3.2 | proj 1, beams 3, ramp2 36, ramp3 36 |

## Controlled performance and cost efficiency

Figures below are **actual health removed / kills** in a 20-second single-boss or 25-second moving fixture. The single-boss result is capped at 1,500 health; group results are capped at their available health unless regeneration/healing replaces it. Different compositions and geometry must not be ranked on one column alone.

| Base tower (gold) | Boss | 8 armored Orcs | 18 Skeletons | Close parallel routes | Separated routes |
|---|---:|---:|---:|---:|---:|
| Archer (100) | 61 / 0 | 29 / 0 | 92 / 3 | 102 / 1 | 80 / 4 |
| Cannon (180) | 182 / 0 | 84 / 0 | 60 / 5 | 90 / 2 | 60 / 5 |
| Bomb (220) | 88 / 0 | 72 / 0 | 204 / 17 | 228 / 7 | 144 / 12 |
| Frost (150) | 68 / 0 | 116 / 0 | 124 / 5 | 96 / 0 | 88 / 5 |
| Tesla (300) | 256 / 0 | 334 / 0 | 179 / 13 | 240 / 5 | 136 / 10 |
| Ballista (280) | 120 / 0 | 180 / 0 | 192 / 16 | 284 / 6 | 144 / 12 |
| Inferno (350) | 692 / 0 | 134 / 0 | 51 / 2 | 54 / 1 | 43 / 2 |

On dense Skeletons, base Bomb dealt 204 health for **93 actual health per 100 gold**, and Ballista 192 for 69; Tesla dealt 179 for 60. On armored Orcs, Tesla dealt 334 for **111 per 100 gold**, Frost 116 for 77, Ballista 180 for 64, and Archer 29 for 29. These are encounter-specific realized value, not universal gold efficiency. Tesla's magical chain efficiently bypasses Orc armor, yet base Tesla killed none of eight Orcs in the finite route window. Base Inferno excelled against the held boss (692 health, 198 per 100 gold), but lost target uptime against moving separated crowds. Projectile speed, target exit, pierce collision, chain falloff, cluster overlap, and Inferno ramp are included because the real combat code ran.

## Support contribution and comparable investment

Two level-3 Archers (600 gold) formed a fixed Physical core. Positions and spawns were held constant. Adding level-1 Frost costs 150 gold, versus level-2 Archer at 180. Level-5 Frost paths cost 1,275; the alternative extra level-5 Archer costs 850 and is therefore cheaper, a limitation of that comparison. Level-5 Cannon branches each cost 1,530 and test Armor Breaker against Siege Cannon at exactly equal gold. Enemy-seconds of status are summed over enemies, so they can exceed elapsed fixture time.

| Scenario | Core 600 | +Frost 750 | +Archer L2 780 | +Blizzard 1,875 | +Deep Freeze 1,875 | +Armor Breaker 2,130 | +Siege Cannon 2,130 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 8 armored Orcs, kills/arrivals | 0/8 | 1/7 | 1/7 | 7/0 | 8/0 | 8/0 | 7/1 |
| 2 Shamans + 7 Trolls, kills/arrivals | 3/6 | 5/3 | 5/4 | 9/0 | 9/0 | 9/0 | 9/0 |
| 2 Shamans + 6 Golems, kills/arrivals at 25 s | 3/0 | 3/0 | 3/0 | 6/0 | 8/0 | 7/0 | 6/0 |
| Boss, actual damage at 20 s | 552 | 620 | 652 | 732 | 828 | 1,500 | 1,500 |

Base Frost produced 40.6 slow enemy-seconds against Orcs, and Deep Freeze 13.7 frozen enemy-seconds. Deep Freeze yielded 8/8 Orc kills versus Blizzard's 7/8 under equal investment, while both cleared supported Trolls. Against supported Golems, Deep Freeze killed 8 versus Blizzard's 6 by the 25-second cutoff; no arrivals had occurred, so this is time-to-kill pressure, not survival evidence. Armor Breaker yielded 5.8 armor-reduced Orc enemy-seconds and 8 kills versus equal-cost Siege Cannon's 7. The boss is fixed, so Frost's boss damage difference measures direct output plus possibly timing, not route exposure. Freeze immunity duration and total healing are not separately quantified.

## Upgrades and all fourteen specializations

The exported 49 rows permit each transition's marginal actual damage and kills to be divided by its individual upgrade cost for any of the 17 scenarios. Saturated results (all enemies dead) make a marginal zero uninformative. The shared 80/120/200/350% price schedule sharply increases cumulative investment: e.g. Archer 100→180→300→500→850, Tesla 300→540→900→1,500→2,550. Upgrades preserve a high-value footprint and extend range or add mechanics; another base tower may outperform an upgrade where legal space and route coverage permit it. A placement-limited map changes that tradeoff. No universal upgrade-cost change is justified by this fixture set.

| Tower | Path A role and observed advantage | Path B role and observed advantage | Weak condition / reading |
|---|---|---|---|
| Archer | Rapid Archer: 18/18 Skeletons and 18 close-route kills at L5 | Marksman: 1,500 boss health and 8/8 Orcs at L5 | A did 1,290 boss health; B killed only 11/18 Skeletons. Distinct roles. |
| Cannon | Siege Cannon: heavy hits, 7/8 Orc kills at L5 | Armor Breaker: 9/18 Skeleton kills, 10 close-route kills, Physical support | B reduced armor in matched composition; A has slower hit cadence. |
| Bomb | Mega Bomb: 8/8 Orcs at L5 | Cluster Bomb: 1,101 held-boss health versus A's 682 | Both saturate Skeleton and close-route tests; overlap contribution needs hit-level instrumentation. |
| Frost | Blizzard: 7/8 Orc kills and 6/8 supported Golems with Archer core | Deep Freeze: 8/8 Orcs, 8/8 supported Golems | Direct boss damage 180 A vs 276 B alone; support context is decisive. |
| Tesla | Chain Storm: 24/24 close-route kills, 504 health at L5 | Thunder Strike: 1,500 boss health; 21/24 close-route kills | A excels dense crowds; B durable targets. Eight targets with 0.85 retention A versus three with 0.92 B. |
| Ballista | Heavy Ballista: 8/8 Orcs at L5 | Multi-Bolt: 13 separated-route kills vs A's 10 | Projectile alignment and overlapping bolt hits matter; impacts/overkill unmeasured. |
| Inferno | Focused Inferno: 1,500 held-boss health at L5 | Multi Inferno: 24/24 close-route kills and 8/8 Orcs | B did 720 held-boss health, A only 6/24 close-route kills. Distinct roles; B has three beam slots. |

The single-tower comparison supports meaningful specialization differences. Several complete-group kill results are saturated and must be re-tested with a larger health budget before changing high-tier values. Level 4 and intermediate values are included in the CSV and 833-run export; this table emphasizes path identity at level 5. Chain Storm and Multi Inferno's crowded-route advantage appears intentional, while their late-game campaign dominance remains unproven without controlled authored-level strategy swaps.

## Enemy roles and pressure

| Enemy | HP / armor / speed | Castle / reward | Role and observed implication |
|---|---:|---:|---|
| Goblin | 30 / 0 / 1.4 | 1 / 5 | Fast early baseline; mixed late waves supply chain/area targets. |
| Skeleton | 12 / 0 / 1.6 | 1 / 2 | Fast swarm; base Bomb killed 17/18 and Ballista 16/18 in fixture. |
| Armored Orc | 100 / 12 / 1.0 | 2 / 12 | Strongly resists low-hit Physical Archer (29 actual health in 8-Orc fixture) and rewards Magical Tesla (334). |
| Stone Golem | 300 / 4 / 0.65 | 4 / 25 | Durable, slow tank; single base Cannon removed 260/300 over 20 s, Archer 152. |
| Troll | 160 / 0 / 0.9 | 3 / 16 | Regenerates 8 HP/s after 2 s without damage. Existing authored Level 6 test observed regeneration; volume unmeasured here. |
| Dark Shaman | 80 / 0 / 1.2 | 2 / 18 | 1.8 radius aura, 5 HP/s healing, +0.2 Haste. Supported fixtures include Orcs, Trolls, and Golems; aura healing amount unmeasured. |
| Ogre Warlord | 1,500 / 10 / 0.55 | 20 / 100 | 50% slow resistance; enrages below 50% HP at 1.4× speed and berserks below 25% at 1.8×. Same definition in all three encounters. |

Armor, regeneration, aura, and mixed-swarm mechanics are present and can affect outcomes. Whether Shaman presence creates enough marginal difficulty needs paired with/without-Shaman authored-wave tests; the current supported fixtures do not isolate that delta. Goblin late-game relevance is as fast mixed pressure and reward income, not individual durability.

## Boss encounters

| Level | Wave / route | Route length | No-effect travel | Maximum theoretical income before boss wave | Observed boss lifetime | Outcome |
|---|---:|---:|---:|---:|---:|---|
| Greenlands 4 | 12 / A | 15.70 units | 28.55 s | 4,806 gold | ~9 s manual | Died; 20/20 |
| Frostlands 8 | 16 / A | 8.87 units | 16.12 s | 10,734 gold | 9.3 s automated | Died; 20/20 |
| Ashlands 12 | 20 / A | 9.22 units | 16.76 s | 19,299 gold | 8.4 s automated | Died; 14/20 overall |

All use 1,500 HP, 10 Physical armor, 0.55 base speed, the same phases and 50% slow resistance. The route travel estimate is length / base speed before phases, slows, freezes, or Haste; it is **not** effective combat exposure. Maximum pre-wave income assumes all prior kills, excludes the boss wave and its completion reward, and is **not** wallet balance or defensive investment. Observed lifetimes came from different builds and are not controlled comparisons. Boss wave also contains 30/36/64 non-boss enemies respectively. Phase entry was observed in Frostlands and Ashlands; phase timestamps, per-tower boss damage, support received, and precise boss spawn-time investment are unverified. The unchanged boss HP alongside roughly 4× theoretical pre-wave income from Level 4 to 12 is a credible scaling concern. A candidate encounter-specific HP range is proposed below, subject to solvability tests; no value is applied.

## Twelve-level economy and difficulty

`Max income` is starting + every kill reward + every completion reward. It is an upper bound over the entire level, **not** cash available before its final encounter. `Before final` is the wallet after the validated build's pre-final preparation purchases where documented. Gold remaining includes final-wave rewards; it cannot fund the completed fight. Spent is recorded tower/upgrade transaction spending, but a type split and sale-refund ledger are unavailable for existing runs. Greenlands logs did not record pre-final gold. The Level 5/12 manual figures are separate user-reported runs.

| Level | Waves / enemies | Start / kills / wave rewards (final) | Max income | Spent | Before final | Left | Castle / stars | Towers/upgrades |
|---|---:|---:|---:|---:|---:|---:|---|---:|
| greenlands_01 | 5/52 | 325/260/465 (120) | 1050 | 800 | — | 250 | 20/20/3 | — |
| greenlands_02 | 8/131 | 500/403/1000 (165) | 1903 | 1560 | — | 343 | 20/20/3 | — |
| greenlands_03 | 10/191 | 700/898/1715 (240) | 3313 | 2560 | — | 753 | 20/20/3 | — |
| greenlands_04 | 12/295 | 1100/1472/2820 (350) | 5392 | 2980 | — | 2412 | 20/20/3 | — |
| frostlands_01 | 12/274 | 1400/1560/2355 (290) | 5315 | 4624 | 128 | 691 | 20/20/3 | 14/9 |
| frostlands_02 | 14/306 | 1700/2122/3525 (360) | 7347 | 6525 | 131 | 822 | 20/20/3 | 14/17 |
| frostlands_03 | 15/376 | 2100/2793/4495 (420) | 9388 | 8494 | 118 | 894 | 20/20/3 | 16/16 |
| frostlands_04 | 16/456 | 2600/3668/5355 (500) | 11623 | 10575 | 159 | 1048 | 20/20/3 | 13/23 |
| ashlands_01 | 16/485 | 2900/3704/5820 (510) | 12424 | 11285 | 179 | 1127 | 18/20/2 | 14/29 |
| ashlands_02 | 18/586 | 3300/4482/7455 (560) | 15237 | 13935 | 169 | 1302 | 20/20/3 | 14/35 |
| ashlands_03 | 18/630 | 3700/5091/8075 (590) | 16866 | 15589 | 113 | 1277 | 20/20/3 | 13/34 |
| ashlands_04 | 20/780 | 4300/6487/9920 (700) | 20707 | 18895 | 370 | 1778 | 14/20/2 | 12/42 |

Greenlands 4's validated defense spent only 2,980 of a possible 5,392 total gold and ended at 20/20 with 2,412 left; that is a strong surplus signal, though final reward (350) is retrospective. The manual Frostlands 5 perfect win spent 2,150 versus automated 4,624 and ended with 3,165 versus 691, respectively; placement/strategy skill may explain much of the difference. Manual Level 12 spent 15,740 versus automated 18,895, with 20/20 rather than 14/20 and 4,967 versus 1,778 left. That indicates a high skill ceiling and possible resource slack, but is not a controlled same-build comparison. Automated no-defense losses confirm enemy pressure exists. Existing valid strategies won all twelve levels, with Ashlands 9 and 12 earning two stars; three-star achievement is not automatic in all cases. Frostlands 5/6 have similar route identities. These observations motivate targeted stress tests before altering economy.

## Map coverage and placement

The runner samples a 0.35-unit grid across the battlefield using each base tower's actual footprint and range, then estimates route length within range at 0.1-unit intervals. Counts represent sampled **legal grid cells**, not the exact continuous buildable area. Route coverage can count both routes and does not account for target concurrency, fire rate, obstacles blocking projectiles, or wave timing. The strongest position can be more than twice the median on several maps; for example Greenlands 1 Archer 8.4 vs median 3.4 route-units, Greenlands 2 Inferno 15.0 vs median 7.2, and Ashlands 10 Archer 7.9 vs median 3.4. Frostlands 6 offers only 20 legal Tesla sample cells versus 59 Archer cells because of footprint and obstacles. Map-specific coverage and the route-wise best-cell coordinates are all in `map_coverage.csv`. High coverage near entrances can concentrate defense value, but the sample does not prove such positions alone clear a level. Changes to placement geometry need rendered and campaign validation, so no geometry change is recommended now.

## Composition findings

The 104 matched cases show that a support addition can prevent arrivals in some fixtures, and that a similar-cost damage addition may do as well. The 3× base Tesla, Ballista, Bomb, and Inferno and mixed Archer/Bomb/Tesla builds in `matched_compositions.csv` test dense and supported enemy pressure plus close/separated routes under identical placement coordinates, though **their total investments differ**.

| Three-tower composition (gold) | 8 armored Orcs, kills | Supported Trolls, kills | Close routes, kills | Separated routes, kills | Held boss, damage |
|---|---:|---:|---:|---:|---:|
| 3 Tesla (900) | 8/8 | 4/9 | 22/24 | 12/24 | 768 |
| 3 Ballista (840) | 2/8 | 4/9 | 21/24 | 12/24 | 360 |
| 3 Bomb (660) | 0/8 | 2/9 | 20/24 | 12/24 | 264 |
| 3 Inferno (1,050) | 2/8 | 1/9 | 4/24 | 10/24 | 1,500 |
| Archer + Bomb + Tesla (620) | 0/8 | 1/9 | 17/24 | 12/24 | 405 |

This is an identification of strengths and failure conditions, not a fair dominance tournament. A base Tesla trio cleared armored Orcs and nearly cleared close parallel routes, but only 4/9 supported Trolls. A base Inferno trio killed the held boss while clearing only 4/24 close-route enemies; level-5 Multi Inferno is a different configuration. Available ordinary campaign wins include mixed defenses, and a final-level win without Inferno. The user-observed low-cost Tesla strategy is evidence of viability, not proof that Tesla invalidates other towers. The authored-level heavy-composition comparisons at matched budgets, including Levels 3, 5–8, 10, and 12, remain unverified.

## Ranked candidate actions — proposals only

| Priority | Current → candidate | Evidence and expected effect | Risk and required validation | Confidence |
|---|---|---|---|---|
| High: boss scaling trial | Frostlands/Ashlands boss 1,500 HP → isolated trial **1,800–2,100 / 2,100–2,500**; Greenlands remains 1,500 | Shared HP despite pre-boss max income 4,806→10,734→19,299 and observed 9.3/8.4 s kills. Aim for longer meaningful phase windows. | Could make short late routes impossible or force Frost/Inferno; test multiple normal builds, no-Inferno, phase times, castle HP, stars, and boss arrival. | Medium |
| Medium: economy stress trial | Greenlands 4 starting 1,100 → isolated **900–1,000**, or selected pre-boss completion rewards 5–10% lower, one variable at a time | Existing validated win spent 2,980 and ended with 2,412; manual strategy may win with less. Seek meaningful choices before boss. | Early waves could become punitive; record wallet before each wave and run ordinary/imperfect builds. | Low–medium |
| Medium: placement trial | No current value change → candidate cap one or two specific high-value cells via obstacle/road revision **only after heat-map review** | Best coverage reaches 2.3–2.6× median in selected maps. | Could reduce legal positions or break existing victories; inspect Game View and map-specific solvability first. | Low |
| Low: Tesla comparison trial | Base Tesla 300 gold → **300 unchanged** pending matched authored-level runs | Strong anti-armor fixture: 334 health vs base Archer 29 across 8 Orcs, but triple price and zero Orc kills. | A premature nerf may remove needed Magical counterplay. | Medium for role, low for global strength |
| No change now: Multi Inferno | Level-5 B 3 beam slots / 2,975 cumulative → **unchanged** | 24/24 close-route kills vs Focused 6/24, but only 720 boss health vs Focused 1,500. | Narrowing its multi-route role would erase specialization identity. | Medium |
| Insufficient evidence: Frost/Armor Break costs, cluster and bolt overlap, Shaman pressure | Serialized values in CSV → **no candidate value yet** | Matched support shows utility; hit-level, healing, and authored-level substitution tests needed. | Changing from capped fixtures could misread true value. | Low |

Candidate HP and starting-gold ranges are design hypotheses, **not** measured successful balance changes. None was temporarily simulated. Recommended next evidence step is isolated config overrides with full boss phase and wallet telemetry, paired strategy runs, then an explicit review before production changes. No tower, enemy, map, wave, economy, or save asset was changed in M9-A.

## Evidence limits and validation

The controlled fixtures cannot resolve player skill, touch placement, visual readability, all twelve authored-level composition alternatives, incremental upgrade utility in every route geometry, or exact hit/overkill/healing/boss phase detail. Map sampling approximates coverage, not effectiveness. Existing winning runs validate solvability, while no-defense losses validate a lower bound on difficulty. Existing Greenlands/Frostlands/Ashlands level-design documents retain the reproducible normal-play purchase sequences.

Full post-tooling Unity 6000.3.8f1 suites passed: **EditMode 110/110**, **PlayMode 68/68**. The audit batch also exited successfully after 937 real-combat runs. The inspected batch logs had no `error CS`, `warning CS`, `Exception:`, failed-run, or compilation-failed entries. `git diff --check` passed for tracked changes; new source and Markdown received a separate whitespace check. No production data, scene, map, wave, upgrade, enemy, economy, or save file appears in the tracked diff. Recovery files remain untouched and untracked.
