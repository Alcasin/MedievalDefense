# M11-D.1 regional battlefields

## Scope and provenance

The reusable campaign battle scene now chooses environment art from the authoritative
`MapDefinition.RegionId`. No route, placement, wave, balance, save, or combat data was
changed. All new artwork was generated for this project with the built-in image
generation tool. The original sheets are kept in
`Docs/M11_Environment_Sources/`; `Docs/M11_Build_Regional_Environment.py`
rebuilds the cropped sprites, seamless-edge surface tiles, and
[regional comparison sheet](M11_Regional_Comparison.png). The processing script uses
Pillow outside the Unity project; the game has no new runtime dependency.

## Themes and asset inventory

| Region | Palette and materials | Final environment references |
| --- | --- | --- |
| Greenlands | Softened natural green, warm worn dirt, pale stone, blue and gold | Approved Road, Castle, Entrance; revised Tree, Bush, Flowers, Rock and variants |
| Frostlands | Slate-blue soil and snow, icy stone, blue roofs, cold gold | Approved Ground, Road, Castle, Entrance; revised pine, ice, rock, and brush cutouts |
| Ashlands | Warm charcoal, muted russet ash, basalt and obsidian, restrained crimson | Approved Ground, Road, Castle, Entrance; revised charred tree, rock, brush, and three obstacle cutouts |

M11-D.1 introduced 17 runtime PNG assets. M11-D.1.1 adds and replaces
decoration cutouts, bringing the regional environment inventory to **31 PNGs**.
Ground, road, castle, and entrance art remains as approved in M11-D.1.
`Docs/M11_Build_Decoration_Polish.py` applies the decoration pass after the
regional environment build script. Eight original source sheets are retained
under Docs, including the four new decoration and obstacle sheets. Unity
imports the regional sprites as Single sprites at 256 PPU,
bilinear filtering, no mipmaps, 512 px maximum texture size, and compressed
texture format. Surface textures use Repeat; cutouts use Clamp. SpriteRenderer
tiled assets use Full Rect meshes. The original Greenlands road remains a
LineRenderer texture and retains its existing importer.

The generated cutouts were inspected for alpha at all four corners; the corners
are fully transparent. Cropping uses per-cell alpha bounds plus a small
shadow margin, so adjoining sheet cells cannot contaminate one another.
Surface tiles receive paired edge colors in the reproducible processing script
to avoid hard seams. Source art retains intentional dark shadows and stone
interiors.

The narrow LineRenderer road ribbon exposed strong parallel bands in the
original Frostlands and Ashlands road tiles. The processing script softens
high-frequency stone seams and averages part of the variation across the road
width. Ashlands road brightness was raised for separation from its ground.
These adjustments affect texture presentation only.

## Map integration

| Region | Levels | Map IDs |
| --- | --- | --- |
| Greenlands | 1–4 | `greenlands_01_map`–`greenlands_04_map` |
| Frostlands | 5–8 | `frostlands_01_map`–`frostlands_04_map` |
| Ashlands | 9–12 | `ashlands_01_map`–`ashlands_04_map` |

`RegionalEnvironmentCatalog` caches three small theme definitions and loads
their sprites from Resources. `CampaignMapView` builds static visual objects
for the current map and removes them when the scene returns or changes.
Individual missing sprites fall back to the existing square or flat road
presentation. The source gameplay data and the single campaign battle scene
remain unchanged.

The ground sprite is tiled exactly over `MapDefinition.Battlefield`. A
slightly larger, darkened tile replaces the flat brown outer frame without
changing playable bounds or screen-to-world conversion. Roads remain
LineRenderers whose points are the authored waypoints. The outer line width is
exactly `2 × RoadHalfWidth`; the textured surface is 0.025 world units
narrower. Eight corner and cap vertices smooth turns, shared sections, and
merges. The textured material tiles along line length. Castles and entrances
are centered on the authored destination and each route start, including
both routes on dual-entrance maps. Sorting remains ground 1, road edge 2,
road surface 3, edge details and obstacles 4–5, castle 6, towers 9,
enemies 11, ranges 12, projectiles 15, and screen-space UI above the world.

Ashlands Level 10 and 12 obstacle rectangles use one compact, wide, or tall
cohesive rock sprite fitted to each authored `Rect`. They add no collider, and
the visual bounds match the existing obstacle geometry. The original repeated
rock grid and rectangular road-texture backing have been removed. Regional
castle decoration cutouts are chosen with a stable per-map hash and placed
only when their full sprite bounds fit clear of the castle, roads, entrances,
obstacles, and legal tower positions. Single-route maps prefer the side away
from the incoming road. M11-D.1.2's clearance check omits both cutouts on all
twelve current maps: the portrait battlefield has insufficient safe space at
their approved sizes. The decorations add no placement rules or physics. Retry
keeps the same composition; Return and Next Level destroy the map root and its
two per-map road materials. Regional sprite references are shared.

The [twelve-map overview](M11_Twelve_Map_Overview.png) is generated directly
from the serialized map waypoints by `Docs/M11_Build_Map_Overview.py`. It is a
**documentation schematic**, not a screenshot or a replacement for rendered
Game View inspection.

## Validation and limits

Final M11-D.1.1 Unity 6000.3.8f1 batch results are **139/139 EditMode** and
**93/93 PlayMode** (232/232 total). The final logs contain no C# error or
warning, Sprite Tiling warning, or unresolved runtime exception. Automated
checks cover all twelve theme resolutions, imports,
waypoint alignment, road width, castle and entrance positions, obstacles,
Retry and Return cleanup, and existing gameplay regressions.

The actual Game View was inspected with the **1080 × 1920** preset for
Greenlands Level 1, Frostlands Level 5 and Level 8, and Ashlands Levels 10 and
12 during the refinement. The final tested state was rendered again for
Levels 1, 5, 10, and 12. At that milestone, castle-side trees and low details
read as grounded landscaping; Ashlands obstacles have coherent compact and tall silhouettes
without the former repeated rock grid or rectangular backing. The editor
display scaled the portrait target to fit the desktop window. The other eight
maps passed automated integration and gameplay tests but were not individually
inspected in the final render pass.

M11-D.1.2 replaced the earlier castle decoration placement with full rendered
sprite-bounds clearance. The final 1080 × 1920 Game View was inspected for
Greenlands Level 1, Frostlands Level 5, and Ashlands Level 10. Each castle
silhouette is clear; no castle-side cutout was rendered because no candidate
passed the clearance checks. All twelve maps passed the automated integration
check. The unchanged regional cutouts remain available if a later map has
sufficient safe space.

The comparison sheet is a **standalone asset composition**, not a screenshot
of rendered gameplay. Android GPU cost, memory use, texture compression
quality, safe-area readability, and final art approval require device and
manual review.

The [decoration before/after sheet](M11_Decoration_Before_After.png) compares
source assets at close range over each regional ground texture. It is generated
by `Docs/M11_Build_Decoration_Comparison.py` and is also **not a Unity capture**.
Three detached fragments in the generated Greenlands rock, Frostlands rock,
and Frostlands crystal cells were removed by explicit reproducible crop bounds.
