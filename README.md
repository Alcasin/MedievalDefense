# MedievalDefense

An offline, portrait medieval fantasy tower defense project for Android / Google Play. The current milestone is **M1: routes and enemies**. Artwork and audio remain placeholders.

## Stack and layout

- Unity **6000.3.8f1 LTS**, C#, URP 2D Renderer, Input System, uGUI, Unity Test Framework.
- Portrait Game View reference: **1080 × 1920**.
- `Assets/_Project/Scripts/Domain`: route geometry, enemy runtime state, castle health.
- `Application`: Goblin design data, object pool, debug session and spawner.
- `Infrastructure`: reserved adapter boundary from M0; no adapter is needed yet.
- `Presentation`: authored route gizmos, visuals, safe area UI, debug controls.
- `Editor`: repeatable M0 and M1 scene generation. Test assemblies are separate for EditMode and PlayMode.

Dependencies run from Domain toward Application and Presentation. Domain uses Unity's `Vector2` for geometry but has no scene or UI dependencies. Runtime state is separate from the ScriptableObject definition.

## M1 behavior

Routes have stable IDs and ordered waypoints. Consecutive duplicate points are removed; invalid IDs, nonfinite positions, and routes with fewer than two distinct points are rejected. Segment and cumulative lengths are calculated once. Movement uses travelled distance, can cross multiple corners in a single update, and clamps at the destination. Remaining distance is available for later targeting logic.

Enemies transition `Inactive → Alive → Dead` or `Inactive → Alive → ReachedDestination`. Terminal outcomes are exclusive. A leased enemy carries a generation token; stale leases cannot damage or move a reused pooled instance. The pool starts with 24 runtime objects in the development scene and expands when needed. Visual GameObjects are also reused. The castle starts with **20 health** and clamps at zero; depletion is signalled but no defeat flow is implemented.

**Provisional Goblin values:** 30 maximum health, 1.4 world units per second, 1 castle damage, 5 kill reward. The reward is configuration only and is not paid in M1. These numbers are for testing and require later balancing.

## Development scene and controls

Open `Assets/_Project/Scenes/M1_RouteAndEnemy.unity` at **1080 × 1920 portrait** and press Play. Blue Route A and orange Route B have distinct lengths and a shared castle destination. The green squares are placeholder Goblins.

The safe area HUD reports castle health, active, spawned, killed, reached, pool, and queued counts. Buttons spawn on A or B, queue an alternating 10 Goblin group at 0.35 second intervals, damage the first active Goblin by 10, kill all active Goblins, and reset the session. Reset cancels queued spawns, recycles active objects, restores castle health, and zeroes statistics. The M0 foundation scene remains available.

The scene controller calls the session's `Tick(deltaTime)` once per `Update` using **`Time.unscaledDeltaTime`**. Debug UI commands take effect before the next tick. If a damage command kills an enemy before that tick, death wins and the enemy cannot arrive. Within a tick, each enemy moves and any arrival is resolved once. This time source is only for the development scene; a later shared Simulation Clock can drive the same API.

## Tests and limits

Use **Window → General → Test Runner** for the full EditMode and PlayMode suites. Batch mode can run `-runTests -testPlatform editmode` and `-runTests -testPlatform playmode` with `-testResults` paths. Tests include M0 regressions, route geometry and invalid inputs, enemy health and lifecycle, castle damage, pooling, scene behavior, debug controls, reset, and a 200 enemy development stress run.

M1 does not include towers, targeting, attacks, projectiles, damage types, waves, economy, upgrades, campaign, saves, final art, audio, or an Android build. The 200 enemy check is a lifecycle check, not a device performance benchmark.
