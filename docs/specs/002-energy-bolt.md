# 002 — Energy bolt and hit feedback

Status approved for implementation.

## What the player can do

Fly around the existing stationary dummy and fire a single energy bolt with left click or the gamepad's left face button. Use the existing Attack input. A press fires one bolt after a brief charge animation, subject to a short cooldown before the next shot. Flight and dashing remain available during the charge.

Give the fighter an original luminous core and a readable forward-facing silhouette. Animate the attack by contracting a ring of energy into the core, then send a visible bolt and trail along its flight path. A hit makes the dummy flash and throws off a burst of particles at the point of contact. The charge, flight trail, and impact use different shapes and timings so each event is recognizable. The existing fighter and dummy views provide the starting geometry.

A small crosshair marks the free-aim direction. The existing menu buttons are for actions, so the crosshair is a noninteractive indicator and does not need a button.

The dummy provides a repeatable target. Each bolt resolves to a hit or expires after its travel limit. This milestone exercises the shot and the hit feedback without adding a health system.

## Aiming

Without a lock, shots follow the crosshair. With a lock, attacks aim at the locked target in both camera modes.

At release, take the target's current position and set the bolt's direction once. The bolt travels straight from then on, giving a moving target time to dodge. Test this with a target that changes position after release.

## Implementation and tests

1. Add an EditMode test for projectile travel and hit detection. Use a segment from the previous bolt position to the next position against the dummy's hit region. The test puts the dummy between those endpoints so an implementation that checks the endpoint alone fails. Add a near miss, a hit recorded once, and expiry.
2. Check input edges, the cooldown, and shot direction in the simulation. The bridge reads the existing input and sends it to the simulation. A PlayMode scenario presses the real Attack input in the scene and checks that menu clicks or mouse recapture do not fire a bolt.
3. Use simulation events for charge, launch, expiry, and impact so effects display what happened. Check charge and hit effects in the real Unity scene with a short recording. Use the same target position for hit detection and for placing the visible dummy.
