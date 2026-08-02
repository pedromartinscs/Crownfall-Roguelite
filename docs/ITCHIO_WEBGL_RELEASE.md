# Crownfall itch.io WebGL release

This release adds a browser-playable upload to the existing Crownfall itch.io project. It does not replace or modify the downloadable Windows ZIP.

## Build, package, and serve

Use Unity 6000.4.0f1 with the Unity Hub module **WebGL Build Support** installed. From the repository root:

```powershell
./scripts/build-webgl.ps1
./scripts/package-webgl.ps1 -SkipBuild
./scripts/serve-webgl.ps1
```

The full build script compiles, installs/validates Tiny Swords, runs Edit and Play Mode tests, deletes stale WebGL output, and creates `Builds/WebGL/Crownfall/index.html`. `-SkipValidation` is available only for an already-validated iteration. The Editor menu equivalent is `Tools > Crownfall > Build > WebGL`.

The packaging script checks every build reference in `index.html`, itch.io's normal extracted-file/size/path limits, and the ZIP root before reporting sizes. Without `-SkipBuild` it produces a fresh build first. Its ignored output is:

```text
Releases/Crownfall-WebGL-v0.1.1-uncompressed.zip
├── index.html
└── Build/
    ├── Crownfall.data
    ├── Crownfall.framework.js
    ├── Crownfall.loader.js
    └── Crownfall.wasm
```

`index.html` must be at the ZIP root. `TemplateData/` is also valid when produced by a future template, but the current self-contained template does not need it. Never test by double-clicking `index.html`; use the local HTTP server. Its default address is `http://127.0.0.1:8080/`, and another non-privileged port can be selected with `-Port 8123`.

The validated v0.1.1 compatibility artifact contains 5 files totaling 125,060,231 extracted bytes; its ZIP is 29,395,997 bytes. The largest files are `Crownfall.wasm` (104,422,557 bytes), `Crownfall.data` (20,059,985 bytes), and `Crownfall.framework.js` (546,655 bytes). WebGL music contributes approximately 5.3 MiB before ZIP compression.

## Runtime behavior

- Target: desktop browsers with keyboard/mouse or a Unity-compatible browser gamepad. Mobile and touch controls are intentionally unsupported.
- Presentation: responsive 16:9 black letterboxing with a separate fullscreen button. Fullscreen is recommended.
- Input: click the canvas before using WASD, mouse buttons, Space, Q, Escape, or a gamepad. Focused gameplay keys and the mouse wheel do not scroll the host page.
- Quit: hidden in WebGL because a page cannot meaningfully quit; unchanged in Windows and the Editor.
- Frame rate: 60 FPS target in WebGL; Windows retains 120 FPS.
- Save: the same version-3 JSON schema and migrations are stored under PlayerPrefs key `com.crownfall-portfolio.crownfall.save.v3`. Storage is browser-profile and itch.io-origin specific, is not shared with Windows, and can be removed by clearing site data or using a temporary/private session.
- Audio: browser policy can suspend audio until the first click, key, or gamepad interaction. The current selected track resumes after focus returns without creating another music source. Master, Music, and SFX sliders remain independent.
- Build format: non-development Unity WebGL build, current Unity 6 WebGL rendering path, WebAssembly threads explicitly disabled, Unity build compression disabled, decompression fallback disabled, data caching enabled, and full exception stack traces. No service worker or PWA is added. This v0.1.1 candidate isolates static-host compression after inspection proved the prior Gzip build was already single-threaded.

Editor tests cover backend-independent save serialization, migration and recovery, platform choices, WebGL settings restoration, output/package validation, and focus-resume source accounting. Only a real browser can prove autoplay policy, browser storage persistence across reloads, pointer/mouse behavior, fullscreen/Escape handling, and a particular gamepad model.

## Upload to the existing itch.io project

1. Open the existing Crownfall project page on itch.io.
2. Choose **Edit game**.
3. Change or confirm **Kind of project** supports HTML/browser execution.
4. Keep the existing Windows ZIP uploaded and marked for **Windows**; do not replace or delete it.
5. Upload `Releases/Crownfall-WebGL-v0.1.1-uncompressed.zip` as a separate file.
6. Mark that ZIP as the file that is **played in the browser**.
7. Leave itch.io's **SharedArrayBuffer support** option off for this candidate; it does not require cross-origin isolation or WebAssembly threads.
8. Choose itch.io's click-to-launch/fullscreen presentation and retain a 16:9 viewport.
9. Save the update privately or as a draft first.
10. Play the uploaded browser build from the itch.io page.
11. Complete the manual checklist below.
12. Publish the updated page only after the uploaded build passes.

No upload is performed by repository tooling.

## Uploaded-build checklist

1. Click to launch; wait for the Unity loader and Crownfall title.
2. Confirm the crest, title, subtitle, four menu actions, and fullscreen control fit. Confirm there is no Quit action.
3. Start a New Run. Confirm menu/gauntlet music begins after the interaction and no duplicate track starts.
4. Verify WASD, mouse aim, left-click combo, right-click guard, Space dash, Q Crown Burst, Escape pause/resume, and one available gamepad.
5. Change Master, Music, and SFX volumes; reload the page and confirm the settings persist.
6. Switch tabs and return. Confirm input and the selected music resume, the run remains valid, and pause/time scale is not stuck.
7. Toggle fullscreen and return with Escape. Confirm the title, HUD, boon cards, boss panel, and results screen remain fully visible.
8. Reach wave 5. Confirm melee and Crown Burst reduce both the red Usurper fill and the numeric current/max HP label.
9. Cross 50% health, wait through the brief transition protection, and confirm the Usurper takes damage in phase two.
10. Defeat the boss. Confirm reinforcements/projectiles disappear and `THE CROWN ENDURES` appears once.
11. Use **View Source on GitHub** only as a direct click and confirm it opens the expected repository.
12. Review the browser console for new exceptions, missing files, decompression/MIME failures, or shader failures before publishing.

Known browser notes: compressed music can produce Unity `getFrequency() is not supported for compressed sound` warnings, and the optional URP FSR upscaler shader may be unavailable even though render scale is 1.0 and the game renders normally. Automated browser control can also be denied pointer-lock permission by its harness; verify normal mouse aiming in the uploaded player. Unity documents that Safari does not support IndexedDB for content running in an iframe, so itch.io-embedded Safari save persistence is not guaranteed; treat Chrome, Edge, or Firefox as the preferred save-capable desktop path and explicitly test Safari if it will be advertised. These observations do not affect the Windows build.
