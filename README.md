# Crownfall

**CROWNFALL: THE FIVE-WAVE GAUNTLET** is a polished single-player Unity portfolio demo: a short top-down 2D action roguelite built with Unity 6000.4.0f1 and the Universal 2D Renderer. A deterministic run uses one generated arena, five escalating waves, four boon choices, a two-phase final boss, and a definitive victory screen. Typical play time is approximately 7-10 minutes.

## Features

- Eight-direction movement and mouse/right-stick aim.
- Buffered two-hit combo, frontal stamina guard, guard break, invulnerable dash, and Crown Burst special.
- Warrior, Archer, Lancer, Monk, elite, and two-phase Usurper behaviors with coordinated attack slots.
- Five deterministic waves: Occupiers, Arrows in the Field, Charging Line, Black Guard, and the Usurper.
- Full health restoration and one of three deterministic contextual boon choices after waves 1-4.
- One connectivity-validated arena with readable lanes, clustered decoration, harmless animated sheep, and a continuous invisible physical perimeter.
- Original Crownfall-owned menu, gauntlet, and boss music plus eleven imported combat/UI event sounds.
- Independent master, music, and SFX volume; procedural fallback audio for unmapped or unavailable clips.
- Keyboard/mouse and gamepad UI navigation, safe persistence migration, automated tests, and reproducible Windows x64 and desktop-browser WebGL builds.
- New Run and Seeded Run. The seed reproduces arena layout, wave variations, elite selection, and boon offers.

## Controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move | WASD | Left stick |
| Aim | Mouse | Right stick |
| Light attack / combo | Left mouse | West button |
| Guard | Right mouse | Left trigger |
| Dash | Space | South button |
| Crown Burst | Q | North button |
| Pause | Escape | Start |

Development builds and the Editor additionally expose F1 (grant XP), F2 (complete the gauntlet for diagnostics), F3 (temporary invulnerability), and 1-4 (spawn an enemy archetype). The full tool window is at `Tools > Crownfall > Developer Tools`.

## Tiny Swords installation

Crownfall uses the Tiny Swords Free Pack by Pixel Frog. Raw third-party artwork is intentionally excluded from Git and is never copied into versioned assets.

1. Obtain Tiny Swords from its official Pixel Frog distribution.
2. Extract the unmodified pack beneath `Assets/ThirdParty/PixelFrog/TinySwords/` so the expected content folders are direct children.
3. Open the project in Unity 6000.4.0f1.
4. Run `Tools > Crownfall > Tiny Swords > Install or Repair`.
5. Run `Tools > Crownfall > Tiny Swords > Validate Installation`.

The installer recreates disposable resources under ignored `Assets/Crownfall/Generated/`. Gameplay requests art through the typed `TinySwordsCatalog`; versioned gameplay code and the bootstrap scene contain no local source GUIDs. Sheep Idle and Grass sequences are generated through the same boundary. Without the local pack, the public project still compiles and presents actionable setup guidance.

## Audio

The tracked WAV files under `Assets/Crownfall/Audio/Imported/` are original project-owned assets. Run `Tools > Crownfall > Audio > Configure and Validate` after import changes. Music preserves its authored sample rate, remains stereo, streams as Vorbis at quality 0.7, does not preload, and loads in the background. Short SFX preserve authored sample rate, import as mono ADPCM, decompress on load, and preload.

`CrownfallAudioLibrary` maps gameplay events to imported clips. `CrownfallAudioService` uses separate crossfaded music sources and a ten-source overlapping SFX pool. Menu/confirmation, guard break, upgrade, boss phase, defeat, and any missing clip retain deterministic procedural fallbacks.

## Validation and build

Portable PowerShell entry points locate the exact editor declared in `ProjectSettings/ProjectVersion.txt`:

```powershell
./scripts/compile.ps1
./scripts/install-tiny-swords.ps1
./scripts/test.ps1
./scripts/build-windows.ps1
./scripts/build-webgl.ps1
./scripts/package-webgl.ps1
```

Audio batch validation:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.4.0f1\Editor\Unity.exe'
& $unity -batchmode -nographics -projectPath (Get-Location) -executeMethod Crownfall.Editor.CrownfallAudioSetup.ConfigureAndValidateBatch -logFile Logs/audio-configure.log
```

The Windows build command validates audio, installs and validates Tiny Swords, runs the project test wrapper, and creates ignored output at `Builds/Windows/Crownfall/Crownfall.exe`. Launch with `-crownfall-seed 12345` for deterministic standalone QA.

The WebGL command creates an itch.io-oriented release at `Builds/WebGL/Crownfall/index.html`. Package it with `scripts/package-webgl.ps1`, then serve it over HTTP with `scripts/serve-webgl.ps1`; do not test by opening `index.html` directly. WebGL targets desktop browsers at 60 FPS, hides the meaningless Quit action, preserves a responsive 16:9 canvas and fullscreen control, and stores the existing version-3 JSON schema in browser-local PlayerPrefs. See [the itch.io WebGL release guide](docs/ITCHIO_WEBGL_RELEASE.md).

## Architecture highlights

- `GauntletPlan` deterministically defines exactly five waves; `EncounterDirector` owns one explicit pending/active/inter-wave/boss lifecycle.
- Planned enemies are reserved before delayed creation. Failed creation and unexpected destruction resolve accounting without arbitrary waits.
- `UnitVisualController` separates state-aware looping animation from replayable one-shots.
- Arena, wave, elite, and contextual boon randomness uses explicit deterministic streams; boon choice history is part of offer context, while cosmetic pitch and sheep timing do not affect gameplay state.
- Every player/enemy movement candidate is radius-constrained inside the arena; defensive recovery returns an invalid living actor to the nearest safe walkable cell.
- Four boon points support Rank II standard boons and Rank I transformative boons. Battle Mend remains only as a compatibility identifier and is never offered.
- The victory screen supports a fresh run, same-seed replay, title return, and the exact source link: <https://github.com/pedromartinscs/Crownfall-Roguelite>.

See [game design](docs/GAME_DESIGN.md), [architecture](docs/GAMEPLAY_ARCHITECTURE.md), and the [playtest report](docs/PLAYTEST_REPORT.md).

## License and attribution

Copyright (c) 2026 Pedro Martins Costa de Souza. The Crownfall source code is public for portfolio and evaluation purposes; no license granting redistribution or commercial reuse has been issued.

Tiny Swords is created by Pixel Frog and remains governed by its own license. Its source artwork and installer-generated derivatives are not distributed by this repository.
