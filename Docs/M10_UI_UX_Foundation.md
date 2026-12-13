# M10-A — Functional UI/UX foundation

## Initial findings

The battle scenes share `M3GameController` and M6's contextual shop and management panel. The older scene builders created text children whose initial visible string included the object's ` Label` suffix. The upgrade marker was a large world-space `TextMesh` located well above each tower, causing overlap in dense builds. The wave preview concatenated every group into one line, and the management text mixed every statistic into one line. Campaign-locked shop cards disappeared entirely, obscuring the roster.

## Functional design system

`FunctionalUiStyle` owns the restrained ready, selected, unavailable, and locked colors, strategic role copy, placement failure wording, and behavior-specific combat-stat formatting. In M10-A.1, unlocked shop cards use name, price, and role only. Green indicates affordable, gold plus an outline indicates selected, and a subdued card with red price indicates unaffordable. Locked cards retain a visible `LOCKED` label. The existing Unity UI, CanvasScaler, safe-area fitter, and event system remain in use. No art, font, package, or gameplay data was added.

## Battle presentation

The HUD puts castle health, gold, and wave progress first, then battle state, speed, active enemies, and projectiles. Existing control labels continue to show pause/resume, speed, auto-start, and wave-preview state. The runtime layout removes serialized ` Label` suffixes, and the builders now write actual button captions. The boss bar still reads current and maximum health from the active boss and writes the phase as text. The regional maximum health values remain sourced from the level assets.

All seven cards stay in their existing quick-access positions. Shop names omit the redundant `Tower` suffix without renaming production assets. A campaign-locked card remains visible with `LOCKED` text and a disabled drag source. Price comes from `TowerDefinition.ToStats()`. Affordability and selection are refreshed from the current wallet and pending choice. The existing tap and drag Release-to-Place transaction remains unchanged.

M10-A.2 simplifies management to tower name, level, chosen specialization, actual sale refund, and upgrade availability. Ordinary upgrade buttons show the next level and actual price. Level 3 shows both authored specialization names, concise descriptions based on their production mechanics, and prices. Level 5 shows `MAX LEVEL` in management details and hides the upgrade action. Numerical combat statistics, damage dealt, and current-to-next stat comparisons remain in the gameplay model and battle results but are no longer shown in tower management.

M10-A.3 removes redundant affordability words from upgrade buttons. Affordable choices use a green background; unaffordable choices remain disabled with a subdued background and red price. Ordinary choices contain two lines, and specialization choices contain three centered lines. Button dimensions and positions are unchanged.

The placement preview color also reflects affordability. Its text maps the existing validator's road, tower, obstacle, spawn, castle, and bounds failures to short player-facing reasons; the purchase transaction still decides validity and gold spending. The selected range circle still uses the actual gameplay range. The tower marker is lower and half the previous scale, with a compact `L4A` style path marker.

The wave preview now aggregates enemy totals and shows route A/B counts for each display name, with explicit boss and support tags. Dense lists are limited to three short lines with a `MORE` indicator. Campaign selection distinguishes locked, available, and completed cards using text plus a shared color palette. Region headings show locked, partial completion, or complete state; existing stars, next level, replay, and campaign completion logic remain intact. The battle result keeps all prior statistics and adds remaining gold. The campaign result still shows earned and best stars, Campaign Complete, and save failures.

## Layout and input assumptions

The reference is 1080 × 1920 portrait. Existing safe-area anchors and CanvasScaler are retained, with shop cards in five fixed columns and management replacing only the shop panel. Controls stay outside the world placement surface. Text has wrap/truncation limits in constrained panels. The layout assumes a portrait screen at least 1080 reference units wide after scaling; device safe areas and unusual font metrics still need device checks. The 9:16 reference is covered by existing UI interaction tests; rendered checks at 9:19.5 and 9:20 remain to be recorded.

## Validation

Unity 6000.3.8f1 passed **112/112 EditMode** and **71/71 PlayMode** tests on the M10-A.3 code. Both result XML files report zero failed or skipped tests. The final logs contain no `error CS`, `warning CS`, or unresolved `Exception:` entries. Focused PlayMode coverage checks shop cards, the simplified management copy, actual sale refund, ordinary upgrade price, all fourteen authored specialization names and descriptions against production mechanics, and a hidden Level 5 upgrade action. Earlier tests cover panel transitions, all seven shop taps and drags, boss HUD, progression, retry, return, and full campaign battles. Batch `-nographics` tests establish behavior and geometry, not rendered legibility. The Unity Hub window did not expose a usable Editor Game View during M10-A, so no new rendered screenshot was verified.

## Known limitations and manual QA

Inspect actual Game Views at 9:16, 9:19.5, and 9:20 on representative devices. Check the safe-area inset, the densest three-line wave preview, all seven shop cards, both specialization choices, tower marker density, and boss phase text. Exercise tap and drag placement near roads, towers, obstacles, the castle, and the screen edge; confirm failed attempts never spend gold. Verify Victory, Defeat, Retry, Return, Next Level, and Campaign Complete with an isolated save. This milestone supplies functional placeholder styling, with final artwork and tutorial work outside scope.
