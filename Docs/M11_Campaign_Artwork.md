# M11-D.2 Campaign Selection artwork

## Direction and assets

The campaign menu uses a restrained blue-gray stone and timber background,
bronze and gold accents, and three painterly regional panoramas. The regional
illustrations are menu scenes, not battlefield maps. They follow the approved
castle colors and materials: sunlit green valleys and blue roofs, snowy pines
and blue-silver mountains, and charcoal fortifications above volcanic ground.
All artwork was generated for this project with OpenAI image generation after
inspection of the existing regional castle and ground art. No interactive
text, stars, locks, or progression values are baked into the images.

Four PNGs are stored under
`Assets/_Project/Art/Campaign/Resources/CampaignMenu/`: `Background`,
`Greenlands`, `Frostlands`, and `Ashlands`. The builder imports them as
single sprites with mipmaps off, bilinear sampling, maximum size 2048, and
default platform compression. The regional card uses the upper 70 percent
of each panorama. The background and cards have color fallbacks if art is
missing at build time. The artwork does not alter regional environment assets.

## Layout and state

The existing Screen Space Overlay canvas, 1080 × 1920 scaler, Safe Area
fitter, campaign controller, and battle navigation remain. Three 1000 × 462
regional cards fit vertically under the title and campaign status. Each has
a landscape illustration, region progress heading, and four level buttons in
two rows. Twelve 440 × 90 touch targets remain visible without scrolling.
The Replay Tutorial button sits at the bottom as a secondary action.

Available levels use a green-bronze button, completed levels a warmer bronze
button, and locked levels a subdued stone button with a geometric lock icon.
Gold filled stars and outlined empty stars are rendered from each level's stored
best result. The total count comes from campaign progression and remains out
of 36. Button and icon layers do not intercept input. The builder menu item
`Medieval Defense/Rebuild Campaign Selection Artwork` regenerates the scene
without changing levels, saves, or progression logic.

## Validation

Final Unity 6000.3.8f1 results: **139/139 EditMode** and **94/94 PlayMode**.
The new PlayMode check covers regional mappings, twelve level identities,
art and input layers, locks, empty and earned stars, total stars, and refresh
after a recorded victory. Existing campaign and tutorial suites remain green.
The final 1080 × 1920 Game View was inspected in the Unity Editor with the
user's completed campaign (33/36 stars). The three headings, cards, twelve
buttons, individual stars, total, and Replay Tutorial fit and remain legible.
The Editor displayed the target at 0.46 scale to fit the desktop window.

Fresh, partially progressed, and individually unlocked regional states were
tested through isolated progression data but were not separately rendered.
1080 × 2340 and 1080 × 2400, Android device performance, physical touch
usability, and final visual acceptance remain unverified.
