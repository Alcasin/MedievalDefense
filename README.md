# MedievalDefense

An offline portrait medieval fantasy tower defense project for Android / Google Play. The current milestone is **M2: tower placement and basic combat**. Visuals remain geometric placeholders.

## Stack and architecture

- Unity **6000.3.8f1 LTS**, C#, URP 2D Renderer, Input System, uGUI, Unity Test Framework.
- Portrait Game View reference: **1080 × 1920**.
- `Domain`: route and placement geometry, enemy and tower runtime, First targeting, projectile movement, castle health.
- `Application`: ScriptableObject definitions, enemy and projectile pools, enemy debug session, combat orchestration.
- `Presentation`: scene input, previews, debug UI, and replaceable visuals.
- `Editor`: repeatable scene and asset generators. EditMode and PlayMode tests have separate assemblies.
- `Infrastructure`: reserved M0 adapter boundary; no adapter is needed yet.

Runtime combat has no scene-object searches. M1's enemy leases and registry are reused without changing M1. M0 and M1 development scenes remain available.

## M2 rules

Placement is free in world space, with no grid or slots. The **entire circular footprint** must fit inside the configured battlefield and avoid both road corridors, both spawn exclusions, the castle exclusion, the static obstacle, and other active towers. The visible roads are **0.5 world units wide** and validation uses **0.25 half-width**. Boundary contact is invalid, with a **0.0001 world-unit tolerance**. An invalid confirm leaves the preview active and creates no tower. Removal releases the footprint. Placement is free during M2; configured prices are not charged.

Each tower automatically targets **First**: the living in-range enemy with the smallest *absolute remaining route distance*. Exact range-boundary contact is eligible within the same 0.0001 tolerance. Equal remaining distances resolve by the smaller stable enemy runtime ID. No manual target mode is available.

Both towers use one single-target tracking projectile behavior. A tower's first shot is ready immediately when a valid target exists. Cooldown starts after each shot; idle time cannot accumulate a burst, and one tower fires at most once per simulation tick. Damage is applied on impact. A projectile follows its target's current position, can leave its source tower's range, and cancels if its generation-token lease becomes stale or the enemy dies or arrives. It has a 12-second lifetime safeguard. A projectile already fired can resolve after its source tower is removed; reset clears it. Damage statistics count actual health removed, capped by remaining enemy health.

The M2 controller calls `CombatSession.Tick(Time.unscaledDeltaTime)` once per `Update`. Within that tick, enemies move and resolve arrivals first, towers acquire targets and fire second, then projectiles move and resolve impacts. If an enemy arrives before a projectile would hit in that tick, the projectile cancels. Existing M1 debug damage commands still resolve before the next tick in the M1 scene. The simulation API can later be driven by a shared clock without depending on `Time.timeScale`.

### Provisional tower data

| Tower | Damage | Interval | Range | Footprint radius | Projectile speed | Price data |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Archer | 8 | 0.5 s | 2.5 | 0.35 | 12 | 100 |
| Cannon | 24 | 1.5 s | 3.0 | 0.45 | 8 | 180 |

Prices are configuration only. Cannon attacks exactly one enemy per shot; area damage is outside M2.

## Development scene

Open `Assets/_Project/Scenes/M2_TowerPlacementAndCombat.unity` at **1080 × 1920 portrait** and press Play. The scene has blue Route A, orange Route B, marked spawns, a shared castle, one static placement obstacle, an Input System EventSystem, and a safe area Canvas.

Tap **ARCHER** or **CANNON**, then tap or drag on the battlefield to show a semi-transparent preview. You can also drag directly from a shop tile. Green means valid; red means invalid. The preview shows footprint and attack range. Press **CONFIRM** to place or **CANCEL** to abandon. Tap a placed tower to see its range and details; **REMOVE TOWER** removes it for debugging. Enemy controls spawn on A/B, queue a mixed group, kill enemies, and reset. **RESET** clears towers, enemies, projectiles, pending group spawns, preview, selection, castle damage, and session counts. Shop and battlefield handlers share a single active pointer ID so an interrupted or second touch cannot move the current preview.

The HUD reports castle health, active enemies, towers, projectiles, spawned, killed, and reached counts. Enemy hit color briefly changes to red; death removes the enemy placeholder. Archer and Cannon have distinct bases, indicators, and projectile colors and sizes.

## Tests and limits

Use **Window → General → Test Runner** to run all EditMode and PlayMode tests. Batch mode supports `-runTests -testPlatform editmode` or `playmode` with `-testResults` paths. Suites cover M0/M1 regressions, placement geometry, targeting, attack timing, projectile lifecycle, pooling, scene controls, pointer handler paths, resets, and a development stress fixture with 200 enemies and 50 towers. This is a lifecycle check, not an Android FPS result.

M2 does not include economy, selling, waves, area damage, armor, effects, upgrades, game-speed controls, campaign, saves, final art, audio, or an Android build. Visual layout and real touch behavior still need manual Game View and device QA.
