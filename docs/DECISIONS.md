# Architecture decisions

## D-001 - Logical catalog boundary

Runtime code uses typed faction, unit, animation, sprite, particle, and UI identifiers. A generated `TinySwordsCatalog` resolves those identifiers to Unity objects. No versioned scene or prefab references ignored Tiny Swords GUIDs.

## D-002 - Disposable generated output

All generated clips, controllers, prefabs, definitions, catalog data, manifests, and the showcase scene live under `Assets/Crownfall/Generated/`. Reinstalling deletes and recreates this subtree. Source import settings may update ignored local `.meta` files.

## D-003 - Stable full-canvas animation slices

Animation sheets are sliced on the authored canvas grid (192, 320, 128, 64, or family-specific tree canvas), not by trimming nontransparent pixels. This preserves a consistent pivot and prevents animation jitter. Frame names are deterministic.

## D-004 - Deterministic paths, not GUIDs

The installer discovers sources only from normalized project-relative paths beneath `Assets/ThirdParty/PixelFrog/TinySwords`. It never persists source GUID values in versioned code or documents.

## D-005 - Rebuild is repair

`Install or Repair` validates sources, configures importers, then atomically rebuilds the generated subtree. This idempotency model removes stale output and makes validation clearer than incremental mutation.

## D-006 - Showcase scope

The showcase validates representative units, terrain, props/resources, one building, particles, and UI. It is generated tooling, not a game scene, and may be removed without affecting compilation.

## D-007 - Runtime-built game presentation

The versioned bootstrap scene contains only `GameBootstrap`. Arenas, actors, and UI are composed at runtime from Crownfall code and the typed generated catalog, preserving a reviewable public scene without local artwork GUIDs.

## D-008 - Explicit deterministic streams

Run structure, arena generation, encounter composition, reward offers, and enemy timing salts derive from explicit seeds. Visual camera shake is intentionally nondeterministic because it does not affect gameplay state or reproducibility.

## D-009 - Grid navigation without a package

Arena connectivity and enemy navigation share the same compact cell model. Flood fill validates reachability, while reusable breadth-first buffers produce local next-step directions. This avoids an external navigation dependency and guarantees every authored spawn is reachable.

## D-010 - Procedural audio and code-authored UI motion

All release sound effects are synthesized deterministically at runtime. UI fades use unscaled time and Unity UI directly. This keeps the repository free of external audio and tweening packages.
