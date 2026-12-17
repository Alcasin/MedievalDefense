# M11-D.3 Battle UI artwork

## Direction and inventory

The battle interface uses dark blue-grey stone, weathered timber, narrow bronze edging, and warm gold highlights. Two original transparent PNGs provide reusable surfaces: `StonePanel.png` for the HUD, controls, management, tutorial, and results; `StoneButton.png` for interactive frames and shop cards. Both were generated for this project with OpenAI image generation, then retained as the source PNGs in `Assets/_Project/Art/BattleUI/Resources/BattleUI/`. No third-party artwork or baked labels are used. The seven shop icons reuse the approved Level 1 tower sprites through `TowerVisualCatalog`.

`StonePanel.png` is 1254 × 1254 pixels; `StoneButton.png` is 1261 × 1247 pixels. `BattleUiArtImporter.Configure` sets Sprite Single, 400 pixels per unit, 120-pixel borders on all four sides for sliced UI, alpha transparency, bilinear filtering, Clamp, no mipmaps, 2048 maximum size, and normal compression. The transparent corners keep rectangular image bounds from creating black blocks. The border texture is shared across states rather than duplicated for every color.

## Integration

`CampaignBattleController` attaches `BattleUiArtwork` to the reusable battle scene at runtime. Its late execution order lets the existing UI and tutorial create their controls first. `BattleUiArtCatalog` caches the two Resources sprites; if either is missing, the existing functional Image color remains. Existing buttons, shop drag sources, text updates, and gameplay controllers remain authoritative. Added surfaces and tower icons have raycasts disabled. The scene builder can regenerate the campaign scene without losing the runtime styling.

The existing HUD data remains castle health, gold, wave, and state. Boss health retains its dynamic fill and phase label, inside the new button frame. The shop retains seven cards, their short name, price, role, semantic state colors, and locked label. Icons fit on the left of each card and text shifts right. Management, upgrade choices, controls, wave preview, and tutorial keep their existing positions, actions, and simplified content. The tutorial's hollow highlight and placement range/validity graphics remain separate from the new surfaces.

The result panel retains its footprint and actions. The former gameplay-maintained text block stays as data but is hidden from rendering; presentation copies the actual values into a heading, wave/castle summary, battle and resource columns, and earned-star line. Campaign result text remains responsible for the campaign-complete message. Victory and Defeat use gold and restrained red headings respectively. Retry and navigation still use the existing controller logic.

## Portrait layout and visual review

The primary Canvas remains configured for 1080 × 1920 with the existing Safe Area, battlefield framing, and panel dimensions. Only internal shop text and icon layout changed. The visible Editor Game View at 1080 × 1920 was inspected in Greenlands 1, Frostlands 8, and Ashlands 12 preparation. Greenlands also showed selected-card state, tap placement, management, range feedback, combat, and Defeat. The three regional battlefields stayed visible and the result content and actions fit in the existing panel. These were Editor observations at a 0.46 display scale, not physical-device validation. Victory, Campaign Complete, active boss, tutorial guidance, specialization/MAX LEVEL, dense combat, and 1080 × 2340/2400 were not visually inspected for this milestone. Automated tests cover several of their functional transitions but do not establish their final visual quality.

## Validation

The added PlayMode check verifies that the shared panel and button sprites load, all seven shop cards receive the matching production tower sprite, and decorative surfaces do not intercept raycasts. Existing campaign UI tests continue to exercise locked cards, management, boss HUD, Retry, Victory, Defeat, Next Level, and Campaign Complete; assertions were added for the result heading and stars. Final Unity batch results: **139/139 EditMode** and **95/95 PlayMode**, with no failed or skipped tests. The final logs contain no C# compilation warnings/errors or unresolved runtime exceptions. Unity Licensing reported an unavailable access token during batch startup, but the suites ran successfully.

## Remaining review

At the primary reference size, inspect an earned-star Victory, Campaign Complete, tutorial overlay, boss encounter, specialization and MAX LEVEL, direct drag release, invalid placement, and Tactical Pause with the artwork active. Compare 1080 × 2340 and 1080 × 2400 in the Game View and perform an actual mobile-device touch/readability review before final visual approval.

## M11-D.3.1 refinement

The button and shop sprites now render on the existing hit-target Image, so its semantic tint follows the carved silhouette instead of a plain rectangle. A raycast-free highlight of the same sprite keeps the dark states legible. A higher sliced pixels-per-unit multiplier keeps the frame border from consuming short Close and Sell buttons. The HUD title and management heading receive additional top clearance; result actions move to symmetric positions for two- and three-button states. Inactive lower controls are hidden at Victory and Defeat and restored in Preparation. The existing preview and selected range renderers already apply `BattlefieldClippedRange`; the reported green circle still needs a rendered identification before any clipping code changes.
