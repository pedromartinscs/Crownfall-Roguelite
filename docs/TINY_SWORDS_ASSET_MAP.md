# Tiny Swords local asset map

Audit source: local pack under `Assets/ThirdParty/PixelFrog/TinySwords/` on 2026-07-31. The audit found 410 PNG, 18 Aseprite, 502 local metadata, 33 `.DS_Store`, and the versioned installation README. Third-party content is intentionally not reproduced here.

## Directory and faction structure

- `Buildings/{Black,Blue,Purple,Red,Yellow} Buildings/`: Archery, Barracks, Castle, House1–3, Monastery, Tower.
- `Units/{Black,Blue,Purple,Red,Yellow} Units/{Archer,Lancer,Monk,Pawn,Warrior}/`.
- `Units/Units (aseprite in Blue only)/`: five editable Blue unit sources; ignored and never consumed by the installer.
- `Particle FX/`: Dust 01–02, Explosion 01–02, Fire 01–03, Water Splash.
- `Terrain/Decorations/`: Bushes, Clouds, Rocks, Rocks in the Water, Rubber Duck.
- `Terrain/Resources/`: Gold resources/stones, meat/sheep, tools, trees/wood.
- `Terrain/Tileset/`: five color tilemaps, shadow, water background, water foam.
- `UI Elements/`: store-page composition sheets plus game-ready banners, bars, buttons, cursors, 25 avatars, 12 icons, papers, ribbons, swords, and wood-table elements.

## Unit animation canvases

All five factions share identical PNG dimensions and names.

| Unit | Animation | Sheet dimensions | Authored canvas / frame count |
|---|---|---:|---:|
| Archer | Idle | 1152×192 | 192×192 / 6 |
| Archer | Run | 768×192 | 192×192 / 4 |
| Archer | Shoot | 1536×192 | 192×192 / 8 canvas frames |
| Archer | Arrow | 64×64 | single sprite |
| Warrior | Idle | 1536×192 | 192×192 / 8 |
| Warrior | Run, Guard | 1152×192 | 192×192 / 6 |
| Warrior | Attack1, Attack2 | 768×192 | 192×192 / 4 |
| Monk | Idle / Run | 1152×192 / 768×192 | 192×192 / 6, 4 |
| Monk | Heal, Heal Effect | 2112×192 | 192×192 / 11 |
| Pawn | Idle variants | 1536×192 | 192×192 / 8 |
| Pawn | Run variants | 1152×192 | 192×192 / 6 |
| Pawn | Interact Axe/Pickaxe | 1152×192 | 192×192 / 6 |
| Pawn | Interact Knife | 768×192 | 192×192 / 4 |
| Pawn | Interact Hammer | 576×192 | 192×192 / 3 |
| Lancer | Idle | 3840×320 | 320×320 / 12 |
| Lancer | Run and directional Defence | 1920×320 | 320×320 / 6 |
| Lancer | directional Attack | 960×320 | 320×320 / 3 |

The source pack's prior tight-slice metadata sometimes exposes extra disconnected pieces as sprites (arrows/effects) and therefore does not reliably equal authored frame count. Crownfall uses the full canvas cells above for stable pivots. Archer Shoot is eight authored canvas frames even though tight component detection may report ten shapes.

## Terrain and resource profiles

- Tilemaps: 576×384, sliced on a 64×64 grid (9×6, 54 tiles). Terrain tile size is 64 pixels.
- Shadow: 192×192, 64×64 grid (3×3). Water background: single 64×64.
- Water Foam: 3072×192, 192×192, 16 frames.
- Bushes: 1024×128, 128×128, 8 frames each.
- Water rocks: 1024×64, 64×64, 16 frames each.
- Rocks: four single 64×64 sprites. Clouds: eight separate 576×256 compositions; treated as single sprites.
- Rubber Duck: 96×32, 32×32, 3 frames.
- Gold resource/stones: static 128×128; highlight sheets are 768×128, 6 frames of 128×128.
- Sheep: Grass 1536×128 (12), Idle 768×128 (6), Move 512×128 (4), all 128×128.
- Trees 1–2: 1536×256, 8 frames of 192×256. Trees 3–4: 1536×192, 8 frames of 192×192. Stumps are static 192×256.
- Meat, tools, and wood resource: single 64×64 sprites.

## Particle profiles

- Dust 01: 512×64 / 8 frames; Dust 02: 640×64 / 10 frames.
- Fire 01–03: 512/640/768×64 / 8, 10, 12 frames.
- Explosion 01: 1536×192 / 8 frames; Explosion 02: 1920×192 / 10 frames.
- Water Splash: 1728×192 / 9 frames.

## Buildings and UI

Buildings are single sprites. Per faction: Archery and Barracks 192×256; Castle 320×256; Houses 128×192; Monastery 192×320; Tower 128×256.

Game-ready UI includes 64×64 icons/fills/tiny buttons, 128×128 small buttons, 256×256 avatars, 320×320 large buttons/papers, 320×64 bar bases, and larger composition sheets. The showcase uses standalone UI elements (button, icon, and bar) as single sprites. Store-page banners/ribbons and irregular multi-element sheets are presentation atlases with uneven transparent margins; their individual sub-elements are intentionally classified as ambiguous and are not cataloged in the initial showcase. They remain importable as full sprites until a semantic UI atlas specification is added.

## Uncertain or exceptional assets

- Tight component slicing in the pack metadata splits some projectiles/effects from unit frames. Crownfall deliberately uses full authored cells.
- Store-page UI composition atlases and `Swords.png` have irregular arrangements and are not semantically named by the source. They are unsupported as individual catalog entries in the initial pipeline.
- `.aseprite` sources are optional authoring files, Blue-only for units, and never required by installation.
- The installer does not treat `.DS_Store` or supplied local `.meta` GUIDs as source data.
