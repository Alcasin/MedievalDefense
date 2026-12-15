# M11-C enemy artwork comparison

Original M11-C source artwork was generated for this project with OpenAI image generation and cropped with `Docs/M11_Crop_Enemy_Effects.ps1`. The approved M11-A Goblin sprite is reused unchanged. No third-party art is included.

| Agile | Swarm | Armored | Stone |
| --- | --- | --- | --- |
| ![Goblin](../Assets/_Project/Art/Prototype/Resources/M11Prototype/Goblin.png) | ![Skeleton](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/skeleton.png) | ![Armored Orc](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/armored_orc.png) | ![Stone Golem](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/stone_golem.png) |
| Goblin | Skeleton | Armored Orc | Stone Golem |

| Regenerating | Support | Boss |
| --- | --- | --- |
| ![Troll](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/troll.png) | ![Dark Shaman](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/dark_shaman.png) | ![Ogre Warlord](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/ogre_warlord.png) |
| Troll | Dark Shaman | Ogre Warlord |

All imported enemy images are 512 × 512 PNGs, 256 pixels per unit, bilinear filtered with mipmaps off. Runtime width is fitted to each enemy's existing collision radius, with a 0.4 world unit minimum. The sprite's lower contact point is aligned consistently by the crop script. Visual dimensions do not affect collision or targeting.

The Ogre Warlord uses one artwork identity for the standard, Frostlands, and Ashlands definitions. The existing authoritative phase drives orange Enraged and red Berserk rings and tint. Health remains in the existing boss HUD.

## Combat reference

| Cannonball | Bomb | Ballista bolt |
| --- | --- | --- |
| ![Cannonball](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/Cannonball.png) | ![Bomb](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/Bomb.png) | ![Ballista bolt](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/BallistaBolt.png) |

| Tesla spark | Frost burst | Fire impact |
| --- | --- | --- |
| ![Tesla spark](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/TeslaSpark.png) | ![Frost burst](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/FrostBurst.png) | ![Fire impact](../Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/FireImpact.png) |

Archer continues to use the approved M11-A Arrow sprite. Tesla arcs, Bomb/Frost radius rings, and Inferno beams retain their event-driven geometry. Projectile, impact, status, and phase visuals are cosmetic and read authoritative runtime state.
