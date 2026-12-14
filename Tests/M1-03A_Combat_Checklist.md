# Milestone 1, step 3, part A: Player combat checklist

Scene: `Game/Assets/_Project/Scenes/PlayerTestLevel.unity`. Rebuild with **DEEPFALL > Build Player Test Level** if it is missing or out of date. Weapon tuning lives in `Assets/_Project/Data/Weapons/` (the builder never overwrites it).

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

## Controls (new)

| Action | Input |
|---|---|
| Light attack | Left click (tap) |
| Heavy attack | Left click (hold) |
| Block | Right click (hold) |

## Where things are

- **Club:** on the table in the start room.
- **Training dummies:** two, just inside the hall. Each shows the last hit and running total, and resets after three quiet seconds.
- **Sparring post:** further into the hall, between the dummies and the crawlspace. Every few seconds its lamp glows red and its arm draws back, then it strikes anything in front of it within about two metres.

## Checks

### Unarmed
- [ ] You start with fists ("Fists" shown bottom right).
- [ ] Tapping attack throws a quick jab; holding it throws a slower hook.
- [ ] Jabs hit a dummy for 6 and hooks for 14.

### Club
- [ ] Looking at the club **while standing** shows "Pick up Club [E]"; picking it up shows the club and changes the HUD to "Club".
- [ ] The club is held in both hands, angled up over the right shoulder.
- [ ] Blocking raises the club horizontally across the face, with one hand sliding up towards the head.
- [ ] The light attack is a right-to-left swing (20 damage); the heavy attack is an overhead smash (42 damage) with a noticeably longer wind-up.
- [ ] A single swing hits each dummy at most once, but a wide swing can hit both if they are in its path.
- [ ] Swinging into a wall stops the swing early with a jolt and a slightly longer recovery.
- [ ] Swings that obviously miss (wrong angle, out of reach) do no damage.

### Costs and commitment
- [ ] Every attack costs stamina; with too little stamina, attacks don't start.
- [ ] You move more slowly and cannot sprint or jump while attacking or blocking.
- [ ] Tapping attack again just before a swing finishes queues the next swing.

### Feel
- [ ] Landing a hit gives a brief freeze and a small camera jolt; heavy hits more so.
- [ ] Dummies flash and rock away from the hit, more for heavy attacks.
- [ ] Being hit flashes the screen red and jolts the view.

### Blocking (use the sparring post)
- [ ] Holding block raises your guard (fists up, or the club across your face).
- [ ] Blocking the post's strike from the front costs stamina instead of most of the health: about 4 damage with the club, about 9 with fists, against 15 unblocked.
- [ ] Facing away from the post while blocking does not protect you.

### Guard bar
- [ ] A blue-grey bar appears above the health bar when you block, and drains while block is held.
- [ ] Holding block continuously empties it in about 2.5 seconds with the club and 1.5 with fists. Your guard then drops on its own.
- [ ] After it empties, holding or pressing block does nothing until the bar has refilled a little (it turns brighter again), and you must press block again.
- [ ] Tapping block repeatedly drains the bar faster than one steady hold.
- [ ] The bar refills shortly after you lower your guard and hides once full.
- [ ] Blocking with too little stamina breaks the guard: full damage, the HUD shows "guard broken", stamina empties, and you briefly cannot attack or block.

### Perfect block (added in step 5)
- [ ] Against a Hollow, raise your guard just as its swing is about to land (within about a quarter of a second): "PERFECT BLOCK" appears in gold under the crosshair, you take no damage and lose no stamina, and the game freezes for a moment.
- [ ] Holding block well before the swing lands gives an ordinary block: "Blocked" in grey, reduced damage and a stamina cost.
- [ ] Running out of stamina while blocking shows "Guard broken" in red.
- [ ] A perfect block still only works facing the attack.

## Notes

Record anything that feels wrong (too slow, too floaty, hits that should or shouldn't land) below, with the weapon and attack.

-
