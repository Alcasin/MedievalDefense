# M9-B — controlled balance candidate trials

## Decision

Recommend **encounter-specific Ogre Warlord health of 2,500 in Frostlands 8 and 3,000 in Ashlands 12**, retaining 1,500 in Greenlands 4. These are proposed values only; the shared production enemy asset remains unchanged. Keep the four tested level economies, tower values, and global upgrade prices unchanged for now. The tested 10–20% economy cuts did not meaningfully improve the measured difficulty curve, while the boss health candidates created a clearer, survivable late encounter across multiple compositions. Treat the proposed boss values as provisional until manual play confirms pacing and fairness.

## Reproduction and scope

The [Editor-only runner](../Assets/_Project/Editor/M9BalanceTrialRunner.cs) loads the serialized campaign, map, wave, tower, upgrade, and enemy assets, then constructs **in-memory** `LevelPlan` variants. It runs real `LevelSession`, `CombatSession`, purchases, upgrades, gold transactions, 30 Hz simulation, and authored routes. It never writes production ScriptableObjects or player saves. The validated purchase rules from `CampaignPlayModeTests` were mirrored in the runner. All twelve unchanged baselines reproduced the earlier automated spend, end gold, castle health, and star results, establishing that the trial harness matches the reference strategy. Results are deterministic simulations, not player experience.

The final export contains **92 distinct authored-level trial configurations**: 12 unchanged baselines, 8 health-only boss variants, 6 alternative boss builds, 8 starting-gold variants, 12 reward variants, 31 strategy variants, 10 strategies with candidate boss health, and 5 combinations. Earlier development reruns are not counted as distinct evidence. Machine-readable output is [m9b_campaign_trials.csv](Balance/m9b_campaign_trials.csv) and per-wave wallet/purchase data is [m9b_wave_gold.csv](Balance/m9b_wave_gold.csv). The seven M9-A exports remain available for full effective configuration statistics and controlled combat context.

The level 8 and 12 baseline strategies use normal purchases, upgrades, and legal placement scoring at each Preparation boundary. Alternative strategies use the same legal-position search and a cap of baseline cumulative spending plus 10% (minimum 150 gold) at each stage. Actual spend is reported because tower prices and available legal cells prevent exact equality. No resources or wins are injected. A recorded `boss_window_damage_by_tower` aggregates all damage by tower type **during the boss's lifetime**, including damage to other enemies; it is not boss-only damage attribution. Slow/freeze values are sampled at roughly 0.3-second intervals, while boss phase timestamps use the simulation clock. Tower investment before boss spawn and wallet at spawn are captured from normal transactions.

## Boss health trials

The boss retains production armor 10, speed 0.55, 50% slow resistance, phase thresholds and speed multipliers, castle damage 20, and kill reward 100. Only maximum health changes in temporary plans. `Remaining` is boss route distance at death; zero means arrival. Health and stars describe the level outcome. Travel without statuses is 28.55 seconds on Greenlands 4, 16.12 on Frostlands 8, and 16.76 on Ashlands 12, before phase speed changes. Those are not guaranteed damage windows.

| Level / build | HP | Result | Castle / stars | Boss life | Normal / enraged / berserk | Remaining route | Slow / freeze sampled | Spawn gold / spent |
|---|---:|---|---:|---:|---:|---:|---:|---:|
| G04 validated | 1500 | Victory | 20/3 | 23.733 s | 16.433/3.833/3.467 s | 2.525 | 23.1/0 s | 1938/2980 |
| F04 validated | 1500 | Victory | 20/3 | 9.3 s | 6.433/1.3/1.567 s | 4.022 | 9.067/0 s | 243/10575 |
| A04 validated | 1500 | Victory | 14/2 | 8.533 s | 6.4/1/1.133 s | 4.893 | 8.1/0 s | 537/18895 |
| F04 validated | 2000 | Victory | 20/3 | 11.033 s | 7.567/2.033/1.433 s | 3.204 | 10.867/0 s | 243/10575 |
| F04 validated | 2500 | Victory | 20/3 | 12.367 s | 8.233/2.133/2 s | 2.425 | 12.067/0 s | 243/10575 |
| F04 validated | 3000 | Victory | 20/3 | 13.833 s | 9.567/2.067/2.2 s | 1.743 | 13.567/0 s | 243/10575 |
| A04 validated | 3000 | Victory | 14/2 | 13.4 s | 8.467/2.4/2.533 s | 2.102 | 13.2/0 s | 537/18895 |
| A04 validated | 4000 | Defeat | 0/0 | 17.033 s | 10.133/3.267/3.633 s | 0 | 16.8/0 s | 537/18895 |
| A04 validated | 5000 | Defeat | 0/0 | 18 s | 11.567/4.8/1.633 s | 0 | 17.7/0 s | 537/18895 |
| A04 no_inferno | 1500 | Victory | 15/2 | 8.267 s | 5.9/1.067/1.3 s | 4.937 | 7.8/0 s | 551/18915 |
| A04 no_inferno | 3000 | Victory | 15/2 | 11.733 s | 8.333/1.833/1.567 s | 3.239 | 11.4/0 s | 551/18915 |
| A04 no_inferno | 4000 | Victory | 15/2 | 14.433 s | 9.233/2.467/2.733 s | 1.559 | 14.1/0 s | 551/18915 |
| A04 no_inferno | 5000 | Defeat | 0/0 | 17.4 s | 10.733/3.8/2.867 s | 0 | 17.1/0 s | 551/18915 |
| F04 tesla_heavy | 2500 | Victory | 20/3 | 13.933 s | 7.933/3.033/2.967 s | 1.243 | 13.867/0 s | 168/10625 |
| F04 tesla_heavy | 3000 | Defeat | 0/0 | 16.367 s | 9.333/3.833/3.2 s | 0 | 16.267/0 s | 168/10625 |
| A04 validated | 3250 | Victory | 14/2 | 14.4 s | 9/2.433/2.967 s | 1.5 | 14.1/0 s | 537/18895 |
| A04 validated | 3500 | Victory | 14/2 | 15.067 s | 9.4/3/2.667 s | 1.207 | 14.7/0 s | 537/18895 |

At 2,500 HP, the level 8 validated build wins 20/20 with a 12.37-second boss life and 2.43 route units remaining. A Tesla-heavy build with **no Inferno in its priority list** wins at 2,500 HP in 13.93 seconds with 1.24 units remaining; it loses at 3,000 HP when the boss reaches the castle. The 3,000-HP candidate therefore has insufficient recovery room across the tested alternatives. Level 8's 2,500 HP candidate is near the lower end of the 12–18-second provisional pacing target without making Inferno mandatory.

At 3,000 HP, the level 12 validated build wins 14/20 and kills the boss after 13.40 seconds with 2.10 units remaining. The previously validated no-Inferno purchase policy also wins, 15/20, in 11.73 seconds. At 3,500 HP the validated build wins in 15.07 seconds with 1.21 units remaining; at 4,000 HP **that same build loses because the boss reaches the castle**, despite the no-Inferno build winning at 4,000. This sharp outcome change makes 3,500–4,000 a fragile recommendation. Level 12's 3,000 HP is below the flexible 15–25-second target in some builds but increases the measured baseline life by 4.87 seconds and leaves a larger route buffer. The healthy Tesla-heavy candidate defense still kills the 3,000-HP boss in 10.67 seconds; the challenge remains composition dependent.

Greenlands 4 remains an introductory 1,500-HP encounter. Its reproduced automated boss lifetime is 23.73 seconds, versus the separate manual observation of approximately 9 seconds. This difference demonstrates how much build and placement affect boss timing. Do not treat the manual and automated durations as paired measurements.

All recorded boss trials sampled slow on the boss for most of its lifetime and sampled no Freeze on the boss; its resistance and freeze immunity remain unchanged. No Shaman Haste was sampled on the boss in the proposed-value runs. The CSV provides phase durations, route progress, spawn gold, and pre-spawn investment for each trial. Phase times are in simulation seconds. Other enemies in the boss waves can still cause castle damage, so the final health number cannot be attributed to the boss alone unless it arrives and deals its lethal 20.

## Economy trials

The level identifiers correspond to campaign Levels 5, 10, 11, and 12. Starting gold and non-final completion rewards were varied **independently**. Candidate starting gold uses 90% and 85% of the serialized value, rounded to integer gold. Each non-final wave reward uses 90%, 85%, or 80% of its own serialized value, rounded individually; the final-wave reward, kill rewards, tower prices, upgrades, health, maps, and waves stay fixed. Per-wave wallet after preparation and cumulative purchases/upgrades are in `m9b_wave_gold.csv`. `Final kill` is actual gold earned from kills in the final wave; `Final reward` credits only after victory. Neither is assumed available for pre-final purchases.

| Level | Variant | Start gold | Non-final reward factor | Result, castle/stars | Spent | Before final | Final kill + completion | Final wallet | Upgrades |
|---|---|---:|---:|---|---:|---:|---:|---:|---:|
| frostlands_01 | baseline | 1400 | 100% | Victory, 20/3 | 4624 | 128 | 273 + 290 | 691 | 9 |
| frostlands_01 | start 90% | 1260 | 100% | Victory, 20/3 | 4480 | 132 | 273 + 290 | 695 | 8 |
| frostlands_01 | start 85% | 1190 | 100% | Victory, 20/3 | 4424 | 118 | 273 + 290 | 681 | 8 |
| frostlands_01 | reward 90% | 1400 | 90% | Victory, 20/3 | 4360 | 186 | 273 + 290 | 749 | 8 |
| frostlands_01 | reward 85% | 1400 | 85% | Victory, 20/3 | 4268 | 174 | 273 + 290 | 737 | 8 |
| frostlands_01 | reward 80% | 1400 | 80% | Victory, 20/3 | 4216 | 123 | 273 + 290 | 686 | 7 |
| ashlands_02 | baseline | 3300 | 100% | Victory, 20/3 | 13935 | 169 | 573 + 560 | 1302 | 35 |
| ashlands_02 | start 90% | 2970 | 100% | Victory, 20/3 | 13635 | 139 | 573 + 560 | 1272 | 35 |
| ashlands_02 | start 85% | 2805 | 100% | Victory, 20/3 | 13455 | 154 | 573 + 560 | 1287 | 33 |
| ashlands_02 | reward 90% | 3300 | 90% | Victory, 20/3 | 13255 | 160 | 573 + 560 | 1293 | 33 |
| ashlands_02 | reward 85% | 3300 | 85% | Victory, 20/3 | 12915 | 154 | 573 + 560 | 1287 | 32 |
| ashlands_02 | reward 80% | 3300 | 80% | Victory, 20/3 | 12555 | 170 | 573 + 560 | 1303 | 31 |
| ashlands_03 | baseline | 3700 | 100% | Victory, 20/3 | 15589 | 113 | 574 + 590 | 1277 | 34 |
| ashlands_03 | start 90% | 3330 | 100% | Victory, 20/3 | 15209 | 123 | 574 + 590 | 1287 | 33 |
| ashlands_03 | start 85% | 3145 | 100% | Victory, 20/3 | 15029 | 118 | 574 + 590 | 1282 | 33 |
| ashlands_03 | reward 90% | 3700 | 90% | Victory, 20/3 | 14795 | 158 | 574 + 590 | 1322 | 35 |
| ashlands_03 | reward 85% | 3700 | 85% | Victory, 20/3 | 14395 | 184 | 574 + 590 | 1348 | 32 |
| ashlands_03 | reward 80% | 3700 | 80% | Victory, 20/3 | 13979 | 226 | 574 + 590 | 1390 | 32 |
| ashlands_04 | baseline | 4300 | 100% | Victory, 14/2 | 18895 | 370 | 708 + 700 | 1778 | 42 |
| ashlands_04 | start 90% | 3870 | 100% | Victory, 14/2 | 18660 | 175 | 708 + 700 | 1583 | 43 |
| ashlands_04 | start 85% | 3655 | 100% | Victory, 14/2 | 18480 | 140 | 708 + 700 | 1548 | 42 |
| ashlands_04 | reward 90% | 4300 | 90% | Victory, 14/2 | 17960 | 382 | 708 + 700 | 1790 | 43 |
| ashlands_04 | reward 85% | 4300 | 85% | Victory, 14/2 | 17610 | 272 | 708 + 700 | 1680 | 42 |
| ashlands_04 | reward 80% | 4300 | 80% | Victory, 14/2 | 17135 | 286 | 708 + 700 | 1694 | 41 |

All 20 isolated economy variants won with the same castle health and stars as their corresponding baseline. The adaptive validated purchasing policy generally spent less when income fell, so similar final wallet balances do **not** prove an economy cut is harmless. Starting cuts changed some upgrade counts by one or two; 20% reward cuts changed Level 5's upgrades from 9 to 7, Level 10's from 35 to 31, Level 11's from 34 to 32, and Level 12's from 42 to 41. The opening wave survived in all trials; the per-wave CSV shows later purchase opportunities. These runs supply no positive evidence that reducing economy improves decisions or recovery from imperfect choices. Keep current starts and rewards. Manual Level 5 and 12 wins with much lower spend remain useful evidence of skill variation, but are not paired with these automated policies.

For clarity, the **current total non-final completion rewards** on Levels 5/10/11/12 are 2,065 / 6,895 / 7,485 / 9,220 gold. Individually rounded 90% trials yielded 1,859 / 6,206 / 6,736 / 8,297; 85% trials yielded 1,755 / 5,860 / 6,362 / 7,837; 80% trials yielded 1,652 / 5,516 / 5,988 / 7,376. The final-wave rewards of 290 / 560 / 590 / 700 were unchanged. These are sums; exact individual authored wave values are in the Frostlands and Ashlands level-design documents.

## Matched-budget campaign strategies

The table reports the final trial strategy outcomes at production boss health. Spending caps are per-wave, but actual spending differs and is shown. `Coverage` is the length of authored routes within range of **at least one** placed tower, sampled at 0.1 world-unit intervals after final preparation; it is geometric, not attack uptime. Full tower coordinates, levels, per-wave gold, and upgrade timing are in the CSVs. Level 5's authored roster excludes Inferno, so that strategy was not attempted there. The balanced mixed reference is the reproduced validated strategy.

| Level | Strategy | Result | Castle / stars | Spent | Towers / upgrades | Before final | Coverage unique / sum |
|---|---|---|---:|---:|---:|---:|---:|
| frostlands_01 | validated | Victory | 20/3 | 4624 | 14/9 | 128 | 16.6/109.5 |
| frostlands_01 | tesla_heavy | Victory | 20/3 | 4606 | 13/10 | 146 | 16.6/103.5 |
| frostlands_01 | physical | Victory | 20/3 | 4624 | 16/17 | 128 | 16.6/123.6 |
| frostlands_01 | magical | Victory | 20/3 | 4650 | 16/7 | 102 | 16.6/113.9 |
| frostlands_01 | support | Victory | 20/3 | 4630 | 16/11 | 122 | 16.6/115.4 |
| frostlands_03 | validated | Victory | 20/3 | 8494 | 16/16 | 118 | 15.8/159.1 |
| frostlands_03 | tesla_heavy | Victory | 20/3 | 8444 | 18/20 | 168 | 15.8/151.2 |
| frostlands_03 | inferno_heavy | Victory | 20/3 | 8490 | 17/19 | 122 | 15.8/150 |
| frostlands_03 | physical | Victory | 10/2 | 8448 | 17/25 | 103 | 15.8/172.8 |
| frostlands_03 | magical | Victory | 20/3 | 8495 | 19/15 | 117 | 15.8/154.2 |
| frostlands_03 | support | Victory | 18/2 | 8474 | 19/22 | 126 | 15.8/193.6 |
| frostlands_04 | validated | Victory | 20/3 | 10575 | 13/23 | 159 | 17.8/134.9 |
| frostlands_04 | tesla_heavy | Victory | 20/3 | 10625 | 13/27 | 109 | 17.8/138.1 |
| frostlands_04 | inferno_heavy | Victory | 20/3 | 10550 | 14/23 | 184 | 17.8/135.3 |
| frostlands_04 | physical | Victory | 6/1 | 10460 | 12/32 | 194 | 17.8/142.9 |
| frostlands_04 | magical | Victory | 20/3 | 10580 | 13/25 | 154 | 17.8/121.6 |
| frostlands_04 | support | Victory | 16/2 | 10590 | 11/31 | 120 | 17.8/128.8 |
| ashlands_02 | validated | Victory | 20/3 | 13935 | 14/35 | 169 | 10.5/84.2 |
| ashlands_02 | tesla_heavy | Victory | 20/3 | 13999 | 14/35 | 105 | 10.5/82.6 |
| ashlands_02 | inferno_heavy | Victory | 20/3 | 13965 | 15/33 | 139 | 10.5/79.6 |
| ashlands_02 | physical | Victory | 16/2 | 13956 | 14/41 | 124 | 10.5/91.9 |
| ashlands_02 | magical | Victory | 20/3 | 13950 | 15/32 | 154 | 10.5/78 |
| ashlands_02 | support | Victory | 20/3 | 13931 | 15/40 | 173 | 10.5/94.3 |
| ashlands_04 | validated | Victory | 14/2 | 18895 | 12/42 | 370 | 18.4/130.8 |
| ashlands_04 | tesla_heavy | Victory | 20/3 | 19155 | 12/42 | 144 | 18.4/137.7 |
| ashlands_04 | inferno_heavy | Victory | 9/1 | 19005 | 13/41 | 231 | 18.4/140.1 |
| ashlands_04 | physical | Victory | 9/1 | 17340 | 12/48 | 1894 | 18.4/144.2 |
| ashlands_04 | magical | Victory | 14/2 | 19120 | 12/38 | 145 | 18.4/127.7 |
| ashlands_04 | support | Victory | 8/1 | 19010 | 13/51 | 221 | 18.4/151.7 |
| ashlands_04 | no_inferno | Victory | 15/2 | 18915 | 12/45 | 355 | 18.4/141.2 |

Tesla-heavy won all five priority levels and earned three stars in each tested build, including the 3,000-HP Level 12 candidate. This strengthens the M9-A concern that Tesla is broadly efficient, but does not isolate Tesla from its supporting Cannon/Frost/Ballista purchases or demonstrate that a price or damage nerf improves the game. Inferno-heavy won Levels 7, 8, 10, and 12, but Level 12 ended at 9/20 and one star under production boss HP. Magical mixed won all tested levels, with two stars at Level 12. Physical-only choices remained viable on some levels yet had low castle health at Levels 7, 8, and 12. Support-oriented results varied. These are **strategy policies**, not optimized builds, and the results support multiple winning archetypes rather than a single mandatory tower.

At candidate boss health, all five tested strategy archetypes still won Level 8 at 2,500 HP and Level 12 at 3,000 HP. The Level 8 Physical build finished at 6/20 and one star, while Tesla, Inferno, and Magical builds finished at 20/20. Level 12 Physical finished at 9/20 and one star; Tesla finished at 20/20. The no-Inferno Level 12 policy separately won at 3,000 HP. Thus ordinary victory is demonstrated across these policy classes, while three stars remain a meaningful objective and some builds have little buffer.

## Upgrade economy and placement constraints

The existing 80% / 120% / 200% / 350% upgrade costs were kept intact. A no-upgrade purchasing policy won Level 5 at 20/20 with only 2,680 spent and 15 base towers, compared with the validated 4,624 spend and 14 towers plus 9 upgrades. That proves upgrades are not mandatory on this level; it does not establish that upgrades are overpriced because the builds spent very different amounts. No-upgrade policies lost Levels 8 and 12 after legal placements saturated at 13 and 12 towers, spending only 2,760 and 2,560 respectively. Upgrade-oriented policies then won Level 8 (9/20, 10,565 spent, 24 upgrades) and Level 12 (10/20, 19,005 spent, 43 upgrades). The constrained map made investment in existing footprints valuable. These policies are intentionally broad and not a controlled comparison of each upgrade step. No global upgrade price change is recommended. The M9-A 49-configuration export contains individual upgrade prices and effective mechanics.

## Candidate combinations and campaign solvability

Individual economy variants were tested before combinations. The combined runs below are checks, not recommended packages. They use the normal transaction path and no injected rewards.

| Combination | Result | Castle / stars | Spent | Boss life | Boss remaining route |
|---|---|---:|---:|---:|---:|
| combo_frostlands_04_boss2500_reward90 | Victory | 20/3 | 10115 | 12.833 s | 2.205 |
| combo_ashlands_04_boss3000_start90 | Victory | 14/2 | 18660 | 13.367 s | 2.037 |
| combo_ashlands_04_boss3000_reward90 | Victory | 14/2 | 17960 | 13.867 s | 2.121 |
| combo_ashlands_04_boss3000_start90_reward90 | Victory | 14/2 | 17780 | 13.867 s | 2.127 |
| combo_ashlands_04_boss3000_no_inferno_start90 | Victory | 15/2 | 18740 | 10.567 s | 3.778 |

The proposed boss-only package changes Levels 8 and 12 in memory; the twelve unchanged baseline runs plus those two candidate runs demonstrate that each level in a complete campaign path is normally winnable under the validated purchasing rules. A single uninterrupted twelve-level progression run with the combined candidate plans was **not** executed. The Level 12 no-Inferno build also wins. All three bosses remain killable. Three stars remain possible on Level 8 and on a Tesla-heavy Level 12 candidate build, while the validated Level 12 build retains two stars. Early levels remain unchanged. These tests do not establish that all ordinary placement mistakes are recoverable or that every human three-star route remains available. Combo reductions preserved the tested victories but offered no clear reason to reduce economy now.

## Final current-versus-proposed values

| Classification | Configuration | Current | Proposed | Measured baseline → candidate | Benefit / risk | Confidence |
|---|---|---:|---:|---|---|---|
| Keep unchanged | Level 4 boss maximum health | 1,500 | **1,500** | Automated 23.73 s; separate manual ~9 s | Preserve introductory encounter; strategy sensitivity remains. | Medium |
| Recommended change | Level 8 boss maximum health | 1,500 | **2,500**, encounter-specific | Validated 9.30 s, 20/20 → 12.37 s, 20/20; no-Inferno Tesla policy wins at 2,500 but loses at 3,000 | Longer late boss phase, with a measured route buffer; smaller buffer for some builds. | Medium |
| Recommended change | Level 12 boss maximum health | 1,500 | **3,000**, encounter-specific | Validated 8.53 s, 14/20 → 13.40 s, 14/20; no-Inferno wins 15/20 at 3,000 | More consequential boss without observed dependence on Inferno; late boss remains short for highly effective builds. | Medium |
| Keep unchanged | Levels 5/10/11/12 starting gold | 1,400 / 3,300 / 3,700 / 4,300 | Same | Both -10% and -15% isolated trials won with unchanged stars/health | Cuts reduce spending but did not demonstrate better challenge; risk less recovery room. | Medium |
| Keep unchanged | Levels 5/10/11/12 non-final rewards | Authored per-wave values | Same | -10/-15/-20% isolated trials won with unchanged stars/health | Cuts alter upgrade opportunities without demonstrated benefit. | Medium |
| Keep unchanged | Tesla, Multi Inferno, upgrade cost schedule | Serialized values in M9-A tables | Same | Multiple archetypes won; specialized results vary by enemy/route | Avoid weakening intended roles without paired component tests. | Medium |
| Requires further evidence | Level 12 boss 3,500 HP | 1,500 | Trial only; **not recommended** | Validated win 15.07 s with 1.21 units left; 4,000 reaches castle and defeats same build | Meets pacing target but risks a steep solvability cliff. | Low–medium |

No proposed value is applied to a production asset. Encounter-specific boss HP would require a later approved implementation that preserves the shared enemy definition for other contexts. Regression validation then needs the complete campaign, alternative Level 8 and 12 builds, no-Inferno Level 12, stars, boss phases, save safety, and both Unity suites.

## Evidence limits and final validation

Boss-only damage by tower, exact healed HP, per-tick Slow/Freeze uptime, player skill, rendered readability, and manual error recovery are unmeasured. The per-wave preparation wallet is measured; the precise choices a human would make with less gold are not. Route coverage is geometric and can count long segments when no enemy is present. Baseline reproduction establishes a useful automated comparison, not a final balance guarantee.

On the final tooling revision, Unity 6000.3.8f1 completed **110/110 EditMode** and **68/68 PlayMode** tests. The 92-trial batch exited successfully. Inspected logs showed no C# compiler errors or warnings, failed tests, or unresolved runtime exceptions. Source-code and Markdown trailing-whitespace checks passed; tracked `git diff --check` passed. Only README is modified among tracked files; the M9-A/M9-B analysis files remain untracked, and no production balance asset, map, wave, save, or Recovery file was changed.
