# Tiny Swords installation pipeline plan

1. Audit the Unity version, repository, Git state, and every local Tiny Swords file.
2. Keep public runtime types independent of local artwork and isolate all disposable output under `Assets/Crownfall/Generated/`.
3. Implement deterministic path validation, asset-family classification, fixed-canvas slicing, importer configuration, generated animation/catalog/prefab resources, and a generated showcase.
4. Expose menu commands and a batch-mode install-and-validate entry point.
5. Cover missing assets, required structure, slicing, path mapping, output containment, idempotency, and showcase catalog completeness with Edit Mode tests.
6. Compile, test, install, delete, reinstall, compare manifests, simulate absent artwork, and audit Git safety before local milestone commits.

The initial showcase set is deliberately smaller than the complete pack, but importer classification covers every PNG family. Unsupported/ambiguous presentation sheets remain documented rather than guessed at runtime.
