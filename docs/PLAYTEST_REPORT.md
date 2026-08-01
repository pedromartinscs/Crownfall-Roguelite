# Crownfall playtest report

## Automated acceptance

- Edit Mode: 46/46 passed after the post-playtest stabilization pass, including safe-bounds/recovery and deterministic contextual boon coverage.
- Play Mode: 9/9 passed: title/audio library, seeded wave-one start, pause/resume, defeat/title return, boundary-aware Archer/Monk/Lancer retreat, enemy knockback/charges, player movement/dash/knockback/recovery, inter-wave healing, and natural five-wave victory.
- The natural run takes about 5.63 seconds with injected test delays and uses production spawn accounting, lethal `CombatHit`, enemy death/removal, four boon selections, and boss death. Its second offer contains the selected Rank-I standard boon for completion at Rank II. It does not call `ForceComplete` or mutate `EncounterTracker`.
- Tiny Swords: 410 local PNGs configured; 98 generated assets plus manifest/catalog validation succeeded after adding sheep ambience.
- Audio: 3 music and 11 imported event clips passed exact-path mapping and importer validation.
- Windows x64 build: succeeded at `Builds/Windows/Crownfall/Crownfall.exe` (189 files, 206,641,425 bytes / 197.07 MiB on disk). Normal and seed `12345` launches remained alive and responsive; the seeded `Player.log` recorded the requested seed and contained zero exception/error lines.
- Missing-pack compile: exit `0`; installer intentionally returned `1` with 43 actionable source-path errors. The full local pack and 99 generated paths were restored afterward.

## Player-observable pass

- All five waves are non-empty and display `WAVE X / 5` plus hostile count.
- Wave 3 contains two Lancers and clears through the same lifecycle as every normal wave.
- A paused three-choice boon follows waves 1-4; no route-choice state is entered.
- Idle/run animation requests no longer restart each frame; one-shots replay explicitly.
- The arena has clustered blockers, readable central lanes, no cyan square water obstacles, and harmless non-colliding sheep.
- Four continuous invisible static walls back the visual border. Archer, Monk, and Lancer retreat slides tangentially near an edge; normal movement, separation, dash, charge, and knockback remain inside radius-safe bounds. A manually invalid actor returns to the nearest safe walkable cell without changing death or spawn accounting.
- Waves 1-4 restore the living player to full current maximum health before each boon screen and play Heal once. Wave 5 does not enter inter-wave healing.
- The first boon screen contains three new active boons. Later screens prioritize the latest incomplete boon, then another owned incomplete boon, and then deterministic new choices. Battle Mend is absent; standard cards stop at Rank II and transformative cards at Rank I.
- Menu, gauntlet, and boss music select by state. Attack, impact, block, dash, bow, heal, damage, death, wave-start, wave-clear, and victory events use imported clips.
- Boss death cleans reinforcement/projectile leftovers and reaches `THE CROWN ENDURES` with fresh run, same-seed replay, title, and GitHub actions.

## Balance targets

- Expected human run: approximately 7-10 minutes.
- Wave counts: 3, 4, 5, 6, and one two-phase boss with limited reinforcement groups.
- Between-wave recovery: full current maximum health after waves 1-4 only.
- Final manual focus: extended gamepad play on additional controller models and subjective audio mix checks on varied speaker/headphone setups. These are low-severity polish items, not known functional blockers.
