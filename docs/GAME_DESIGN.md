# Crownfall game design

## Run promise

A run is a nine-node march through Occupied Meadows, River Fortifications, and the Black Keep. The seed fixes routes, arenas, encounter compositions, and upgrade offers. Nodes offer a primary route and, after the opening battle, an alternate route whose encounter, elite risk, and reward are visible before selection.

The intended run length is 15-25 minutes: opening fights teach the four actions, middle nodes mix ranged pressure and healing, and Keep encounters use denser Black formations before the Usurper.

## Combat language

- Attack 1 is the quick commitment; buffered input converts recovery into the heavier Attack 2.
- Guard protects only a frontal arc. Blocked damage creates chip damage and spends stamina; exhaustion causes a readable guard break.
- Dash spends stamina and grants a short explicit invulnerability window.
- Crown Burst spends stamina, telegraphs, then damages and knocks back in an area.
- Anticipation, recovery, hit stop, camera shake, flash, particles, procedural audio, and authored animation communicate each exchange.

The player has 120 base health and 100 stamina. Stamina rewards alternating offense, movement, and defense rather than holding guard indefinitely.

## Enemies and coordination

- Warrior pursues, telegraphs melee, and guards when wounded.
- Archer maintains range, repositions around blocked sight lines, and fires a cataloged faction arrow. Elite Archers fire a deliberate follow-up shot.
- Lancer advertises a long charge and is punishable after a miss. Elite Lancers recover faster and create stronger arrival feedback.
- Monk retreats from melee, channels limited heals on wounded allies, and cannot sustain an endless stalemate.

Separation steering and a shared attack-slot budget prevent stacking and simultaneous unavoidable attacks. Grid navigation routes pursuit around blocked cells.

## Encounters

- Elimination: clear two or three waves.
- Siege: destroy one or two faction Barracks while defenders continue pressure.
- Survival: hold connected ground through timed escalating waves; remaining hostiles are cleaned up at completion.
- Boss: learn the Usurper's charge and shockwave cadence. Below half health, faster patterns and two limited reinforcement calls create phase-two pressure.

## Upgrades

Eighteen upgrades are available with maximum ranks and invalid-choice filtering:

1. Sharp Edge - damage.
2. Momentum - attack speed and recovery.
3. Royal Vitality - maximum health and immediate heal.
4. Battle Mend - post-encounter recovery.
5. Iron Lungs - stamina capacity.
6. Bulwark - guard efficiency.
7. Steady Guard - stamina and guard-break recovery.
8. Fleet Dash - dash cooldown.
9. Phantom Dash - damaging dash trail.
10. Keen Eye - critical chance.
11. Executioner - low-health non-boss executions.
12. Sweeping Strikes - attack reach and arc.
13. Riposte - perfect-block counter wave.
14. Crown Burst - special damage.
15. Royal Echo - second special pulse.
16. Blood Pact - low-health damage bonus.
17. Thorns - melee retaliation.
18. Adrenaline - kill-triggered attack haste.

Level-up safely pauses combat and presents three deterministic, unique, non-maxed choices. Route rewards add healing, maximum health, a boon choice, or a short blessing without inventory overhead.
