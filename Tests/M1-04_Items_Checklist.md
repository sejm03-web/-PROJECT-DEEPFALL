# Milestone 1, step 4: Items checklist

Scene: `Game/Assets/_Project/Scenes/PlayerTestLevel.unity`. Rebuild with **DEEPFALL > Build Player Test Level** if it is missing or out of date. Items live in `Assets/_Project/Data/Items/` and loot tables in `Assets/_Project/Data/Loot/` (the builder never overwrites them).

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

## Controls (new)

| Action | Input |
|---|---|
| Open or close the inventory | Tab or I |
| Move an item | Drag with left click |
| Rotate while dragging | R |
| Use, equip, take or take off | Right click |
| Drop on the floor | Drag outside the panels |
| Close | Tab, I, Esc or E |

## Where things are

- **Start room:** the club on the table, two bandages on the floor, a crate in the far left corner.
- **Hall:** a crate just inside on the right, a crate on top of the stairs platform, a pile of silver coins near the sparring post.
- **Side room** (behind the east door): a chest, plus a padded jerkin and a leather cap on the floor.
- **Arena:** a chest in the back left corner, and the Hollow (search it once it's dead).

## Checks

### Picking up and the backpack
- [ ] Looking at the club shows "Pick up Club [E]"; picking it up puts it in the backpack (not straight into your hands).
- [ ] Tab opens the inventory: backpack grid in the middle, equipment slots on the left. The mouse is free and you can't look around, but you can still walk.
- [ ] Items take up their size (the club is three squares tall).
- [ ] Dragging moves items; dropping where it doesn't fit puts the item back.
- [ ] R while dragging turns the item sideways.
- [ ] Picking up coins tops up the coins you already carry before using a new square.
- [ ] Hovering shows the item's name, category, size, value and what it does.
- [ ] The bottom line shows the total value you're carrying and your armour percentage.
- [ ] With a full backpack, the pickup prompt says "(no room)".

### HUD
- [ ] The health, stamina and guard bars show their numbers ("Health 100 / 100", "Stamina 100 / 100", "Guard 100%"), which change as they drain and refill.
- [ ] Stamina shows "(exhausted)" and the guard bar "(recovering)" while they are empty and refilling.

### Equipment
- [ ] Dragging the club onto the Weapon slot (or right-clicking it) equips it: it appears in your hands and the HUD says "Club".
- [ ] Taking the club off (right-click the slot, or drag it back to the backpack) returns you to fists.
- [ ] Armour only goes in its own slot (the cap won't go in the chest slot).
- [ ] Wearing the jerkin and cap shows Armour 20%, and the Hollow's chop hurts less (about 21 instead of 26). The damage floor hurts the same as before.
- [ ] Equipping something over an item already in that slot swaps them.

### Using and dropping
- [ ] Right-clicking a bandage when hurt heals 30 and uses one. At full health nothing happens.
- [ ] Dragging an item outside the panels drops it in front of you; it falls to the floor and can be picked up again.

### Containers
- [ ] Looking at a crate shows "Search Crate"; E opens the inventory with the crate's contents on the right.
- [ ] A crate or chest has a few random items the first time; reopening it shows whatever you left.
- [ ] Dragging between the container and the backpack works both ways.
- [ ] Right-clicking an item in the container takes it into your backpack.
- [ ] Right-clicking something in your backpack that can't be used or equipped moves it into the open container.
- [ ] Walking away from an open container closes its panel.
- [ ] Chests tend to hold better loot (valuables and armour) than crates.

### Hollow drops
- [ ] A living Hollow can't be searched.
- [ ] Once dead, looking at the body shows "Search Hollow", with one or two items.

### Death
- [ ] Dying with the inventory open closes it, and the level restarts as before (losing items on death comes in step 6).

### Bleeding (added in step 5)
- [ ] Now and then (about 1 hit in 12), a Hollow hit that isn't blocked starts bleeding: the health bar pulses bright red and reads "(bleeding: use a bandage)".
- [ ] Bleeding drains health slowly and steadily, without the red screen flash, and doesn't stop on its own.
- [ ] Left alone, bleeding eventually kills you.
- [ ] Using a bandage stops the bleeding (even at full health) and heals as before.
- [ ] The damage floor and blocked hits never cause bleeding.

## Notes

Record anything that doesn't work, or feels awkward to use.
