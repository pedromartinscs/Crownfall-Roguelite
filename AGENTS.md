# Crownfall repository guide

## Unity and editor discovery

- Required Unity editor: **6000.4.0f1** (revision `8cf496087c8f`), as declared by `ProjectSettings/ProjectVersion.txt`.
- Never silently use a different editor version.
- On Windows, inspect `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe` first, followed by the other standard Unity Hub roots. The editor currently expected on this workstation is `C:\Program Files\Unity\Hub\Editor\6000.4.0f1\Editor\Unity.exe`.
- Do not place workstation-specific absolute paths in source or serialized assets.

## Project structure

- `Assets/Crownfall/Runtime/`: public runtime abstractions; must compile without Tiny Swords.
- `Assets/Crownfall/Editor/TinySwordsInstaller/`: versioned installer, validation, batch entry point, and showcase generation.
- `Assets/Crownfall/Tests/EditMode/`: deterministic and integration Edit Mode tests.
- `Assets/Crownfall/Tests/PlayMode/`: bootstrap and complete-path smoke tests.
- `Assets/Crownfall/Documentation/`: Unity-visible installation documentation.
- `Assets/Crownfall/Generated/`: ignored, disposable installer output only.
- `Assets/ThirdParty/PixelFrog/TinySwords/`: ignored local source pack; only its existing `README.md` and permitted `.meta` may be versioned.
- `docs/`: project plan, status, decisions, and audited asset map.

## Coding conventions

- Use namespace `Crownfall` for runtime code and `Crownfall.Editor` for editor-only code.
- Use four spaces, braces on new lines, explicit access modifiers, and nullable-safe guard clauses.
- Keep pure path, manifest, and slicing logic separate from Unity Editor APIs.
- Prefer typed enums and catalog entries over runtime string lookup or local GUID references.
- Main gameplay systems must depend on logical artwork interfaces/catalogs, never raw Tiny Swords paths, textures, or GUIDs.
- All generated paths must be checked by `TinySwordsPaths.IsGeneratedPath` before writing.

## Validation commands

PowerShell examples (from repository root):

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.4.0f1\Editor\Unity.exe'
& $unity -batchmode -nographics -quit -projectPath (Get-Location) -logFile Logs/crownfall-compile.log
& $unity -batchmode -nographics -projectPath (Get-Location) -executeMethod Crownfall.Editor.TinySwordsBatch.InstallAndValidate -logFile Logs/tiny-swords-install.log
& $unity -batchmode -nographics -projectPath (Get-Location) -executeMethod Crownfall.Editor.CrownfallAudioSetup.ConfigureAndValidateBatch -logFile Logs/audio-configure.log
& $unity -batchmode -nographics -projectPath (Get-Location) -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile Logs/editmode-tests.log
& $unity -batchmode -nographics -projectPath (Get-Location) -runTests -testPlatform PlayMode -testResults Logs/playmode-results.xml -logFile Logs/playmode-tests.log
& $unity -batchmode -nographics -projectPath (Get-Location) -executeMethod Crownfall.Editor.Build.CrownfallBuildBatch.BuildWindows -logFile Logs/windows-build.log
```

The installer batch method exits `0` on success and nonzero on validation failure. Inspect both the process exit code and log.
Portable wrappers are available in `scripts/compile.ps1`, `scripts/install-tiny-swords.ps1`, `scripts/test.ps1`, and `scripts/build-windows.ps1`.

The Windows build belongs under ignored `Builds/Windows/Crownfall/`. Use `Tools > Crownfall > Developer Tools` only in the Editor for seeded starts, spawn/stress controls, generation diagnostics, and confirmed save reset.

## Third-party and generated-file rules

- Never commit, stage, copy, embed, encode, repackage, or redistribute Tiny Swords PNG, Aseprite, or other source artwork.
- Never copy third-party pixels into a versioned scene, prefab, test fixture, document, binary, base64 value, or snapshot.
- Never commit generated sprites, clips, controllers, prefabs, scenes, or catalogs. They belong only under `Assets/Crownfall/Generated/`.
- Versioned runtime/editor code must not serialize references to local Tiny Swords GUIDs.
- Installer output is disposable and must be reproducible from deterministic relative paths.
- Before committing, inspect `git status`, `git diff --cached`, tracked files, and ignored Generated/ThirdParty paths.
- Leave the repository in a clean, compiling state. Only create milestone commits after compile and relevant validation succeed. Never push unless explicitly requested.
