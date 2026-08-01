# Gameplay architecture

## Runtime flow

`GameBootstrap` owns high-level state transitions only: setup, title, gameplay, pause, upgrade, route choice, and results. It loads `TinySwordsCatalog` from the ignored generated `Resources` folder, creates the current arena/player/director, and records run results. The bootstrap scene serializes only the public Crownfall script.

`RunPlan` and `RunSession` define the nine deterministic nodes. Every node has independent arena, encounter, and reward seeds. `DeterministicRandom` is the only random source used by reproducible planning and content.

## Arena and navigation

`ArenaGenerator` creates a compact cell definition, clears spawn radii, carves paths, validates reachability with flood fill, retries invalid candidates, and performs a deterministic repair as a final fallback. `ArenaRuntime` binds logical terrain, water, props, and blockers from the catalog. Its reusable breadth-first navigation buffers provide obstacle-aware enemy directions without a navigation package or per-frame allocations.

## Combat

`CombatantModel` implements health, stamina, invulnerability, guard arc, chip damage, guard break, recovery, and death without MonoBehaviour dependencies. `PlayerController` polls Input System devices, moves through `Rigidbody2D`, orients authored sprites, buffers combo input, and schedules dash/special windows.

`ICombatTarget` and `CombatHit` keep hit delivery common across the player, enemies, and siege structures. `UnitVisualController` handles state playback, facing, Y sorting, shadows, flash, and non-authored death presentation. `Projectile` and particle visuals use local pools.

## Enemies and encounters

`EnemyDecisionModel` is the testable behavior selector. `EnemyController` performs navigation, separation, telegraphs, state-specific attacks, elite modifiers, healing limits, and the Usurper pattern/phase state. `EncounterDirector` owns deterministic composition, waves, objectives, attack-slot coordination, unexpected-destruction cleanup, completion, and boss UI data. `EncounterTracker` is the pure soft-lock-resistant completion model.

## Progression, UI, saves, and audio

`UpgradeCatalog` is a typed registry of definitions and maximum ranks; `PlayerBuild` stores only logical ranks and derived combat modifiers. `CrownfallUI` builds scalable 1920x1080 reference layouts at runtime and supports Input System UI navigation. `CrownfallSaveService` stores only versioned primitive data under `Application.persistentDataPath` and safely recovers from missing, future, or malformed files. `ProceduralAudio` deterministically synthesizes concise sound effects in memory, so no audio binary is committed.

## Editor and release boundary

The Editor assembly validates and installs local art, prepares the public bootstrap scene, exposes development controls, and builds Windows x64. Generated art resources stay under ignored `Assets/Crownfall/Generated/`; local player output stays under ignored `Builds/`. Portable scripts discover the editor version and standard Unity Hub paths.
