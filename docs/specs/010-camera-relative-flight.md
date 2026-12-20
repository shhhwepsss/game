# Camera-relative flight controls

Interpret WASD and dash against the most recently displayed gameplay camera in both free camera and follow-target camera. W follows the full camera forward vector, including vertical pitch. S reverses it. A and D follow camera left and right. Space and Ctrl retain camera up and down, including the tilt relative to the world.

Use the same axes during camera transitions. Q without WASD dashes along camera forward. Retain the current dash input priority, speed, braking and cooldown. Keep camera-relative movement independent of the look input stored for free aim and the choice of target.

Verify forward flight and a sideways dash with a tilted follow camera, forward and vertical flight with tilted free camera, and steering during a target switch.
