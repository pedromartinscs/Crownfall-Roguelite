# Crownfall game design

## Run promise

**CROWNFALL: THE FIVE-WAVE GAUNTLET** is a focused 7-10 minute portfolio demo. One seed creates one connected arena, five enemy formations, wave-four elite variation, and four sets of boon offers. There is no route-selection state in the active run.

## Combat language

- Attack 1 is the quick commitment; buffered input converts recovery into the heavier Attack 2.
- Guard protects a frontal arc, spends stamina, and can break.
- Dash spends stamina and grants a finite invulnerability window.
- Crown Burst spends stamina, telegraphs, then damages and knocks back nearby threats.
- Anticipation, recovery, hit stop, camera shake, flash, particles, owned SFX, and authored animation communicate each exchange.

## The five waves

1. **The Occupiers** — three Red Warriors teach basic melee pressure.
2. **Arrows in the Field** — two Red Warriors and two Red Archers introduce ranged priority.
3. **The Charging Line** — Warriors, one Archer, and two Lancers introduce long telegraphed charges.
4. **The Black Guard** — a six-unit Red/Purple/Black formation with Warrior, Archer, Lancer, Monk, and one deterministic elite.
5. **The Usurper** — the existing two-phase boss retains charge, shockwave, phase transition, and at most two limited reinforcement groups.

Every planned spawn is reserved before presentation delays begin. A normal wave clears only after the spawn sequence is finished, pending count is zero, and all required living hostiles are removed. Boss death commits victory and removes surviving reinforcements and projectiles.

## Between waves

After waves 1-4, spawning stops, `WAVE CLEARED` and its imported SFX play, and the living player is restored to full current maximum health. The imported Heal SFX plays once and the HUD updates before time scale becomes zero for three valid boon choices. Selecting one resumes the HUD, presents the next wave title, plays the imported wave-start SFX, and starts the next formation. No healing or boon screen follows wave 5, and no route screen is entered.

The run grants exactly four boon points. Standard numerical boons cap at Rank II; Phantom Dash and Royal Echo are transformative Rank-I-only boons. Battle Mend is excluded because inter-wave recovery is already complete. The first offer contains only new boons. Later offers guarantee the most recently selected incomplete boon, prefer one other owned incomplete boon, then fill with deterministic new choices. This supports Rank II + Rank II, Rank II + Rank I + Rank I, and four distinct Rank-I builds without Rank III or Rank IV cards.

## Enemies and boss

Warriors pursue and guard, Archers manage distance and line of sight, Lancers advertise charges and recover after misses, and Monks retreat and spend limited heals. Retreat becomes tangential near the perimeter so ranged enemies maintain distance without pushing endlessly into a wall. Separation and shared attack slots prevent unreadable stacking. The Usurper changes cadence below half health and can summon only limited Black Guard groups.

## Environment and presentation

The generator uses deterministic obstacle clusters rather than uniform scatter, preserves a clear central lane, and contains no internal Water cells. Four continuous invisible static walls form the physical perimeter independently of decorative trees and rocks. All actor movement is radius-constrained inside that perimeter, with nearest-walkable recovery as a defensive fallback for an already-invalid position. The raw cyan water-background sprite is never used as a one-cell obstacle. Two or three non-colliding sheep use the inspected Idle and Grass loops; they cannot navigate, target, receive hits, or affect completion. Tree1 was inspected as a wind sequence, but combat trees remain static for clarity.

## Audio and settings

Menu, gauntlet, and boss tracks crossfade through separate 2D music sources. Eleven mapped events use tracked Crownfall-owned clips. A ten-source SFX pool permits overlap and per-event pitch without mutating an already-playing source. Deterministic procedural fallbacks remain available. Master, music, and SFX volume persist independently; version-2 saves migrate to music volume 0.75.

## Victory

Boss death stops encounter progression, cleans hostiles/projectiles, hides boss UI, fades boss music, plays the victory clip, and presents `THE CROWN ENDURES`. Results include time, seed, enemies defeated, waves cleared, and score. Actions support fresh replay, same-seed replay, title return, and the exact GitHub source URL.
