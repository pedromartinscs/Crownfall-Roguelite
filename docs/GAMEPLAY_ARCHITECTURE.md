# Crownfall gameplay architecture

## Flow ownership

`GameBootstrap` owns title, gameplay, pause, inter-wave boon selection, and results. It creates one `ArenaRuntime`, one persistent player, and one `EncounterDirector` per run. `RouteChoice` remains only as a legacy enum/UI helper for source compatibility and is never entered by production gauntlet flow.

`RunPlan` wraps a single run node and a `GauntletPlan`. `GauntletPlan.Create(seed)` explicitly builds five `WaveDefinition` values. The seed derives arena, composition variation, elite, enemy timing, and boon streams without `UnityEngine.Random`.

## Wave lifecycle

`EncounterTracker` is a pure finite-state accounting model:

- `BeginWave` atomically reserves every planned spawn.
- `ResolveSpawn` decrements pending and increments living only on successful creation.
- `WaveSpawnSequenceActive`, `PendingSpawns`, `LivingEnemies`, and `InterWaveActive` jointly gate clear eligibility.
- `TryBeginInterWave` is a single-owner transition claim.
- Failed creation and unexpected destruction resolve accounting instead of soft-locking.
- Final-boss removal commits completion once; reinforcement and projectile cleanup follows before results.

`EncounterDirector` owns timing, creation, attack slots, UI status, boss reinforcements, and handoff to bootstrap. Tests can shorten timings, but use the same production lifecycle and normal `CombatHit` death/removal path.

## Animation

`UnitVisualController.PlayLoop` starts Idle or Run only when logical state changes. `PlayOneShot` and `Replay` intentionally restart guard, attacks, shoot, heal, dash, and charge. Player and enemy state updates therefore no longer reset looping clips to normalized time zero every frame.

## Arena and art boundary

`ArenaGenerator` creates a deterministic connected grid with clustered blockers and no internal Water cells. `ArenaRuntime` renders ground, clustered decoration, static blockers, and non-colliding sheep. Navigation, player, enemy, and boss spawns all use validated walkable cells.

All Tiny Swords artwork remains local and ignored. The installer creates units, animations, sheep ambient assets, prefabs, particles, and `TinySwordsCatalog` under `Assets/Crownfall/Generated/`. Versioned runtime code stores no ignored source GUID.

## Audio

The versioned `CrownfallAudioLibrary` in `Resources` contains direct references only to tracked Crownfall-owned WAV assets. `CrownfallAudioService` owns two crossfaded looping music sources plus a ten-source SFX pool. Imported mappings are preferred; generated procedural fallbacks cover optional/unmapped events.

`CrownfallAudioSetup` configures and validates importers through `AudioImporter`, creates/updates the library, reports exact missing paths, and is invoked by the Windows build pipeline.

## Persistence and UI

Save version 3 adds `musicVolume`. Version-2 data retains progress/settings and receives 0.75 music volume; malformed or future data returns safe defaults. The HUD reports objective, `WAVE X / 5`, hostiles, health, stamina, XP, seed, and boss phase/health. Victory offers fresh and same-seed replay plus the exact source URL.
