# Milestone 1, step 3, part B: Test enemy checklist

Scene: `Game/Assets/_Project/Scenes/PlayerTestLevel.unity`. Rebuild with **DEEPFALL > Build Player Test Level** if it is missing or out of date. The Hollow's tuning lives in `Assets/_Project/Data/Enemies/Hollow.asset` (the builder never overwrites it). After changing the level layout, rebuild so the walkable area is baked again.

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

## Where things are

- **Arena:** through the doorway at the far (north) end of the hall, past the crawlspace. A Hollow stands guard at the back.
- **Summon lever:** the red lever in the hall, just right of the arena doorway. Each pull summons another Hollow at the back of the arena, up to three at once.

## The Hollow

- Slow: it walks slower than you, so you can always back away.
- **Overhead chop** (most common): the cleaver goes up high, and its eyes and blade glow red for almost a second before it comes down. 26 damage.
- **Swipe:** quicker wind-up, sideways from its right. 16 damage.
- 100 health: about five light club swings or three heavy smashes.
- **Poise:** a heavy smash plus a light swing, or three light swings in quick succession, staggers it.

## Checks

### Noticing and chasing
- [ ] Stepping into the arena doorway: the Hollow stops, its eyes flicker red, and it turns to face you, then comes after you.
- [ ] Creeping up behind it: it doesn't notice you until you're very close (about 2.5 m).
- [ ] It walks around the pillars and crates rather than into them.
- [ ] It follows you out into the hall, up the stairs and up the ramp.
- [ ] It can't follow you through the crawlspace.
- [ ] Closing a door in its face stops it. Opening the door lets it through again.
- [ ] Breaking line of sight (for example through the crawlspace or behind a closed door) for about six seconds: it gives up and walks back to its post.
- [ ] Hitting it from behind makes it turn and chase immediately.

### Its attacks
- [ ] Each attack has a clear wind-up with the red glow, long enough to react to.
- [ ] Backing away during the wind-up makes it miss.
- [ ] Sidestepping around it during the wind-up can make the chop miss (it turns slowly while winding up).
- [ ] Getting hit hurts (26 for the chop, 16 for the swipe), with the red flash and view jolt.
- [ ] Blocking it with the club (facing it) takes only a fraction of the damage and costs stamina. Blocking with fists takes more.
- [ ] Blocking with low stamina breaks your guard.
- [ ] Attacking it next to a wall: its swing can be stopped by the wall.
- [ ] After each attack there is a clear pause (its recovery) where you can hit it back.
- [ ] Ordinary hits don't interrupt its attacks.

### Stagger and death
- [ ] A heavy smash followed by a light swing staggers it: it reels back, stops whatever it was doing (including mid-attack) and is helpless for about a second.
- [ ] Three light swings in quick succession also stagger it; spaced out, they don't.
- [ ] It flashes pale when hit.
- [ ] It dies after roughly five light club swings or three heavy smashes, collapses backwards and stays down. You can walk over the body.
- [ ] Dying to it restarts the level as before.

### Summon lever
- [ ] Looking at the lever shows "Summon a Hollow"; pulling it makes a Hollow appear at the back of the arena.
- [ ] With three summoned Hollows alive, the prompt says so and pulling does nothing.
- [ ] Several Hollows don't damage each other when their swings overlap.

## Notes

Record anything that feels off (too slow, too easy to stagger, wind-ups too long or short, hard to read) and any tuning you try in `Hollow.asset`.
