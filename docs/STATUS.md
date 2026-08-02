# Crownfall status

Current milestone: itch.io WebGL compatibility candidate on `codex/webgl-itch-compatibility`.

- [x] Deterministic Tiny Swords installer and public/local artwork boundary.
- [x] One connectivity-valid deterministic arena with no internal water cells.
- [x] Exactly five escalating waves with explicit pending-spawn lifecycle.
- [x] Full current-maximum-health restoration and deterministic contextual three-choice boon after waves 1-4; no active route selection.
- [x] Four-point boon progression with Rank-II standard caps, Rank-I transformative caps, and no active Battle Mend.
- [x] Continuous invisible arena perimeter, radius-aware movement containment, tangential retreat, and defensive nearest-walkable recovery.
- [x] State-aware player/enemy animation loops and replayable combat one-shots.
- [x] Harmless animated sheep from inspected Idle/Grass sequences.
- [x] Two-phase Usurper, limited reinforcements, cleanup, and definitive victory results.
- [x] Tracked original menu/gauntlet/boss music and eleven mapped SFX with procedural fallback.
- [x] Independent master/music/SFX settings and safe version-2 to version-3 migration.
- [x] Natural full-run Play Mode coverage without `ForceComplete`.
- [x] Production-path Usurper melee, Crown Burst, health UI, phase-two, cleanup, and victory coverage.
- [x] Separate Windows and WebGL build pipelines with reversible platform settings.
- [x] Browser-specific save, frame-rate, Quit, focus/audio, responsive template, packaging, and local HTTP tooling.

## Latest observed validation

- Exact editor: Unity `6000.4.0f1` (`8cf496087c8f`).
- Compile: exit `0`, no C# warning or error.
- Edit Mode: 54/54 passed.
- Play Mode: 15/15 passed; natural five-wave victory still uses production accounting without `ForceComplete` or tracker mutation.
- Installer: configured 410 source PNGs, generated 98 assets, validation passed.
- Audio: 3 music clips and 11 imported SFX configured and validated.
- Delete/reinstall: 99 non-metadata generated paths recreated with zero path differences; restored catalog validation passed.
- Missing-pack simulation: public compile exit `0`; installer exit `1` with 43 actionable path/setup errors; all 410 ignored local PNGs restored.
- Windows x64: 189 files, 206,643,379 bytes (197.07 MiB on disk); Unity build report 206,398,435 bytes.
- Audio contribution: approximately 6 MiB in the build report (2.4 MiB boss, 2.2 MiB gauntlet, 1.3 MiB menu, plus short SFX).
- Standalone: normal and `-crownfall-seed 12345` launches remained alive and responsive; Player.log reported seed `12345` with zero exception and zero error lines.
- WebGL Build Support: installed for the required Unity 6000.4.0f1 editor.
- Thread diagnosis: the prior Gzip build was already single-threaded (`PlayerSettings.WebGL.threadsSupport` serialized false, loader `hasWasmThreads` false, and the WASM validates without thread features). SharedArrayBuffer and multithreading are therefore eliminated as the cause of its itch.io loading failure.
- WebGL compatibility candidate: 5 files, 125,060,231 extracted bytes; threads explicitly disabled, compression Disabled, decompression fallback disabled, and data caching retained. The ZIP is 29,395,997 bytes with `index.html` at its root.
- Local HTTP/browser: all five exact extracted ZIP files returned HTTP 200. The automated release-candidate browser smoke loaded the title in 7.6 seconds and started a run. Six compressed-audio frequency warnings and one optional URP upscaler warning were observed; the automation harness also denied pointer lock, but gameplay still loaded and rendered.
- Browser limitation: Unity documents that Safari cannot use IndexedDB from an iframe, so PlayerPrefs save persistence on an itch.io-embedded Safari player is not guaranteed. Chrome, Edge, and Firefox are the preferred save-capable desktop targets.
- Safety: no generated or Tiny Swords artwork is tracked; Builds, Releases, Logs, Library, Temp, Generated, and local third-party content remain ignored.
