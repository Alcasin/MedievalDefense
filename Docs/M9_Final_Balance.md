# M9-C — approved production balance

## Result and approved values

M9-C applies only the approved encounter-specific Ogre Warlord maximum health. Greenlands Level 4 remains **1,500**, Frostlands Level 8 is **2,500**, and Ashlands Level 12 is **3,000**. The original shared `Ogre_Warlord.asset` remains at 1,500 HP and development scenes still reference it. The change is intentionally local to two authored final-wave spawn references. Tower, upgrade, other enemy, boss non-health, economy, map, wave timing, save, and progression values are unchanged.

The [M9-A audit](M9_Balance_Audit.md) and [M9-B controlled trials](M9_Balance_Trials.md) are historical pre-change evidence. Level 8's 2,500-HP boss survived 12.37 seconds with 2.43 route units remaining against the validated build; the no-Inferno Tesla-heavy policy also won. That policy lost to boss arrival at 3,000 HP. Level 12's 3,000-HP boss survived 13.40 seconds with 2.10 units remaining against the validated build, and the alternative no-Inferno policy won. The same validated build lost to boss arrival at 4,000 HP. The 3,500-HP Level 12 trial left only 1.21 units of route buffer. Economy cuts, Tesla changes, Multi Inferno changes, and global upgrade price changes were not approved and were not applied.

## Configuration and regeneration

Two new `EnemyDefinition` assets, [Frostlands](../Assets/_Project/Data/M5_Enemies/Ogre_Warlord_Frostlands.asset) and [Ashlands](../Assets/_Project/Data/M5_Enemies/Ogre_Warlord_Ashlands.asset), retain `enemyId: ogre_warlord`, display name, placeholder prefab, boss classification, armor 10, speed 0.55, castle damage 20, kill reward 100, collision radius 0.5, 50% slow resistance, phase thresholds at 50% and 25%, and phase multipliers 1.4× and 1.8×. Only maximum health differs. Both assets use the existing runtime class; no regional combat conditional or global difficulty multiplier was added. Runtime phase checks use current health divided by the active asset's maximum health, so the new phase thresholds scale proportionally.

The Frostlands 16th wave and Ashlands 20th wave each replace **one** boss asset reference, retaining one boss, its existing spawn schedule, route, and reward. The Greenlands 12th wave, M5 and M6 development waves, and shared definition retain their original reference. [Frostlands builder](../Assets/_Project/Editor/M8FrostlandsBuilder.cs) and [Ashlands builder](../Assets/_Project/Editor/M8AshlandsBuilder.cs) write the regional references on regeneration. Both builders were executed successfully, followed by the M7 campaign builder; the authored wave references remained correct. M7 scene regeneration changed Unity object IDs in two scenes, so those generated scene diffs were removed after inspection. The existing campaign scenes remain unchanged. All 164 authored waves and stable level identifiers remain present.

## Actual production normal-play results

The Editor-only [production validation method](../Assets/_Project/Editor/M9BalanceTrialRunner.cs) ran the **actual serialized campaign plans** through `LevelSession`, legal placement validation, normal purchase/upgrade transactions, authored routes, enemy pooling, and real combat at 30 Hz. Unlike the M9-B candidate trials, it did not substitute boss health. It wrote [production results](Balance/m9c_production_validation.csv) and [per-wave wallet results](Balance/m9c_wave_gold.csv) separately, preserving the M9-A and M9-B exports. Each listed boss was killed in combat (`boss_outcome=1`); no arrival was counted as a victory. Phase durations use the simulation clock. Health and stars are final level outcomes; route progress and remaining distance are captured at boss removal.

| Level / strategy | Waves | Boss HP | Life | Normal / enraged / berserk | Route progress / remaining | Kills / escaped | Castle / stars | Spent / pre-final / left |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| greenlands_04 / validated | 12 | 1500 | 23.733 s | 16.433/3.833/3.467 s | 13.179/2.525 | 295/0 | 20/3 | 2980/1826/2412 |
| frostlands_04 / validated | 16 | 2500 | 12.367 s | 8.233/2.133/2 s | 6.443/2.425 | 456/0 | 20/3 | 10575/159/1048 |
| ashlands_04 / validated | 20 | 3000 | 13.4 s | 8.467/2.4/2.533 s | 7.119/2.102 | 776/4 | 14/2 | 18895/370/1778 |
| frostlands_04 / tesla_heavy | 16 | 2500 | 13.933 s | 7.933/3.033/2.967 s | 7.625/1.243 | 456/0 | 20/3 | 10625/109/998 |
| ashlands_04 / no_inferno | 20 | 3000 | 11.733 s | 8.333/1.833/1.567 s | 5.982/3.239 | 777/3 | 15/2 | 18915/355/1763 |

The four Level 8/12 production runs matched their corresponding M9-B temporary candidate trials in boss lifetime, castle health, spend, and final gold. The Level 4 production result matched the existing automated baseline. Boss Slow was sampled through most of each production encounter; no boss Freeze or Shaman Haste was sampled. The `boss_window_damage_by_tower` column includes damage to other enemies during the boss lifetime and is **not** boss-only attribution.

## Complete campaign, save, and lifecycle

The production validation method won all twelve levels independently without any candidate override. The full PlayMode campaign test additionally started with isolated fresh progression, launched Levels 1–12 sequentially, completed **164/164 authored waves**, killed all three bosses through ordinary combat, checked both region unlocks and Campaign Complete, recorded stars and best results, returned between battles, saved and reloaded progression, and confirmed a repeated earlier victory did not overwrite the best star total. It used only legal purchases, upgrades, and wave starts. No failed level was bypassed and no player save was touched. The existing normal-play purchase policies required no adjustment for the approved health values.

| Level | Waves | Kills / escaped | Castle / stars | Spent | Pre-final gold | Final gold |
|---|---:|---:|---:|---:|---:|---:|
| greenlands_01 | 5 | 52/0 | 20/3 | 800 | 55 | 250 |
| greenlands_02 | 8 | 131/0 | 20/3 | 1560 | 92 | 343 |
| greenlands_03 | 10 | 191/0 | 20/3 | 2560 | 355 | 753 |
| greenlands_04 | 12 | 295/0 | 20/3 | 2980 | 1826 | 2412 |
| frostlands_01 | 12 | 274/0 | 20/3 | 4624 | 128 | 691 |
| frostlands_02 | 14 | 306/0 | 20/3 | 6525 | 131 | 822 |
| frostlands_03 | 15 | 376/0 | 20/3 | 8494 | 118 | 894 |
| frostlands_04 | 16 | 456/0 | 20/3 | 10575 | 159 | 1048 |
| ashlands_01 | 16 | 484/1 | 18/2 | 11285 | 179 | 1127 |
| ashlands_02 | 18 | 586/0 | 20/3 | 13935 | 169 | 1302 |
| ashlands_03 | 18 | 630/0 | 20/3 | 15589 | 113 | 1277 |
| ashlands_04 | 20 | 776/4 | 14/2 | 18895 | 370 | 1778 |

The regression tests verify that the three final waves have exactly one boss each, all other waves have none, the original M5/M6 boss references remain unchanged, and all non-health serialized boss fields match. They also exercise the same pool object across regional and shared boss definitions, full-health initialization, proportional Enraged/Berserk transitions, healing capped at the active maximum, death once, and no stale lease. The PlayMode HUD test launches each regional campaign level, checks the exact max-health label, full and half health-bar fill, phase label, Retry reset, and Return cleanup. Existing terminal projectile, Inferno, cluster, economy, reward, and save tests remain in the full suites.

## Validation and remaining limits

Unity 6000.3.8f1 batch suites completed after implementation: **EditMode 112/112 passed** (including two new regional configuration tests); **PlayMode 69/69 passed** (including the new HUD/Retry test and the uninterrupted 164-wave campaign). The 14-run production validation batch completed successfully. Inspected logs contained no C# compilation errors or warnings, failed tests, or unresolved runtime exceptions. The source whitespace check and tracked `git diff --check` passed; standard Unity serialization line endings were assessed separately. No tower, normal enemy, upgrade, map, reward, save, or progression asset changed.

The M9-B results establish automated solvability and candidate pacing, not human difficulty. Manual checks should play Levels 4, 8, and 12 at 1080 × 1920 portrait, confirm the boss bar labels and colors, watch each phase and death, Retry, Return, and test the Level 12 no-Inferno build. Boss-only damage attribution, exact healed HP, and human recovery from ordinary mistakes remain unmeasured. No additional balance adjustment is implied by this milestone.
