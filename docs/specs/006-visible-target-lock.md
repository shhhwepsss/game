# Visible target lock

Lock acquisition and retention require the target's glowing core to be inside the current gameplay camera's view with a clear line of sight from that camera. Solid arena stone blocks lock. Losing sight releases lock immediately, and seeing the target again requires a new input.

Tab cycles only through living, visible targets within the configured world-space radius of the currently locked enemy. If no target qualifies, keep the current lock. Defeating the current target releases lock. Set the default radius to 18 world units in Flight Prototype Settings.

Keep both starting enemies visible from the opening view and from each other's locked view so switching is available from the starting position. Verify acquisition, an obstructed lock, a target leaving the screen, and a switch rejected by a smaller radius.
