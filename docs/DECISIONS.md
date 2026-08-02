# Architecture decisions

## D-001 - Logical catalog boundary

Runtime code uses typed faction, unit, animation, sprite, ambient, particle, and UI identifiers. A generated `TinySwordsCatalog` resolves them to Unity objects. No versioned scene or prefab references ignored Tiny Swords GUIDs.

## D-002 - Disposable generated output

All Tiny Swords-derived clips, controllers, prefabs, scenes, catalogs, and manifests live under ignored `Assets/Crownfall/Generated/`. Reinstalling deletes and recreates the subtree.

## D-003 - Stable full-canvas animation slices

Animation sheets use authored canvases rather than trimmed pixels, preserving pivots and preventing jitter.

## D-004 - Deterministic paths, not source GUIDs

The installer discovers normalized paths beneath `Assets/ThirdParty/PixelFrog/TinySwords` and never persists ignored source GUIDs in versioned content.

## D-005 - Rebuild is repair

`Install or Repair` validates sources, configures importers, and atomically recreates disposable output.

## D-006 - Runtime-built presentation

The versioned bootstrap scene contains only `GameBootstrap`. Runtime code composes the arena, actors, audio service, and UI.

## D-007 - Explicit deterministic streams

Arena layout, wave variations, elite choice, enemy timing salts, and boon offers derive from explicit seeds. Camera shake, audio pitch, and ambient sheep timing are cosmetic.

## D-008 - Grid navigation without a package

Flood fill validates connectivity while reusable breadth-first buffers route enemies around blocked cells.

## D-009 - One arena and one five-wave state machine

The portfolio release uses `GauntletPlan` and one arena. Every planned spawn is reserved before delayed creation. Pending, living, spawning, inter-wave, boss, and completion states prevent empty-wave races and duplicate transitions without arbitrary waits.

## D-010 - State-aware animation requests

Looping Idle and Run start only on logical state changes. Replayable attacks and specials intentionally restart. This removes per-frame `Animator.Play` resets while preserving combat responsiveness.

## D-011 - Owned imported audio with fallback

Tracked Crownfall WAV assets are allowed direct versioned GUID references through `CrownfallAudioLibrary`; the Tiny Swords restriction does not apply to project-owned audio. `CrownfallAudioService` uses imported mappings first and deterministic procedural clips as safe fallbacks.

## D-012 - No fake internal water

The final gauntlet generates no internal Water cells and never renders the raw water-background sprite as a square pond. Clustered blockers preserve deterministic connectivity and combat readability.

## D-013 - Ambient sequences require inspection

Sheep Idle and Grass were visually inspected and are generated as non-colliding loops. Tree1 was confirmed as wind/idle, but combat trees remain static for clarity; damage or harvesting sequences are never used as idle.

## D-014 - Arena containment is a movement invariant

Decorative border colliders are not authoritative because their silhouettes can contain gaps. Four continuous invisible static walls provide the physics layer, while every actor movement candidate is radius-constrained through `ArenaRuntime`. Nearest-walkable recovery exists only as a defensive fallback for an already-invalid living actor and does not alter encounter accounting.

## D-015 - Four-point contextual boon progression

The five-wave release grants exactly one boon point after waves 1-4. Standard active boons cap at Rank II, Phantom Dash and Royal Echo cap at Rank I, and Battle Mend is inactive because each inter-wave transition restores full current maximum health. Offers deterministically prioritize the latest incomplete selection, then another owned incomplete boon, then new choices using the run seed, offer index, and ordered choice history.

## D-016 - Platform-specific persistence behind one schema

Windows and Editor builds retain the existing atomic JSON file backend. WebGL uses a namespaced PlayerPrefs JSON value because the save is small and browser-close filesystem synchronization is less predictable. Both backends share serialization, version-2 migration, future-version rejection, malformed-data recovery, and defaults; saves are not transferred between platforms.

## D-017 - Reversible WebGL audio import scope

The authored WAV files and desktop importer settings are authoritative. WebGL builds temporarily change only long music to Compressed In Memory AAC, then restore Streaming Vorbis even when a build fails. SFX remain mono ADPCM/Decompress On Load. This avoids unsupported browser streaming without inflating all music to uncompressed memory or changing source files.

## D-018 - Static-host-compatible WebGL release

WebGL uses Unity 6's current WebGL rendering path, Gzip with decompression fallback, data caching, and full exception stack traces. A minimal custom template supplies responsive 16:9 sizing, black letterboxing, focus and scroll containment, and fullscreen without adding a service worker or marketing shell. Windows output and settings remain independent.

## D-019 - Boss readability without balance changes

Production-path tests prove melee, Crown Burst, health ratio, phase transition, post-transition damage, cleanup, and victory. The existing health and damage values remain unchanged. Current/max HP text supplements the red fill because a small valid hit against the wave-scaled health pool can be difficult to perceive.

## D-020 - Isolate itch.io compression compatibility

Inspection of the prior Gzip artifact proved it was already single-threaded: the project setting was false, the generated loader declared no WebAssembly thread support, and the WASM validated with thread features disabled. The v0.1.1 compatibility candidate therefore keeps `PlayerSettings.WebGL.threadsSupport` explicitly false and changes only compression to Disabled with decompression fallback off. Data caching, exception support, audio overrides, template behavior, persistence, rendering, memory settings, gameplay, and Windows settings remain unchanged.
