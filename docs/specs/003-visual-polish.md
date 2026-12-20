# 003 — Visual polish for the playable flight arena

Status: storm-ring concept approved for implementation.

## Art direction

Set the duel above a storm, inside a broken ring of dark stone and metal. Use large landmarks at different heights so the player can judge speed and altitude while flying. Keep the sky and arena subdued so combat effects stay readable.

Give the player a luminous cyan core surrounded by angular fragments. Tilt the fragments into turns, spread them on boost, and pull them inward during attack charge. The amber target has a different silhouette so the player can identify it at a distance. Build on the existing fighter and dummy views and drive the motion from gameplay state.

## Combat and boundary readability

- Charge builds inward around the player's core. The launched bolt has a bright leading edge and a longer trail. On contact, show a brief flash and sparks at the hit point. Test each cue from the actual third-person camera.
- When the arena starts pushing the fighter back, reveal the nearby section of the boundary. Send particles in the direction of the actual return force. Test below the center, where the return can push upward, as well as the side and top of the arena.
- Use restrained glow, distance haze, and directional light to establish depth. Check that the reticle, target, projectile, and impact remain readable against the lightest and darkest parts of the scene.

## First playable pass

Apply the look to one arena, the player, the dummy, and the existing bolt. Build the environment composition first, then the fighter motion and surface treatment, then the boundary and combat effects. Record comparable views in Unity from spawn, while boosting, during an attack, and during a return from below the arena center. Verify both camera modes.

Visual reference: the approved [storm-ring concept](../references/storm-ring-concept.png). The starting gameplay camera is composed to match its major forms, with the player below center, the target above and right, the foreground arch against the left edge, and a distant island visible through the opening. The arena uses 3D meshes so these landmarks can be flown around.

[Storm Ring gameplay reference](../references/storm-ring-gameplay.png) shows the first playable visual pass from the Unity flight camera.

Compare the [baseline](../references/storm-ring-before.png) and [revised view](../references/storm-ring-revised.png) at the same 1600 × 900 starting camera. Both are Unity camera captures without the interface. The focused PlayMode test `StormPortrait_ShowsSweptWingsAndOpenSentinel` checks the lower wing proportions, the opening around the target, and the colors rendered at both cores.

The [storm panorama](../../Assets/Textures/StormCloudPanorama.png) and [basalt surface](../../Assets/Textures/StormBasalt.png) are original generated assets used in the playable scene. Arena and fighter geometry are generated in Unity.
