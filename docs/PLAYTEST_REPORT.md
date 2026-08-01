# Crownfall playtest report

## Automated coverage

- Baseline installer suite: 15 existing Edit Mode tests preserved.
- Gameplay Edit Mode suite: deterministic run plans and arenas, connectivity/repair/spawns, damage/invulnerability, guard direction/break, dash window, upgrade validity/ranks, save round trip/recovery, enemy decisions, encounter completion, and public assembly boundaries.
- Play Mode smoke suite: title bootstrap, seeded run creation, encounter completion, paused upgrade selection/resume, stable defeat/results/title return, and a complete deterministic nine-node run through the victory state and persisted completion statistic.

## Standalone QA

The Windows x64 executable was launched locally at 1920x1080. Title-screen QA found that Tiny Swords' large button source is a segmented presentation asset rather than a directly stretchable rectangle; runtime buttons were changed to restrained authored-color panels while keeping catalog UI art for the crest and presentation elements.

The rebuilt player was launched directly into deterministic seed `12345`. The arena, HUD, Blue Warrior, Red formation, water, blocking trees, resources, Y sorting, and sharp point-filtered sprites rendered correctly. This pass exposed use of an edge terrain cell as the repeated ground sprite; the catalog was corrected to select the seamless interior tile, with deterministic tint/flip variation added to reduce repetition. Opening enemy damage and first-wave count were reduced after an idle-player timing check showed an overly abrupt initial defeat.

## Balance targets

- Opening elimination: three enemies in wave one and four in wave two.
- Survival: roughly 62-76 seconds depending on node.
- Boss: 620 base health scaled by final difficulty, two phases, limited reinforcement groups.
- Expected complete run: approximately 15-25 minutes for a player familiar with the controls.

## Remaining playtest focus

No release-blocking fault is currently known. Desirable future polish includes longer human gamepad sessions across multiple controller models, more bespoke arena edge composition, and additional procedural ambience. These do not block the portfolio demo's complete run path.
