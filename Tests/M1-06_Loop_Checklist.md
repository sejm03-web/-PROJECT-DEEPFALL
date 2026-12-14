# Milestone 1, step 6: Loop checklist

Start from the hub: open `Game/Assets/_Project/Scenes/Hub.unity` and press Play. Rebuild with **DEEPFALL > Build Player Test Level** (it builds all three scenes).

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

Note: the dungeon can still be played on its own, but runs are meant to start from the hub. Stopping Play mid-expedition counts as abandoning it, so the next time the hub loads it records a death.

## Testing keys

| Key | Where | Does |
|---|---|---|
| Shift + F9 | Hub | Wipe the save and start fresh |
| F8 | Dungeon | Raise the danger level now |
| F5 / F6 / F7 | Dungeon | New dungeon, danger down, danger up (as before) |

## Checks

### First time in the hub
- [ ] Shift + F9 to start clean. You arrive in a small room with a welcome message; silver is 0 in the top right.
- [ ] Stash (west wall): E opens it beside your backpack; it is a large empty 10 by 8 grid.
- [ ] Sell box (east counter): E opens it with a button underneath reading "Put things here to sell them".
- [ ] Two gates in the north wall: green "Shallow (starts at danger 1)" and red "Deep (starts at danger 3)".
- [ ] Dragging an item out of the inventory onto empty space puts it back rather than dropping it.

### Into the dungeon
- [ ] Use the Shallow gate: the dungeon loads at danger 1, carrying whatever you had.
- [ ] The inventory shows a 2 by 2 **Pouch** under the backpack, labelled "kept if you die", and "At risk if you die: N silver" below.
- [ ] The top right shows the danger level and a countdown to the next rise.

### Rising danger
- [ ] Press F8 (or wait 4 minutes): "The dungeon stirs. Danger 2..." appears and the danger level goes up.
- [ ] New Hollows turn up in rooms you are not in, never appearing in front of you.
- [ ] Containers you have not opened yet hold more at higher danger.
- [ ] At danger 5 the countdown reads "maximum".

### Extracting
- [ ] At the green pad, the prompt reads "Extract (stay on the pad for 5 seconds)". Press E and a countdown appears.
- [ ] Stepping off the pad interrupts it ("you left the pad"). Start again and let a Hollow hit you: it is interrupted ("you were hit").
- [ ] Bleeding alone does not interrupt it.
- [ ] Stay for the full 5 seconds: you return to the hub with a message saying how much you escaped with, and everything you carried is still there.

### Dying
- [ ] Put something in the pouch and something in the backpack, equip armour, then go in and die.
- [ ] "YOU DIED" shows, then after about 3 seconds you are back in the hub, told how much gear you lost.
- [ ] The backpack and equipment are empty; the pouch still has its item.
- [ ] The "Died" count in the top right went up.

### Stash, selling and saving
- [ ] Put items in the stash, then go on an expedition and die: the stash is untouched.
- [ ] Put valuables in the sell box: the button reads "Sell everything here for N silver". Click it: silver goes up by N and the box empties.
- [ ] Leave something in the sell box, stop Play and press Play again: it is still there, along with the stash, your silver and what you carry.
- [ ] Stop Play in the middle of an expedition, then start the hub again: the run is recorded as abandoned and you keep only the pouch.

## Notes

Record anything that feels off here, with the date.
