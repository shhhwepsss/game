# Storm Ring roster art

## Scope

Translate the approved concept plates into the real-time arena using rigid basalt
fragments, chamfered metal edges and emissive cores. Judge the designs from the
flight camera as well as close up. The plates are the art target, not a promise
of pixel parity under different cameras, lighting and motion.

- **Cyan hero:** four separated swept fragments, with a large lower wing pair,
  suspended around a bright cyan sphere. Keep existing flight deformation.
- **Amber Sentinel:** two side prongs and a tall rear spine framing an amber orb.
  The arena uses this silhouette twice.
- **Burst Sentinel:** three shallow swept vanes and three orange charge insets,
  highlighting the next shot during an existing three-shot burst.
- **Heavy Sentinel:** two massive side clamps and a broad top keystone around a
  molten core with a thin equatorial ring.
- **Storm Warden:** five floating segments of a shattered arena ring frame a
  dark gold-rimmed eclipse. Play it from a separate duel option: this art pass
  reuses Heavy's existing attack, with no new phases or move set.

Do not change the standard arena's four opponents, controls, hitboxes, or
difficulty rules. Both encounters use the existing arena and round systems.

## Visual review in Unity 6000.0.82f1

1. Open SampleScene and choose Играть. Check the cyan silhouette when idle,
   banking, boosting and charging.
2. Approach and lock onto each Sentinel. Compare vertical Amber, three-vane
   Burst, and broad Heavy at range. Check all cues and the core hit flash.
3. In the pause menu choose Бой со Стражем. Inspect the golden eclipse and
   five open crown segments, then hit the core and verify the duel. Use the
   arena button in the pause or result screen to return to the four sentinels.
4. Run SampleSceneFlightPlayModeTests, including the existing StormPortrait
   camera test. Real-time appearance still requires a visual pass.
