# Milestone 2, step 6: Descending checklist

Version 0.2.7 (shown in the top-left corner).

Rebuild with **DEEPFALL > Build Player Test Level** first, then open `Game/Assets/_Project/Scenes/Hub.unity` and press Play. Automated tests: **Window > General > Test Runner > EditMode > Run All**.

In the dungeon, **F9** takes the stairs at once, for quick testing.

## The hub

- [ ] There are three gates in the north wall: Shallow (green), Deep (red) and Endless descent (blue).
- [ ] Each gate's prompt says how many floors it has and its starting danger; Endless descent says it has no last floor.
- [ ] The hub's stats line shows your deepest floor.

## Stairs and floors

- [ ] The exit chamber has a stone arch over a dark stairwell in one corner, as well as the extraction pad.
- [ ] Looking at the stairs shows "Descend to floor 2 (danger N)".
- [ ] Taking the stairs loads a new, different dungeon. The corner text shows "Floor 2 of 3" and the danger is one higher than when you left.
- [ ] Everything you carried comes with you, in the same places, including your pouch and equipped weapons.
- [ ] Your health is what it was when you took the stairs; it is not refilled.
- [ ] If you were bleeding, you're still bleeding on the new floor, and a bandage still stops it.
- [ ] The stairs can't be used while extracting.
- [ ] On floor 3 of a Shallow or Deep expedition, the exit chamber has no stairs: only extraction.
- [ ] In Endless descent, every floor has stairs, and the corner text shows just "Floor N".
- [ ] From floor 3, crates and chests noticeably hold more.

## Ending a run

- [ ] Extracting on a deeper floor returns you to the hub with everything, and the message says which floor you escaped from.
- [ ] Dying on a deeper floor keeps only your pouch, and the message says which floor you died on.
- [ ] Stopping Play on floor 2 and starting again counts as an abandoned expedition, as before.
- [ ] The hub's deepest floor goes up after reaching a new depth.

## Notes

Record how it feels to choose between the stairs and the pad, and whether three floors feels like the right length for an expedition.
