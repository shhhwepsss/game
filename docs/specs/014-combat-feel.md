# Storm Ring combat feel

The approved [Storm Ring combat plan](https://chatgpt.com/space/page_1ebbc3f4d9f4819182a83d37f650e66e) calls for one combined Unity build.

- **Dash.** Start with two charges. Each spent charge returns independently after 10 seconds, with a 3-second gap between successful dashes. Spending both at 0 and 3 seconds returns them at 10 and 13 seconds.
- **Stun.** A normal hit stuns a Sentinel for 0.75 seconds. It cannot move or attack during the stun. Additional hits deal damage and keep the original recovery time. A hit during a charge cancels the shot and shows an interrupt cue. The Sentinel can keep moving after that interrupt.
- **Camera.** Keep both fighters visible during lock-on, including directly above the enemy. Try easing the camera sideways first and pull back when additional room is needed. Leave space between the player’s fighter and the top edge.
- **HUD.** Group player health and the two dash slots at bottom center. Use compact enemy names and health bars, with a draining stun bar beside them. Keep the fight readable and fit the storm arena’s look.
- **Sentinels.** Name the standard fighters Sable and Vesper, the burst shooter Kestrel, and the heavy shooter Bastion. Give each fighter the ability to dodge, lead shots, and punish predictable movement. They can also coordinate attacks from different angles. The player reads the setup from the usual charge effects and sounds.
- **Audio.** Build from an atmospheric opening into a stronger combat beat. Add flight, dash, charge, and fire cues for the fight. Give shots the weight of recorded thunder, with some electrical crackle during the charge.

Play a combined round in Unity. Climb above the lock, spend both dashes, land normal and interrupting hits, and check the HUD during recovery. Observe solo and coordinated Sentinel attacks and listen for the movement, charge, fire, and music cues.
