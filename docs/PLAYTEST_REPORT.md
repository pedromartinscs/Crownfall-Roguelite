# Crownfall playtest report

## Automated acceptance

- Edit Mode: 54/54 passed after the WebGL release pass, including safe-bounds/recovery, deterministic contextual boons, browser save behavior, platform choices, WebGL settings restoration, release-path validation, and boss-health formatting.
- Play Mode: 15/15 passed: the prior suite plus production melee/Crown Burst boss damage, wave-5 health-ratio/HUD synchronization, phase-two recovery, pending-reinforcement victory cleanup, and focus-resume audio source accounting.
- The natural run takes about 5.63 seconds with injected test delays and uses production spawn accounting, lethal `CombatHit`, enemy death/removal, four boon selections, and boss death. Its second offer contains the selected Rank-I standard boon for completion at Rank II. It does not call `ForceComplete` or mutate `EncounterTracker`.
- Tiny Swords: 410 local PNGs configured; 98 generated assets plus manifest/catalog validation succeeded after adding sheep ambience.
- Audio: 3 music and 11 imported event clips passed exact-path mapping and importer validation.
- Windows x64 build: succeeded at `Builds/Windows/Crownfall/Crownfall.exe` (189 files, 206,643,379 bytes / 197.07 MiB on disk). Normal and seed `12345` launches remained alive and responsive; the seeded `Player.log` recorded the requested seed and contained zero exception/error lines.
- Missing-pack compile: exit `0`; installer intentionally returned `1` with 43 actionable source-path errors. The full local pack and 99 generated paths were restored afterward.
- WebGL build/package: succeeded with 5 extracted files totaling 28,727,600 bytes and a 28,188,997-byte ZIP whose root contains `index.html`. Local HTTP returned 200 for HTML, loader, data, framework, and WASM.

## Usurper damage audit

- No melee collider/range/layer routing defect was found. A production `AttackCombo` physics overlap reaches `EnemyController.ReceiveHit`, decreases `CombatantModel.Health` and `HealthRatio`, and updates the HUD fill on the following frame.
- The base combo deals 22 then 31 damage before boons/crit. Crown Burst deals 42 before its upgrades. At wave 5 the Usurper has `620 × 1.32 = 818.4` maximum health (displayed as 819), so an unmodified first strike changes the fill by only about 2.7%. That subtle change was the likely player observation; current/max HP text now makes every valid hit explicit without altering balance.
- Phase two starts at 50%. Its intended 1.25-second transition invulnerability ignored an immediate hit, expired, and a subsequent production Crown Burst damaged the boss. No persistent-invulnerability defect was found.
- A separate lifecycle defect was confirmed: if the boss died while reinforcement creation was still pending, victory was not retried after the last reservation resolved. The director now retries the single guarded victory commit at that point; the test reaches Victory once and leaves no enemies or projectiles.
- Approximate unmodified requirement from full wave-5 health: 38 first strikes, 27 second strikes, 16 complete two-hit combos, or 20 Crown Bursts, ignoring boon/crit changes and the phase threshold timing.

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
- The existing red boss fill remains, with a current/max HP line synchronized to the same health values.

## Balance targets

- Expected human run: approximately 7-10 minutes.
- Wave counts: 3, 4, 5, 6, and one two-phase boss with limited reinforcement groups.
- Between-wave recovery: full current maximum health after waves 1-4 only.
- Final manual focus: the uploaded itch.io origin's audio unlock and save reload, normal mouse/pointer-lock behavior, fullscreen/Escape, extended gamepad play on additional controller models, and subjective audio mix checks. These are low-severity browser/platform checks, not known gameplay blockers.
