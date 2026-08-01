# Crownfall playtest report

## Automated acceptance

- Edit Mode: 38/38 passed after the final lifecycle implementation.
- Play Mode: 5/5 passed: title/audio library, seeded wave-one start, pause/resume, defeat/title return, and natural five-wave victory.
- The natural run takes about 6.4 seconds with injected test delays and uses production spawn accounting, lethal `CombatHit`, enemy death/removal, four boon selections, and boss death. It does not call `ForceComplete` or mutate `EncounterTracker`.
- Tiny Swords: 410 local PNGs configured; 98 generated assets plus manifest/catalog validation succeeded after adding sheep ambience.
- Audio: 3 music and 11 imported event clips passed exact-path mapping and importer validation.
- Windows x64 build: succeeded at `Builds/Windows/Crownfall/Crownfall.exe` (197.06 MiB on disk). Title and seed `12345` launches remained alive; Player.log contained zero exception lines.
- Missing-pack compile: exit `0`; installer intentionally returned `1` with 43 actionable source-path errors. The full local pack and 99 generated paths were restored afterward.

## Player-observable pass

- All five waves are non-empty and display `WAVE X / 5` plus hostile count.
- Wave 3 contains two Lancers and clears through the same lifecycle as every normal wave.
- A paused three-choice boon follows waves 1-4; no route-choice state is entered.
- Idle/run animation requests no longer restart each frame; one-shots replay explicitly.
- The arena has clustered blockers, readable central lanes, no cyan square water obstacles, and harmless non-colliding sheep.
- Menu, gauntlet, and boss music select by state. Attack, impact, block, dash, bow, heal, damage, death, wave-start, wave-clear, and victory events use imported clips.
- Boss death cleans reinforcement/projectile leftovers and reaches `THE CROWN ENDURES` with fresh run, same-seed replay, title, and GitHub actions.

## Balance targets

- Expected human run: approximately 7-10 minutes.
- Wave counts: 3, 4, 5, 6, and one two-phase boss with limited reinforcement groups.
- Between-wave recovery: 12% maximum health.
- Final manual focus: extended gamepad play on additional controller models and subjective audio mix checks on varied speaker/headphone setups. These are low-severity polish items, not known functional blockers.
