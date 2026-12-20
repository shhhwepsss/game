# Interrupting a charged shot

If a player bolt hits the sentinel during its charge, deal the normal damage and cancel that shot. Show a distinct burst where the charge was forming. A hit before the charge or after release deals normal damage without an interrupt. Released bolts continue along their existing paths.

An interrupted charge spends that sentinel's turn. The team waits the usual recovery period and then the other living sentinel takes over. A sole survivor can try again after recovery. Contact on the same simulation tick as release interrupts the attack, because player impacts resolve before enemy shots.

Verify that switching to the charging sentinel and hitting it cancels the projectile, that firing too late leaves the launched bolt active, and that the team can attack again. Record the target switch, impact, and interruption in Unity.
