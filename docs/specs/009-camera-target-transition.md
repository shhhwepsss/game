# Camera transition between locked targets

When Tab selects another enemy in follow-camera mode, the marker, lock and shot aim select it immediately. Ease the camera around the player toward the new enemy over 0.30 seconds. Follow the player's movement and update the destination if the new enemy moves during that transition.

A second switch starts from the camera's current pose. Free camera remains under player control, and losing lock still returns to free aim immediately. Verify that the camera passes through intermediate poses and finishes aimed at the selected target.
