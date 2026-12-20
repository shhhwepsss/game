# First duel

Turn the amber sentinel in SampleScene into a single PvE opponent. Start from the approved arena composition. The sentinel stays at its starting point until the first hit, then strafes side to side and warns with an amber charge before each shot.

Both fighters take three hits to defeat. The sentinel aims at the player's position when its charge ends. Both fighters' shots travel straight after release. Preserve the existing choice between locked aim and crosshair aim. Display remaining health for each fighter and a clear win or loss result. Rematch returns both fighters to their starting state without changing the saved camera setting. The existing pause menu still resumes the current round.

Use the existing attack cycle and projectile collision logic for both fighters. Keep enemy movement, warning timing and damage rules in simulation code. The scene bridge advances both fighters, and the views display health and effects. Verify a miss or dodge with a moving player, hits on both sides, a win, a loss and a clean rematch through the scene.
