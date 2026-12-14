# Milestone 1, step 5: Dungeon checklist

Scene: `Game/Assets/_Project/Scenes/Dungeon.unity`. Rebuild with **DEEPFALL > Build Player Test Level** (it builds both scenes). The room templates are in `Assets/_Project/Prefabs/Rooms/`; select one in the Project window and open it to see its spawn spots (coloured gizmos).

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

## Testing keys

| Key | Does |
|---|---|
| F5 | Generate a new dungeon (new seed, same danger) |
| F6 / F7 | Lower or raise the danger level (same layout, new contents) |

The seed and danger level are shown in the top-right corner. To replay a dungeon, type its seed into **Fixed Seed** on the `Dungeon` object before pressing Play.

## Checks

### Layout
- [ ] Pressing Play puts you in a small starting chamber with one way out, a club on the floor, and usually a crate.
- [ ] The dungeon is a series of rooms joined by doorways: pillared halls, rooms split by a wall with a gap, cross-shaped junctions, and small dead-end treasure rooms.
- [ ] Unused doorways are walled off; there are no holes into the void.
- [ ] Some doorways have doors that open and close.
- [ ] You can always find the exit chamber (a green glowing pad). Looking at the pad shows "Leave the dungeon".
- [ ] F5 gives a different layout each time. The same seed (typed into Fixed Seed) gives the same layout.

### Contents and danger
- [ ] At danger 1, rooms have a Hollow or two, mostly standing still.
- [ ] At danger 5 (press F7 a few times), there are clearly more Hollows, and most are wandering.
- [ ] The starting chamber never has enemies.
- [ ] Treasure rooms always have a chest and at least one guard.
- [ ] Crates and items on the floor appear in rooms and can be looted as before.
- [ ] Hollows chase you between rooms, through open doorways, and give up and go back as before.
- [ ] Roaming Hollows wander around their room and still notice you.

### Leaving and dying
- [ ] Using the exit pad gives a new dungeon with a message, and you keep what you were carrying.
- [ ] Dying restarts with a new dungeon at the same danger level.

## Notes

Record anything that doesn't work, rooms that feel wrong, or layouts that seem unfair (note the seed).
