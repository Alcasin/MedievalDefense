# M12-A audio system

## Direction and provenance

M12-A introduces an original, lightweight procedural audio prototype. The five 12-second mono music loops were synthesized by `Tools/generate_m12_audio.py` using Python's standard library; no third-party samples or recordings are present. The 31 effects are rendered offline by [render_sfx.py](../Tools/render_sfx.py) with NumPy. All waveforms and melodies originate in the two project scripts. No external audio licenses or attribution requirements apply. These assets and algorithms are project-owned. They provide functional music and feedback, but are **not** finished orchestral production audio. No external audio-generation service was available for this milestone.

## Inventory and mappings

`Assets/_Project/Audio/Resources/Audio/Music/` contains `menu.wav`, `greenlands.wav`, `frostlands.wav`, `ashlands.wav`, and `boss.wav`. Each source file is 529,244 bytes, 12 seconds, 22,050 Hz, 16-bit mono. `GameAudio.RegionMusic` uses the authoritative level ID prefix; boss music starts only while an active boss is present. The menu scene selects the menu loop. Music continues between Preparation and Combat and does not restart per wave. A 0.55-second volume fade connects tracks.

### M12-A.1 listening guide

Open [the offline comparison](M12_Sound_Review.html) in a browser. Old reproduces the M12-A formula before runtime pitch and volume. New embeds each exact game WAV. The former Frost attack used Freeze. All ordinary deaths used EnemyDeath. Navigation and selection used Ui. The old Tesla preview assumes the corrected event connection.

| Event | Design |
|---|---|
| Ui, Select, Navigate | Paired wooden resonances, staggered latch, soft air sweep |
| Build, Invalid, Upgrade, Sell | Timber settling with grit, descending interval, ascending metallic partials, bouncing coins |
| Archer, Ballista | Damped string delay lines with arrow flight or heavy latch and bolt |
| Cannon, Bomb, Explosion, Impact | Pressure wave with echo, hollow launch with fuse, layered blast and debris, short contact |
| Frost, Tesla, Inferno | Crystalline cascade, irregular electrical arcs, seamless overlapping flame texture |
| Goblin, Orc, Troll, BossDeath | Falling formant voices with distinct contours, armor resonance, low growl or heavy collapse |
| Skeleton, Golem, Shaman | Hollow bone scatter, stone fracture and debris, reverse magic swell |
| Castle, Wave, BossSpawn, BossEnraged, BossBerserk | Masonry impact, rising horn, low brass and accelerating phase calls |
| Victory, Defeat, CampaignComplete | Rising major fanfare, descending minor phrase, extended celebration with chimes |

## Runtime architecture and limits

GameAudio preloads 31 mono PCM clips at 24 kHz, 16 bits, 1,046,324 source bytes including headers. The persistent pool has 12 effect sources plus two music sources. Each effect has at most two simultaneous copies, with one for boss, castle, result and Inferno cues. Ordinary deaths share a 160 ms gate and a 350 ms per-family gate. Cannon and Explosion use 190 ms, Impact 120 ms, Invalid 250 ms and other cues 70 ms. Lower ranks can yield to higher ranks. Frequent cues vary by ±3% with a separate random generator. Total effect gain is capped at 1.5 before the independent SFX slider. The music slider still controls both sides of the 550 ms crossfade.

BattleAudioBridge listens to committed events. One protected looping source serves all valid Inferno locks, including secondary targets. Leaving Combat, losing all targets, sale of the last firing Inferno or scene cleanup releases it. Resume checks live locks again. Pitch and throttling follow real time at all three speeds. Navigation sounds on campaign scene entry. The five music tracks and the existing campaign save format remain unchanged.

`AudioSettingsUi` creates a small AUDIO entry and Music/SFX sliders at runtime in campaign selection and battle scenes. This survives scene builder regeneration. Existing gameplay state, placement, damage, economy, progression, and visuals remain authoritative.

## Import and mobile considerations

`M12AudioImporter.Configure` configures the source WAVs for mono, Vorbis compression at quality 0.45, compressed-in-memory loading, deferred preload, and preserved 22,050 Hz sample rate. Source music totals about 2.65 MB before Unity compression. ShortEffectImporter applies the SFX settings only under Audio/Sfx. Android playback performance and device loudness were not measured.

## Validation and limits

M12-A.1 passed 139/139 EditMode and 99/99 PlayMode. The campaign test observes one assigned flame loop, release on pause, sale, Retry, Defeat and Return, and reacquisition after resume. These checks verify Unity component state. Listening approval remains open.

The audio tests cover bank import, peak limits, cue mapping, preference independence, panel access, scene navigation, singleton and pool size, throttling and stopping. The offline comparison contains 31 pairs. A synthetic 12-voice stress mix with each original music source peaked at 0.236 or less. This excludes Unity resampling and device playback.

The five music WAV files were inspected analytically: all are 12 seconds, their peaks range from 0.141 to 0.211 of full scale, and their first-to-last sample discontinuities are at most 0.00003 of full scale. This checks file integrity and gross clipping, not perceived loudness or musical quality. The audio-capable output tool could return the WAV data, but this assistant environment did not provide audio input for actual listening. A visible Unity Editor launch also could not be inspected reliably through the window tool; the batch suites and UI hierarchy tests do not replace an audible or rendered Game View review. Final-quality orchestral music and polished SFX remain incomplete acceptance items.

## Minimal manual audio QA

At normal device volume, open Campaign Selection and test both sliders at zero, midpoint, and full. Enter Greenlands, Frostlands, and Ashlands and check each loop, wave start, tower purchases, all seven attack families, impacts, enemy arrivals, and transitions back to the menu. In Level 4, 8, or 12, check boss music only when the boss appears and the phase cues once per transition. Test dense combat, Inferno targeting and sale, Tactical Pause/Resume, and 1x–3x speed without audio buildup. Confirm Victory, Defeat, Retry, Return, Next Level, and Campaign Complete stop or replace the expected sound. Judge loudness, repetition, loop seam, and mobile speaker quality by listening; none of those subjective checks was completed here.
