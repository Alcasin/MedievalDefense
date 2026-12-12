# M8-A Greenlands level design

These are authored mechanics-first levels with provisional economy and placeholder geometry. They replace only Greenlands 1–4. Frostlands and Ashlands retain their M7 two-wave configurations.

## Map architecture

Each `MapDefinition` contains a stable ID, theme, battlefield rectangle, one or two ordered routes, a shared castle position, road half-width, spawn and castle exclusions, and optional rectangular obstacles. `CampaignBattleController` supplies the selected map before `M3GameController` creates the session. Both enemy routes and placement validation use that map. `CampaignMapView` renders roads at twice the authored half-width with rounded joins, spawn markers, and the castle. The M0–M6.1 scenes keep their original authored routes. One-route maps provide a private duplicate route for the pre-existing two-route `LevelSession`; their authored waves may reference only route A.

All four maps use battlefield `(-2.55,-3.35,5.1,7)`, road half-width `0.25`, spawn exclusion radius `0.4`, castle `(0,2.6)` with exclusion radius `0.55`, and no static obstacles. Coordinates below are world units in enemy travel order. The optional obstacle list is supported by the map format and validator but intentionally unused in these four introductory layouts.

| Level | Route geometry | Design purpose |
|---|---|---|
| 1 | A: `(-1.9,-2.75) → (-1.9,0.9) → (1.3,0.9) → (1.3,2.1) → (0,2.6)` | Simple U with a broad inner build area. |
| 2 | A: `(-2,-2.75) → (1.7,-2.75) → (1.7,-1.25) → (-1.55,-1.25) → (-1.55,0.5) → (1.55,0.5) → (1.55,2) → (0,2.6)` | Long S with repeated coverage opportunities. |
| 3 | A: `(-2,-2.75) → (-2,-1.4) → (0.4,-1.4) → (0.4,-0.1) → (-1.4,-0.1) → (-1.4,1.35) → (1.45,1.35) → (1.45,2.25) → (0,2.6)` | Sharp turns and unequal coverage positions for armor and swarms. |
| 4 | A: `(-2,-2.75) → (-2,-1.5) → (1.4,-1.5) → (1.4,-0.25) → (-1.5,-0.25) → (-1.5,1.2) → (1.45,1.2) → (1.45,2.2) → (0,2.6)`; B: `(2,-2.75) → (2,-1.5) → (1.4,-1.5)`, then follows A to castle | Long boss approach, two spawn entrances, and shared late defense. |

## Resources and introductions

All levels start at 20 castle health. Gold below is starting gold; each wave also awards its authored completion reward and existing enemy kill rewards. Tower and enemy stats, damage, upgrades, and sale rules are unchanged.

| Level | Gold | Waves | Towers | New enemy |
|---|---:|---:|---|---|
| Greenlands 1 | 325 | 5 | Archer | Goblin |
| Greenlands 2 | 500 | 8 | Archer, Cannon | Skeleton |
| Greenlands 3 | 700 | 10 | Archer, Cannon, Bomb | Armored Orc |
| Greenlands 4 | 1,100 | 12 | Archer, Cannon, Bomb, Frost | Ogre Warlord |

## Complete wave composition

Each group is written `type count × @ spawn interval / initial delay / route`. Intervals and delays are seconds from the start of that wave. Groups with overlapping schedules spawn concurrently. `G` = Goblin, `S` = Skeleton, `O` = Armored Orc, `B` = Ogre Warlord. `A` and `B-route` are route identifiers `route_a` and `route_b`; `B` as an enemy means boss. Rewards are gold after wave completion.

| Level | Wave | Reward | Groups | Purpose |
|---|---:|---:|---|---|
| 1 | 1 | 75 | G 6× @1.15 /0 /A | Initial Archer coverage |
| 1 | 2 | 80 | G 8× @1.0 /0 /A | Longer stream |
| 1 | 3 | 90 | G 10× @0.9 /0 /A | Faster stream |
| 1 | 4 | 100 | G 7× @0.7 /0 /A; G 6× @0.8 /7 /A | Two pulses |
| 1 | 5 | 120 | G 15× @0.72 /0 /A | Sustained final defense |
| 2 | 1 | 95 | G 8× @1.0 /0 /A; S 3× @0.9 /5 /A | Skeleton introduction |
| 2 | 2 | 105 | G 6× @0.95 /0 /A; S 6× @0.65 /3 /A | Mixed density |
| 2 | 3 | 110 | S 12× @0.55 /0 /A | First Skeleton swarm |
| 2 | 4 | 120 | G 10× @0.7 /0 /A; S 5× @0.75 /9 /A | Sparse then dense |
| 2 | 5 | 125 | S 8× @0.48 /0 /A; G 8× @0.62 /5 /A | Reversed ordering |
| 2 | 6 | 135 | G 5× @0.95 /0 /A; S 14× @0.45 /3 /A | Swarm behind screen |
| 2 | 7 | 145 | S 18× @0.43 /0 /A | Dense Skeleton group |
| 2 | 8 | 165 | G 10× @0.62 /0 /A; S 18× @0.42 /4 /A | Mixed final pressure |
| 3 | 1 | 120 | G 8× @0.9 /0 /A; S 6× @0.7 /5 /A | Review swarm defense |
| 3 | 2 | 130 | O 2× @2.4 /0 /A; G 8× @0.75 /3 /A | First armor |
| 3 | 3 | 140 | S 15× @0.48 /0 /A; O 2× @2.0 /6 /A | Armor behind swarm |
| 3 | 4 | 150 | G 10× @0.64 /0 /A; O 3× @1.8 /4 /A | Mixed targeting |
| 3 | 5 | 160 | O 4× @1.7 /0 /A; S 12× @0.48 /3 /A | Armor leading swarm |
| 3 | 6 | 175 | S 20× @0.42 /0 /A; G 6× @0.65 /5 /A | Area damage opportunity |
| 3 | 7 | 185 | O 5× @1.6 /0 /A; G 12× @0.58 /2 /A | Heavy front line |
| 3 | 8 | 200 | G 8× @0.65 /0 /A; S 15× @0.44 /4 /A; O 4× @1.6 /8 /A | Three-part timing |
| 3 | 9 | 215 | O 6× @1.45 /0 /A; S 16× @0.42 /3 /A | Armor and density |
| 3 | 10 | 240 | O 7× @1.35 /0 /A; G 10× @0.52 /3 /A; S 12× @0.42 /8 /A | Final mixed formation |
| 4 | 1 | 170 | G 12× @0.78 /0 /A; S 8× @0.65 /4 /B-route | Second entrance introduction |
| 4 | 2 | 180 | O 3× @2.0 /0 /A; G 10× @0.72 /3 /B-route | Split armor and swarm |
| 4 | 3 | 190 | S 20× @0.44 /0 /B-route; G 8× @0.7 /5 /A | Dense alternate entrance |
| 4 | 4 | 200 | O 4× @1.7 /0 /A; S 12× @0.52 /3 /B-route | Two-lane targeting |
| 4 | 5 | 210 | G 14× @0.58 /0 /B-route; O 4× @1.65 /5 /A | Swarm before armor |
| 4 | 6 | 220 | S 24× @0.4 /0 /B-route; O 3× @1.6 /6 /A | Frost and area control |
| 4 | 7 | 230 | O 5× @1.5 /0 /A; G 14× @0.58 /4 /B-route | Dual entrance pressure |
| 4 | 8 | 245 | S 18× @0.42 /0 /B-route; G 12× @0.57 /5 /A; O 4× @1.5 /8 /A | Three groups |
| 4 | 9 | 260 | O 6× @1.4 /0 /A; S 20× @0.41 /3 /B-route | Heavy mixed wave |
| 4 | 10 | 275 | G 16× @0.52 /0 /B-route; O 6× @1.35 /5 /A | Rapid alternate entrance |
| 4 | 11 | 290 | S 24× @0.38 /0 /B-route; O 7× @1.3 /5 /A; G 10× @0.55 /9 /A | Pre-boss combined pressure |
| 4 | 12 | 350 | G 12× @0.62 /0 /B-route; S 14× @0.45 /4 /B-route; O 4× @1.6 /7 /A; B 1× @1 /16 /A | One Ogre Warlord after escorts |

The boss retains its existing health, armor, phases, slow resistance, and castle damage. No special damage multiplier is used. The long winding route allows the available Cannons to be upgraded and positioned for repeated fire while Frost slows supporting groups.

## Validation and balance

The deterministic normal-play scenario purchases legal towers and upgrades through `LevelSession`, uses real combat at 3× speed, and starts every wave manually. `W0` means before wave 1; `Wn` means after completing wave n and before starting the next. Coordinates are world positions. All placements and upgrade purchases passed the live transactions.

| Level | Waves cleared | Killed / escaped | Castle | Stars | Gold earned / spent / left | Boss |
|---|---:|---:|---:|---:|---:|---|
| 1 | 5/5 | 52 / 0 | 20/20 | 3 | 725 / 800 / 250 | — |
| 2 | 8/8 | 131 / 0 | 20/20 | 3 | 1,403 / 1,560 / 343 | — |
| 3 | 10/10 | 191 / 0 | 20/20 | 3 | 2,613 / 2,560 / 753 | — |
| 4 | 12/12 | 295 / 0 | 20/20 | 3 | 4,292 / 2,980 / 2,412 | Killed in combat; no castle arrival |

### Winning purchase sequence

- **Level 1:** W0 Archer `(-0.35,0.25)`, `(-0.35,-0.80)`, `(-1.05,1.65)`; W1 Archer `(-1.05,-0.45)`; W2 Archer `(0.35,-0.10)`; W3 Archer `(0,1.65)`; W4 Archer `(-1.05,-1.50)`, `(1.05,0.25)`.
- **Level 2:** W0 Archer `(0.70,-0.45)`, Cannon `(-0.35,-0.45)`, Archer `(-0.70,1.30)`, Archer `(1.75,-0.45)`; W1 Archer `(-1.75,-1.85)`; W2 Cannon `(0.35,1.30)`; W3 Archer `(2.10,0.25)`; W4 Archer `(-1.05,2.00)`, `(2.10,2.35)`; W5 Archer `(-2.10,0.95)`, `(-1.75,1.65)`; W6 Archer `(1.05,3.05)`, `(-1.40,2.70)`; W7 Archer `(-2.10,2.35)`.
- **Level 3:** W0 Cannon `(0.70,0.60)`, Bomb `(1.40,-0.10)`, Archer `(-0.35,0.60)`, Cannon `(-1.05,-2.20)`; W1 Archer `(-2.10,-0.45)`; W2 Cannon `(-1.05,2.35)`, Archer `(0,-2.20)`; W3 Archer `(-2.10,0.60)`, `(2.10,1.30)`; W4 Bomb `(1.40,-1.15)`; W5 Cannon `(1.40,3.05)`; W6 Bomb `(1.05,-2.20)`; W7 Cannon `(-1.75,3.05)`, Archer `(-0.35,-2.90)`, `(-2.10,2.00)`; W8 Archer `(2.10,2.35)`, `(2.10,-1.85)`, `(1.75,-2.90)`.
- **Level 4:** W0 Cannon `(-1.05,2.00)`, Cannon `(-0.35,-2.55)`, Bomb `(0.70,-2.55)`, Frost `(1.75,0.60)`, Cannon `(-1.05,3.05)`, Cannon `(1.05,3.05)`; W1 Frost `(-1.75,-0.80)`; W2 first Cannon to levels 2 and 3; W3 second Cannon to level 2; W4 second Cannon to level 3 and third Cannon to level 2; W5 third Cannon to level 3 and fourth Cannon to level 2; W6 fourth Cannon to level 3; W8 Frost `(2.10,-0.10)`; W11 Frost `(2.10,1.30)`.

No-defense runs reached normal Defeat: Level 1 after two complete waves with 20 escapes; Level 2 after one wave with 20 escapes; Level 3 after one wave with 19 escapes; Level 4 during wave 1 with 20 escapes. Each had zero kills and zero remaining castle health.

These are first-pass solvability fixtures, not final balance targets. Level 4 ends with substantial spare gold for this tested strategy, so later manual balance work may tighten its economy. A second distinct winning strategy for Levels 3 and 4 has not been validated.

The final complete suites passed **106/106 EditMode** and **64/64 PlayMode** tests. Rendered 1080 × 1920 checks covered selection and Greenlands 1–3, including the removal of the reused scene's legacy obstacle visual. Greenlands 4's geometry, two route widths, spawn and castle placement, and normal boss combat were checked in PlayMode; its rendered Game View remains unverified with the current player save because that level is locked.
