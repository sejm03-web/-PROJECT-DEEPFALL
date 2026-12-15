# Milestone 2, step 4: Trap, ambush and secret rooms checklist

Version 0.2.5 (shown in the top-left corner).

Open `Game/Assets/_Project/Scenes/Dungeon.unity` and press Play, or start an expedition from the hub. Rebuild with **DEEPFALL > Build Player Test Level**.

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

Each special room turns up in about half of all dungeons. Press **F5** in the dungeon for a fresh layout until you find one; F6 and F7 lower and raise the danger.

## Trap junction

A cross of corridors with paler plates in the floor of each arm and a blade swinging across the middle.

- [ ] Stepping on a plate makes a click. About half a second later it fires: darts across the north and south arms, spikes from the floor in the east and west arms.
- [ ] Jumping or stepping back straight after the click avoids the hit.
- [ ] Each plate leaves a narrow gap along one wall that lets you walk past without setting it off.
- [ ] A plate can't fire again for a few seconds.
- [ ] Darts hurt and can occasionally cause bleeding; spikes hurt more.
- [ ] The blade swings on a steady rhythm, whooshes each pass and hurts when it hits. Timing your crossing gets you through unhurt.
- [ ] Leading a Hollow onto a plate or under the blade hurts it too.
- [ ] There is often an item lying in the middle under the blade.

## Ambush hall

A long hall with Hollows lying on the floor like corpses, buttresses along the walls, and a chest at the far end.

- [ ] The lying Hollows don't move, groan or notice you as you walk in.
- [ ] Reaching the middle of the hall wakes them all, gates slam down across every doorway, and a message says it's an ambush.
- [ ] From danger 2, some ambushers are Brigands standing in the alcoves.
- [ ] Hitting a lying Hollow before the ambush wakes it.
- [ ] Killing every ambusher lifts the gates, with a message.
- [ ] Higher danger means more ambushers (two at danger 1, up to five at danger 5).
- [ ] The chest holds normal chest loot.

## Secret vault

- [ ] Somewhere off a side room, one doorway is filled by a paler, cracked wall.
- [ ] Hitting it makes a hollow knock rather than the usual wall sound.
- [ ] A few club hits, one pistol shot or a firebomb breaks it, leaving rubble.
- [ ] Behind it is an unguarded vault with a chest on a plinth and some loose items.
- [ ] At danger 3 and above, the vault's chest holds an Ancient Relic noticeably more often than other chests.

## Generation

- [ ] Every dungeon can still be walked from the start to the exit without breaking any wall.
- [ ] Trap and ambush rooms are always on the way to the exit; a vault never is.

## Notes

Record anything that felt unfair (a trap with no warning, an ambush you couldn't escape) and what you'd change.
