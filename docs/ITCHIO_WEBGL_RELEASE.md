# Crownfall itch.io and Windows release packaging

The browser version is live and working on the existing Crownfall itch.io project. This guide records the archive-path incident, the permanent packaging fix, and the reproducible WebGL and Windows release procedure. Repository tooling does not upload either artifact.

## Incident and exact root cause

The hosted player stalled because itch.io returned `404 Not Found` for:

```text
https://html-classic.itch.zone/html/18638190/Build/Crownfall.loader.js
```

The generated `index.html` was correct. It set `buildUrl = "Build"` and requested `Build/Crownfall.loader.js`, `Build/Crownfall.framework.js`, `Build/Crownfall.data`, and `Build/Crownfall.wasm`.

Direct inspection of the old `Crownfall-WebGL-v0.1.1-uncompressed.zip` central directory found these actual names:

```text
Build\Crownfall.data
Build\Crownfall.framework.js
Build\Crownfall.loader.js
Build\Crownfall.wasm
index.html
```

The defect was Windows backslash separators in all four `Build` entries. It was not flattening, capitalization, an extra wrapping directory, or an incorrect HTML reference. itch.io requested the distinct POSIX archive name `Build/Crownfall.loader.js`, which did not exist.

`scripts/ReleaseArchive.ps1` now computes every entry relative to the build root, converts `\` to `/`, rejects rooted or traversing paths, and writes entries explicitly with `ZipArchive`. `scripts/package-webgl.ps1` validates the ZIP central directory itself with ordinal, case-sensitive comparisons. It rejects backslashes, capitalization/location mismatches, duplicate logical paths, an extra wrapper, unresolved local HTML references, itch.io limit violations, and archives that cannot be extracted cleanly.

Automated Edit Mode regressions cover a valid POSIX package, the old backslash failure, a flattened loader, a `Crownfall/` wrapper, a lowercase `build/` mismatch, missing framework/data/WASM files, and a valid nested POSIX reference.

## Reproduce both packages

Use Unity 6000.4.0f1 with WebGL Build Support and Windows Build Support installed. Run the complete compile, Tiny Swords, audio, Edit Mode, and Play Mode validation matrix first. Then, from the repository root:

```powershell
./scripts/build-webgl.ps1 -SkipValidation
./scripts/package-webgl.ps1 -SkipBuild
./scripts/validate-webgl-local.ps1 -Port 8125
./scripts/build-windows.ps1 -SkipValidation
./scripts/package-windows.ps1 -SkipBuild
```

Without `-SkipValidation`, each build wrapper also runs its normal prerequisite validation. Both build scripts guard and delete only their exact stale platform output before invoking Unity. WebGL creates `Builds/WebGL/Crownfall/index.html`; Windows creates `Builds/Windows/Crownfall/Crownfall.exe`.

## Final WebGL artifact

The ignored release artifact is:

```text
Releases/Crownfall-WebGL-v0.1.2-itchfix.zip
|-- index.html
`-- Build/
    |-- Crownfall.data
    |-- Crownfall.framework.js
    |-- Crownfall.loader.js
    `-- Crownfall.wasm
```

`index.html` must be directly at ZIP root, with no `Crownfall/` wrapper. `TemplateData/`, `StreamingAssets/`, and any other generated files are included when Unity produces them, always with their exact relative case and forward-slash separators.

The 2026-08-02 final package contains 5 files totaling 125,060,263 extracted bytes. The ZIP is 29,396,087 bytes. Its exact central-directory list is:

```text
Build/Crownfall.data
Build/Crownfall.framework.js
Build/Crownfall.loader.js
Build/Crownfall.wasm
index.html
```

The build remains a non-development Unity WebGL build with threads explicitly disabled, compression disabled, decompression fallback disabled, data caching enabled, and full exception stack traces. The existing responsive 16:9 template, fullscreen control, hidden WebGL Quit action, browser PlayerPrefs/IndexedDB save behavior, audio overrides, and boss HP feedback are unchanged.

## Final Windows artifact

The ignored release artifact is:

```text
Releases/Crownfall-Windows-v0.1.1.zip
|-- Crownfall.exe
|-- Crownfall_Data/
|-- UnityPlayer.dll
|-- UnityCrashHandler64.exe
|-- MonoBleedingEdge/
`-- other required Unity runtime files
```

The ZIP has no outer `Crownfall/` directory. It rejects source/project folders, `.cs` files, absolute/traversing/backslash paths, duplicate logical paths, and Unity's `Crownfall_BurstDebugInformation_DoNotShip` diagnostics.

The 2026-08-02 final Windows package contains 188 shipped files totaling 206,398,435 extracted bytes. The ZIP is 46,183,015 bytes. `Crownfall.exe` and `UnityPlayer.dll` are directly at root, and `Crownfall_Data/` contains the player data.

## Central-directory verification

Both package scripts print every `ZipArchiveEntry.FullName` after validation. To inspect either final ZIP independently:

```powershell
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path 'Releases/Crownfall-WebGL-v0.1.2-itchfix.zip'))
try { $zip.Entries | ForEach-Object FullName } finally { $zip.Dispose() }
```

For WebGL, compare the result exactly with the five-entry list above. No entry may contain `\`. For Windows, confirm `Crownfall.exe` and `UnityPlayer.dll` are exact root entries and at least one entry begins exactly with `Crownfall_Data/`.

## Itch.io-like nested validation

Never validate only the uncompressed build directory or by double-clicking `index.html`. Run:

```powershell
./scripts/validate-webgl-local.ps1 -Port 8125
```

The script deletes only its guarded stale validation directory, extracts the exact final ZIP to `Temp/WebGLItchValidation/html/18638190/`, serves the parent, verifies HTTP 200 for these URLs, and stops the server:

```text
http://127.0.0.1:8125/html/18638190/index.html
http://127.0.0.1:8125/html/18638190/Build/Crownfall.loader.js
http://127.0.0.1:8125/html/18638190/Build/Crownfall.framework.js
http://127.0.0.1:8125/html/18638190/Build/Crownfall.data
http://127.0.0.1:8125/html/18638190/Build/Crownfall.wasm
```

The final automated browser smoke loaded the title screen and started a run from this nested URL. It found no 404, MIME, or decompression failures. Observed warnings were the known compressed-audio `getFrequency()` warning and unsupported optional shaders; the automation harness also denied pointer lock. Normal mouse/pointer lock remains a manual browser check.

## Runtime and uploaded-build checklist

- Target desktop browsers with keyboard/mouse or a Unity-compatible browser gamepad. Mobile and touch controls are intentionally unsupported.
- WebGL targets 60 FPS; Windows retains 120 FPS.
- Click the canvas before using WASD, mouse buttons, Space, Q, Escape, or a gamepad.
- Browser saves use the existing version-3 JSON schema under PlayerPrefs key `com.crownfall-portfolio.crownfall.save.v3`. They are origin/profile specific and are not shared with Windows.
- Browser policy can suspend audio until the first interaction. Master, Music, and SFX sliders remain independent.
- Confirm the title, four menu actions, hidden Quit action, and fullscreen control fit at 16:9.
- Start a run and verify input, audio unlock, pause/resume, focus return, fullscreen/Escape, and save persistence.
- Reach wave 5 and confirm melee and Crown Burst update both the Usurper fill and numeric current/max HP.
- Defeat the boss and confirm reinforcements/projectiles are cleaned and `THE CROWN ENDURES` appears once.
- Review the console for new exceptions, missing files, decompression/MIME failures, or shader failures.

Safari does not reliably provide IndexedDB persistence to iframe-hosted content, so Chrome, Edge, and Firefox are the preferred save-capable desktop browsers. The optional URP upscaler/shader and compressed-audio frequency warnings are known observations; they do not indicate an archive-path failure.

## Final itch.io upload actions

1. Open the existing Crownfall project page on itch.io and choose **Edit game**.
2. Leave the currently working browser upload and its HTML/player settings unchanged.
3. Replace only the existing downloadable Windows file with `Releases/Crownfall-Windows-v0.1.1.zip`.
4. Mark the replacement download for **Windows** and keep its display/version metadata consistent with the page.
5. Save the page and download the replacement once to confirm itch.io serves the new ZIP.
6. Extract that downloaded copy and launch `Crownfall.exe` for the remaining manual visual/audio checks.

Do not claim the newly reproduced `Crownfall-WebGL-v0.1.2-itchfix.zip` was tested on itch.io unless it is separately uploaded and tested there. The working browser upload came from the manually repaired POSIX-path package; the project pipeline now reproduces that structure locally.
