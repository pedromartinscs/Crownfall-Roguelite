# Architecture decisions

## D-001 — Logical catalog boundary

Runtime code uses typed faction, unit, animation, sprite, particle, and UI identifiers. A generated `TinySwordsCatalog` resolves those identifiers to Unity objects. No versioned scene or prefab references ignored Tiny Swords GUIDs.

## D-002 — Disposable generated output

All generated clips, controllers, prefabs, definitions, catalog data, manifests, and the showcase scene live under `Assets/Crownfall/Generated/`. Reinstalling deletes and recreates this subtree. Source import settings may update ignored local `.meta` files.

## D-003 — Stable full-canvas animation slices

Animation sheets are sliced on the authored canvas grid (192, 320, 128, 64, or family-specific tree canvas), not by trimming nontransparent pixels. This preserves a consistent pivot and prevents animation jitter. Frame names are deterministic: `<file>_000`, `<file>_001`, and so on.

## D-004 — Deterministic paths, not GUIDs

The installer discovers sources only from normalized project-relative paths beneath `Assets/ThirdParty/PixelFrog/TinySwords`. It never persists source GUID values in versioned code or documents.

## D-005 — Rebuild is repair

`Install or Repair` validates sources, configures importers, then atomically rebuilds the generated subtree. This simple idempotency model removes stale/incomplete output and makes validation easier than incremental mutation.

## D-006 — Showcase scope

The showcase validates representative units, terrain, props/resources, one building, particles, and UI. It is generated tooling—not a game scene—and may be removed without affecting compilation.
