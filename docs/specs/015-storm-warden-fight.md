# 015 · Storm Warden: Break the Eclipse

**Status:** First implementation. Timings are starting values pending a Unity playtest.  
**Entry:** Select **Бой со Стражем** in the flight prototype. The separate four-Sentinel arena is unchanged.

## The fight in one sentence

The Warden points its shattered ring at you and sends the ring's shadow across the arena. Slip through one of two gaps, swing behind the Warden, and shoot the rear of its eclipse core while it is exposed.

The player should learn to read the shape, then get faster at turning a dodge into an attack. No new button, dash invulnerability, or forced camera move.

## One cycle

| Beat | Normal starting values | What the player sees and does |
|---|---:|---|
| **Line up** | 0.60 s | The Warden faces you. Its five basalt pieces widen around the black core as the attack plane takes shape. |
| **Lock the gaps** | 1.05 s | The ring stops tracking. Thin edges outline two wide, opposite openings in the warning disc. Gold hatching marks danger; the safe openings are empty. Turn and fly toward a gap, or boost around the outside edge. |
| **Crown Sweep** | 0.95 s | A thin patterned wave travels straight toward the position it locked onto, with the same gaps. Crossing a solid part costs one health. Flying through a gap or beyond the visible outer edge is safe. |
| **Rear exposure** | 1.80 s max | The wave dissipates, the crown separates, and gold-white strands spill out behind the dark core. Fly to the back and land a bolt. One hit closes the core immediately; otherwise it closes when the timer runs out. |
| **Reform** | 0.70 s | The pieces draw back together. The next warning uses a new gap angle. The Warden does not turn toward you until the next lineup. |

You start with the existing **5 health**. The Warden has **3 seals**, shown on its health bar. Each successful opening breaks one seal. The third breaks the crown and ends the duel. Missing an opening costs time, not health. A dodge at long range is safe, but shooting from the front never progresses the fight.

## What makes the pattern fair

- The warning and moving wave share one locked direction and the same two 48° openings. On the first attempt the two openings are near upper-right/lower-left; rotate the pair 45° between cycles. No random layout or rotation after the lock cue.
- Start with a 22-unit wave radius and about 30 units of travel. The center is visibly filled; the gap wedges start 2.5 units from the center. Outside the disc is safe. The solid decorative basalt pieces aren't invisible colliders.
- A hit is decided when the bolt reaches the exposed **rear half** of the core, not when it is fired. The first valid impact ends the opening. The target lock remains available for flying and aiming; it never bypasses the shield. The HUD says **SHIELDED** or **REAR OPEN** (localize with the rest of the menu). Reflected sparks explain a blocked shot.
- Keep the existing pause, restart, and camera modes. Openings must read through shape, edge motion and contrast, not color or sound alone. Don't shake the camera when players need to line up a gap.
- For the first pass, adjust warning and exposure time on Easy/Hard; keep the openings and damage the same. No extra attacks below one seal, no minions, and no new arena.

## Implementation and verification

Put the cycle, locked orientation, gating, and damage in a small fixed-tick WardenFightState (the same idea as a Redux reducer: state plus input gives the next state). The scene bridge supplies positions and projectile hits. The view reads the exact same wave pose and safe sectors that the simulation uses. Sweep the player's previous-to-current position against the moving wave so a fast dash cannot skip a collision; a single wave damages the player at most once.

**Automated:** Check that aim freezes on the warning beat; the center, one solid sector, both gaps and the outside edge resolve correctly; a fast dash through a solid sector still registers; frontal and late bolts are blocked; one rear hit breaks exactly one seal; pause freezes the current beat; death and rematch clear the wave and reset the opening.

**Unity playtest:** With both camera modes, beat it once using an opening and once by boosting around the rim. A new player should recognize the safe region by the second telegraph and understand why the first frontal bolt failed. Try for a 35–60 second first clear. If players consistently arrive behind the Warden just after the core shuts, increase the exposure first rather than changing the flight controls.

**Project context:** [Roster art spec](https://github.com/shhhwepsss/game/blob/art/storm-ring-character-roster/docs/specs/014-storm-ring-roster-art.md) · [Current flight tuning](https://github.com/shhhwepsss/game/blob/art/storm-ring-character-roster/Assets/Settings/FlightPrototypeSettings.asset)
