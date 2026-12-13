# Ashlands Level Design

> Historical M8-C validation below used the original 1,500-HP Ogre Warlord. M9-C now assigns the Level 12 final wave a 3,000-HP encounter asset; current production results are in [M9_Final_Balance.md](M9_Final_Balance.md).

M8-C authored content; final global balance remains provisional. All four maps use battlefield Rect(-2.55,-3.35,5.1,7), road half-width 0.25, spawn radius 0.4, castle (0,2.6) with radius 0.55, and 20 castle health. All seven base towers and their approved upgrade paths are available. Static obstacles exclude placement through the same MapDefinition geometry used to render their placeholder blocks; they do not block projectiles or line of sight.

## Ashlands 1: Ashen Crossing

Ashen Crossing. A: (-2,-2.7) → (-2,0.1) → (-1.2,0.1) → (-1.2,1.65) → (0,2.6). B: (2,-2.7) → (2,-1.6) → (0.8,-1.6) → (0.8,0.65) → (1.8,0.65) → (1.8,1.75) → (0,2.6). Two asymmetric routes share only the castle.

Starting gold: 2900. Waves: 16. Completion rewards below are credited only after the wave resolves.

| Wave | Completion gold | Spawn groups (count, interval, initial delay, route) |
|---:|---:|---|
| 1 | 260 | Goblin ×16 @ .65s, delay 0s, A; Armored Orc ×5 @ 1.25s, delay 0s, B |
| 2 | 270 | Skeleton ×18 @ .48s, delay 0s, B; Stone Golem ×2 @ 2.1s, delay 0s, A |
| 3 | 280 | Troll ×3 @ 1.75s, delay 0s, A; Goblin ×18 @ .5s, delay 0s, B |
| 4 | 290 | Dark Shaman ×2 @ 1.8s, delay 0s, B; Armored Orc ×7 @ 1.1s, delay 1s, B; Skeleton ×16 @ .48s, delay 0s, A |
| 5 | 305 | Stone Golem ×4 @ 1.8s, delay 0s, A; Troll ×4 @ 1.6s, delay 0s, B |
| 6 | 320 | Goblin ×24 @ .44s, delay 0s, A; Skeleton ×22 @ .42s, delay 0s, B |
| 7 | 335 | Armored Orc ×9 @ 1.05s, delay 0s, A; Dark Shaman ×2 @ 1.8s, delay 1s, A; Troll ×4 @ 1.6s, delay 0s, B |
| 8 | 350 | Stone Golem ×5 @ 1.65s, delay 0s, B; Skeleton ×25 @ .4s, delay 0s, A |
| 9 | 365 | Troll ×6 @ 1.4s, delay 0s, A; Goblin ×26 @ .42s, delay 0s, B; Dark Shaman ×2 @ 1.9s, delay 1s, A |
| 10 | 380 | Armored Orc ×11 @ 1.0s, delay 0s, B; Stone Golem ×5 @ 1.65s, delay 0s, A; Skeleton ×20 @ .43s, delay 5s, A |
| 11 | 395 | Dark Shaman ×3 @ 1.7s, delay 0s, A; Troll ×6 @ 1.4s, delay 1s, A; Goblin ×28 @ .41s, delay 0s, B |
| 12 | 410 | Skeleton ×30 @ .38s, delay 0s, A; Armored Orc ×11 @ .98s, delay 0s, B; Dark Shaman ×2 @ 1.8s, delay 2s, B |
| 13 | 430 | Stone Golem ×7 @ 1.5s, delay 0s, A; Troll ×7 @ 1.3s, delay 0s, B |
| 14 | 450 | Goblin ×30 @ .4s, delay 0s, B; Skeleton ×30 @ .38s, delay 0s, A; Dark Shaman ×3 @ 1.7s, delay 1s, B |
| 15 | 470 | Armored Orc ×13 @ .92s, delay 0s, A; Stone Golem ×7 @ 1.5s, delay 0s, B; Troll ×5 @ 1.4s, delay 5s, A |
| 16 | 510 | Stone Golem ×8 @ 1.45s, delay 0s, A; Troll ×8 @ 1.25s, delay 0s, B; Dark Shaman ×3 @ 1.7s, delay 1s, A; Skeleton ×28 @ .39s, delay 7s, B |

## Ashlands 2: Molten Fortress

Molten Fortress. A: (-2,-2.7) → (-2,-0.5) → (1.9,-0.5) → (1.9,1.8) → (0,2.6). Placement obstacles: Rect(-0.9,-2.25,1.2,1.0) and Rect(-0.8,0.25,1.0,0.7), each expressed as x, y, width, height. One readable route and two constrained build regions.

Starting gold: 3300. Waves: 18. Completion rewards below are credited only after the wave resolves.

| Wave | Completion gold | Spawn groups (count, interval, initial delay, route) |
|---:|---:|---|
| 1 | 290 | Armored Orc ×6 @ 1.2s, delay 0s, A; Skeleton ×18 @ .48s, delay 3s, A |
| 2 | 300 | Stone Golem ×3 @ 2.0s, delay 0s, A; Goblin ×20 @ .48s, delay 1s, A |
| 3 | 315 | Troll ×4 @ 1.65s, delay 0s, A; Dark Shaman ×1 @ 1s, delay 0s, A; Armored Orc ×7 @ 1.15s, delay 2s, A |
| 4 | 330 | Skeleton ×26 @ .41s, delay 0s, A; Goblin ×22 @ .45s, delay 4s, A |
| 5 | 345 | Stone Golem ×5 @ 1.7s, delay 0s, A; Armored Orc ×8 @ 1.05s, delay 3s, A |
| 6 | 360 | Troll ×5 @ 1.5s, delay 0s, A; Skeleton ×24 @ .42s, delay 1s, A; Dark Shaman ×2 @ 2.0s, delay 2s, A |
| 7 | 375 | Armored Orc ×10 @ 1.0s, delay 0s, A; Goblin ×24 @ .44s, delay 4s, A |
| 8 | 390 | Stone Golem ×6 @ 1.55s, delay 0s, A; Troll ×5 @ 1.5s, delay 3s, A |
| 9 | 405 | Dark Shaman ×2 @ 1.8s, delay 0s, A; Armored Orc ×11 @ .98s, delay 1s, A; Skeleton ×22 @ .42s, delay 5s, A |
| 10 | 420 | Goblin ×30 @ .4s, delay 0s, A; Skeleton ×30 @ .39s, delay 3s, A |
| 11 | 435 | Troll ×7 @ 1.35s, delay 0s, A; Stone Golem ×6 @ 1.5s, delay 4s, A |
| 12 | 450 | Armored Orc ×13 @ .93s, delay 0s, A; Dark Shaman ×3 @ 1.7s, delay 2s, A; Goblin ×26 @ .42s, delay 6s, A |
| 13 | 465 | Skeleton ×34 @ .37s, delay 0s, A; Stone Golem ×7 @ 1.45s, delay 4s, A |
| 14 | 480 | Troll ×8 @ 1.25s, delay 0s, A; Armored Orc ×13 @ .92s, delay 3s, A |
| 15 | 495 | Dark Shaman ×3 @ 1.7s, delay 0s, A; Troll ×8 @ 1.3s, delay 1s, A; Skeleton ×26 @ .4s, delay 5s, A |
| 16 | 510 | Stone Golem ×8 @ 1.4s, delay 0s, A; Goblin ×32 @ .39s, delay 4s, A |
| 17 | 530 | Armored Orc ×15 @ .87s, delay 0s, A; Skeleton ×32 @ .38s, delay 2s, A; Dark Shaman ×3 @ 1.7s, delay 5s, A |
| 18 | 560 | Stone Golem ×9 @ 1.35s, delay 0s, A; Troll ×9 @ 1.2s, delay 2s, A; Dark Shaman ×3 @ 1.7s, delay 3s, A; Goblin ×30 @ .4s, delay 7s, A |

## Ashlands 3: Obsidian Labyrinth

Obsidian Labyrinth. A: (-2,-2.7) → (-2,-1.7) → (-0.6,-1.7) → (-0.6,-0.3) → (-1.7,-0.3) → (-1.7,1.35) → (-0.5,1.35) → (0,2.6). B: (2,-2.7) → (2,0.9) → (0.8,0.9) → (0.8,1.8) → (0,2.6). A winding left route and a shorter right route.

Starting gold: 3700. Waves: 18. Completion rewards below are credited only after the wave resolves.

| Wave | Completion gold | Spawn groups (count, interval, initial delay, route) |
|---:|---:|---|
| 1 | 320 | Skeleton ×18 @ .47s, delay 0s, A; Armored Orc ×6 @ 1.18s, delay 0s, B |
| 2 | 335 | Stone Golem ×3 @ 1.9s, delay 0s, A; Goblin ×20 @ .48s, delay 0s, B |
| 3 | 350 | Dark Shaman ×2 @ 1.9s, delay 0s, A; Troll ×4 @ 1.6s, delay 1s, A; Skeleton ×20 @ .44s, delay 0s, B |
| 4 | 365 | Armored Orc ×9 @ 1.05s, delay 0s, B; Goblin ×24 @ .43s, delay 0s, A |
| 5 | 380 | Stone Golem ×5 @ 1.65s, delay 0s, B; Troll ×5 @ 1.45s, delay 0s, A |
| 6 | 395 | Skeleton ×28 @ .4s, delay 0s, A; Dark Shaman ×2 @ 1.8s, delay 1s, A; Armored Orc ×8 @ 1.08s, delay 0s, B |
| 7 | 410 | Goblin ×27 @ .41s, delay 0s, B; Stone Golem ×6 @ 1.55s, delay 0s, A |
| 8 | 425 | Troll ×7 @ 1.35s, delay 0s, B; Dark Shaman ×2 @ 1.8s, delay 1s, B; Skeleton ×24 @ .41s, delay 0s, A |
| 9 | 440 | Armored Orc ×11 @ .98s, delay 0s, A; Stone Golem ×6 @ 1.5s, delay 0s, B |
| 10 | 455 | Dark Shaman ×3 @ 1.7s, delay 0s, A; Troll ×7 @ 1.35s, delay 1s, A; Goblin ×29 @ .4s, delay 0s, B |
| 11 | 470 | Skeleton ×32 @ .38s, delay 0s, B; Armored Orc ×12 @ .95s, delay 0s, A; Dark Shaman ×2 @ 1.8s, delay 2s, B |
| 12 | 485 | Stone Golem ×8 @ 1.4s, delay 0s, A; Troll ×7 @ 1.3s, delay 0s, B |
| 13 | 500 | Goblin ×32 @ .39s, delay 0s, A; Skeleton ×31 @ .39s, delay 0s, B; Dark Shaman ×3 @ 1.7s, delay 2s, A |
| 14 | 515 | Armored Orc ×14 @ .88s, delay 0s, B; Stone Golem ×8 @ 1.4s, delay 0s, A; Troll ×6 @ 1.35s, delay 5s, A |
| 15 | 530 | Dark Shaman ×4 @ 1.6s, delay 0s, B; Troll ×9 @ 1.2s, delay 1s, B; Skeleton ×27 @ .4s, delay 0s, A |
| 16 | 545 | Stone Golem ×9 @ 1.35s, delay 0s, B; Armored Orc ×14 @ .9s, delay 0s, A; Goblin ×28 @ .4s, delay 5s, A |
| 17 | 565 | Troll ×10 @ 1.15s, delay 0s, A; Dark Shaman ×4 @ 1.6s, delay 1s, A; Skeleton ×34 @ .37s, delay 0s, B |
| 18 | 590 | Stone Golem ×10 @ 1.3s, delay 0s, A; Armored Orc ×16 @ .85s, delay 0s, B; Dark Shaman ×4 @ 1.6s, delay 1s, B; Skeleton ×30 @ .38s, delay 6s, A |

## Ashlands 4: Final Siege

Final Siege. A: (-2,-2.7) → (-2,-1.4) → (-0.8,-1.4) → (-0.8,0.2) → (-2,0.2) → (-2,1.6) → (-0.7,1.6) → (0,2.6). B: (2,-2.7) → (2,-0.4) → (0.9,-0.4) → (0.9,1.0) → (2,1.0) → (2,1.9) → (0.8,1.9) → (0,2.6). Central placement obstacle: Rect(-0.35,-1.0,0.7,1.6).

Starting gold: 4300. Waves: 20. Completion rewards below are credited only after the wave resolves.

| Wave | Completion gold | Spawn groups (count, interval, initial delay, route) |
|---:|---:|---|
| 1 | 350 | Goblin ×18 @ .55s, delay 0s, A; Armored Orc ×7 @ 1.12s, delay 0s, B |
| 2 | 365 | Skeleton ×22 @ .44s, delay 0s, B; Stone Golem ×3 @ 1.9s, delay 0s, A |
| 3 | 380 | Troll ×4 @ 1.55s, delay 0s, A; Dark Shaman ×2 @ 1.8s, delay 1s, A; Goblin ×22 @ .45s, delay 0s, B |
| 4 | 395 | Armored Orc ×10 @ 1.0s, delay 0s, B; Skeleton ×25 @ .42s, delay 0s, A |
| 5 | 410 | Stone Golem ×5 @ 1.65s, delay 0s, A; Troll ×5 @ 1.4s, delay 0s, B |
| 6 | 425 | Dark Shaman ×2 @ 1.8s, delay 0s, B; Armored Orc ×10 @ 1.0s, delay 1s, B; Goblin ×26 @ .42s, delay 0s, A |
| 7 | 440 | Skeleton ×30 @ .39s, delay 0s, A; Goblin ×28 @ .4s, delay 0s, B |
| 8 | 455 | Troll ×7 @ 1.3s, delay 0s, A; Stone Golem ×6 @ 1.5s, delay 0s, B; Dark Shaman ×2 @ 1.8s, delay 2s, A |
| 9 | 470 | Armored Orc ×12 @ .94s, delay 0s, A; Skeleton ×28 @ .4s, delay 0s, B |
| 10 | 485 | Stone Golem ×7 @ 1.45s, delay 0s, A; Troll ×7 @ 1.3s, delay 0s, B; Dark Shaman ×3 @ 1.7s, delay 1s, B |
| 11 | 500 | Goblin ×32 @ .39s, delay 0s, B; Armored Orc ×13 @ .92s, delay 0s, A |
| 12 | 515 | Skeleton ×34 @ .37s, delay 0s, A; Dark Shaman ×3 @ 1.7s, delay 1s, A; Troll ×7 @ 1.25s, delay 0s, B |
| 13 | 530 | Stone Golem ×8 @ 1.4s, delay 0s, B; Armored Orc ×14 @ .9s, delay 0s, A; Goblin ×30 @ .39s, delay 6s, A |
| 14 | 545 | Troll ×9 @ 1.2s, delay 0s, A; Dark Shaman ×3 @ 1.7s, delay 1s, A; Skeleton ×32 @ .38s, delay 0s, B |
| 15 | 560 | Armored Orc ×15 @ .87s, delay 0s, B; Stone Golem ×9 @ 1.35s, delay 0s, A; Dark Shaman ×3 @ 1.7s, delay 2s, A |
| 16 | 575 | Goblin ×34 @ .38s, delay 0s, A; Skeleton ×35 @ .37s, delay 0s, B; Troll ×7 @ 1.25s, delay 6s, A |
| 17 | 590 | Stone Golem ×10 @ 1.3s, delay 0s, A; Troll ×10 @ 1.15s, delay 0s, B; Dark Shaman ×4 @ 1.6s, delay 1s, B |
| 18 | 605 | Armored Orc ×17 @ .82s, delay 0s, A; Skeleton ×36 @ .36s, delay 0s, B; Dark Shaman ×4 @ 1.6s, delay 2s, A |
| 19 | 625 | Stone Golem ×11 @ 1.25s, delay 0s, B; Troll ×10 @ 1.15s, delay 0s, A; Goblin ×34 @ .38s, delay 6s, A |
| 20 | 700 | Ogre Warlord ×1 @ 1.0s, delay 7s, A; Stone Golem ×8 @ 1.5s, delay 0s, B; Troll ×8 @ 1.35s, delay 2s, B; Dark Shaman ×4 @ 1.8s, delay 3s, B; Armored Orc ×12 @ .98s, delay 4s, A; Skeleton ×32 @ .4s, delay 9s, B |

## Validation and balance

The focused PlayMode test used normal purchases and upgrade transactions at Preparation boundaries, all authored waves, legal placements, and the available seven-tower roster. Seconds below are active simulation time converted to 1x. “Before final” is gold on hand immediately before starting the final wave, after preparation purchases and upgrades. Final-wave rewards cannot fund that encounter.

| Level | Outcome | Waves | Towers | Upgrades | Kills | Arrivals | Health | Stars | Earned | Spent | Before final | Left | Approx. 1x seconds |
|---|---|---:|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|
| ashlands_01 | Win | 16 | 14 | 29 | 484 | 1 | 18/20 | 2 | 9512 | 11285 | 179 | 1127 | 198 |
| ashlands_01 | Loss | 0 | — | — | 0 | 16 | 0/20 | — | — | — | — | — | 13 |
| ashlands_02 | Win | 18 | 14 | 35 | 586 | 0 | 20/20 | 3 | 11937 | 13935 | 169 | 1302 | 273 |
| ashlands_02 | Loss | 0 | — | — | 0 | 16 | 0/20 | — | — | — | — | — | 15 |
| ashlands_03 | Win | 18 | 13 | 34 | 630 | 0 | 20/20 | 3 | 13166 | 15589 | 113 | 1277 | 234 |
| ashlands_03 | Loss | 0 | — | — | 0 | 16 | 0/20 | — | — | — | — | — | 11 |
| ashlands_04 | Win | 20 | 12 | 42 | 776 | 4 | 14/20 | 2 | 16373 | 18895 | 370 | 1778 | 301 |
| ashlands_04 | Loss | 0 | — | — | 0 | 16 | 0/20 | — | — | — | — | — | 13 |

Level 12 boss: one Ogre Warlord spawned, entered Enraged and Berserk, died through normal combat, and never reached the castle. The focused strategy observed no boss Haste, although Shaman haste affected other enemies. Its boss spawn-to-death lifetime was approximately 8.4 simulation seconds; this is short and remains a provisional balance concern. The build included level 5 Multi Inferno B, Ballista A, Cannon A, Tesla A, Frost A, Bomb A, and Archer A. Per-tower boss damage was not instrumented, so individual boss damage contributions remain unverified. A second, no-Inferno Level 12 winning strategy was validated independently.

### Purchase positions and upgrade timing

#### ashlands_01

- after wave 0 buy cannon (0.00, -0.45)
- after wave 0 buy tesla (-0.35, 0.60)
- after wave 0 buy inferno (-0.35, -1.50)
- after wave 0 buy frost (0.35, 1.30)
- after wave 0 buy ballista (1.75, -0.45)
- after wave 0 buy bomb (-1.05, -0.80)
- after wave 0 buy archer (0.00, -2.55)
- after wave 1 buy cannon (1.05, 3.05)
- after wave 2 buy tesla (-1.05, -2.20)
- after wave 2 upgrade cannon (0.00, -0.45) to 2
- after wave 2 upgrade tesla (-0.35, 0.60) to 2
- after wave 2 upgrade inferno (-0.35, -1.50) to 2
- after wave 2 upgrade frost (0.35, 1.30) to 2
- after wave 2 upgrade ballista (1.75, -0.45) to 2
- after wave 2 upgrade bomb (-1.05, -0.80) to 2
- after wave 2 upgrade archer (0.00, -2.55) to 2
- after wave 2 upgrade cannon (1.05, 3.05) to 2
- after wave 3 buy inferno (-1.05, 2.70)
- after wave 3 upgrade archer (0.00, -2.55) to 3
- after wave 4 buy frost (2.10, 2.35)
- after wave 4 upgrade cannon (0.00, -0.45) to 3
- after wave 5 buy ballista (1.05, -2.55)
- after wave 5 upgrade frost (0.35, 1.30) to 3
- after wave 6 buy archer (-2.10, 1.65)
- after wave 6 upgrade tesla (-0.35, 0.60) to 3
- after wave 6 upgrade frost (2.10, 2.35) to 2
- after wave 7 buy archer (-2.10, 2.70)
- after wave 7 upgrade cannon (0.00, -0.45) to 4A
- after wave 7 upgrade archer (-2.10, 1.65) to 2
- after wave 8 upgrade inferno (-0.35, -1.50) to 3
- after wave 8 upgrade archer (-2.10, 1.65) to 3
- after wave 9 upgrade tesla (-0.35, 0.60) to 4A
- after wave 10 upgrade cannon (0.00, -0.45) to 5A
- after wave 11 upgrade inferno (-0.35, -1.50) to 4A
- after wave 12 upgrade frost (0.35, 1.30) to 4A
- after wave 12 upgrade ballista (1.75, -0.45) to 3
- after wave 13 upgrade frost (0.35, 1.30) to 5A
- after wave 13 upgrade archer (0.00, -2.55) to 4A
- after wave 14 upgrade ballista (1.75, -0.45) to 4A
- after wave 14 upgrade frost (2.10, 2.35) to 3
- after wave 15 upgrade bomb (-1.05, -0.80) to 3
- after wave 15 upgrade archer (0.00, -2.55) to 5A
- after wave 15 upgrade cannon (1.05, 3.05) to 3

#### ashlands_02

- after wave 0 buy inferno (0.70, 0.25)
- after wave 0 buy cannon (-1.40, 0.25)
- after wave 0 buy tesla (0.35, 1.65)
- after wave 0 buy ballista (1.05, -1.50)
- after wave 0 buy frost (-1.05, -2.90)
- after wave 0 buy bomb (-0.70, 1.65)
- after wave 0 buy archer (2.10, -1.15)
- after wave 1 buy inferno (0.70, -2.55)
- after wave 2 buy cannon (-1.75, 1.30)
- after wave 2 upgrade inferno (0.70, 0.25) to 2
- after wave 2 upgrade cannon (-1.40, 0.25) to 2
- after wave 2 upgrade tesla (0.35, 1.65) to 2
- after wave 2 upgrade ballista (1.05, -1.50) to 2
- after wave 2 upgrade frost (-1.05, -2.90) to 2
- after wave 2 upgrade bomb (-0.70, 1.65) to 2
- after wave 2 upgrade archer (2.10, -1.15) to 2
- after wave 2 upgrade inferno (0.70, -2.55) to 2
- after wave 2 upgrade cannon (-1.75, 1.30) to 2
- after wave 3 buy tesla (1.75, 2.70)
- after wave 3 upgrade inferno (0.70, 0.25) to 3
- after wave 4 buy ballista (1.75, -2.55)
- after wave 4 upgrade cannon (-1.40, 0.25) to 3
- after wave 5 buy frost (-1.05, 2.70)
- after wave 5 upgrade tesla (0.35, 1.65) to 3
- after wave 6 buy archer (-1.75, 2.35)
- after wave 6 upgrade ballista (1.05, -1.50) to 3
- after wave 6 upgrade archer (2.10, -1.15) to 3
- after wave 7 buy archer (-2.10, 3.05)
- after wave 7 upgrade cannon (-1.40, 0.25) to 4A
- after wave 7 upgrade frost (-1.05, -2.90) to 3
- after wave 8 upgrade tesla (0.35, 1.65) to 4A
- after wave 9 upgrade ballista (1.05, -1.50) to 4A
- after wave 9 upgrade archer (-1.75, 2.35) to 2
- after wave 10 upgrade cannon (-1.40, 0.25) to 5A
- after wave 11 upgrade inferno (0.70, 0.25) to 4B
- after wave 12 upgrade frost (-1.05, -2.90) to 4A
- after wave 12 upgrade bomb (-0.70, 1.65) to 3
- after wave 12 upgrade archer (2.10, -1.15) to 4A
- after wave 13 upgrade frost (-1.05, -2.90) to 5A
- after wave 13 upgrade cannon (-1.75, 1.30) to 3
- after wave 14 upgrade bomb (-0.70, 1.65) to 4A
- after wave 14 upgrade tesla (1.75, 2.70) to 2
- after wave 14 upgrade archer (-2.10, 3.05) to 2
- after wave 15 upgrade archer (2.10, -1.15) to 5A
- after wave 15 upgrade cannon (-1.75, 1.30) to 4A
- after wave 16 upgrade bomb (-0.70, 1.65) to 5A
- after wave 16 upgrade frost (-1.05, 2.70) to 2
- after wave 17 upgrade inferno (0.70, -2.55) to 3
- after wave 17 upgrade tesla (1.75, 2.70) to 3

#### ashlands_03

- after wave 0 buy ballista (0.00, 0.25)
- after wave 0 buy inferno (0.35, -0.80)
- after wave 0 buy tesla (1.05, -0.10)
- after wave 0 buy cannon (0.35, -1.85)
- after wave 0 buy frost (-1.05, 0.60)
- after wave 0 buy bomb (-1.05, 2.35)
- after wave 0 buy archer (-2.10, -0.80)
- after wave 1 buy ballista (1.75, 2.00)
- after wave 2 buy inferno (-0.35, -2.55)
- after wave 2 upgrade ballista (0.00, 0.25) to 2
- after wave 2 upgrade inferno (0.35, -0.80) to 2
- after wave 2 upgrade tesla (1.05, -0.10) to 2
- after wave 2 upgrade cannon (0.35, -1.85) to 2
- after wave 2 upgrade frost (-1.05, 0.60) to 2
- after wave 2 upgrade bomb (-1.05, 2.35) to 2
- after wave 2 upgrade archer (-2.10, -0.80) to 2
- after wave 2 upgrade ballista (1.75, 2.00) to 2
- after wave 2 upgrade inferno (-0.35, -2.55) to 2
- after wave 3 buy tesla (1.40, 3.05)
- after wave 3 upgrade ballista (0.00, 0.25) to 3
- after wave 3 upgrade tesla (1.05, -0.10) to 3
- after wave 4 buy cannon (1.05, -2.55)
- after wave 4 upgrade inferno (0.35, -0.80) to 3
- after wave 5 buy frost (-2.10, 2.00)
- after wave 5 upgrade cannon (0.35, -1.85) to 3
- after wave 5 upgrade frost (-1.05, 0.60) to 3
- after wave 6 buy bomb (-1.75, 3.05)
- after wave 6 upgrade bomb (-1.05, 2.35) to 3
- after wave 6 upgrade archer (-2.10, -0.80) to 3
- after wave 7 upgrade ballista (0.00, 0.25) to 4A
- after wave 7 upgrade archer (-2.10, -0.80) to 4A
- after wave 8 upgrade tesla (1.05, -0.10) to 4A
- after wave 9 upgrade inferno (0.35, -0.80) to 4B
- after wave 10 upgrade cannon (0.35, -1.85) to 4A
- after wave 10 upgrade frost (-1.05, 0.60) to 4A
- after wave 10 upgrade cannon (1.05, -2.55) to 2
- after wave 11 upgrade cannon (0.35, -1.85) to 5A
- after wave 12 upgrade frost (-1.05, 0.60) to 5A
- after wave 12 upgrade archer (-2.10, -0.80) to 5A
- after wave 13 upgrade bomb (-1.05, 2.35) to 4A
- after wave 13 upgrade ballista (1.75, 2.00) to 3
- after wave 14 upgrade ballista (0.00, 0.25) to 5A
- after wave 15 upgrade bomb (-1.05, 2.35) to 5A
- after wave 16 upgrade tesla (1.05, -0.10) to 5A
- after wave 17 upgrade ballista (1.75, 2.00) to 4A
- after wave 17 upgrade tesla (1.40, 3.05) to 2
- after wave 17 upgrade frost (-2.10, 2.00) to 2

#### ashlands_04

- after wave 0 buy inferno (0.00, 1.30)
- after wave 0 buy ballista (0.70, -1.50)
- after wave 0 buy cannon (-0.35, -2.20)
- after wave 0 buy tesla (-1.05, 2.35)
- after wave 0 buy frost (1.75, 0.25)
- after wave 0 buy bomb (0.70, -2.55)
- after wave 0 buy archer (-1.05, 0.95)
- after wave 1 buy inferno (1.05, 2.70)
- after wave 1 buy cannon (-1.75, 3.05)
- after wave 2 buy frost (-1.75, -0.45)
- after wave 2 buy frost (2.10, 2.70)
- after wave 2 upgrade inferno (0.00, 1.30) to 2
- after wave 2 upgrade ballista (0.70, -1.50) to 2
- after wave 2 upgrade cannon (-0.35, -2.20) to 2
- after wave 2 upgrade tesla (-1.05, 2.35) to 2
- after wave 2 upgrade frost (1.75, 0.25) to 2
- after wave 2 upgrade bomb (0.70, -2.55) to 2
- after wave 2 upgrade archer (-1.05, 0.95) to 2
- after wave 2 upgrade inferno (1.05, 2.70) to 2
- after wave 2 upgrade cannon (-1.75, 3.05) to 2
- after wave 2 upgrade frost (-1.75, -0.45) to 2
- after wave 2 upgrade frost (2.10, 2.70) to 2
- after wave 3 buy frost (-1.05, -2.90)
- after wave 3 upgrade inferno (0.00, 1.30) to 3
- after wave 3 upgrade ballista (0.70, -1.50) to 3
- after wave 3 upgrade cannon (-0.35, -2.20) to 3
- after wave 3 upgrade frost (1.75, 0.25) to 3
- after wave 3 upgrade archer (-1.05, 0.95) to 3
- after wave 4 upgrade tesla (-1.05, 2.35) to 3
- after wave 4 upgrade frost (-1.75, -0.45) to 3
- after wave 5 upgrade bomb (0.70, -2.55) to 3
- after wave 5 upgrade cannon (-1.75, 3.05) to 3
- after wave 5 upgrade frost (-1.05, -2.90) to 2
- after wave 6 upgrade inferno (1.05, 2.70) to 3
- after wave 6 upgrade frost (2.10, 2.70) to 3
- after wave 7 upgrade inferno (0.00, 1.30) to 4B
- after wave 8 upgrade ballista (0.70, -1.50) to 4A
- after wave 8 upgrade archer (-1.05, 0.95) to 4A
- after wave 9 upgrade cannon (-0.35, -2.20) to 4A
- after wave 9 upgrade frost (1.75, 0.25) to 4A
- after wave 10 upgrade cannon (-0.35, -2.20) to 5A
- after wave 10 upgrade frost (-1.05, -2.90) to 3
- after wave 11 upgrade tesla (-1.05, 2.35) to 4A
- after wave 11 upgrade frost (-1.75, -0.45) to 4A
- after wave 12 upgrade frost (1.75, 0.25) to 5A
- after wave 13 upgrade inferno (0.00, 1.30) to 5B
- after wave 14 upgrade bomb (0.70, -2.55) to 4A
- after wave 14 upgrade archer (-1.05, 0.95) to 5A
- after wave 15 upgrade ballista (0.70, -1.50) to 5A
- after wave 16 upgrade tesla (-1.05, 2.35) to 5A
- after wave 17 upgrade bomb (0.70, -2.55) to 5A
- after wave 17 upgrade frost (2.10, 2.70) to 4A
- after wave 18 upgrade inferno (1.05, 2.70) to 4B
- after wave 19 upgrade inferno (1.05, 2.70) to 5B

### Alternative Final Siege win without Inferno

M8C_ALTERNATIVE towers=12 upgrades=45 kills=777 escaped=3 health=15 stars=2 earned=16378 spent=18915 remaining=1763 goldBeforeFinal=355 seconds1x=284,1007

- after wave 0 buy ballista (0.70, -1.50)
- after wave 0 buy cannon (0.00, 1.30)
- after wave 0 buy tesla (-0.35, -2.20)
- after wave 0 buy bomb (-1.05, 2.35)
- after wave 0 buy frost (1.75, 0.25)
- after wave 0 buy archer (-1.05, 0.95)
- after wave 0 buy ballista (1.05, -2.55)
- after wave 1 buy cannon (1.05, 2.70)
- after wave 1 buy tesla (-1.75, 3.05)
- after wave 2 buy frost (-1.75, -0.45)
- after wave 2 buy frost (2.10, 2.70)
- after wave 2 upgrade ballista (0.70, -1.50) to 2
- after wave 2 upgrade cannon (0.00, 1.30) to 2
- after wave 2 upgrade tesla (-0.35, -2.20) to 2
- after wave 2 upgrade bomb (-1.05, 2.35) to 2
- after wave 2 upgrade frost (1.75, 0.25) to 2
- after wave 2 upgrade archer (-1.05, 0.95) to 2
- after wave 2 upgrade ballista (1.05, -2.55) to 2
- after wave 2 upgrade cannon (1.05, 2.70) to 2
- after wave 2 upgrade tesla (-1.75, 3.05) to 2
- after wave 2 upgrade frost (-1.75, -0.45) to 2
- after wave 2 upgrade frost (2.10, 2.70) to 2
- after wave 3 buy archer (-1.05, -2.90)
- after wave 3 upgrade ballista (0.70, -1.50) to 3
- after wave 3 upgrade cannon (0.00, 1.30) to 3
- after wave 3 upgrade tesla (-0.35, -2.20) to 3
- after wave 3 upgrade bomb (-1.05, 2.35) to 3
- after wave 3 upgrade frost (1.75, 0.25) to 3
- after wave 3 upgrade archer (-1.05, 0.95) to 3
- after wave 4 upgrade ballista (1.05, -2.55) to 3
- after wave 4 upgrade cannon (1.05, 2.70) to 3
- after wave 4 upgrade archer (-1.05, -2.90) to 2
- after wave 5 upgrade tesla (-1.75, 3.05) to 3
- after wave 5 upgrade frost (-1.75, -0.45) to 3
- after wave 6 upgrade frost (2.10, 2.70) to 3
- after wave 6 upgrade archer (-1.05, -2.90) to 3
- after wave 7 upgrade ballista (0.70, -1.50) to 4A
- after wave 7 upgrade cannon (0.00, 1.30) to 4A
- after wave 7 upgrade archer (-1.05, 0.95) to 4A
- after wave 8 upgrade tesla (-0.35, -2.20) to 4A
- after wave 9 upgrade bomb (-1.05, 2.35) to 4A
- after wave 9 upgrade frost (1.75, 0.25) to 4A
- after wave 10 upgrade cannon (0.00, 1.30) to 5A
- after wave 10 upgrade archer (-1.05, -2.90) to 4A
- after wave 11 upgrade bomb (-1.05, 2.35) to 5A
- after wave 12 upgrade frost (1.75, 0.25) to 5A
- after wave 12 upgrade archer (-1.05, 0.95) to 5A
- after wave 13 upgrade ballista (0.70, -1.50) to 5A
- after wave 14 upgrade ballista (1.05, -2.55) to 4A
- after wave 14 upgrade frost (-1.75, -0.45) to 4A
- after wave 15 upgrade ballista (1.05, -2.55) to 5A
- after wave 16 upgrade cannon (1.05, 2.70) to 4A
- after wave 16 upgrade tesla (-1.75, 3.05) to 4A
- after wave 17 upgrade tesla (-0.35, -2.20) to 5A
- after wave 18 upgrade cannon (1.05, 2.70) to 5A
- after wave 18 upgrade frost (2.10, 2.70) to 4A
- after wave 19 upgrade tesla (-1.75, 3.05) to 5A

## Complete campaign configuration

All twelve levels use 20 castle health. The enemy total is the authored spawn count, including bosses, across all waves; it is independent of kills or arrivals in a particular attempt. Tower counts describe availability, not a required build.

| Global level | Region level | Waves | Authored enemies | Starting gold | Towers available | Validation |
|---:|---|---:|---:|---:|---:|---|
| 1 | Greenlands 1 | 5 | 52 | 325 | 1 | Normal Victory in isolated fixture; 3★ in representative run |
| 2 | Greenlands 2 | 8 | 131 | 500 | 2 | Normal Victory in isolated fixture; 3★ in representative run |
| 3 | Greenlands 3 | 10 | 191 | 700 | 3 | Normal Victory in isolated fixture; 3★ in representative run |
| 4 | Greenlands 4 | 12 | 295 | 1100 | 4 | Normal Victory in isolated fixture; 3★ in representative run |
| 5 | Frostlands 1 | 12 | 274 | 1400 | 5 | Normal Victory in isolated fixture; 3★ in representative run |
| 6 | Frostlands 2 | 14 | 306 | 1700 | 6 | Normal Victory in isolated fixture; 3★ in representative run |
| 7 | Frostlands 3 | 15 | 376 | 2100 | 7 | Normal Victory in isolated fixture; 3★ in representative run |
| 8 | Frostlands 4 | 16 | 456 | 2600 | 7 | Normal Victory in isolated fixture; 3★ in representative run |
| 9 | Ashlands 1 | 16 | 485 | 2900 | 7 | Normal Victory in isolated fixture; 2★ in representative run |
| 10 | Ashlands 2 | 18 | 586 | 3300 | 7 | Normal Victory in isolated fixture; 3★ in representative run |
| 11 | Ashlands 3 | 18 | 630 | 3700 | 7 | Normal Victory in isolated fixture; 3★ in representative run |
| 12 | Ashlands 4 | 20 | 780 | 4300 | 7 | Normal Victory in isolated fixture; 2★ in representative run |

Totals: Greenlands 35 waves; Frostlands 57; Ashlands 72; campaign 164. Starting resources and wave composition remain subject to final global balancing.

## Known limitations

The deterministic strategy is one solvability example, not proof of final balance. Level 12 retained 14 castle health and its boss survived only about 8.4 seconds after spawning. An alternative no-Inferno composition also won, but both strategies are deterministic fixtures rather than a balance survey. Mobile touch, device performance, and final art remain outside this milestone.

## Final automated validation and rendered review

Unity 6000.3.8f1 full suites passed 110/110 EditMode and 68/68 PlayMode. The complete twelve-level PlayMode scenario legitimately completed all 164 authored waves, killed all three bosses, crossed both region unlocks, displayed Campaign Complete, earned 34 stars, and retained the total after an isolated save reload. The four Ashlands focused scenarios won and lost normally; Retry restored each map and Return cleared it. Map tests checked waypoint, road, spawn, castle, tower-placement, and obstacle data. The authored obstacles also matched their runtime placeholder positions and sizes in PlayMode.

Rendered 1080 × 1920 Ashlands screenshots remain unverified. An isolated PlayMode fixture launched all four maps but Unity batch mode did not produce Game View captures; the fixture and its artifacts were removed afterward. The player's actual progression save was not changed for preview access.
