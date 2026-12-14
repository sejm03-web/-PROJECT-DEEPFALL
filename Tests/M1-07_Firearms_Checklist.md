# Milestone 1, step 7: Firearms, firebomb and Brigand checklist

Mechanics are easiest to try in the test level: open `Game/Assets/_Project/Scenes/PlayerTestLevel.unity` and press Play. Then try them in a real run from the hub. Rebuild with **DEEPFALL > Build Player Test Level**.

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

## Controls

| Key | Does |
|---|---|
| Left click | Fire (pistol) |
| Right click (hold) | Aim down the sights (pistol) |
| R (hold) | Reload, stage by stage |
| Q | Swap main weapon and sidearm |
| G | Throw the equipped firebomb |

## Checks

### Slots and swapping
- [ ] In the start room, pick up the pistol, 6 Powder and Shot and 3 firebombs from the floor, and the club from the table.
- [ ] Equip the club, then the pistol: the pistol goes into the **Sidearm** slot and the club stays in hand.
- [ ] Q swaps them, with the new weapon coming up from below; you can't attack until it's up.
- [ ] Take the club off: the pistol is drawn on its own and still fires. Equipping only the pistol also works.
- [ ] Equip the firebombs: they go into the **Throwable** slot, shown as "Firebomb x3".

### The pistol
- [ ] With the pistol out, the bottom right shows "Loaded" or "Empty: hold R to reload", and how much powder and shot you carry.
- [ ] Hold R: the reload goes through Half-cocking, Pouring powder, Ramming the ball, Priming and cocking (about 4 seconds). You move slowly while reloading. One Powder and Shot is used.
- [ ] Let go of R halfway: the stage in progress is lost but finished stages are kept, and no extra ammunition is used when you carry on.
- [ ] With no powder and shot, R says so and nothing happens.
- [ ] Left click fires after a tiny delay, with a flash, smoke, a kick and a streak to where it hit.
- [ ] Holding right click brings the pistol to the centre and makes shots accurate; from the hip they spread a little.
- [ ] Shooting range (through the doorway in the hall's west wall): the target readouts show high damage at 5 m, less at 12 m and least at 22 m.
- [ ] One close shot kills a Hollow from full health, or staggers it if it's further away.
- [ ] Firing near idle Hollows makes them come to where you fired from, even if they can't see you.

### The firebomb
- [ ] G throws a flask in an arc. It breaks on what it hits and leaves fire on the floor for about 6 seconds.
- [ ] Hollows in the fire take damage. Standing in it hurts you too.
- [ ] The Throwable slot's count drops with each throw and empties after the last.

### The Brigand
- [ ] Use the tan lever beside the arena doorway (left of the red Hollow lever) to summon a Brigand.
- [ ] When it sees you within about 18 m it stops, raises its pistol, and the muzzle glints brighter for about a second before it fires.
- [ ] Breaking line of sight (behind a pillar) before it fires makes it give up the shot.
- [ ] Blocking does not stop its shot.
- [ ] After firing it stands and reloads for about 5 seconds: the moment to rush it.
- [ ] Up close it fights with a knife (quick stabs and slashes) that can be blocked.
- [ ] When it dies, its body can be searched, often for coin and powder and shot.

### In the dungeon
- [ ] At danger 1 there are only Hollows. From danger 2 (F7 or F8) some enemies are Brigands, and more of them as danger rises.
- [ ] Crates, chests and Hollows sometimes hold powder and shot, firebombs or a pistol.
- [ ] A loaded pistol taken out of the dungeon is still loaded in the hub.

## Notes

Record anything that feels off here, with the date.
