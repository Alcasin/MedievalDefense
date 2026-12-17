# M11-A — Art direction and Greenlands 1 visual prototype

## Visual identity

Stylized medieval fantasy for a portrait casual tower-defense game: clear cartoon silhouettes, warm stone and timber, controlled saturated accents, painterly surface detail, and soft shadows. The field reads at a glance; attack ranges, roads, enemies, and placement feedback stay more prominent than decoration. The view is near-overhead with a modest 3/4 impression in buildings and characters. Sprites share a consistent light from the upper left. Artwork in this milestone is a **limited prototype**, pending rendered Game View and user art-direction review.

| Region | Terrain and road | Structures and accents | Status |
| --- | --- | --- | --- |
| Greenlands | Softened spring greens, warm ochre earth, worn pale stones | Light masonry, honey timber, blue cloth, small vegetation | Environment integrated on Levels 1–4 |
| Frostlands | Cool blue-white snow, muted slate, icy blue road edges | Snow-capped masonry, dark pine and cold steel | Environment integrated on Levels 5–8 |
| Ashlands | Charcoal volcanic ground, russet ash, restrained amber lava light | Blackened stone, iron, ember-red cloth | Environment integrated on Levels 9–12 |

## Production method and rights

Original source illustrations and textures were generated for this project with the available built-in image-generation tool. The two transparent sheets supplied eight isolated cutouts; each was cropped to its alpha bounds and downscaled without changing its painted content. Grass and road texture sources were downscaled to 512 × 512. The project contains the ten cropped PNG assets; layered source masters were not produced. No external downloaded artwork or dependency was added. This establishes a coherent prototype and does not claim final approved art quality. Later production should retain layered masters and perform an art review for silhouette, perspective, seams, and mobile legibility.

## Implemented assets

| Sprite | PNG canvas (px) | Role |
| --- | ---: | --- |
| Grass | 512 × 512 | Tiled Level 1 terrain |
| Road | 512 × 512 | Textured route surface |
| Castle | 481 × 512 | Shared destination |
| Entrance | 511 × 437 | Route start |
| Tree | 433 × 435 | Edge decoration |
| Flowers | 412 × 288 | Edge decoration |
| Rock | 431 × 235 | Edge decoration |
| ArcherTower | 356 × 512 | Archer preview and placed tower |
| Goblin | 352 × 408 | Pooled Goblin view |
| Arrow | 413 × 127 | Archer tracking projectile view |

All are under `Assets/_Project/Art/Prototype/Resources/M11Prototype/`. Transparent cutouts retain alpha; the two surface textures are opaque. Unity import uses Sprite Single, 256 pixels per unit, center pivot, bilinear filtering, no mipmaps, 512-pixel maximum, normal compression, Repeat for terrain textures, and Clamp for cutouts. `M11PrototypeArtImporter.Configure` reapplies those settings after reimport. Future assets should use a consistent world-size target rather than arbitrary transform scale; names should describe the depicted object, and region-specific art should be organized separately. Atlas these sprites by scene or region when the roster grows, then measure Android texture memory and draw calls before choosing compression overrides.

## Integration and sorting

`M11PrototypeArt` provides runtime sprite references and activates only for `greenlands_01_map`. It is presentation-only. `CampaignMapView` builds a tiled grass SpriteRenderer exactly over the authoritative battlefield rectangle. Textured road lines follow the map's serialized waypoints. Their outer edge is exactly `2 × RoadHalfWidth`; the colored texture is slightly narrower, leaving a narrow visible border that marks the real placement exclusion. The castle and entrance are centered at the authored destination and spawn coordinates. Small decorations sit outside the buildable field; they add no collision or placement rules. The original placeholder map view is restored when the map is cleared. Other maps keep their existing views.

`M3GameController` changes only view sprites and view sizes for Level 1 Archer, Goblin, and Archer tracking arrows. The Archer sprite fits the 0.7-world-unit footprint diameter; its targeting origin, footprint, range ring, preview checks, level marker, and upgrades remain unchanged. Goblin art fits 0.4 world units, matching its collision diameter. Enemy health/status tinting and pooled view reuse remain active. Arrows rotate with their actual direction and use the existing projectile lease, position, and cleanup. Missing art falls back to the prior placeholder. No gameplay data or scene builder output requires a new art reference, so rebuilding campaign scenes retains the runtime visual binding.

M11-A.1 adds `GoblinVisualMotion` to the pooled Greenlands 1 Goblin view. It samples the authoritative route distance after each simulation frame and renders one fixed tick behind using the simulation clock's remaining fraction. The view stays on the route, with a maximum 0.012-world-unit lift and 1.2% vertical stretch driven by distance traveled. Horizontal sprite flipping uses a direction threshold and distance hysteresis; the sprite is never rotated. Tactical Pause holds the last rendered fraction and pose. The component resets distance, facing, scale, and position on pool release and initializes from each new lease. The simulation position, collision, speed, and targeting remain untouched. These are algorithmic behavior checks; rendered walking smoothness still needs manual observation.

M11-A.1 final batch validation passed **120/120 EditMode** and **86/86 PlayMode** tests. New checks cover route-bound interpolation, horizontal turns, pause pose stability, 1x–3x speed compatibility, pool reuse, Retry cleanup, and unchanged simulation positions. The final logs contain no C# compilation diagnostics or unresolved runtime exceptions.

## M11-B tower expansion

The M11-A Archer base is retained. Six new base families and fourteen independent specialization illustrations extend its painterly timber, stone, blue heraldry, and upper-left lighting across all twelve campaign maps. Reinforced masonry, pennants, and a gilded crown add readable Level 2, 3, and 5 progression. These are visual-only layers; combat data and placement geometry remain unchanged. Greenlands 1 retains the approved environment art; the other maps retain their environment placeholders. The tiled Grass sprite now imports with a Full Rect mesh, resolving the Sprite Tiling warning at its actual source. See [M11 tower visuals](M11_Tower_Visuals.md) for the full 49-configuration mapping, asset provenance, import settings, comparison sheet, and validation limits.

Sorting orders: field border 0; terrain 1; road edge 2; road surface 3; edge decoration 4; entrance 5; castle 6; existing fallback enemies 7; tower 9; prototype Goblin 11 for visibility around towers; range and placement rings 12; tower level marker 13; projectile 15; screen-space UI above the world. The painted sprites include their own restrained grounding shadows. UI and tutorial presentation are unchanged.

## Validation and remaining work

Final automated results are recorded in the M11-A implementation report. The latest complete suites passed **117/117 EditMode** and **85/85 PlayMode** tests. Tests inspect sprite imports, Level 1-only activation, unchanged authored map geometry, view initialization, preview, arrow, Goblin pool reuse, and fallback. The existing suites cover all twelve maps, 164 waves, campaign solvability, saves, upgrades, and tutorial behavior.

Rendered gameplay views were **not verified**. The Unity Editor opened at the 1080 × 1920 Game View preset, but it was in an empty scene. An isolated graphics-enabled batch capture test ran without producing screenshots; its first variant also confirmed that `WaitForEndOfFrame` is not supported by this batch runner. The temporary capture fixture was removed. Empty battlefield, preview, placed/multiple towers, moving Goblins, arrow attacks, active combat, selection/range, tutorial overlay, and Victory all still need rendered gameplay inspection before art approval. Texture repetition, road seam appearance, scale, contrast, and sprite-edge artifacts remain visual risks.

At the time of M11-A, remaining artwork included six tower families, additional Archer upgrade appearances, six enemy families, regional environment sets beyond Greenlands 1, effects polish, complete animations, finished UI, and audio. The original visuals were source prototypes. Later milestones addressed several of these items; the current status is documented below and in their milestone reports.

## M11-D.1 regional environments

The historical prototype notes above describe M11-A. M11-D.1 extends the approved
Greenlands structures and style to every authored map, reduces the bright green
ground saturation, and introduces original Frostlands and Ashlands terrain,
roads, castles, entrances, and restrained decorations. The twelve map geometries
and gameplay rules remain authoritative. See [regional environments](M11_Regional_Environments.md)
and the [three-region comparison sheet](M11_Regional_Comparison.png) for the
current assets, processing, sorting, and validation limits.

## Minimal manual QA

Use an isolated campaign save and tutorial preference profile. At 1080 × 1920, open fresh Greenlands 1 and inspect the empty field, Archer preview and placements, route edges, castle and entrance, moving Goblins, fired arrows, selection/range, level marker, tutorial, Victory and Defeat. Place multiple Archers, upgrade one, Retry, and Return. Confirm other maps retain their placeholder fallback. Check a device-sized portrait view for legibility and touch input. Do not treat this checklist as completed visual validation.

## Campaign selection

M11-D.2 extends the established painterly castle and regional palette into
Campaign Selection. See [campaign artwork](M11_Campaign_Artwork.md) for asset
inventory, layout, and validation.

## M11-D.3 battle interface

The remaining battle panels and controls now use reusable sliced stone and bronze artwork, while shop icons reuse the approved tower sprites. Result information is grouped inside the existing panel without changing rewards or progression. See [battle UI artwork](M11_Battle_UI_Artwork.md) for inventory, import settings, runtime styling, rendered review, and limitations.
