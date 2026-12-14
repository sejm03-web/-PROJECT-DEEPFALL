# Milestone 1, step 2: Player test checklist

Scene: `Game/Assets/_Project/Scenes/PlayerTestLevel.unity`. If it is missing or out of date, rebuild it with **DEEPFALL > Build Player Test Level** in the Unity menu bar.

Automated tests: **Window > General > Test Runner > EditMode > Run All** (health and stamina rules, player prefab wiring).

## Controls

| Action | Key |
|---|---|
| Move | W A S D |
| Look | Mouse |
| Sprint | Left Shift (forwards only) |
| Crouch | Left Ctrl or C (hold) |
| Jump | Space |
| Interact | E |
| Free the mouse | Escape (click the game view to recapture) |

## Checks

### Movement
- [ ] Walking speeds up and slows down smoothly rather than snapping.
- [ ] Mouse look turns the body left and right; looking up and down stops just short of vertical.
- [ ] Sprinting only works while moving forwards.
- [ ] The jump barrier in the hall needs a jump; it cannot be walked over.
- [ ] The stairs (west side of the hall) can be climbed by walking.
- [ ] The ramp (east side of the hall) can be walked up and down.
- [ ] Walking into a wall and then away does not leave the player "stuck" or sliding.

### Crouching
- [ ] Holding crouch lowers the view and slows movement.
- [ ] The crawlspace in the middle of the hall can only be entered while crouched.
- [ ] Releasing crouch inside the crawlspace keeps the player crouched until clear of the roof.
- [ ] Jumping is not possible while crouched.

### Stamina
- [ ] Sprinting drains the stamina bar; walking does not.
- [ ] Stamina starts recovering about one second after you stop sprinting.
- [ ] Draining stamina completely turns the bar a darker colour (exhausted) and prevents sprinting and jumping until it has partly recovered.
- [ ] Each jump costs a small amount of stamina.

### Health and death
- [ ] Standing on the red floor area drains health.
- [ ] Standing on the green floor area restores health, but not above full.
- [ ] Reaching zero health shows "YOU DIED", stops the controls, and restarts the level after about three seconds.

### Interaction
- [ ] Looking at a door within reach shows "Open door [E]"; looking away or stepping back hides it.
- [ ] Doors open away from the player and close again on a second press.
- [ ] The prompt does not appear through walls.
- [ ] The lever by the hall entrance turns the two hall chandeliers on and off, and its colour changes.

## Notes

Record anything that feels wrong (too fast, too floaty, too punishing) below, with the value you would change in `Assets/_Project/Settings/PlayerMovementSettings.asset` if known.

-
