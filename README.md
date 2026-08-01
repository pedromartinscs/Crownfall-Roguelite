# Crownfall

Crownfall is a single-player top-down 2D action roguelite built with Unity 6000.4.0f1 and the Universal 2D Renderer. It is a portfolio demo focused on responsive combat, deterministic procedural content, distinct enemy AI, data-driven upgrades, editor tooling, persistence, automated tests, and reproducible Windows builds.

The last loyal Blue Warrior crosses three occupied regions, breaks Red, Purple, and Black formations, and confronts the two-phase Usurper. A seeded run contains nine combat nodes and normally targets about 15-25 minutes.

## Features

- Eight-direction movement and mouse/right-stick aim.
- Buffered two-hit combo, frontal stamina guard, guard break, invulnerable dash, and Crown Burst special.
- Warrior, Archer, Lancer, and Monk enemies with coordinated attack slots and navigation over a connectivity-validated arena grid.
- Elite modifiers, elimination, siege, and survival encounters.
- Three deterministic regions, route choices, recovery rewards, and a multi-phase final boss.
- Eighteen rankable upgrades, including behavioral dash, riposte, execution, retaliation, special echo, and low-health synergies.
- Keyboard/mouse and gamepad UI navigation.
- Versioned settings and run statistics with safe malformed-save recovery.
- Original deterministic procedural sound effects; no external audio is included.
- Local Tiny Swords installation, automated validation, Edit Mode and Play Mode coverage, and Windows x64 build automation.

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

The pause screen lists current upgrades and the run seed. The title screen supports a typed seeded run.

Development builds and the Editor additionally expose F1 (grant XP), F2 (complete encounter), F3 (temporary invulnerability), and 1-4 (spawn each enemy archetype). The full tool window is at `Tools > Crownfall > Developer Tools`.

## Tiny Swords installation

Crownfall uses the Tiny Swords Free Pack by Pixel Frog. Raw third-party artwork is intentionally excluded from Git and is never copied into versioned assets.

1. Obtain Tiny Swords from its official Pixel Frog distribution.
2. Extract the unmodified pack beneath `Assets/ThirdParty/PixelFrog/TinySwords/` so the expected `Buildings`, `Factions`, `Particle FX`, `Terrain`, `UI Elements`, and `Units` folders are direct children.
3. Open the project in Unity 6000.4.0f1.
4. Run `Tools > Crownfall > Tiny Swords > Install or Repair`.
5. Run `Tools > Crownfall > Tiny Swords > Validate Installation`.

The installer configures the ignored source importers and recreates all disposable resources under ignored `Assets/Crownfall/Generated/`. Gameplay requests art through the typed `TinySwordsCatalog`; versioned gameplay code and the bootstrap scene contain no local source GUIDs. Without the local pack, the public project still compiles and shows actionable setup guidance.

## Validation and build

Portable PowerShell entry points discover the exact version from `ProjectSettings/ProjectVersion.txt` and locate the matching Unity Hub editor:

```powershell
./scripts/compile.ps1
./scripts/install-tiny-swords.ps1
./scripts/test.ps1
./scripts/build-windows.ps1
```

Equivalent direct commands from the repository root are:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.4.0f1\Editor\Unity.exe'
& $unity -batchmode -nographics -quit -projectPath (Get-Location) -logFile Logs/compile.log
& $unity -batchmode -nographics -projectPath (Get-Location) -executeMethod Crownfall.Editor.TinySwordsBatch.InstallAndValidate -logFile Logs/tiny-swords-install.log
& $unity -batchmode -nographics -projectPath (Get-Location) -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile Logs/editmode-tests.log
& $unity -batchmode -nographics -projectPath (Get-Location) -runTests -testPlatform PlayMode -testResults Logs/playmode-results.xml -logFile Logs/playmode-tests.log
& $unity -batchmode -nographics -projectPath (Get-Location) -executeMethod Crownfall.Editor.Build.CrownfallBuildBatch.BuildWindows -logFile Logs/windows-build.log
```

The Editor build command is `Tools > Crownfall > Build > Windows`. Output is ignored at `Builds/Windows/Crownfall/Crownfall.exe`. For deterministic standalone QA, launch with `-crownfall-seed 12345`.

## Architecture highlights

- A minimal public bootstrap scene creates runtime state and loads the generated catalog through a logical `Resources` boundary.
- Run plans, upgrade offers, arena candidates, encounter compositions, and timing salts use explicit deterministic random streams.
- Pure models cover damage, guard, invulnerability, upgrades, run planning, arena connectivity, enemy decisions, encounter completion, and saves.
- Runtime components separate flow, input/player combat, enemy behavior, encounter direction, arena presentation/navigation, UI, procedural audio, effects, and persistence.
- Common projectiles and particle effects are pooled. Versioned scenes never depend on ignored artwork.

See [game design](docs/GAME_DESIGN.md), [architecture](docs/GAMEPLAY_ARCHITECTURE.md), and the [playtest report](docs/PLAYTEST_REPORT.md).

## License and attribution

Copyright (c) 2026 Pedro Martins Costa de Souza. The Crownfall source code is public for portfolio and evaluation purposes; no license granting redistribution or commercial reuse has been issued.

Tiny Swords is created by Pixel Frog and remains governed by its own license. The Tiny Swords source artwork and installer-generated derivatives are not distributed by this repository.
