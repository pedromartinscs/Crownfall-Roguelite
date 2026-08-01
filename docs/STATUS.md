# Crownfall status

Current milestone: playable Windows portfolio demo release candidate on `codex/crownfall-demo`.

- [x] Deterministic Tiny Swords installer preserved and expanded through typed logical resources.
- [x] Minimal public bootstrap and actionable missing-catalog screen.
- [x] Keyboard/mouse and gamepad-aware player combat and UI.
- [x] Deterministic nine-node run across three regions with route choices.
- [x] Connectivity-validated procedural arenas and grid navigation.
- [x] Warrior, Archer, Lancer, Monk, elite behavior, and group coordination.
- [x] Elimination, siege, survival, rewards, and soft-lock cleanup.
- [x] Eighteen upgrades with ranks, validity filtering, and behavioral synergies.
- [x] Two-phase Usurper boss, victory, defeat, results, and run statistics.
- [x] Procedural audio, pooled effects/projectiles, UI transitions, camera feedback, and authored deaths.
- [x] Portable compile/install/test/build scripts and Editor developer tools.
- [x] Windows x64 player created and launched successfully.
- [x] Final delete/reinstall, missing-pack compile, complete-suite rerun, and clean Git audit.

## Latest observed validation

- Exact editor: Unity `6000.4.0f1` (`8cf496087c8f`).
- Compile: exit `0`, with no C# compiler warning or error.
- Edit Mode: 31/31 passed, 0 failed, 0 skipped.
- Play Mode: 6/6 passed, including a deterministic nine-node run through victory; the original 5/5 smoke set also passed again immediately after regeneration.
- Installer: configured 410 source PNGs, generated 94 resources plus the manifest, and validation passed.
- Delete/reinstall: 95 non-metadata generated paths recreated with zero path differences; Unity exit `0`.
- Missing-pack simulation: public compile exit `0`; installer exit `1` with 43 actionable missing-source errors; local source restored and installer validation passed.
- Windows build: succeeded at `Builds/Windows/Crownfall/Crownfall.exe`; 188 files, 200,249,905 bytes (190.97 MiB).
- Standalone: title and deterministic seed `12345` gameplay launched; the process remained alive, final presentation was inspected, and Player.log contained no runtime exception.
- Safety: no generated or third-party artwork is tracked; only the permitted Tiny Swords README pair is tracked; build and Generated paths are ignored.

## Local demo milestones

- `7de9c8f` - `feat: add Crownfall gameplay foundation`
- `df9f6aa` - `feat: polish presentation and release tooling`
