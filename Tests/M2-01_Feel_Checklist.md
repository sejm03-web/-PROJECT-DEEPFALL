# Milestone 2, step 1: Feel and usability checklist

Open `Game/Assets/_Project/Scenes/PlayerTestLevel.unity` and press Play for most checks; use a run from `Hub.unity` for the dungeon ones. Rebuild with **DEEPFALL > Build Player Test Level**.

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

All sounds are placeholders made by the game itself. The aim is that each one is there, plays at the right moment and comes from the right direction, not that it sounds good.

## Checks

### Your own sounds
- [ ] Footsteps while walking; faster and louder when sprinting; very quiet when crouching; none when standing still.
- [ ] A soft step when you jump, and a thud when you land from a height.
- [ ] Swinging the club or fists makes a whoosh; heavy attacks a deeper one.
- [ ] Hitting a dummy or enemy makes a thump; heavy hits are heavier. Hitting a wall makes a sharper knock.
- [ ] Blocking at the sparring post clangs; a perfect block rings clearly differently; a guard break crunches.
- [ ] Taking damage (red floor, enemies) makes a grunt; dying plays a low falling tone.

### Pistol and firebomb
- [ ] Firing is loud. Pulling the trigger when it isn't loaded clicks.
- [ ] Each reload stage makes a small click, and a finished reload a firmer double click.
- [ ] Throwing a firebomb whooshes, it smashes where it lands, and the fire crackles until it dies down (quieter as it fades, and from where the fire is).

### Enemies
- [ ] Hollows groan now and then, even when they haven't seen you, and you can tell which direction they are in.
- [ ] A Hollow shrieks when it spots you and growls as it winds up an attack.
- [ ] A Brigand shouts when it spots you and its hammer clicks as it starts aiming, before the shot. The shot is loud and comes from the Brigand.
- [ ] After shooting, if you are close, the Brigand backs away while it reloads, still facing you. Sprint after it: you can catch it, and it fights with its knife.
- [ ] A Brigand far away reloads standing still, and clicks when it's loaded again.
- [ ] Staggering an enemy and killing one each make a sound.

### World
- [ ] Doors creak, levers clunk, containers and Hollow bodies make a sound when searched, and picking things up rustles.
- [ ] In the dungeon, the extraction countdown ticks each second and a chime plays on escaping (it carries on into the hub).
- [ ] When the danger level rises (F8 in the dungeon to force it), a low rumble plays.

### Pause menu
- [ ] Escape pauses: everything stops, including sounds and the fire, and the mouse is free.
- [ ] Escape or Resume carries on where you left off.
- [ ] Mouse sensitivity changes how fast you look around after resuming; volume changes how loud everything is.
- [ ] Both settings are kept after stopping and starting Play again.
- [ ] With the inventory open, Escape closes the inventory instead of pausing.
- [ ] In the test level and hub there is no "Abandon expedition" button.
- [ ] In the dungeon, Abandon expedition asks to confirm, then returns you to the hub with the death message: everything carried is lost except the pouch.
- [ ] Quit game stops Play mode in the editor.
- [ ] You can't pause after dying.

## Notes

Record anything that sounds wrong, is missing or plays at the wrong time here.
