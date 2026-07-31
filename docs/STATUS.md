# Tiny Swords pipeline status

Current milestone: deterministic installer pipeline complete and validated on 2026-07-31.

- [x] Repository and Unity version audited.
- [x] Complete local directory and PNG dimensions audited.
- [x] Asset-family slicing profiles established from actual files.
- [x] Public/local separation implemented.
- [x] Installer and generated showcase implemented.
- [x] Batch entry point and Edit Mode tests implemented.
- [x] Compile, test, delete/reinstall, absent-pack, and repository-safety validation completed.
- [x] Successful local milestone commits created.

## Validation record

- Exact editor: Unity `6000.4.0f1` at the standard Unity Hub path.
- Clean compile: exit `0`; no C# compiler errors.
- Batch install/validate: exit `0`; 410 source PNGs configured; 21 generated resources plus the manifest; showcase structure validation succeeded.
- Edit Mode: 15/15 tests passed, 0 failed, 0 skipped (the parameterized slicing suite includes normal units, Lancers, terrain, particles, and tall tree canvases).
- Destructive recovery: verified and removed only `Assets/Crownfall/Generated/`, then reinstalled; the same 22 non-metadata paths were recreated and validation passed.
- Missing-pack simulation: temporarily moved the five ignored source directories to a verified `C:\tmp` path and restored them in `finally`; public compile exited `0`, installer exited `1`, and reported every missing/misplaced directory with repair instructions.
- Safety audit: no Generated asset and no third-party file other than the permitted README pair is tracked; generated and source artwork paths are ignored; no unexpected versioned binaries or local source GUID references were found.

Generated showcase: `Assets/Crownfall/Generated/Scenes/TinySwordsShowcase.unity` (ignored and reproducible).

## Local milestones

- `79ca292` — `docs: audit Tiny Swords asset pipeline`
- `91bea91` — `feat: add deterministic Tiny Swords installer`

Update this document after every validated milestone. It must describe observed results, not intended results.
