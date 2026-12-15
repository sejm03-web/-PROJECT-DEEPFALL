# Milestone 2, step 5: Elite enemy checklist

Version 0.2.6 (shown in the top-left corner).

Rebuild with **DEEPFALL > Build Player Test Level** first. Automated tests: **Window > General > Test Runner > EditMode > Run All**.

## In the test level

Open `Game/Assets/_Project/Scenes/PlayerTestLevel.unity` and press Play. The arena now has a third lever (rust-coloured, to the right of the doorway) that summons a Grave Warden at the back of the arena.

- [ ] The Warden is clearly taller and bulkier than a Hollow, in armour, with a long blade.
- [ ] A health bar with "Grave Warden" appears at the top of the screen once it notices you, and disappears when it dies or gives up.
- [ ] Light club swings do little damage and rarely stagger it.
- [ ] Heavy smashes, a pistol shot or a firebomb stagger it. While it's staggered, hits do noticeably more damage.
- [ ] **Wide sweep:** a long wind-up, then a broad swing. Blocking or stepping back avoids it.
- [ ] **Lunging thrust:** from a few metres away it pulls back, then lunges forward several metres. Backing off doesn't save you; sidestepping or blocking does.
- [ ] **Ground slam:** a long overhead wind-up, then a slam with a visible ring and a crash. Blocking doesn't stop the shockwave; getting clear does.
- [ ] Below half health it's enraged: its eyes glow red, "(enraged)" shows by its name, and it attacks and moves faster.
- [ ] It dies, collapses, and its body can be searched: coin, valuables and sometimes gold.

## In the dungeon

Open `Game/Assets/_Project/Scenes/Dungeon.unity` and press Play, or take the Deep gate from the hub. Elite chambers only appear from danger 3: press **F7** to raise the danger and **F5** for a fresh layout until you find one (at danger 5 there's always one).

- [ ] The chamber is a large hall with four pillars, a throne on a raised dais and a chest behind it. It's always a dead end off the route; you can reach the exit without going in.
- [ ] Its doorway has no locked gate; you can walk away at any time.
- [ ] The Warden stands motionless with dark eyes until you come within about nine metres in its sight, then rises and comes for you.
- [ ] Leading it well away from its chamber makes it give up and walk back. Once home, its health bar is full again.
- [ ] No Hollows or Brigands are placed in the chamber.
- [ ] Its body often holds an Ancient Relic at danger 3 and 4, and always at danger 5.
- [ ] The chest behind the throne holds more than an ordinary chest.
- [ ] At danger 1 and 2, no elite chamber ever appears.

## Notes

Record anything that feels wrong, especially how long the fight takes and whether each attack is readable in time.
