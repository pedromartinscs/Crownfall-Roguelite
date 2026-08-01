# Crownfall status

Current milestone: final five-wave portfolio demo on `codex/final-polish`.

- [x] Deterministic Tiny Swords installer and public/local artwork boundary.
- [x] One connectivity-valid deterministic arena with no internal water cells.
- [x] Exactly five escalating waves with explicit pending-spawn lifecycle.
- [x] Recovery and deterministic three-choice boon after waves 1-4; no active route selection.
- [x] State-aware player/enemy animation loops and replayable combat one-shots.
- [x] Harmless animated sheep from inspected Idle/Grass sequences.
- [x] Two-phase Usurper, limited reinforcements, cleanup, and definitive victory results.
- [x] Tracked original menu/gauntlet/boss music and eleven mapped SFX with procedural fallback.
- [x] Independent master/music/SFX settings and safe version-2 to version-3 migration.
- [x] Natural full-run Play Mode coverage without `ForceComplete`.

## Latest observed validation

- Exact editor: Unity `6000.4.0f1` (`8cf496087c8f`).
- Compile: exit `0`, no C# warning or error.
- Edit Mode: 38/38 passed.
- Play Mode: 5/5 passed; natural five-wave victory test passed in about 6.4 seconds.
- Installer: configured 410 source PNGs, generated 98 assets, validation passed.
- Audio: 3 music clips and 11 imported SFX configured and validated.
- Delete/reinstall: 99 non-metadata generated paths recreated with zero path differences; restored catalog validation passed.
- Missing-pack simulation: public compile exit `0`; installer exit `1` with 43 actionable path/setup errors; all 410 ignored local PNGs restored.
- Windows x64: 189 files, 206,633,233 bytes (197.06 MiB on disk); Unity build report 206,388,289 bytes.
- Audio contribution: approximately 6 MiB in the build report (2.4 MiB boss, 2.2 MiB gauntlet, 1.3 MiB menu, plus short SFX).
- Standalone: title and `-crownfall-seed 12345` launches remained alive; seeded window identified as `Crownfall`; Player.log reported the seed and zero exception lines.
- Safety: final worktree clean; no generated or Tiny Swords artwork tracked; Builds and Logs remain ignored.
