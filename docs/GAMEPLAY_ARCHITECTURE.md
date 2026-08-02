# Crownfall gameplay architecture

## Flow ownership

`GameBootstrap` owns title, gameplay, pause, inter-wave boon selection, and results. It creates one `ArenaRuntime`, one persistent player, and one `EncounterDirector` per run. A run-local `BoonProgression` records ordered selections, the most recent selection, and points spent; it resets with every new run and is not persisted. `RouteChoice` remains only as a legacy enum/UI helper for source compatibility and is never entered by production gauntlet flow.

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

`ArenaGenerator` creates a deterministic connected grid with clustered blockers and no internal Water cells. `ArenaRuntime` renders ground, clustered decoration, static blockers, and non-colliding sheep. It also creates four overlapping-corner, 1.5-unit-thick static `BoxCollider2D` walls under `Arena Boundaries`; these have no sprite or `ArenaObstacle` marker, so they contain actors without affecting ranged line-of-sight checks.

`ConstrainActorPosition`, `IsActorSafelyInside`, and `RecoverActorPosition` define the central actor-position invariant. The safe rectangle combines the physical border depth, actor radius, and a small numerical epsilon. Player movement, dash, and knockback plus enemy pursuit, retreat, reposition, separation, knockback, Lancer charge, and boss charge constrain every candidate before `MovePosition`. A living actor found outside is immediately moved to the nearest safe walkable cell, outward movement is cleared, and Editor/development builds log its type and old/new positions. Navigation, player, enemy, and boss spawns continue using validated walkable cells.

All Tiny Swords artwork remains local and ignored. The installer creates units, animations, sheep ambient assets, prefabs, particles, and `TinySwordsCatalog` under `Assets/Crownfall/Generated/`. Versioned runtime code stores no ignored source GUID.

## Audio

The versioned `CrownfallAudioLibrary` in `Resources` contains direct references only to tracked Crownfall-owned WAV assets. `CrownfallAudioService` owns two crossfaded looping music sources plus a ten-source SFX pool. Imported mappings are preferred; generated procedural fallbacks cover optional/unmapped events.

`CrownfallAudioSetup` configures and validates importers through `AudioImporter`, creates/updates the library, reports exact missing paths, and is invoked by both build pipelines. Desktop music remains Streaming/Vorbis. A WebGL build scope temporarily imports only the three music clips as Compressed In Memory/AAC at quality 0.65, then restores and reimports the exact desktop settings; short SFX are unchanged.

## Persistence and UI

Save version 3 adds `musicVolume`. Version-2 data retains progress/settings and receives 0.75 music volume; malformed or future data returns safe defaults. `CrownfallSaveService` selects a file backend on Windows and in the Editor, while WebGL player builds store the same JSON and migration behavior under the namespaced PlayerPrefs key `com.crownfall-portfolio.crownfall.save.v3`. Browser storage is deliberately independent from the Windows save file.

`CrownfallPlatform` centralizes the two intentional runtime differences: WebGL targets 60 FPS and omits Quit, while desktop remains at 120 FPS and retains it. Focus restoration asks the existing audio service to resume only its selected stopped music source, so repeated hooks cannot stack sources. The HUD reports objective, `WAVE X / 5`, hostiles, health, stamina, XP, seed, and boss phase/current/max health. Victory offers fresh and same-seed replay plus the exact source URL.

The build layer keeps Windows and WebGL outputs separate. WebGL uses a small custom Unity template for a black responsive 16:9 frame, canvas focus, fullscreen, gameplay-key scroll suppression, and Unity persistent-data autosynchronization. The itch.io compatibility pipeline explicitly disables WebAssembly threads, Unity build compression, and decompression fallback while retaining data caching and full exception stack traces. Its uncompressed output is an isolated experiment after the prior Gzip build was proven single-threaded.

The five-wave boon catalog excludes Battle Mend, caps standard effects at Rank II, and keeps Phantom Dash/Royal Echo at Rank I. `BoonOfferContext` combines run seed, offer index, current build, most recent selection, and ordered history. Offers reserve the latest valid rank-up first, one other owned incomplete boon second, then deterministic unowned choices; maximized, inactive, and duplicate IDs are filtered. The UI distinguishes `NEW BOON` from `UPGRADE BOON`, and `GameBootstrap` validates the selected ID against the live offer and consumes each screen once.
