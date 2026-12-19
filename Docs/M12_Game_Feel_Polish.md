# M12-B · Game feel and final gameplay polish

## Starting point

At ef92316 the campaign drew approved tower sprites, interpolated enemy motion, status and boss cues, projectile and impact effects, and styled panels. A damage tint depended on health differences between rendered frames. Removed enemies disappeared with their pooled views. Paid transactions already supplied audio events. The new feedback uses the same transaction boundaries without adding sound calls.

## Timing and ownership

| Event | Response | Clock |
| --- | --- | --- |
| Paid purchase | Settle from 0.065 world units above the position, slight undershoot, clipped expanding ground contact | 0.20 s unscaled |
| Paid upgrade, either branch | Apply the new art at commit, fade a warm gold tint and pulse up to 4.5% | 0.28 s unscaled |
| Archer, Cannon, Bomb, Ballista | Respectively 0.023, 0.046, 0.032 and 0.052 units of view recoil. Cannon warms briefly, Bomb dips vertically. Existing projectiles and explosions remain independent | 0.16 s simulation, Ballista 0.21 s |
| Frost and Tesla | Ice-blue and electrical tints with 2.5% and 1.8% activation pulses | 0.16 s simulation |
| Inferno | Warm modulation from the live beam list and ramp stage, shared across slots | Simulation, while locked |
| Nonlethal damage | Warm hit tint over existing status and phase colors | 0.13 s simulation, 0.25 s retrigger interval |
| Death | Copy only sprite, facing, pose and tint into a fading silhouette, shrink by 17% | 0.23 s simulation, boss 0.38 s |
| Castle damage | Local warm tint and health emphasis, stationary camera | 0.24 and 0.32 s simulation, 0.40 s throttle |
| Kill credit | Show actual positive wallet credit, rise 0.29 units and fade inside the field | 0.72 s simulation, minimum 0.25 s between labels |
| Wave | Emphasize wave on start and gold after successful positive completion credit | 0.45 and 0.55 s unscaled |
| Boss | Sprite and bar entrance, warm phase emphasis on actual phase change | 0.35–0.45 s simulation |
| UI | Color-tint press, immediate Shop/Management exchange with incoming opacity recovery | 0.065 and approximately 0.11 s unscaled |
| Result | Fade from 86% opacity, gentle heading lift in scale for Victory, subdued Defeat, larger final campaign pulse | 0.28 s unscaled, finale 0.42 s |

Simulation time comes from the existing 30 Hz clock. Tactical Pause holds combat poses, death fades and floating rewards at their current age. Purchase, upgrade, panel and result responses continue independently. No transform used for targeting, placement or projectile launch is animated. HUD text and input areas retain their existing roles.

## Limits and cleanup

- Three reusable contact rings, seven ordinary silhouettes plus one reserved boss slot, and three non-raycasting reward labels per battle. Allocation is lazy. Labels near another active reward are suppressed within 0.6 units. Suppression never affects wallet credit.
- No captured enemy references in silhouettes. Hit history is removed with the lease. Arrivals produce no kill label or death visual. Sale releases tower motion and its contact immediately.
- Wave completion clears transient combat feedback before preparation. Terminal cleanup takes priority over any final-hit fade. Victory keeps the final wave HUD cue. Retry restores defaults even from Preparation. Return and Next Level unload the scene-owned objects and detach event subscriptions.
- Existing battle effects, audio bridge, voice limits, tutorial, save format, data and battle transactions remain in place. No new package, coroutine per hit, camera motion, damage numbers or additional overlay screen.

## Automated validation

Unity 6000.3.8f1 completed both full suites with exit code 0. FullEditMode.xml records 139/139 and FullPlayMode.xml records 103/103, totaling 242/242 with no skips. No compiler errors, compiler warnings or unresolved runtime exceptions appeared in the final runs. Unity licensing reported an unavailable access token during startup in both logs. The runners completed successfully.

Four new PlayMode cases exercise paused purchases and upgrades, projectile origin and recoil, hit/death/credit reuse under 48 simultaneous removals, all seven attack families, arrivals and wave credit. Existing tests now also assert boss cues, result fades and navigation cleanup. Audio checks bound concurrent build and upgrade playback and verify a single bridge. The existing 200-enemy, 50-tower, 3× stress fixture passed. That legacy fixture measures simulation and cleanup, not campaign rendering performance.

The full normal campaign completed all 164 waves with three boss kills and 34/36 stars. All 25 corresponding log entries matched M12A_Results/SfxA1PlayMode.log, including 12 wins, 12 undefended defeats and the full campaign summary. Campaign tests use temporary storage.

## Review evidence and limits

A temporary graphics-enabled PlayMode fixture used an isolated campaign, scripted enemy groups and extra review funds. It rendered Unity cameras into 1080 × 1920 textures with a camera-space canvas above the battlefield. The editor's batch Game View screenshot request produced no files. These are offscreen renders. The review fixture was removed before the complete suites. The saved renders precede the final HUD string formatting and final-wave gold retention change.

- Greenlands 01 showed the placement contact, upgrade tint and management layout, health and castle emphasis, and credited +5G labels inside the field.
- Frostlands 04 and Ashlands 04 showed dense mixed combat at 1× and 3×, the enraged boss bar, beams, impacts and intermittent rewards. Paused frames were also sampled at 1080 × 2160 with the existing camera framing.
- Reviewed Defeat, Victory, Campaign Complete, Retry and Return. Increased initial result opacity from 68% to 86% after seeing towers through the text. The label conversion handles both overlay and camera-space canvases.
- See local M12B_Results/sheet-final-placement.jpg and sheet-final-greenlands_01-pause.jpg. Review funds and seeded progression in these images are fixture values.
- Stills cannot establish smoothness or isolate every individual shot, hit, fade or specialization. No direct interactive Game View sign-off, Android profiling or listening session. The approved audio assets and playback code were untouched.

## Manual QA

1. Drag off the field, then place legally. Pause, upgrade through a branch and sell. Check the single audio cue per transaction and immediate button response.
2. Inspect all seven releases, sustained Inferno, overlapping statuses and the last kill in a wave at 1× and 3×. Pause mid-effect, resume and check for lingering labels.
3. Let enemies through, observe boss arrival and both phases, then check Retry, Next Level and Return during the result fade on a phone.

## Files and working tree

- Assets/_Project/Scripts/Application/CombatSession.cs, EnemySession.cs and LevelSession.cs publish shot direction, nonlethal health loss and successful credit notifications.
- Assets/_Project/Scripts/Presentation/M3GameController.cs and new M3GameController.Feedback.cs with its Unity meta file handle view state and lifecycle. BattleUiArtwork.cs owns button tint and result transitions.
- Assets/_Project/Tests/PlayMode/CampaignPlayModeTests.cs, README.md and this document cover validation and usage.
- Uncommitted on main at ef92316. M12B_Results/ contains new local evidence. Pre-existing Recovery files, M11 and M12-A logs and results, and Validation/ remain untracked and untouched. No commit or push.
