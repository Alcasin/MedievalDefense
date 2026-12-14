# M10-B — Interactive tutorial and onboarding

## Design and architecture

The existing Greenlands 1 campaign battle hosts the interactive tutorial. Guidance observes committed game actions and never changes combat, economy, timing, maps, or wave data. `TutorialSequence` is an ordered set of stable step identifiers, short messages, highlight targets, completion signals, activation rules, and dismissal rules. It remembers successful actions performed ahead of a prompt. `TutorialBattleController` is created only by the reusable campaign battle controller. It subscribes to successful purchase and upgrade events from `LevelSession`, level state changes, enemy death outcomes, and tower choice or management events from `M3GameController`. Failed transactions emit no completion signal. No tutorial code runs in development battles.

The panel is added at runtime beneath the existing Safe Area, below the boss-health slot and above the battlefield controls. It uses the functional placeholder palette. Its background, message, and highlight do not receive raycasts; only `SKIP` and `GOT IT` are interactive. The target highlight follows the current shop card or control and is removed on step changes, target loss, terminal states, and scene destruction. The panel is nonmodal: all existing valid gameplay actions remain available.

M10-B.1 replaced the full-quad Unity Outline effect with four golden-yellow, 4-unit edge Images. The highlight root has no Graphic, each edge ignores raycasts, and the target's interior, background, text, and icons remain visible. The same border is used for shop cards, upgrade and specialization choices, and battle controls.

## Level 1 sequence

| ID | Visible message | Completion |
| --- | --- | --- |
| `select_archer` | Select an Archer. | Archer chosen from the shop |
| `place_tower` | Release near the road to build. Tap or drag from the shop. | Successful paid tower purchase |
| `start_wave` | Start the wave. | First wave enters Combat |
| `earn_gold` | Defeat enemies to earn gold. | First enemy dies during Combat |
| `select_placed` | Tap a placed tower to manage it. | Placed tower selected |
| `upgrade_tower` | Upgrade your tower when you have enough gold. | Successful paid upgrade |
| `final_guidance` | Protect your castle and defeat every wave. | `GOT IT` or ordinary Victory |

The upgrade prompt is deferred when the selected tower cannot afford its next upgrade. If management closes, the prompt changes to “Tap a placed tower to upgrade it.” Placement is free-form and uses the existing validator and Release-to-Place paths. An invalid release and an unaffordable or invalid upgrade leave the tutorial step and gold unchanged. A player can continue or win without finishing the sequence; Victory marks onboarding complete. Defeat hides guidance; Retry restarts the unfinished sequence with the reset battle. Completed or skipped state is retained.

## Contextual introductions and arbitration

At most one optional tip is displayed per preparation or combat phase. Main Level 1 instructions take priority. A displayed tip is recorded once; dismissal does not open a backlog immediately. The battle queries actual tower unlocks, upcoming authored wave groups, and map obstacles to choose context. Tips never require a purchase or control change.

| Trigger | Copy |
| --- | --- |
| First Archer unlock | Archer: Fast attacks against individual enemies. |
| First Cannon unlock | Cannon: Powerful attacks against tougher enemies. |
| First Bomb unlock | Bomb: Damage groups with explosions. |
| First Frost unlock | Frost: Slow enemies so towers can attack longer. |
| First Tesla unlock | Tesla: Lightning chains between nearby enemies. |
| First Ballista unlock | Ballista: Bolts pierce multiple enemies. |
| First Inferno unlock | Inferno: Sustained attacks against durable targets. |
| Skeleton in an upcoming wave | Skeletons move quickly and often arrive in groups. |
| Armored Orc in an upcoming wave | Armor reduces physical damage. Magic bypasses armor. |
| Stone Golem in an upcoming wave | Stone Golems are slow and have high health. |
| Troll in an upcoming wave | Trolls regenerate after avoiding damage. |
| Dark Shaman in an upcoming wave | Dark Shamans heal and speed up nearby allies. |
| Ogre Warlord in an upcoming wave | The Ogre Warlord becomes faster as its health falls. |
| First authored obstacle map | Obstacles block tower placement. Find a clear area. |
| First Level 3 tower managed | Choose a specialization. Each path gives a different ability. |
| First eligible combat phases | Pause to plan your defense. / Change the game speed whenever you like. / Enable Auto Start to launch later waves automatically. |

The enemy copy reflects the production assets and combat implementation: armor applies to physical damage, Troll regeneration follows damage avoidance, Shaman auras heal and haste allies, and the boss speeds up at health thresholds. The tip reads the upcoming wave rather than a parallel schedule. A boss tip is offered during Preparation when it wins the one-tip arbitration; it never blocks a boss encounter. Optional tips can be omitted if another higher-priority tip occupies the relevant phase.

## Skip, replay, and persistence

`SKIP` immediately hides guidance and highlights without changing gold, towers, wave state, castle health, or campaign progress. It persists the choice to suppress future optional tips. Campaign Selection creates a `REPLAY TUTORIAL` button that launches the existing Greenlands 1 battle with main guidance forced on, without resetting stars or unlocks. Ordinary replays of a completed Level 1 battle do not restart the main sequence.

`TutorialPreferences` keeps a versioned JSON preference under the namespaced PlayerPrefs key `MedievalDefense.Tutorial.v1`. It records main completion, skip state, and one-time tip IDs independently from the campaign save file and schema. Invalid or unsupported preference JSON falls back to fresh tutorial preferences; read or write failures do not block gameplay. Existing progressed campaigns do not receive the Level 1 main tutorial unless replay is requested. Tests substitute an in-memory store and isolated temporary campaign directories; the player's campaign save and tutorial preferences are not touched by automated tests.

## Validation and limitations

The final Unity 6000.3.8f1 batch runs passed **115/115 EditMode** and **80/80 PlayMode** tests (195/195 total), with no C# compilation errors, C# warnings, or unresolved runtime exceptions in either log. Tutorial tests cover sequence catch-up, preference reload and failure, successful and invalid interactions, both placement methods, optional tips, skip, replay, Retry, terminal cleanup, normal Level 1 victories, and UI geometry. Existing suites cover the complete twelve-level campaign, regional bosses, economy, upgrades, placement, and UI input. Headless PlayMode keeps its output at 640 pixels wide even after 1080-pixel resolution requests, so the Safe Area bounds checks verify layout relationships at the effective headless size only. They do not establish rendered legibility or touch-device usability. Actual Game View states at 1080 × 1920, 1080 × 2340, and 1080 × 2400 remain to be inspected in a rendered Editor session.

M10-B.1 final batch validation passed **115/115 EditMode** and **82/82 PlayMode** tests (197/197 total). The added checks cover a hollow four-edge highlight on Archer, Cannon, ordinary upgrades, specialization choices, Pause, Speed, and Auto; exact target alignment; transparent interior; raycast safety; cleanup; and completed/skipped preference precedence with explicit Replay. No C# compilation errors, C# warnings, or unresolved runtime exceptions appeared in the final logs. Rendered readability at portrait resolutions remains a manual check.

## Minimal manual QA

Use an isolated progression and tutorial preference profile. On fresh Greenlands 1, tap or drag Archer and try an invalid placement before a valid one; verify prompts advance only on success. Start the first wave, kill an enemy, select a tower, and buy an upgrade. Check Skip, Retry after Defeat, Return, and Replay Tutorial without changing stars. On later levels, inspect one tower unlock, an upcoming enemy, and a pre-boss tip. Check the panel, Skip button, and highlights at the three portrait resolutions and with a device safe-area inset. Confirm battlefield, shop, management, global controls, and result actions remain clickable.
