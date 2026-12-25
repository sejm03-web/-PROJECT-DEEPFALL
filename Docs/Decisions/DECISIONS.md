# Decisions Log

Record of design and technical decisions. Newest first. Add an entry whenever a significant decision is made or changed.

Entries older than the two Phase 2 entries cite section numbers from GDD v1.0; GDD v1.1 renumbered its sections.

## Template

```
### YYYY-MM-DD: Short title
- Decision:
- Reason:
- Alternatives considered:
```

## Decisions

### 2026-12-25: Shoulder plates follow where the arm points
- Decision: A player's shoulder plates turn with the direction of the upper arm and ignore its roll. They go further as the arm reaches forward, and the cap turns about a spot nearer the neck so that it stays closed there (`LooseParts.Leaning`). The owner agreed to the repair.
- Reason: Plates took a share of the arm's whole turn. When an arm reaches forward most of that is roll, which stood the cap on edge beside the neck.
- Alternatives considered: Changing the blows, which are approved; plates that barely move, which leaves the arm coming out through them.
- Beneath a chest piece the body is drawn without the skin that no chest piece, whole or broken, ever lets you see (`FigureSkins.Covered`), a quarter of it. It used to come out through the coat behind the shoulder, where the plate had hidden it.
- Enemies keep the older rule, as their look in motion is approved. A stud now takes its bones from the plate it is set in, checked when the pieces are written out.

### 2026-12-25: A heavy weapon leads the body
- Decision: The war hammer keeps its times, but its head trails the hands, falls behind the shoulder before an overhead blow and carries the hands down once it has landed. It is drawn from over the right shoulder.
- Reason: The owner chose a heavier look at the same times, and approved the hammer from films and a trial build as the first of the remaining weapons.
- Alternatives considered: Slower blows, which would change the balance; keeping the hands in view after a heavy blow, which looked light.
- Each blow reaches within a centimetre of where it did and crosses the middle of the view within 0.02 seconds of before. How heavy a weapon moves is set in one place, `HEFT` in `Game/ArtSource/blows.py`, which also stops a forearm being wrung and keeps an approved blow from being looked for afresh.

### 2026-12-25: The sounds of drinking, binding and lighting
- Decision: Each touch of the hand is a sound of its own, sixteen in all, played at the moment the movement makes it (`UseMotion.Moments`, `SoundChoice.Heard`). The draught is drunk in three full swallows, which set its length at 3.1 seconds. The player's own arms and friends' figures play them from the same place, `PlayerFigure.Hearing.cs`, so nothing extra is sent; friends hear only the louder ones. All of it is recorded, CC0, and made by `sounds_using.py`. Approved in play the same day.
- Reason: The owner asked for the movements to be paced to the sounds, chose fuller swallows over quicker ones, and wanted two or three swallows with no breath after. One long recording could not stop when the player is cut short, or follow a change of pace.
- Alternatives considered: A 2.7 second draught with three quick swallows; a breath out at the end; bottle sounds only.

### 2026-12-25: Healing takes time, and bombs are lit
- Decision: What heals more takes longer. A bandage or cloth patch takes 1.8 seconds and works as it is pulled tight (1.03); a potion takes 3.1 and works at the third swallow (2.24). Cut short before that, nothing is healed and nothing is lost. A firebomb or powder grenade is lit as it is drawn and leaves the hand at 0.5 seconds, not 0.35.
- Reason: The owner liked the movements and asked for them to be slower, "just to add more tension", and the potion slower still "because it heals more". They then chose the longer, fuller swallows over film with sound.
- Alternatives considered: Everything at 1.4 seconds, as it was; a potion of 2.7 seconds with quicker swallows; a separate step to light a bomb.
- What friends see has its own pose behind the same hands (`PlayerFigure.Seen.cs`). First person was right, but from outside only the hands moved, which looked strange. Every new movement is to be judged from a friend's side too, close up.
- The moments that are felt and heard are named in `UseMotion.Moments`, so sounds follow the hand if a pace changes.

### 2026-12-25: The dagger's, club's, war hammer's and fists' sounds
- Decision: Each has the cutlass's 22 sounds in a voice of its own, and the dagger a 23rd for its backstab. The dagger is a small bare blade, quick and light with a short ting; the club a dull, close knock of timber; the hammer the deepest, a thud with its iron kept short, which breaks through plate; the fists a dry, close smack. Approved in play the same day. All of it is recorded, CC0, and made by `sounds_melee.py`. The number of a sound now takes two bytes in co-op, as there are more than 255. Friends must therefore all have the same version of the game: an older copy would misread the sounds it is sent, and nothing checks for this yet.
- Reason: The owner chose the plainer version of each, after asking for "every single weapon" to be distinct from the next and for sounds that tell what a blow did and how the guard stands.
- Alternatives considered: A quieter knife with hardly any ring; a bigger, deeper club; a hammer whose iron rings on; deeper, duller body blows for the fists (the B versions).

### 2026-12-25: The main menu's title is the forged name, still warm

The plain silver lettering looked out of place after the start-up scene. The owner chose the forged name with the feet of all its letters still glowing ("B is my favourite") over one cooled as the film ends. It is made by `mark.py -- title`, in the film's own hall and light with the hall left out, so that the two match. "PROJECT" sits above the letters, beside the dagger's grip. The letters are solid shapes here: up close, the font tool's own edges folded over at thin strokes.

### 2026-12-25: The start-up: a long fall, then the name is struck and forged
- Decision: When the game opens, the player falls down a deep shaft and through a fire, into a hall of the dungeon. There a dagger drops and strikes the stone, a thorned briar grows from it to make the D of DEEPFALL, and the other letters rise red-hot and cool to silver in turn. The mouse pointer is a dagger, silver, and gold over anything that can be clicked. The game icon is the same dagger and briar with fire behind it.
- Reason: The owner chose the fall and this ending from pictures and a rough moving sample. One mark, the dagger and briar, then runs through the start-up, the icon and the pointer.
- Alternatives considered: Letters that fall down the shaft with the player; the name standing in a fire that sinks; a briar that drags the letters out of the floor; an ember, opening doors, or a Hollow in the dark instead of the fall.
- The fall runs into the hall without a cut: flames close round the player, the view tips up through them, and the hall shows as they thin. The owner found the first version, a straight cut, "very jarring".
- The hall is built and painted as the game's rooms are, from the dungeon's own sheet of painted stone, so that the title belongs to the game. It was plain grey columns before. The walls stay dark, and the lights on the name don't touch them, so the name is the brightest thing.
- The pointer: the "waisted blade", which narrows, flares and ends in a ring, chosen by trying it over the main menu against a slimmer, straighter dagger.
- The icon: "half-cooled", which joins the owner's two favourites. The blade burns at the tip and is silver by the guard. A plainer drawing without the frame is used below 48 pixels.

The owner approved the interface, start-up scene and menus in the game the same day: "UI and start screen and menus look amazing".

### 2026-12-25: The musket's and blunderbuss's sounds
- Decision: Both follow the approved pistol, each with a voice of its own. The musket is one hard crack with a deep roll of about two seconds; the blunderbuss a broad, short roar of several shotguns with a little lead after. Both are a step louder than the pistol and deeper. The musket's rod goes down in three pushes, the blunderbuss takes loose lead, and their locks are heavier. They share only the flask, the pan, the long rod's slide and the misfire. All of it is recorded, CC0, and made by `sounds_longguns.py`.
- Reason: The owner wants the guns to sound similar but "every single weapon" to be distinct from the next, and chose the deeper, less crackly version of each.
- Alternatives considered: A brighter musket and a rougher blunderbuss with more lead (the B versions); a musket that is only a bigger pistol; a blunderbuss that stops dead.

### 2026-12-25: Damaged armour approved, and players and armour go into the game
- Decision: the owner approved the near-breaking and broken versions of all 17 pieces from pictures ("It looks absolutely fantastic, and it's exactly the design language that I want"), and asked for the five players and all the armour, damage included, to go into the game.
- A piece looks near breaking below a quarter of its condition, when the inventory already marks it red, and broken at nothing, when it stops protecting. Each piece changes by itself.
- Damage is a changed shape with pale padding showing, not rust, because rust already marks Plain gear.
- Friends must see it too, so a player's figure also tells friends how worn each piece is.
- In the game from 0.20.4. Fine armour wears the approved colours exactly. Plain is rusty and dusty, Superior brighter, and Exquisite polished, with blued shadows on steel and oxblood leather. This is new, and for the owner to judge.
- A damaged shape is fetched in the background the first time a piece comes to that, so it appears a moment after the blow rather than holding up the fight.
- The iron helm no longer counts as hiding the face, as there are eyes to be seen in it.

### 2026-12-25: All 17 pieces of armour approved
- Decision: the owner approved the other 16 pieces from pictures ("They look absolutely fantastic. Very good job on the armor"), so the whole set is settled.
- The owner also asked for armour that looks damaged when it is close to breaking, so that a friend can see it and say so. The owner saw the steel cuirass near breaking and broken, and asked for both states on every piece in that style.
- Not in the game yet.

### 2026-12-25: The steel cuirass is the pattern for all armour
- Decision: the owner approved the new steel cuirass from pictures ("I absolutely love what you've done with the steel cuirass") and asked for the rest to be made the same way.
- It is made of true layers over a padded coat: breast and back with a keel, a pointed second plate, collar, stepped shoulders, hoops, and thigh plates that swing with the coat.
- Kept: skeleton, slots, and how each piece fits with the others, on both the man's and the woman's build.
- Cost: shoulder and thigh plates need a few extra bones of their own when the armour goes into the game. Whole figures are lighter than today's.
- Not in the game yet.

### 2026-12-25: The players' new look, and rags of their own
- Decision: the red-haired sellsword in his starting rags is the pattern for the five players. The owner chose to have the other four made in his style.
- Each player gets rags of their own, where today all five share one set. Friends in co-op can then be told apart by outline as well as by sash colour.
- Kept: skeleton, height, and the exact shape and painting of the hands, so grips and animations still fit.
- Cost: when they go into the game, the figure must pick its shirt, sleeves, breeches and foot wraps by player, and those files grow.
- **Approved:** the owner is happy with all five (25 December 2026), rags of their own included. Not in the game yet. Armour comes next, one sample first.

### 2026-12-25: The pistol's sounds, "Hard and heavy"
- Decision: The pistols use the owner's chosen draft E. The shot is one deep, hard blow that is over quickly, and the ramrod knocks with solid wood. The lock snaps in the 0.12 seconds the shot already took, empty and misfire sound different, and a loaded pistol clicks as it is drawn. All three pistols and the brigands' share the sounds. The musket and blunderbuss keep theirs until they are remade. All of it is recorded, CC0, and made by `sounds_pistol.py`.
- Reason: The owner asked for guns that are fuller, bassier and harder, and less loud and crackly, with a ramrod that is deeper and more purposeful. The crackle was hiss in old film recordings, so clean cannons and guns now carry the weight, with a real flintlock smoothed inside them.
- Alternatives considered: Three first drafts (A "Old flintlock", B "Smoke and thunder", C "Hard crack"), too loud and crackly with a twanging ramrod; and D "Deep and round", the same shot with a longer roll.

### 2026-12-25: The pistols, and the hand that loads them

- Decision: the owner approved the pistol's new movements, and then its left hand. The thumb of the hand holding the pistol draws the cock, while the other hand steadies the barrel from below. The flask comes in level from the side and is tipped at the last moment, for the muzzle and for the pan.
- Reason: a real pistol is cocked with the thumb. The old left hand reached over the barrel to do it, and flipped over to prime, which bent the wrist further than a wrist goes.
- How: the hand is worked out from what it holds, as before. A change of weapon now carries the left hand over from wherever it was. The grips round the barrel and on the ball are set by eye, so that what was approved is what is in the game.
- Later: the cock and frizzen are one piece with the lock and can't be seen to move. That needs a change to the model.

### 2026-12-25: The new interface and the new bodies are approved in play (0.20.1)
- Decision: the interface built from 0.19.1 to 0.19.10 is the game's look for every screen, and the 13 enemies and 16 hub people stay as they are in 0.20.1. The owner played 0.20.1 and said: "New UI works properly, and the new models have come into the game perfectly, so very happy with that."
- Reason: both were approved from pictures first and are now confirmed in the game.
- Still open: the full set of tests hasn't been run over the new models yet, and nothing from 0.19.1 on is committed. The owner asked to hold that while the other work goes on.

### 2026-12-25: The new enemies and hub people in the game (0.20.1)
- **Approved in play** by the owner on 25 December 2026: the enemies and hub people now make one theme, and the remaining models keep going in that direction (`Docs/Art/STYLE_GUIDE.md`, "One theme for everyone").
- **All in one go, before any more are made**, as the owner asked: 13 enemies and 16 people.
- **A sheet of tones.** Each colour is one narrow band from dark to light, and a facet is one place on it, so everyone shares a single material. The colours are in `ArtSource/Tones.txt`, exactly as in the approved pictures; the old painted sheet stays for weapons, players and items.
- **Cloth, plates and jaws move by code** (`LooseParts`), after whatever moves the body, so it works with today's movement and with later animation. Cloth pauses out of sight, moves every second or third frame from 8 metres, and hangs still beyond 26.
- **No piece of cloth turns faster than 600 degrees a second.** The walk-and-fight trial found strips and shoulder plates flicking from one place to another in a single frame; this, and plates that follow an arm past half a circle, stopped it.
- **Enemies are photographed in the built game** with `-deepfallFoes` beside part "look" (`FoeTour`): every kind as the player meets it, and what ten of them cost a frame.
- **Measured** on the owner's PC at Low, 1920 by 1080: 0.20.1 against 0.19.10 on floor 2618 is the same within the spread between runs (half the frames under 1.6 ms for both with nothing else running, 2.4 and 2.5 ms with another copy open). Ten new enemies fighting in view add about 1 ms a frame, of which their cloth is 0.2 to 0.6 ms. Not measured on an older PC.
- **Tints are gone from the Hollows.** Each now has its own painted skin, where the Drowned and Hulking used to be the same skin coloured over.
- **The hub's hands have no lighter versions for far away any more.** The new people are about two fifths lighter than the old, so nothing is gained by it.

### 2026-12-25: How the interface is checked (0.19.10)
- Decision: A change to a screen is checked by photographing it in the built game at 1920 by 1080, 2560 by 1440 and 2560 by 1080, at the normal and the largest text size, and by working its menu with the trials of `Tools/screens.ps1`. What friends see is checked by `Tools/pair.ps1`, two copies playing a trip together. Speed is measured on one fixed floor against an older build, with nothing else running.
- Reason: The two copies found faults that neither the tests nor one copy alone could: names missing below, words left on the screen and a view sinking through the floor.
- Measured: 0.19.9 against 0.18.7 on floor 2618, at 1920 by 1080 on the owner's PC. With three friends on screen half the frames took under 1.9 ms (2.1 before) and 99% under 2.6 ms (3.2 before). A big fight was the same, held at 144 frames a second for the trial. Memory made each frame in a fight fell from 17.1 to 10.2 KB.
- Alternatives considered: Checking by eye in play only (slow, and the largest text and other screen shapes are easily forgotten).

### 2026-12-25: The cutlass sounds like bare steel
- Decision: The cutlass's sounds are "Bare blade": almost only real steel and real cuts, with a noticeable metallic twang on every swing, hit and block, kept subtle. The twang is one real sword's ring, so the weapon has one voice. How long it rings says what the blow did, and how clear it rings says how strong your guard is. No added thumps, no air made from noise and no voices. Each of the other weapons gets a set of its own by the same approach.
- Reason: The owner chose it from five drafts laid over the new animations: "exactly what I'm looking for", and "it works great with the animations". Weapons should report more to the player and fit the game.
- Alternatives considered: "Old steel" and "Dead weight" (deep and heavy, with grunts) did not sound like a sword and were too bombastic. "Light ring" and "Springy twang" kept the older sounds underneath.

### 2026-12-25: What comes and goes in play, and the end of the old drawing (0.19.9)
- Decision: Everything that is only on the screen while it goes on (helping up, breaking a lock, a countdown, a hand being played, being down, watching a friend, the gesture wheel, the words over a death) is one part of the interface, `Moments`. Whoever it belongs to asks for it each frame, and it is gone when nobody asks. Unity's old immediate drawing (`OnGUI`) is no longer used anywhere, and a test keeps it out.
- Reason: Each had its own drawing code, which lay over every menu, ignored the text size and could be left behind on the screen.
- Alternatives considered: A small screen of its own for each (more code, and nothing to stop two from covering each other).

### 2026-12-25: The main menu and the loading screen (0.19.8)
- Decision: The game opens on a main menu laid over the player's own hub, seen by an eye of its own across the plaza. It is part of the hub's scene, not a scene of its own. Nothing is written to a save while it is open. The pause menu in the hub leads back to it, except in a co-op session. A loading screen covers every change between the hub and the floors, with a picture taken in the game. It shows no progress bar, because the game stands still while a floor is made and a bar would only be for show.
- Reason: The owner asked for a proper main menu and loading screen in the same look, and for the theme to run on from the menu into the hub without a break.
- Alternatives considered: A scene of its own for the menu (slower to start, and it would not show the player's own hub). Joining friends from the menu: the owner chose to keep that at the co-op board.

### 2026-12-25: How the player moves, and the cutlass as the sample
- Decision: Movement gets a heavier look at the same times, with blows after Dark and Darker and hands after Hunt: Showdown. A weapon gathers early and hangs loaded, whips through late, then carries past and sinks. Swings are still worked out by `Game/ArtSource/blows.py`, so what is seen is what hits. Drawing, drinking, lighting bombs and idle moments are keyed in Blender (`Game/ArtSource/Moves`) and baked by `Tools/moves.ps1`. The owner approved the cutlass as the sample; the other weapons follow its style.
- Changing weapons takes 0.35 to 0.65 seconds by weight, in place of 0.45 for all, and nothing can be done until the new one is up. Dearer swaps for the hammer and long guns are a small change of balance, chosen by the owner.
- Every blow keeps its times, its reach to a centimetre, and the moment it crosses the middle of the view to 0.02 seconds.
- Reason: The owner found swings, reloads, throws and healing all lacking. They were correct but looked calculated, with little build-up or follow-through.
- Alternatives considered: Slower or snappier blows, which would have meant balancing every enemy again. Being able to act a quarter of a second into a swap, which would have made swapping stronger. Recorded motion, as clips of hands and reloads with a clear licence are rare.
- Agreed for later: potions and bandages work at the swallow and are kept if interrupted; bombs are lit within today's throwing time.

### 2026-12-25: The game's theme is The Long Stair and Embers
- Decision: "The Long Stair and Embers" is the theme of the whole game. It plays in the main menu and is the hub's only music, carrying on from one to the other without a break. Later music should share its tune: eight bars in D minor that step slowly downwards (`STAIR` in `Game/ArtSource/realband.py`), over low cellos and a distant organ.
- Reason: The owner called it "genuinely fantastic" and expects it to "become a staple of the game's musical identity".
- Alternatives considered: The Long Stair or Low Embers by itself. A darker version for the menu. Low Embers in turn with it in the hub. Keeping the two older hub tunes, which were livelier than the hub is meant to be; they can be made again with `Game/ArtSource/hearth.py`.

### 2026-12-25: Tavern songs kept for a tavern, a sombre hub, and only real instruments
- Decision: "Last Orders" and "The Rolling Barrel" are finished as tavern music and wait outside the project until there is a tavern to play them in. The hub and main menu are to have sombre music instead, still being chosen. New music is played only on CC0 recordings of real instruments, led by plucked strings and drums, by `Game/ArtSource/realband.py`.
- Reason: The owner found the lively songs right for a tavern but too upbeat for the hub, and didn't want a digital sound.
- Alternatives considered: The lively songs in the hub. Instruments made in code, as in today's hub music. Hiring a musician, or using a music program.
- A tavern is the owner's idea, not yet designed or on the roadmap.

### 2026-12-25: The hub's boards and the altar (0.19.6)
- Decision: The quest board, trainer, board of records, mirror and co-op board are `HubMenu`s like the other places. The end of a run and passing news share one kind of board, which lies over any other menu. The altar's choice has a board of its own that neither dims the game nor hides your health, because the game goes on behind it. While a name or code is typed, the game's own keys rest.
- Reason: One base closes every menu in the same ways, and what is learnt in one holds in the next. Typing used to walk the player about.
- Alternatives considered: Dimming the game behind the altar too (foes could come up unseen).

### 2026-12-25: Photographs in the hub's menus (0.19.5)
- Decision: The pictures of places, portals, decorations, people, crates and foes in the hub's menus are photographs of the game's own models, taken by `MenuPictures` whenever the hub or the whole level is rebuilt, and kept in `Resources/UI/Places`. The menus on `HubMenu` are all laid out on the shared board, from the parts in `UiKit` and `UiParts`, and its old drawing code is gone.
- Reason: A sign can show what a place will become, and the pictures can never fall behind the models. A photograph costs nothing to draw, where a second camera in the hub would.
- Alternatives considered: Live views from a camera (slower, and a place not yet restored isn't there to look at). Drawn pictures (would need redoing with each change to the hub).

### 2026-12-25: Settings, text size and plain backgrounds (0.19.4)
- Decision: One settings board is used both as a tab of the character screen, where the game goes on, and as a page of the pause menu, where time stops and no other tab can be reached. Text size makes small words up to a quarter larger and leaves the largest titles alone; lists scroll and squares shrink a little to make room. Plain backgrounds put words on solid dark backs. Both take effect at once, through `Reading`, which every shared part goes through. Menus read the mouse through one class of our own, `UiControls`, not Unity's event system, which the plan had suggested.
- Reason: Nobody should be able to sort their pack while paused. Making every word larger by the same share would push titles off their boards. Controllers aren't planned, so the event system would bring a second way of handling clicks beside the inventory's own and nothing else.
- Alternatives considered: Scaling the whole interface up (boards already fill the screen). Settings only in the pause menu, as before.

### 2026-12-25: The people of the hideout remade in the enemies' style
- Decision: All 16 hub people will be remade to match the new enemies, one at a time, in `Builds/ModelWork`. The owner chose faces cut in clear planes over each person's own lifelike head, with natural eyes and living skin; the same person in a richer outfit, still known at a glance; and Hild the Blacksmith first. Hild is finished as the sample, and the owner approved her on 25 December 2026. The other 15 were then made to her pattern and approved the same day, and the owner asked for all the new models so far, enemies and people, to go into the game before any more are made.
- Kept from today's models: bone names, height, the shape of the hands (within about 1 mm), piece names, and blinking, frowning and glancing, so their work in the hub still fits. New: a jaw with teeth, bones for hanging cloth, and stiff shoulder plates, as on the enemies.
- Reason: Smooth people beside angular enemies and weapons looked as though they came from two games. Earlier hand-made faces were turned down as ghoulish, so the lifelike base stays beneath the planes.
- Alternatives considered: Keeping today's faces on new bodies (smooth heads on angular bodies). New outfits from scratch (people would no longer be recognised).

### 2026-12-25: The Hollows remade, closer to the concept art (plan: one batch with the other enemies)
- Decision: The four Hollows are remade by script in the same angular, painted style, with a tone for each facet and a skin tint for each kind. The owner approved the concept of all four and the finished Hollow, which now set the look for later monsters (see "The dead" in the style guide). The other nine enemies are remade in the same way, from concepts the owner has also approved (see "The other enemies"). All thirteen are finished in the work folder and checked in Blender, not yet in Unity. The owner approved the finished look of all of them, and plans attack and defence animations later. None goes into the game until all are finished; then all go in together. They keep their joints, heights and hand sizes, and get a painted sheet of their own. Thin parts have no painted light edge, as each edge doubles or trebles a part's triangles.
- Reason: The monsters were furthest from the concept art: one flat olive skin, upright outlines, and four kinds that looked alike. The shared painted sheet is full, and a separate one leaves the weapons and everything else as they are.
- Alternatives considered: Today's look with more detail. A new style (everything, weapons included, would need redoing). A Hollow dressed as a dead delver, or in today's clothes. One skin colour for all four. The Hollow alone first, in 0.20.1 (the interface work continues in the same folder, and one batch means one rebuild and one round of testing).
- Prepared for animation at the owner's request, and approved by them on 25 December 2026, in Blender only: armour plates are stiff, with helper bones under the shoulder plates of the Barrow Knight, Grave Warden and Brigand; long cloth hangs on chains of bones that swing and lie on the floor; every enemy with a mouth showing has a jaw bone (the Mimic uses its lid); the Crawler, Mimic and Wraith have skeletons of their own; the Hound's tail has bones. The first 32 bones of the men and the Hound are unchanged, so today's movement still fits. The prepared files are in `Builds/ModelWork/ready/`, and `sway.py` there is the pattern for the game's cloth code. Tested in nine fighting poses for the men and five for the rest.
- Still to do in the game for this: code to move the cloth, shoulder helpers and jaws, and to move the Crawler, Mimic and Wraith by their new skeletons. The slot for recorded motion (`IRecordedMotion`) is there, but nothing uses it, and the weapon arm still follows the code. The four fingers still move as one. The Abbot's and Knight's hems can dip 4 to 6 cm into the floor in the deepest crouch.

### 2026-12-25: What shows in play, and for how long (0.19.3)
- Decision: The corner map is the only thing always on show down below. The floor, danger and score come up under it for six seconds when one of them changes, goals for seven, and messages for four to nine seconds by their length. Messages wait while a menu is open, unless the menu has already repeated them. Picking something up is said there too, as in the approved picture. The hub's corner keeps only the purse.
- Reason: The owner chose "only what matters now". The Map page always has the floor, danger, Fortune and score, and the board of records has the rest.
- Alternatives considered: Danger always on show. One message at a time in the middle, as before (it covered the enemy).

### 2026-12-25: Every screen in the new look, and a loading screen (0.19.2)
- Decision: The whole interface will follow the look of 0.19.1, which the owner approved in the game. A loading screen joins the main menu in 0.19.7. Hub menus are made on one shared board, `MenuPage`, starting with the Chest of Spoils.
- Reason: The owner asked for one design throughout. Today the picture freezes while the next place loads, with nothing to say so.
- Alternatives considered: Bringing the main menu forward (its Settings page has to be made first, in 0.19.4).

### 2026-12-25: How the new interface is built (0.19.1)
- Decision: Every frame, bar and sign is one picture made by `Game/ArtSource/uiframes.py`, cut up at run time by `UiArt`. Screens are laid out in units on a page of 1920 by 1080 and scaled by the smaller of the screen's height and width. The display in play and the character screen build themselves when the game starts, so the level builder only connects them to the player. A backpack or stash with more rows gets smaller squares, never below 40 units.
- Reason: One picture keeps drawing cheap and the look the same everywhere. A page that always fits needs no layout of its own for each screen shape.
- Alternatives considered: Frames drawn in code, as before (too plain for the approved look). Scrolling the backpack (hides what you carry).

### 2026-12-25: One interface, redesigned (plan for 0.19.1 to 0.19.9)
- Decision: Ornate thorned silver frames on menus and a slim display in play, following the owner's gothic concept art but painted, not pixel art. Gold marks what is selected. Character, Inventory, Quests, Map and Settings share one tabbed screen, and M opens its Map tab. A main menu over a view of the hub. Text size, rarity marks and plain backgrounds. Mouse and keyboard only. Placeholder screens move to Unity's canvas system one group at a time.
- Reason: Two looks and two drawing systems sat side by side, messages covered other things, and there was no main menu. Green, as in the concept art, is already the Uncommon colour.
- Alternatives considered: Keeping today's floating map on M, which allows fighting with it open (the owner chose the tab). Separate screens. Controller support. A Journal tab, before there is a journal.

### 2026-12-25: Stonework in four files, stored exactly (0.18.8)
- Decision: The carved stonework is shared between four files by name, and Git stores it and the navigation data as binary.
- Reason: The single file had passed GitHub's 100 MB limit. The rule for `.asset` files treats them as text, which had removed bytes from these binary ones, so safe copies up to 0.17.12 hold damaged stonework.
- Alternatives considered: Git's large file storage (uses up the account's allowance at each change). Leaving the stonework out of Git (a fresh copy would need a rebuild before it could be played).

### 2026-12-25: The cave's secrets and people (0.18.2 to 0.18.7)
- Decision: The gate's key has its own dice, apart from the floor's, so each player looks for their own. Its chance starts at 1% a floor and rises 0.75 points for each expedition without it. The Gambler's crates are decided and saved when offered, cost one and a half times what they hold on average, and show the true odds, worked out from what can really be given. Garden pickings, crates and looks are each player's own; the gate, areas, stage and survivors follow the host.
- Reason: Nobody should wait for ever, nor change a crate by reloading. A price above the average keeps finds from the dungeon worth more than gambling.
- Alternatives considered: Buying without limit, or wagering items (rewards grinding, or loses a favourite weapon). A scene with the camera taken away for restoring (takes control from friends as well).

### 2026-12-25: The hub becomes a cave (0.18.1)

- **One tall cavern, no wider than the plaza was.** The owner asked for the feel of being deep in a cave, from two concept pictures. Height gives the scale, so traders stay close.
- **Plain shapes first.** The owner approves size and routes before anything is finished, then one finished corner before the rest.
- **Rooms keep their insides.** Each area was already built in its own frame, so only its place, height and shell change. `Cuts` in the Cavern file holds every place.
- **The cave's rock has its own files** in `Models/Places/Cavern`, as the shared stonework file is near GitHub's size limit.

### 2026-12-24: The nearest server, and no accidents in the hub (0.17.16)

- **The host chooses the server, not Unity's library.** The owner saw 457 ms to a friend in the same region. The library measures the servers once, and if that fails it uses a fixed default without saying so. The game now measures twice, falls back on the PC's time zone, logs the figures and shows the server on the co-op board. Only the host's distance is measured, as the server is fixed before anyone joins.
- **Things carried can't be used in the hub outside a bout.** Loading a gun is still allowed, as it wastes nothing, and dragging a kit is deliberate.
- **Quests are filtered by what is open.** Requests already accepted are kept, and can be given up. Offers posted before the rule are replaced. Grave Wardens are rare in the Shallows, so requests for them wait for the Deep.

### 2026-12-24: A joined player's shots are heard (0.17.14)

Enemies think only in the host's game, and a joined player's shot was never told to it. The shooter's game now sends where it fired and how loud the gun is, and the host applies the usual hearing, two-room limit included. Bombs and thrown rocks needed nothing: they already land in every game.

In 0.17.15 footsteps, which only beasts hear, go the same way. They are sent without a guarantee of arriving, as another step soon follows.

### 2026-12-24: Before the fight, and the cost of a careful look (0.17.13)

- **Noise is limited by rooms as well as metres.** The owner found that one shot at the start could bring a whole floor. No noise now carries more than two rooms, counted through doorways, so a shot still has a price without deciding the run.
- **Ambushers are hidden, not disguised.** Bodies on the floor gave the room away. They can't be seen, heard or struck until the gates fall, on any player's screen, and rise from a burst of dust so nobody simply pops into view.
- **Bosses and elites pace, but notice nobody.** They keep well away from the doorways, and wake exactly as they did: the Abbot when his doors seal, an elite when you come near or strike it.
- **Mending and uncovering cost time instead of money or items.** Being stopped wastes nothing, as losing a kit to a stray blow would only teach players to repair in the hub. Armour patches take as long as a cleaning kit, though the owner named only kits and whetstones, so the three stay alike.
- **The uncovering can no longer be skipped,** which reverses 0.17.4. What has been found can be taken at once, so in danger you choose what to leave.

### 2026-12-24: Graphics choices, and what they leave alone (0.17.12)

Low, Medium and High set five parts at once: sharpness, shadows, shading in corners, surfaces, and lights and blood. Each can also be set alone. Low turns shadows off, as they cost the most. Fires fade nearer to the player but the light in a room, enemies and warnings are untouched, so nobody sees less danger on Low. High is exactly the look before this version.

### 2026-12-24: A handle lies across the hand, not along it (0.17.11)

In 0.16.2 one-handed handles lay 40 degrees slantwise and 2 cm in from the finger roots, to keep the wrist straight. There the ball of the thumb holds the handle off the palm, so the fingers curl up beside it and the owner saw a loose, low hand. The slant is now 15 degrees for the cutlass and 27 for the dagger (at 15 its counter wrung the forearm), the depth is chosen by fitting, and the fit measures how far round the handle each finger goes, since bends alone can add up to a fist beside the handle. The price is a little more bend at the wrist.

### 2026-12-24: Difficulty by depth (0.17.11)

- **A table by danger, not one straight line,** so each step can be tuned without moving the others.
- **The Abyss is measured against good gear.** The best weapons, grades and reinforcing do about twice what plain ones do, so enemies there have up to twice the health.
- **Numbers of enemies are unchanged.** More would crowd the rooms and cost frame rate.
- **Friends count for more health deeper down,** as each brings blessings and mastery of their own. One player alone sees no difference.

### 2026-12-24: Money and prices (0.17.10)

- **The first steps stay cheap; the last cost.** Areas opened for the first time and the first rank of training are unchanged. Second levels cost about half as much again to twice as much, third levels about two and a half times, and the last training rank 10 gold instead of 6.
- **Cutting coin alone did nothing.** With less coin and fewer trinkets from danger 5, a cleared Abyss still paid about 10 gold, as gear took their place. More than half of it was rare and epic gear to sell. So used gear that is rare or better now sells for half.
- **Mending costs a share of what a thing is worth:** 35% from broken, 15% for common gear, so good gear has a price to keep and starting gear hardly any.

### 2026-12-24: Weapon mastery (0.17.9)

- **Learnt from health taken, not kills,** so in a group everyone who fights learns, and nobody has to land the last blow. Overkill, shields, dummies and the sparring ring teach nothing.
- **Perks never add damage.** The weapon jobs of 0.16.2 stand, and a new player beside a master is not left behind.
- **The finish is a fifth grade of the painted sheet.** Friends already receive the grade, so nothing new is sent. It hides how well made the weapon is, which its name still says; it can be turned off.
- **First figures:** 300, 1000, 2400 and 5000 points, where a point is ten health taken at danger 1. A cleared Shallows is worth roughly 300 to 400.

### 2026-12-24: The end of a run, and next goals (0.17.8)

- **The report is written below and shown in the hub,** through the save, so nothing is lost between the two, even if the game is closed.
- **Records are judged against how things stood when the run began.** A first run breaks none, as everything would be one.
- **Goals are worked out, never set.** They come from the same rules as the prices and quests themselves, so they can't name something already owned. Coin and each material count equally towards how near one is. Finding a lost person can't be counted, so it shows no share.
- **Where to look is named only where it is true:** bitterroot in the Cathedral, saltpetre in the Fortress, relics from danger 3.

### 2026-12-24: Blessings (0.17.7)

- **An altar on about four floors in five,** placed by the seed so it is in the same spot for everyone. What it offers is each player's own, and never something they hold.
- **Three kinds at a time.** The three on offer come from different kinds (blades, firearms, staying alive, moving, finding), so a choice is a real one and a player with no gun is not offered three for guns.
- **Kneeling does not pause the game,** and being hurt closes the choice. An altar in a dangerous room is worth clearing first.
- **Fire, thunder and the tithe use what the game already sends between players,** so friends see their effects. The rest touch only the player who holds them.
- All the figures are in one table (`BlessingRules`), to be tuned with difficulty in 0.17.11.

### 2026-12-24: The inventory shows what the game uses (0.17.6)

- **Layout.** The owner's reference has figures on the left, worn gear as a body, and the pack beneath. The character stays on the right, as asked. With a chest or a trader open, that takes the place of the figures and the character, so the grids keep their size.
- **Own frames.** The boards, brackets and rules are drawn in code for this game, not taken from the reference.
- **Figures come from the same rules the fighting uses,** so the page can't drift from what happens.

### 2026-12-24: Traps hide by matching, not by darkness (0.17.5)

Each keeps one fair tell (a raised flag, a small bore, a row of holes), so a careful player can always spot it. A large room has a 45% chance of a second trap once it has a first. A dart plate with no solid wall within 9 m becomes a spike plate.

### 2026-12-24: Fortune (0.17.4)

- **It rises at the stairs, and only after half the floor's rooms.** Rising with time or kills would reward waiting about; rising with every staircase would reward running past everything.
- **It changes what is found, never how much.** Common things become up to 30% rarer, Rare up to 60% likelier, and Epic or better up to twice as likely. It can't bring anything out before its danger.
- **The host decides it** and sends it with the stairs, as it does danger.
- **Chests reveal once for each player,** and any click ends it, so it never holds anyone up in a fight.
- **An elite's better find takes the place of its plainest one,** so elites don't pay more coin than before.

### 2026-12-24: Wounds cut from the enemy's own shape (0.17.3)

- **A wound is a small piece of the enemy's own surface,** lifted a few millimetres, with a picture laid over it. It hangs on the same bones, so it bends with the body and falls with it. Unity's projected decals would also have marked whatever stood close by, and cost more to draw.
- **Each screen draws its own wounds** from the blows it is told of. The message about a blow now also says whether it had an edge or was a shot.
- **No marks on doors, trap plates or anything else that moves,** as they would be left hanging in the air.
- **Friends don't see your stained blade yet.** It would need sending, and they rarely see it close to.

### 2026-12-24: The answer to a perfect block (0.17.2)

- **A counter's own damage is 70% of a heavy blow.** The enemy it blocked is already left open and takes half as much again, so the two together come to about one heavy blow. Making the counter itself that strong would have doubled the reward.
- **It fires on the press, with no holding for a heavy one,** because the moment is short.
- **It can be made while block is still held,** so there is no need to let go first.
- **A "heavy" enemy attack is one with an impact of 0.7 or more,** taken from the attacks as they were, so none had to be marked by hand and no timing changed.

### 2026-12-24: Weight without stopping the world (0.17.1)

Blows got their weight from a short freeze of the game's clock, which can't be used online, so co-op felt lighter. The freeze is removed for everyone. What is drawn of the weapon is held where it struck and then catches up with the real swing (`SwingBite`), so timing, reach and damage don't change. Blows now also carry the way the weapon was moving, which the host shares, so that a body is thrown the same way on every screen.

### 2026-12-24: A job for every weapon (0.16.2)

The balance report showed the dagger beating dearer weapons at everything, armoured enemies included. Each weapon now leads at one thing: the dagger from behind, the cutlass at blocking, the club at staggering with quick blows, and the war hammer against armour and shields. Damage and rules change, but no swing, timing or gun damage does, as those were approved by feel. The price of powder waits for 0.16.3, so that money is balanced once and not twice.

### 2026-12-24: Less lag for joining players (0.15.5)

- **The struck player's own game has the last word on an enemy's blow.** The host only knows where they were a moment ago, so it struck people who had already dodged. It can only turn a hit into a miss, never the reverse, with 0.35 m of leeway. The price is that a friend may see a blow land that did nothing.
- **Friends' movement is our own (`FriendMotion`), not Unity's NetworkTransform.** Unity's smoothing added about 0.2 s, and without it friends stalled and leapt on up to half of all frames. Ours sends the true time with each position.
- **Friends are not predicted forward.** They are shown a short, steady time late instead. Guessing ahead would make them overshoot whenever they stop or turn.
- **Loot is shown to respond at once, but nothing is given until the host says so,** so items can't be doubled.
- **Lag is measured by the PC's own clock** (`LagTrial`, with a relay script that delays and drops packets between two copies on one PC), so changes can be compared in milliseconds.
- **Blood and dirt on the hands are postponed,** at the owner's request.

### 2026-12-24: Hands for the hideout's people, and from afar (0.15.4)

- **The hideout's people wear the players' own hands and gloves,** read from `Hands.txt` and `Gloves.txt` and made a little smaller, rather than a second set. Anything done to the players' hands reaches them too.
- **Their fingers close by touch when they appear** (`HubHand`), not from saved grips as players' do: they hold only round tools, so it is worked out once from how thick the tool is.
- **Lighter versions come from Unity's own Mesh LOD,** in up to five steps, chosen by size on the screen. The player's own hands are kept whole.
- Unity 6.7 crashes making these for a mesh whose first surface is empty, as bare hands are, so that surface is given one hidden facet.
- Enemies keep their old hands, as agreed.

### 2026-12-24: Gloves, gauntlets and wraps (0.15.3)

- **Gloves are the hand, drawn out by the thickness of the leather.** They share its faces and bends, so every fitted grip works with gloves on. Leather is thinner on the palm (about half a millimetre) for the same reason. `Game/ArtSource/gloves.py` makes and paints them.
- **Each grade of leather has a picture of its own;** steel, brass and straps stay on the shared sheet, whose grades already differ.
- **Finger plates are rigid**, one to a bone, and carry on round the joint behind. Only the plate at the thumb's root gives with the leather, because that part of a hand swells and folds.
- **Sleeves and linen take their bends from the arm beneath,** when the figure is built (`OwnPeople.BendSleeves`), so a new chest piece can't fold differently from the elbow inside it.
- **Gauntlets have a second, short cuff** for wear with the coat, the one chest piece whose sleeves reach the wrist.
- **Enemies and traders keep the old gloves** for now. Traders change in 0.15.4.

### 2026-12-24: How hands hold and use small things (0.15.2)

- **Fitted like weapons.** `GripFit.Things.cs` works out a grip for every throwable, usable item and loading tool, for the man and the woman. A new item gets one from its shape, and the build says so if it can't.
- **Three ways of holding a throwable:** round the handle, in the fingers, or as a spear. Loading tools that are pinched (the ball, and the gun's hammer) use the thumb and first two fingers.
- **Only looks.** An item still works at the moment it always did. The movement that follows takes 1.4 seconds rather than 1.1, so a hand never goes faster than about 3 metres a second, as a real one doesn't. Striking cuts it short.
- **Your weapon leaves its place on screen** while you bandage or sharpen, because both hands are needed. It is the only time it does.
- **A hand never changes what it holds in one step:** it opens, takes the next thing and closes.
- **Small movements only ever ease a finger,** and never the one on a trigger, so nothing looks like a shot or a twitch.

### 2026-12-24: How hands are made and how they hold things (0.15.1)

- **Hands come from the MakeHuman base (CC0)**, like the faces and bodies, set on our own skeleton so every animation still works. `Game/ArtSource/hands.py` shapes them and `handskins.py` paints them.
- **Grips are fitted, not posed by hand.** The level builder seats the palm on each weapon and searches for the finger angles that put the most flesh on it with nothing sunk in, in the proportions real joints bend. The game only looks the result up, so it costs nothing in play. A new weapon gets its grip by itself.
- **What the grips follow:** a pistol deep in the web of the hand with the first finger free of the grip, the hand round the small of a musket's stock, and a hammer grip on clubs and hafts.
- **Weapons stay where they were on screen.** The hand moves to them, by up to about 3 cm along a handle.
- **Grips came forward from 0.15.2 (owner's request)**, because the hands can't be judged without them.

### 2026-12-24: How arms move with a weapon (0.15.1)

- **Asked for by the owner:** hands, wrists, elbows and shoulders should move as they do in life.
- **What was wrong, measured:** the forearm was turned 140 to 180 degrees in mid-blow, where a real one manages about 85. The hand slid up to 180 degrees round its own handle, and the elbow closed when it should have opened.
- **Blows are now worked out, not drawn.** `Game/ArtSource/blows.py` models trunk, shoulder, elbow, forearm and wrist with the limits of real joints. It finds the easiest movement that still takes the tip along its old path, so damage and timing stay as they were. Blows reach within 15 cm of as far, and the tip keeps within about 30 cm of its old path as it lands. A test holds them to it. `gunhold.py` does the same for holding guns. `BlowBaker` puts the results in the game.
- **One set of movements for everyone.** What is drawn, what hits and what friends see all come from the same table.
- **What it follows:**
  - Hammering: the wrist cocks back and uncocks as the blow lands ([PMC2901240](https://pmc.ncbi.nlm.nih.gov/articles/PMC2901240), [PMC3368495](https://pmc.ncbi.nlm.nih.gov/articles/PMC3368495)).
  - Throwing: the large joints lead and the small ones follow ([PMC7174497](https://pmc.ncbi.nlm.nih.gov/articles/PMC7174497)).
  - Swords: how one is held and cut with ([swordfight.uk](https://swordfight.uk/hold-the-sword/)).
  - Pistols: the forearm in line behind the barrel ([Outdoor Life](https://outdoorlife.com/guns/how-to-hold-a-pistol)).
- **Weapons at rest have moved a little on screen**, which the milestone's plan had ruled out. Guns are held further out, and long guns across the body: a wrist can't be straight behind them otherwise.
- **Known limit:** these are calculated movements, not recorded ones. Motion capture would add small irregularities that this doesn't have.

### 2026-12-24: Decisions from the 0.14.9 playtest notes (0.14.10)

- **Spoils stay from floor 2 (owner's choice):** the rule stops quick trips for free gear. The game now explains it.
- **Poison stays with you (owner's choice):** each player's own game counts their poison, as it does for burns, so nobody is hurt twice in co-op.
- **Steps:** the strides the player hears set the pace for every figure. Feet spend less of each stride on the ground so that they still don't slide.
- **Rock, paper, scissors is for two (owner's choice), and the host keeps the game.** Hands are only sent once both are chosen, so neither player's game knows early. Someone who doesn't choose in 8 seconds is dealt a hand.
- **Trained throws hurt enemies only:** extra damage to friends and yourself would make training a risk.
- **Stacks:** a stack bigger than your own training allows is never cut down, so a friend's larger stack is safe in a shared chest.

### 2026-12-23: Aprons are fitted last, and capes share one painted sheet (0.14.9)

- **Aprons:** they are now laid over the finished clothes and drawn taut, as real cloth is. Before, they were shaped on a plain body and then bent with it, which pushed them into every hollow.
- **Men's clothes:** the right body was always chosen; it was the clothes that followed every hollow of the chest. They are now drawn straight across and down after fitting, and a test measures them.
- **Capes:** all nine are painted on one sheet and use one material, so nine designs cost no more to draw than one. The torn and cut hems are part of the picture; the cloth itself still moves as before.
- **Wood:** the sheet for places is painted at twice the size (4096) so that grain can be seen. Metal and shine stay at the old size to save memory.
- **Noticeboards** are one family, so that quests, records and co-op read as the same kind of thing. The notes are real sheets lying on the planks.

### 2026-12-23: Every facet faces somewhere, and holds are judged from the player's eyes (0.14.8)

- **White glow:** facets smaller than about 3 mm across lost their direction to rounding, and one invalid pixel is enough for bloom to blow out. Shapes now scale up before working out a direction and fall back to "up". A test checks every mesh made for the game.
- **Holds:** 0.14.6 passed its wrist limits and still looked wrong in play, so poses are now also photographed through the player's own camera, at rest, in every blow and on guard.
- **Hideout paving is broken, dungeon paving is not:** below, cracked floor warns of a collapse, so worn slabs are used only in the hideout.
- **Traders use the players' MakeHuman-based people** (CC0), so there is one way of making a person.

### 2026-12-23: One way of holding things, for the player and for friends (0.14.6)
- Decision: a hand turns round a handle towards the line of the forearm, by one smooth sum, and the elbow moves to help. A test keeps it from spinning in any blow. The player's own arms and friends' use the same code and the same loading steps. The step and the item in hand are sent with what a player is doing.
- Reason: hand-set angles for each pose left wrists folded in the poses between, and friends saw a loading that was not the real one.
- Alternatives considered: correcting each pose by hand; bought animations.

### 2026-12-23: Sound effects are layered from free recordings, by script (0.14.x)
- Decision: `Game/ArtSource/sounds.py` makes every effect from CC0 recordings, layered and brought to a set loudness. Enemies and friends have footsteps. Walls and closed doors muffle. What enemies can hear is unchanged.
- Reason: the effects should match the music, listening should be a skill, and no store pack should be needed to hear the game as intended.
- Alternatives considered: silent enemy footsteps, muffling only loud sounds, and keeping the store packs.

### 2026-12-23: Music from free recordings, fight layers of our own
- Decision: hub, place and boss music come from CC0 recordings; the fight heartbeat, strings and drums are made in code. It is mostly quiet below. Background sounds never imitate a step, a voice or a door, and music starts only once an enemy has seen someone.
- Reason: a good start now, with any piece replaceable by one file; players must be able to trust what they hear.
- Alternatives considered: only free tracks; all music made in code; tracks supplied by the owner; constant soft music.

### 2026-12-23: Artwork faults are found by measuring (0.12.13)

- Decision: `LookFaults` looks from every spot a player can stand and lists surfaces that are missing, seen from behind or in the same place as another. A model with a broken point is refused when it is made.
- Reason: one broken point in a chest lid made strongboxes fill a room and took a stone from every round doorway. Checking by eye had missed it.
- Consequence: run `LookFaults.Both` after changing the building kit. Tests keep the worst faults from coming back.

### 2026-12-23: The hideout's people are posed in code, and trophies are the foes' own heads (0.12.11)

- Decision: each trader has their own modelled body. Their breathing, looking and work are worked out from where the hands should be, not recorded. Trophies are cut from the monsters' own models. The cavern backdrop has a small shader of its own.
- Reason: seven people need only a few movements each, and this way the hands meet the work. A trophy then always matches the foe. Unity's standard shader lost the backdrop's "draw behind everything" setting whenever the file was imported again.
- Consequence: a new trader needs a model, a line naming what they do, and nothing else. If a monster is remodelled, its trophy follows.

### Places differ by stone, light and fire, not by their own kit (0.12.9, 0.12.10)

All three places share one set of carved blocks, each with its own stone colours, arch shape and light from above. The Fortress's
fires are dimmed to 60% as a room is placed (`PlaceLook.Tint`), because full torchlight turned its cold stone as brown as the
Dungeon's. A new place needs a column of colours, a light and its own few shapes, rather than a new kit.

### 2026-12-23: Rooms are carved from their own blocks (0.12.8)

- **Decision:** The plain blocks rooms are built from are carved in the editor into stone courses, flagstones, vaults and planks, at their real size. Nothing is laid over them any more, and their colliders are not touched.
- **Decision:** One painted sheet has four colourings (dungeon, cathedral, fortress, hideout) with the same layout, so any piece fits in any place by changing its material.
- **Decision:** No store pack's models are used. Ours live in `Assets/_Project/Made` and `Assets/_Project/Models`, in Git.
- **Why:** What you see and what you bump into are now the same thing, floors can no longer flicker against tiles laid on them, and the art is our own.
- **Consequences:** Stone is stored once for each size of block, about 40 MB in all. A room with new block sizes is carved on the next level build.

### 2026-12-23: One art style for the whole game (0.12.4 to 0.12.12)

- **Decision:** Loot, then monsters, then the three places, then the hub are remade in the look of the weapons and people. Rooms keep their size, routes and cover, and enemies fight as before. `Docs/Art/STYLE_GUIDE.md` sets the rules.
- **Decision:** Today's enemies are redesigned before any new ones are added. The Tunnel Hound becomes a gaunt, plated war dog.
- **Decision:** Loot shows its rarity with a flat pool of colour (`GroundGlow`) that lights nothing, in place of a light.
- **Why:** The owner wants one design language and mood settled now, so later content can follow it, with no store art passed off as our own.
- **Consequences:** A great deal changes before the next group playtest, so only looks change in these versions.

### 2026-12-23: Our own people and armour, and a choice of character (0.12.3)

- **Decision:** Move away from store art. People, clothes and armour are modelled by scripts in `Game/ArtSource` (Blender runs them) and read by `OwnPeople`. Monsters come next, then the dungeon's furniture. Sounds stay, with a credits page to come.
- **Decision:** Players choose one of five characters, saved as `SaveData.character`: 1 to 5, or 0 for no choice yet. With 0, you are the Veteran alone and whoever matches your seat in co-op, as before.
- **Why:** The owner wants the game's look to be its own, and not to pass off other people's work.
- **Consequences:** Every piece added in `people.py` before `her_pieces` gets a woman's cut by itself. Co-op messages carry the character, so a group needs the same version.

### 2026-12-23: One model for each weapon, shown by number (0.12.2)

- **Decision:** Every weapon has a painted mesh made in code (`PaintedWeapons`). Each held shape carries all the weapons of its kind, and `WeaponDefinition.look` picks one. Co-op gear messages carry that number and the grade, in place of a tint. Pack weapon models and tints are no longer used in hand.
- **Why:** The owner approved the 0.12.1 sample and asked for all weapons. Tints couldn't show rarity or wear, and two weapons could look alike.
- **Consequences:** Players in a group need the same version. A new weapon needs a mesh and a place in `PaintedWeapons.Looks`; a test fails without one.

### 2026-12-23: Painted surfaces for hands and gear (0.12.1)

- **Look:** the owner chose faceted shapes with painted wear, after the weapons concept sheet, improving what we have rather than buying packs. Rarity will show in an item's fittings, and grade in how clean it is. A sample comes first; the rest follows once the look is approved.
- **One sheet of surfaces, made in code** (`Editor/PaintedSurfaces.cs`): a band for each surface with a strip for its worn edges, on Unity's standard lit material. Four versions of the sheet cover the grades, so changing grade only swaps the material. Raise `Edition` in that file to have the sheets painted again.
- **Worn edges are cut into the mesh** (`Editor/PaintedShape.cs`) along sharp outer edges only. That keeps them thin and crisp at any distance without a custom shader.
- **The Cutlass and Flintlock Pistol are the game's own models now,** so they look the same with or without the pirate pack.
- **The character pack's body is repainted as the level is built.** The new meshes stay in `_PackDressing`, out of Git like the pack.

### 2026-12-23: Smooth motion (0.12.0)

- **Joints that jump are eased, not re-animated.** When an enemy's joint would turn much further in one frame than it had been turning, it blends over about a tenth of a second. A striking arm is left alone, so blows still land where they appear to.
- **Sounds are unpacked in the background as the game starts.** Unpacking on first play held up the frame, most noticeably at the first gunshot.
- **The carried light sits over the shoulder.** Beside the hand, it burnt out the colour of whatever was held.
- **Smoothness is measured, not judged by eye.** `-deepfallSmooth` walks a floor and stages a ten-enemy fight, and logs slow frames and jumping joints.

### 2026-12-23: Stories and decorations (0.11.8 to 0.11.9)

- **Decision:** the Library's stories use the quest system but not the board's three places. In co-op, an item only a joined player is looking for is added to the chest on their own game, after the host has said what is in it. Decoration styles are bought once and used anywhere; they never cost relics or give a bonus.
- **Why:** a long story shouldn't block everyday quests or depend on who hosts, and looks shouldn't compete with power.
- **Consequence:** styles and places are saved by their position, so new ones go at the end of their list (`Decor.cs`).

### 2026-12-23: Danger comes from depth, and gear from danger (0.11.3 to 0.11.4)

- **Decision:** danger has ten levels and rises only with stairs and shrines, never with time. Each expedition has its own floor and ceiling. Enemies grow tougher from level 4. Better gear, grades and Epics each need a certain danger.
- **Why:** the owner wants players to choose their own pace, with a longer climb and rewards that match it.
- **Consequence:** nothing hurries a careful player. If runs feel slack, a rare wandering hunter is the first thing to consider, after asking the owner.

### 2026-12-23: Trophies, the rack and sparring (0.11.6 to 0.11.7)

- **Decision:** trophies are earned by escaping after a kill and are looks only. A weapon on the rack is held there and nowhere else, so it can't be copied. While someone spars, the save holds what they had before the bout.
- **Why:** quitting or crashing at any moment must never lose or duplicate gear.
- **Consequence:** anything new that changes the player's gear in the hub has to respect a bout in progress (`HubController.PutAside`).

### 2026-12-23: The hub becomes a plaza you rebuild (milestone 11)
- Decision: a round plaza in a cavern replaces the hall. New saves start with the Merchant and Medical Wing; other areas open by finding a person below, getting home alive, then paying. Old saves keep every trader.
- Decision: in co-op the host's hub decides which areas can be used.
- Decision: ten danger levels over four expeditions, each with a ceiling. Danger rises with floors and shrines, never with time.
- Reason: the owner wanted more to work towards at home and below, at a pace the player chooses.
- Alternatives considered: keeping the hall with rooms off it; paying alone to open areas; a timer that slows as danger climbs.

### 2026-12-23: Your own body (0.10.4)
- Decision: an empty armour slot shows the bare body, not plain clothes. The sash and armbands stay on in a group whatever is worn, since they tell friends apart.
- Decision: in first person the whole arm turns with the view, not only the hand.
- Reason: gear should be seen to matter from the first piece; and hands tied to the view with shoulders tied to the body twisted the arms.
- Alternatives considered: plain starting clothes (hides the difference the first pieces make); limiting how far down a player can look.

### 2026-12-23: The hideout's room (0.10.3)
- The bays are at the hall's two ends, not along its long sides as first proposed: the gates and boards already fill those walls.
- After the broken look, each level adds to the one before, so an upgrade never takes anything away.
- The host sends its stations' levels twice a second while at home. That is four bytes, and it means anyone who joins or comes home late needs nothing special.
- The north-west corner of the hall is left free for trophies and later additions.

### 2026-12-23: The medical and alchemy stations (0.10.2)
- All four stations share one menu (StationMenu). The smiths add repairs to it; the two new stations only make things.
- Neither has a trader, so neither has reputation: their level is all that matters.
- A station's look follows its level through a list of stages. There are two so far, broken and working; 0.10.3 adds the rest.
- A Powder Grenade takes 5 Saltpetre rather than the proposed 4, so that it isn't worth more than its materials.

### 2026-12-23: The hideout's stations (0.10.1)
- Station levels decide only what can be made. Reputation still decides reinforcing, prices and stock, so the two never overlap.
- Levels are kept in each player's own save. In a group everyone uses their own.
- Nothing made may be worth more than its materials, and a test checks every recipe. Some recipes and coin costs in the proposal were changed for this, or because buying the item would have been far cheaper.
- Loot can belong to a place. Elsewhere it is a quarter as likely, rather than absent, so an unlucky route never blocks an upgrade.

### 2026-12-23: The Wraith (0.9.2)
- Whether it is solid is worked out from what it is doing and how far through its strike it is. Every player's game already has both, so all agree without another message.
- A joined player's blow counts if the Wraith was solid on their own screen, so lag never robs them of a well-timed hit.
- It has dice of its own and is added to a room with no other enemies, so the rest of the floor is unchanged.
- Players are neither blocked nor shoved by it. A body that comes through walls could otherwise push them into one.
- Powder grenades and poison pass through it. Only fire and holy water don't, to give them a clear use.

### 2026-12-23: The Mimic (0.9.1)
- It replaces one of a floor's ordinary chests, on 4 floors in 10 below the first. Secret, elite and boss chests are never Mimics, and another chest is always left, so a quest's item always has a place.
- The seed decides, with dice of its own, so everyone in a group agrees and nothing else on the floor changes.
- The bite takes a third of full health, so it never kills from full. It can't be blocked, because the warning is the chest itself, but armour softens it.
- Only a friend's blow makes it let go. Your own doesn't, or the hold would mean nothing.

### 2026-12-22: The Forgotten Fortress, part two (0.8.14)
- Loose stones always give a second's warning, and fallen rubble can be walked over, so they never trap anyone or close a route.
- An enemy on its rounds doesn't set them off; one chasing you does. That makes them a weapon you can lead enemies under, without the Fortress emptying itself before you arrive.
- They hang only in Fortress rooms, and never just inside a doorway.

### 2026-12-22: Two pistols (0.8.13)
- Two pistols are always taken up together; Q or a number key goes back to one. Slot 1 is the left hand, so its button and its box on the hotbar are on the same side.
- The pair is loaded one after the other, not both at once. That way a blow never costs more than the step in hand, and one shot is ready sooner.
- Any flintlock pistol counts, including the Double-barrel and Quick-loading ones. Other weapons can't be paired.

### 2026-12-22: Room mix (0.8.12)
- A floor draws two or three large designs, one or two long ones and up to four small ones, at least one a fight. If none of them fits a spot, any design may be used, so a floor is never cut short.
- Boss, elite, trap, ambush, treasure and secret rooms keep their own rules and chances.

### 2026-12-22: The map (0.8.11)
- The group shares one map. Each game says which rooms its own player has found, and the host passes on the whole list. Working it out from where friends stand was tried first, and went wrong for a moment after the stairs.
- Only shapes and doorways are drawn. Enemies, loot, traps and unfound secret rooms are left out, so the map helps you find your way but doesn't scout for you.

### 2026-12-22: Save slots, the weapons stash and trader stock (0.8.10)
- Slot 1 keeps the old save's file name, so nobody's save has to be moved. Deleting a slot keeps one copy beside it, ending in `.deleted`.
- The stash is two grids of the same size, grown together by Storage training. Weapons that don't fit stay among the items rather than being lost.
- Traders' goods are drawn from a number kept in the save, not stored as a list. What was bought is stored, so restarting the game neither changes nor refills a counter.
- Everyday supplies, a Club and the Merchant's Ancient Relic (reputation 4) are always in; everything else is drawn. One thing earned by reputation is always among them, so the quest board's promises hold.

### 2026-12-22: Order of work after the 0.8.7 playtest
- Decision: playtest fixes first, then save slots with a weapons stash and changing trader stock, a minimap, the room mix, two pistols, the rest of the Fortress, the Mimic and the Wraith, and then the hideout. The hideout starts with stations you can upgrade. In co-op everyone sees the host's hideout but uses their own levels, stash and unlocks.
- Reason: the owner's choices, from the playtest notes.
- Note: the minimap's, pistols' and stash upgrade's finer points are proposals the owner may still change.

### 2026-12-22: A log fire's healing is shared
- Decision: a log fire has the same 30 health to give as before, between everyone who stands by it. Each game warms its own player and reports it; the host says when the fire is spent.
- Reason: the owner asked for fires to heal everyone near and run down as normal.
- Alternatives considered: 30 health for each player, which would make fires worth far more in a group.

### 2026-12-22: The seed picks the route
- Decision: after the dungeon, an expedition goes on to the Sunken Cathedral or the Forgotten Fortress, worked out from the first floor's seed and kept in the save. An endless descent visits one, then the other. The Fortress is a rundown, filthy ruin under a vast cavern, not under open sky.
- Reason: the owner chose both. Runs differ more, and everyone in a group already has the seed, so nothing extra is sent.
- Note: expeditions saved before 0.8.8 carry on to the Cathedral.
- Alternatives considered: one place to each floor in a fixed order, and the Fortress only in an endless descent.

### 2026-12-22: Variety comes from the seed
- Decision: room turns, furniture, loose dangers and sorts of enemy are all rolled from the floor's seed. Furniture and dangers have rolls of their own, separate from enemies and loot. Sorts of enemy share the usual bodies and count for the same quests.
- Reason: the owner asked for plenty of variety. Using the seed keeps co-op games identical with nothing extra to send.
- Note: rooms are turned but not mirrored, because Unity handles mirrored collision badly. New enemies from the concept art are still to come.
- Alternatives considered: many more hand-made rooms, which is slower and still repeats.

### 2026-12-22: Everyone in co-op sees the same thing
- Decision: whatever happens in the world is decided once and shown to everyone. Each player's game speaks for that player, the host's for the enemies. Traps and moving floors are passed on, and anything rhythmic follows the session's clock.
- Reason: the owner asked for it. Differing screens are confusing and frustrating.
- Note: new traps and effects must follow this, and the two-player check compares both screens.
- Alternatives considered: the host deciding everything, which would make a joined player's own dodges feel late.

### 2026-12-22: One place to a floor
- Decision: a floor uses rooms from one place only, worked out from its number: the dungeon first, then the Sunken Cathedral. Boss, elite, trap and ambush rooms belong to any place and take on its light.
- Reason: the owner wants places to change as you go down. Working it out from the floor keeps co-op games matching without a message.
- Alternatives considered: choosing a place at the hub; mixing rooms from every place on one floor.

### 2026-12-22: Who goes over an edge
- Decision: any stagger beside an unrailed drop sends an ordinary enemy over; elites and bosses never fall. Only heavy blows push players, everywhere and not just at edges, and never shots. The host decides an enemy's fall; each player's own game decides theirs.
- Reason: one rule for each side is easy to learn, railings become useful cover, and co-op needs no new messages.
- Alternatives considered: a separate kick or shove move (another key to learn); letting elites fall (it would skip their fights).

### 2026-12-22: Height stays inside rooms
- Decision: every doorway is at the same level. Rooms rise or sink by one storey (3.6 m) inside their own walls, with stairs wherever someone can fall. An automatic test walks from every spot of every room to a doorway. The Sunken Cathedral comes before the Forgotten Fortress, and places change as you go down.
- Reason: the generator can keep joining any room to any other, so floors stay reliable, while rooms still get balconies, bridges and pits.
- Alternatives considered: doorways at different levels (needs layouts in three dimensions and far more rooms before they fit together); bottomless pits (the owner chose falls that hurt but aren't the end); swimming.

### 2026-12-22: A shield is worked out from what its bearer is doing
- Decision: the Barrow Knight's shield covers 60 degrees to each side of the way he faces, and lets 15% of a blow's damage through. It is down while he swings his sword, staggers, or has just been perfectly blocked. Only the host counts how worn his guard is. Which elite guards a chamber is always rolled from the floor's seed.
- Reason: every game already knows which way he faces and what he is doing, so all players see the same shield with no extra messages. Rolling every time keeps the rest of the floor the same for everyone.
- Alternatives considered: a solid shield that blows must physically hit (unreliable with a moving arm, and unfair with co-op delay); sending the shield's state in each update.

### 2026-12-22: Pellets land as one blow, and flasks burst where the thrower's game says
- Decision: a shot's pellets are added up for each target and land as one blow, staggering in full once half of them hit. Smoke bombs, grenades and holy water burst where the thrower's game says; the other games only show the flight. That game counts harm to enemies, doors and walls, and each player's own game counts harm to them. Stuns are applied by the host.
- Reason: one damage number, one flinch and one message for each shot. A bouncing grenade can roll differently in each game, and smoke must be in the same place for everyone, since the host decides what enemies see.
- Alternatives considered: a blow for each pellet (a dozen numbers and messages a shot); each game working out its own burst, as firebombs do (smoke and blasts could differ between players).

### 2026-12-22: Who a throw hurts in co-op (0.7.2)
- Decision: every game flies its own copy of a throw. A blow from it is counted only by the thrower's game. Fire is counted once for each victim: enemies by the host, each player by their own game, doors and walls by whoever lit it.
- Reason: fire has no owner, so a joined player's firebomb was ignored by the host and hurt nothing.
- Alternatives considered: the thrower's game counting everything (many small messages a second for each fire, and no kill until the host agreed).

### 2026-12-22: A melee blow also strikes what the crosshair is on (0.7.1)
- Decision: if a swing has met nothing by halfway, whatever the crosshair is on is struck, provided the weapon reaches it and no wall is between. Hounds can be hit along their whole length.
- Reason: blades follow the visible weapon, which passed over low, long enemies even at touching distance.
- Alternatives considered: larger blades for every weapon (would hit things beside you that you didn't aim at).

### 2026-12-22: Item pictures are taken from the game's own models
- Decision: every item's picture is rendered by the level builder (or DEEPFALL > Render Item Pictures) from what the player sees: worn armour pieces, held weapons with their tint, and world models. Items with no model use small shapes built in code (`ItemShapes`). The same source is baked into one model per item (`Model/Name` in the catalogue), used in the hand, in flight and on the ground. The Fantasy Inventory Icons pack is no longer used. Item names leave the grid tiles and stay in the tooltip.
- Reason: the pack's cartoon icons did not match the gear (the plain jerkin showed as a royal tunic), and names printed over them were hard to read.
- Alternatives considered: choosing closer icons from the pack (none match the low-poly models); hand-drawn icons (can replace these later, one file each).

### 2026-12-22: Reloads last as long as the hands need (0.6.14)
- Decision: player reloads are nearly twice as long, at the owner's request. The free hand is placed from its shoulder, not from the view. Fires are only played near the listener.
- Reason: the loading movements could not be followed at the old speed. A shot is now a bigger commitment, which suits the setting, but it makes guns weaker in a long fight, so it needs watching in playtests.
- Alternatives considered: fewer loading movements at the old speed; slowing enemies' reloads too.

### 2026-12-22: Our own public domain recordings, and a screen that fades (0.6.13)
- Decision: finished clips live in `Resources/Sounds`, named after the sound or voice and a number, and go in Git. They come before art pack clips, which come before generated ones. Enemy voices are worked out on each player's own game from what the enemy is seen doing, so nothing more is sent online. While playing, panels are rounded and see-through and fade when idle; the hotbar stays. Menus keep the concept art's frames.
- Reason: every source is marked CC0, so the clips can be in a public repository, and anyone building from it hears the same game. The owner chose which parts fade.
- Alternatives considered: Asset Store sound packs (can't go in Git); rounding the menus too; hiding every bar at rest.

### 2026-12-22: Arms are posed afresh every frame, and motion keeps its speed (0.6.12)

- **From the owner's playtest:** arms glitched and rotated, blows were choppy and too quick, and capes were too big at the top.
- **Arms:** each bone is set outright from where the hand and elbow are, never turned on from the frame before, so nothing builds up. The knuckles follow the weapon's cutting edge, which can't flip as the arm's own line could.
- **Blows:** slower through the strike, with a shorter recovery, so the attack rate stays as playtested. Hits still follow the same path as the drawing, at the same speed.
- **Capes** are a small sheet of cloth shaped in code. How far it hangs from the back is measured for each kind of chest armour in the pack.
- **Closing the game:** Unity's online services held the program open for about eleven seconds after everything had saved. The game leaves the session (two seconds at most), saves, then ends its own program instead of waiting. Only done once online play has been used.

### 2026-12-22: One body for both views, and a flowing combo (0.6.11)

- **The owner chose:** quick attacks that follow on from each other in a set order, with the same damage whichever way they go; and seeing your own legs and body.
- **One figure:** the player's own body is the same figure friends see in co-op, without its head, kept just behind the camera. Its arms reach for where the weapon view puts the hands, so armour shows on them with no separate arm models.
- **What you see is what hits:** each blow in a combo has its own path (`lightCombo` on the weapon), used for both drawing and hit tracing. The first is the weapon's original swing.
- **Reloads** are drawn from the existing steps and their progress, so upgrades and interruptions need nothing extra.
- **On raised two-handed blows** the left hand leaves the haft during the wind-up, as it would otherwise cover the view.

### 2026-12-22: Players are animated from a small signal, not streamed (0.6.10)

- **The owner chose:** the GanzSe character pack as the body, showing the gear really worn; player colours on a sash and armbands; every kind of action shown, including gestures; and the player's own body in first person, which follows as 0.6.11.
- **What is sent:** what a player is doing (five bytes) and wearing (nine bytes), only when it changes. Each game plays the movement out for itself from that and the figure's position.
- **The body** is built from the pack's pieces into the ignored dressing folder. Without the pack, a jointed block figure with the same bones moves the same way.
- **Looks:** each piece of armour names its piece of the pack (`figureLook`), set by the level builder. The free pack has six styles in three colours, so new armour may share a look.

### 2026-12-22: Enemy motion in code, ready for recordings
- Decision: enemy movement stays worked out in code, rebuilt with weight, and falling bodies use a small simulation of our own rather than the engine's rigid bodies. Recorded animation can later replace the legs and trunk through `IRecordedMotion`. Staggers push further, but are no more frequent. Bodies settle once and don't react afterwards. Corpses no longer block players.
- Reason: blows must land exactly where weapons appear to, for every monster, without downloads. Our own simulation has no colliders, so bodies can't block players, stop shots or set off traps. Each player's game works out its own falls, so online the resting pose can differ slightly.
- Alternatives considered: motion capture now; knockdowns; bodies that react after death; engine ragdolls.

### 2026-12-22: Capes as trophies with small bonuses
- Decision: nine capes for boss, depth, wealth and teamwork achievements, one worn at a time, each with a bonus of a few per cent. They are kept in the save, not the inventory: never lost, no space used. Existing records count towards them.
- Reason: something lasting to show for achievements, visible to friends, without a cape anyone must have.
- Alternatives considered: looks only; stronger bonuses; starting everyone from zero.

### 2026-12-22: Grounded movement
- Decision: speed builds up and runs down, a sprint more slowly than a walk; sideways is 85% and backwards 70% of forward speed. Crouching at a run slides, for stamina, without attacking. Falls over about 2.5 metres hurt. View motion is subtle, never moves the aim, and can be turned off.
- Reason: movement should feel natural and purposeful, and backing away should not beat every chase for free.
- Alternatives considered: a heavier, Dark and Darker pace; a light touch with today's speeds; vaulting and leaning (not chosen for now).

### 2026-12-22: Co-op groups leave a floor together
- Decision: extracting needs every living player on the pad and on their feet; the stairs need everyone near them. Downed players block it, dead ones do not. The host decides, and any player can start it. This replaces the 0.5.2 rule where a player could escape alone and leave the group.
- Reason: playtest feedback; a joined player who extracted alone was sent out of the group.
- Alternatives considered: leaving downed players behind; counting a downed player who fell on the pad.

### 2026-12-16: One UI look, drawn in code, with open-licence fonts
- Decision: Version 0.6.3 gathers the game's look into one place, `UiTheme`:
  - colours, and serif fonts (Cinzel for titles, EB Garamond for text);
  - frames drawn in code: charcoal panels with silver double lines and diamond studs, inset slots, framed buttons and plates;
  - every size given for a 1080-line screen and scaled from it.

  The two fonts are under the SIL Open Font Licence and go into Git with their licences. Unlike the Asset Store packs, they may be redistributed.

  The concept art's minimap, compass, character stats, menu tabs, portrait and medallion are left out: they are new features, not polish.
- Why: The owner supplied concept art and chose frames drawn in code now, art later. They asked for scaling across a mix of screen sizes, and for a free font. Text was sized in each file at fixed pixels, so menus shrank on large screens; one theme keeps everything consistent and makes the later swap to real UI art one change.
- Alternatives considered: A UI art pack from the Asset Store now (the owner chose to wait); scaling whole screens with `GUI.matrix` (blurs text at 4K).

### 2026-12-16: Monsters from the Low Poly Monster pack, animated in code
- Decision: Milestone 6 gives the monsters bodies from the Low Poly Monster Character Pack. Its rigged models exist only in a Blender file, so they are exported with Blender (outside Unity, once) into the ignored pack folder. They are animated in code by a component (`EnemyRig`) that bends the bones from the enemy's own state and attack timing: a stride by speed, a sway at rest, the weapon arm reaching for the grip the game traces blows from, the chest drawing back and turning through each attack, a flinch when hit, a reel when staggered, limp limbs once dead. Mapping: Hollow to Skeleton (0.6.0); Brigand to Orc, Grave Warden to Minotaur, Carrion Abbot to Skeleton Mage, Tunnel Hound to Werewolf (next); the Bloated Crawler stays greybox.
- Why: The owner chose the pack's own rigs (2026-12-16). The pack has no animation clips, and code-driven poses keep every attack in step with the moments it hits, so fights stay as readable and fair as they are. It also works in co-op with no extra network traffic.
- Alternatives considered: Mixamo rigs and clips (better motion, but a manual download per monster and per move, and attacks would need re-timing to match the game); the GanzSe modular humans (human only).

### 2026-12-16: Co-op playtest fixes: shared feedback goes through the host
- Decision: In 0.5.7 the host shares what only its game knows: damage numbers for every blow on an enemy (skipping the striker, who already saw theirs) and whether each enemy is bleeding (a flag in the enemy updates, shown on the other games as a blood trail only). Players' own sounds and pings go to the host, which passes them on to the others in the same place. Enemy health in groups is eased to 15% more per extra player, now that a joined player's blows count.
- Why: The owner's first co-op playtest found the joined player couldn't see blood or damage numbers, nor hear teammates, and that enemies were far too tough; the last was mostly a bug that sent a joined player's blows at zero damage.

### 2026-12-16: Enemies scale with the group size at setting out
- Decision: The host sends the number of players with the expedition when the group sets out (0.5.6), and that number holds for the whole run, deaths and departures included, so every game builds each floor alike. Each player beyond the first adds about 35% more enemies per room (capped by the room's places, with a seeded roll for the fraction), 25% more enemy health, and one more enemy per reinforcement wave. Solo floors use no extra rolls and are unchanged. A command-line save slot (-deepfallSave NAME) lets two copies on one PC keep separate saves.
- Why: The owner chose scaling with player count (2026-12-15). Fixing the size at setting out keeps the floors identical on every game without sending the population itself.

### 2026-12-16: Shared loot is held by the host; one searcher per container; downed, then watching
- Decision: In co-op (0.5.5) the host's game holds the contents of every container on the floor, rolls them when first searched, and lets one player search each container at a time; the searcher sends back what is left, which goes on to everyone. Floor items are numbered in build order on every game (items dropped or thrown later get a number made from the player's id), and picking one up asks the host, who gives it to the first to ask. A killing blow while a friend stands on the same floor leaves the player down for up to 60 seconds; a friend staying beside them for 3.5 seconds helps them up with 30% health. A player who dies leaves a body holding their backpack and worn gear, records the death as usual, and watches the group; the host's game keeps running while the host watches.
- Why: First come, first served without two players ever taking the same item, kept simple by never letting two players change one container at once. Revive-then-spectate and gear left on the body are the owner's answers to the co-op questions (2026-12-15).

### 2026-12-16: Smiths work on equipped gear only; gear fills empty slots; field repair kits
- Decision: From playtest feedback (0.5.4). The blacksmith and armourer list only equipped weapons and armour. Picking up or looting equippable gear puts it into an empty slot it fits (a second weapon into the other weapon slot); a throwable slot emptied by throwing is kept for that throwable until the player equips or removes something there. Rare field repair kits (whetstone for melee weapons, cleaning kit for firearms, armour patches for armour) mend the most worn equipped piece of their kind anywhere, including the dungeon. The hub gains a board of records, with new totals counted from 0.5.4 on. Long enemy lunges (2 m or more) are traced down the enemy's centre line, at least 0.3 m thick, and keep turning towards the target.
- Why: The owner's playtest feedback: shorter, clearer smith menus; less inventory shuffling after looting; a reason to carry repairs into the dungeon; long-term goals to look back on; and the Grave Warden's lunge was missing players standing slightly off its line.

### 2026-12-16: The shared dungeon is built from one seed; the host's game runs the enemies
- Decision: In co-op every player's game builds each floor itself from the host's seed, so rooms, doors, walls, ambush rooms and enemies come out the same and are numbered in the order they were made. Only the host's game runs enemies; the others follow snapshots it sends ten times a second as plain named messages (`CoopLink`), not network objects. Doors and walls are passed on by whoever changes them; ambushes, danger, reinforcements and the Abbot's risen dead come from the host. An enemy's blow on another player's figure is passed to that player's game to land, so blocking and bleeding stay local; a joined player's blow on an enemy is passed to the host to land (5.3), and shown at once on their own screen. The host leads stairs and escape; the host dying or giving up, or leaving, sends everyone home with their gear. Containers and loot stay each player's own until step 4.
- Why: Building from a seed needs no network object per door or enemy and keeps the dungeon code nearly unchanged; one game deciding what enemies do keeps everyone's fights consistent, and landing a blow where the struck player is keeps blocking responsive.

### 2026-12-15: Co-op uses Netcode for GameObjects 2.14 with figures that follow each player
- Decision: Co-op is built on Netcode for GameObjects 2.14 and Multiplayer Services 2.5.1 (sessions and relay join codes), with Multiplayer Play Mode for testing several players in the editor. Version 3 of Netcode for GameObjects was tried first, but on Unity 6.7 it is built on Unity's Entities framework, which DEEPFALL doesn't use; 2.14 needs only the transport. Each player's own controller stays as it is; the network spawns a figure per player that follows them, moved by its owner. Scene management is off in 5.1: everyone keeps their own copy of the hub. A host-on-this-PC option and start-up switches allow testing without a Unity Cloud project.
- Why: Keeps the player's complex controller untouched while the networked parts grow step by step, keeps the project light, and lets co-op be tested before the cloud project is linked.

### 2026-12-15: A player list, a game clock and the expedition's own save
- Decision: Ahead of networking, three seams go in (0.5.0). A player list (`Players`, with `PlayerPresence` on each player) replaces every lookup of "the" player, and says which player is at this screen. Enemies choose among players with `TargetRules`: whoever last hurt them within 20 m, else the nearest living player, keeping their current target unless another is a quarter nearer. Pause and hit-stop go through `GameClock`, which stops or slows the world only when playing alone. The expedition's fields move into their own part of the save (`ExpeditionState`, save version 4), read from the top level of older saves. The three largest scripts are split into partial classes along their existing sections.
- Why: Co-op needs to know which player is meant, can't stop the world for one player, and lets the host own the expedition while each player keeps their own save. Making these changes alone first keeps each networking step small, and solo play is the check that nothing broke.

### 2026-12-15: Co-op for up to four is milestone 5
- Decision: Multiplayer becomes the next major push, ahead of the GDD's §21 "long-term stretch goal" wording (the owner to update the GDD). Co-op for up to 4 players, built on Netcode for GameObjects 2 with Unity's Multiplayer Services: one player hosts and others join with a code through the relay; Steam invites later. A downed player can be revived, otherwise they die and spectate, with their gear left on their body. Loot is shared, first come first served. Enemies grow in number and toughness with each extra player. If the host leaves, the run ends for everyone, who keep what they carried. Solo play stays fully offline. Each player keeps their own save. 0.4.7 first fixes the review's two issues (health carried home so the hearth matters, and crash-safe saving); 5.0 then prepares the code without networking (a player list, enemies choosing a target, splitting the largest files, pause and hit-stop off the world clock, the save split into the player's and the run's).
- Reason: The owner wants multiplayer built early so later features are made with it in mind. The full review is in `Docs/Reviews/2026-12-15_Review_and_Multiplayer.md`.
- Alternatives considered: FishNet or Mirror (community-run, would need our own relay or Steam); Steam networking from the start (needs a Steam app ID before testers can play); host migration from the start (much more work); separate loot per player (less tension).

### 2026-12-15: One mega patch, then multiplayer
- Decision: Everything outstanding from the playtests and earlier discussions that needed no new design call went into one release, 0.4.6: the hub hearth and quest notes, throwing weapons and throwable junk, log piles, urns and coffins, scoring, the death camera, rarity glow on floor loot, door-bash and crawler-skid animation, three of the pack's combat sounds (chosen by Claude, as the owner had not picked), and a first cut of about a third to chest and Brigand relic drops. Scoring is announced through a game-wide event (`ScoreEvents`) that the dungeon adds up into the run's score, which is saved with the run and logged. Multiplayer is the next major push.
- Reason: The owner asked for all of it at once before turning to multiplayer. Claude advised doing multiplayer first, since every new single-player system adds to the networking work; the owner chose the patch first.
- Alternatives considered: Multiplayer first (recommended by Claude, declined); one version per feature (slower to playtest). Still open: what reputation level 5 unlocks, gear experience, Phase 2, and which container Tom found would not close with E.

### 2026-12-15: Milestone 4 is readable fights
- Decision: After the second playtest the owner chose three of its requests as milestone 4: hit feedback (0.4.1), a hotbar on keys 1 to 4 (0.4.2) and enemy patrols (0.4.3). Hit feedback is one overlay that listens to every hit through a game-wide event raised by `Health`, so no weapon or enemy needed changing; its numbers can be turned off.
- Reason: Fights were hard to read (how much damage, from where, whether armour soaked it), and these three answer the most common playtest notes without changing the design. The balance pass waits for run logs.
- Alternatives considered: Scoring, breakable doors, burnable log piles and random throwables (left for the owner to decide); per-enemy health bars (more clutter than numbers).

### 2026-12-15: Weapon models, icons and recorded sounds follow the dressing rules
- Decision: Held weapons get a `Dressing` (no shadows, tilted where needed) over their greybox shapes, keeping the greybox hand. Items name an icon (`iconKey`) and a model for lying in the world (`worldModel`); sounds the packs cover play recorded clips from the catalogue instead of generated ones. All of it is looked up by name in the Git-ignored catalogue, each pack is optional, and anything missing falls back to greybox shapes, coloured squares or generated sounds. Items the icon pack lacks get icons pictured from pack models by the builder, on the inventory's dark square, following the concept art in `Docs/Art/Concept/` (weapons diagonal, painted icons on dark). Weapons sharing a model are told apart by a tint (`modelTint`). Combat sounds stay generated until the owner has listened to the pack's.
- Reason: Keeps the public repository free of licensed files and a fresh clone playable, while giving the inventory and weapons a readable, consistent look now.
- Alternatives considered: Hand-drawn icons for the missing items (not available yet); separate catalogues per pack (more files, same rules); swapping every sound at once (the pack's retro style may not suit combat).

### 2026-12-15: Art dressing goes over the greybox, named not referenced
- Decision: Art from Asset Store packs is laid over the greybox at runtime by a `Dressing` component. The greybox keeps its colliders and stays what gameplay and enemy navigation use; the dressing hides its renderers and places pack pieces (cover pieces without colliders, a few props with them). Scenes and prefabs only name pieces ("Tiles/Dungeon_Wall_Var1"); a `DressingCatalogue`, built from the pack into the Git-ignored `Game/Assets/_PackDressing/Resources/`, finds them. A dressing is all or nothing: if any piece is missing, that object stays greybox. Rooms are 5 m high to fit the pack's walls, and the pack's archways are stretched to clear our 2 m by 2.6 m doorways.
- Reason: Gameplay, tests and layouts stay exactly as they were; committed files never reference licensed assets, so the public repository stays clean and a fresh clone still builds and plays in greybox; and swapping or adding a pack later only changes names.
- Alternatives considered: Replacing the greybox with pack prefabs (committed files would reference pack files a clone does not have, and collision would change); making the repository private and committing the pack (rejected in the previous decision).

### 2026-12-15: Asset Store packs stay out of Git
- Decision: Third-party Asset Store packs are imported into the Unity project but kept out of the repository: each pack's folder is listed in `.gitignore`. Anything in the game that uses a pack must fall back to the greybox version when the pack is missing, so a fresh clone still opens, builds and plays. Windows builds include the packs. The first pack is Ultimate Low Poly Dungeon by Broken Vector (`Game/Assets/BrokenVector/`).
- Reason: The repository is public, and the Standard Unity Asset Store EULA allows using assets in a game but not redistributing the source files. Packs are also large.
- Alternatives considered: Making the repository private (loses the public view of the project); committing the packs anyway (breaks the licence).

### 2026-12-15: Playtest groundwork and level 5 Legendaries
- Decision: Before balancing, collect evidence. Testers get a report form, and the build keeps a plain-text run log beside the save (one line per expedition: floors, danger, time, kills, outcome, cause of death, value, purse, upgrade ranks). Game data only; testers choose to send it. Damage now carries a cause ("fire", "a dart trap", or the attacker's name) so deaths can be explained in the log and the hub. An editor Economy Report estimates what each floor is worth by generating real layouts and rolling the real loot tables, assuming a full clear. Reputation level 5 offers one exclusive quest per trader, each paying a Legendary item once: the Prospector's Lodestone (extra loot roll in chests and crates), Ashfall (heavy hits leave fire) and the Penitent's Mail (no bleeding). Each reuses an existing system; each has a line of history, as GDD v1.1 describes for legendary equipment. The Lodestone's floor 6 counts on arrival, like the other depth quests.
- Reason: GDD v1.1 section 22 makes feedback and balance the immediate priority, and the economy needs numbers before tuning. The level 5 rewards were the last placeholder in milestone 3, and three items are a small first test of the legendary idea.
- Alternatives considered: Automatic upload of logs or crash reports (more than a prototype needs, and a privacy question); balancing from guesswork now (rejected until feedback arrives); more legendary items or procedural histories (GDD says keep them few and authored).

### 2026-12-15: Phase 2 concepts remain exploratory
- Decision: The proposed regions (The Forgotten Depths, The Sunken City, The Living Hollows, The Buried Sanctum and The Abyss), trophy display, expedition journal/bestiary, legendary equipment with histories, hub evolution and other-explorer encounters are concepts for future evaluation. They are not all approved for immediate implementation. Milestone 3 stage 0.3.6 (feedback, fixes, balance and a new shareable build) remains the immediate outstanding priority.
- Reason: The current game needs playtesting and a balance pass before additional content expands the project. Keeping concepts separate from scheduled work protects scope and makes future decisions evidence-led.
- Alternatives considered: Treating all brainstormed ideas as committed roadmap tasks (rejected; too much scope before feedback).

### 2026-12-15: Phase 2 world and narrative direction
- Decision: The Phase 2 creative direction is a small surface world made up of a few isolated settlements struggling to survive; mystery told through both subtle environmental clues and major narrative revelations; and the possibility of friendly, neutral and hostile encounters with other explorers. The atmosphere should be grounded dark fantasy: grim, atmospheric, dangerous and believable. These are design preferences, not a commitment to implement every related feature immediately. Recorded in GDD v1.1 and `Docs/GameDesign/WORLD_AND_NARRATIVE.md`.
- Reason: This supports the three player motivations established for DEEPFALL: recovering wealth, discovering the unknown and becoming a respected survivor. A small surface world keeps scope manageable and gives the underground stronger contrast. Multiple forms of mystery provide ambient discovery and larger narrative momentum.
- Alternatives considered: A large surface overworld (rejected in favour of a compact world); mystery delivered only through notes or only through major plot beats (the preferred direction combines both); other explorers limited to one disposition (the preferred direction allows varied encounters).

### 2026-12-15: Quests and reputation
- Decision: Quests are built from a fixed list of templates in code, each tied to a trader and a minimum reputation level, and kept in the save. The board shows three offers and up to three accepted; offers are replaced after each expedition. Hunt and Delve progress is counted during expeditions and kept even on death; items are handed in at the board, taken from the stash first. Retrieve quests put their item in a random unsealed chest on the named floor of the named expedition. Reputation is points per trader with levels at 10, 25, 45, 70 and 100; unlocks are rules (prices, stock multiplier, Masterwork) plus wares on each counter with a minimum level. The satchel chain widens the backpack by a column through the same code that applies upgrades. Level 5 rewards are left as placeholders, as the plan said.
- Reason: The stage 5 plan. Templates in code keep quests easy to test and to add; storing whole quests in the save means a saved quest survives later changes to its template.
- Alternatives considered: Quests as data assets (more files to wire for little gain at this size); reputation from selling as well as quests (left out so quests are the way to earn it).

### 2026-12-15: Beasts and factions
- Decision: Enemies have a faction (undead, Brigand or beast), and each floor rolls a dominant one that supplies about 60% of its enemies. Beasts are the only enemies that hear footsteps; the radius depends on walking, sprinting or crouching and on armour weight. Hounds are placed in packs that share a turn-taker: one hound attacks at a time while the others circle, and the one that just bit waits a moment. Fear of fire is a check against burning patches near the hound and across its path. The crawler's burst is a new enemy state and a poison cloud that hurts everything, enemies included. Ambush rooms, the elite and the boss keep their own enemies.
- Reason: The stage 4 plan. Factions make floors feel different without making enemies tougher, which keeps the danger level as the dial for difficulty. Turn-taking keeps packs dangerous but readable; a pack that all bit at once would be unfair at three hounds.
- Alternatives considered: Footstep hearing for every enemy (rejected in the plan: each faction should be detected differently); pathfinding that routes around fire (more work; stopping short of fire reads the same to the player).

### 2026-12-15: The first boss
- Decision: The Carrion Abbot's chamber is a new room category, Boss, that takes the exit chamber's place on boss floors (an expedition's last floor, and every fifth floor of Endless descent), so the way out is always behind him. It is entered from one side only, and it reuses the ambush room's gates to seal the player in until he dies; the extraction pad, reliquary and stairs refuse to work while he lives. Two-phase enemies are data: each attack can be limited to the first or second phase, and the second phase is the existing enrage. The boss-only behaviour (the toll, raising the dead, incense, the bell's stun) lives in its own component beside the shared enemy controller. The great bell reacts only to unblockable damage (gunshots) and breaking firebombs. The censer combo is approximated by fast censer swings and a fire-leaving slam rather than a true three-hit chain.
- Reason: Making the boss room the exit keeps the generator's guaranteed route intact and makes the owner's rule (trapped until he is defeated) fall out naturally. Reusing the ambush gates, enrage, stun and firebomb code kept the boss small. Gunshots are the one damage the game already marks as unblockable, which tells the bell apart from a jumping melee swing without new plumbing.
- Alternatives considered: A boss room off the route (it could be skipped, against the plan); a true attack-chain system for the censer (more work than the first boss needed; can be added if the approximation doesn't feel right).

### 2026-12-15: Gear condition and the craft traders
- Decision: Each weapon and armour piece carries its own condition (0 to 1) and reinforcement level (0 to 2) on its item stack, saved in a version 3 save; trinkets, coins and materials have none. Gear wears with use and is never destroyed: broken weapons do half damage, broken armour stops nothing, broken guns won't fire, and worn guns can misfire. The blacksmith and armourer each have a shop counter and a work bench: a full repair costs a tenth of the item's value plus materials; one level of reinforcing is open now and Masterwork waits for reputation in stage 5. Armour has a weight class that slows movement and stamina recovery; accessories carry one named effect each. Chests and the Warden's remains grew to 8 by 6 and Brigands to 5 by 3, because the bigger armour could otherwise fail to fit a lucky roll.
- Reason: The owner asked for condition and repairs, with numbers to be tuned later and possibly skills for maintaining gear. Keeping state on the stack, rather than in separate item definitions, means a worn club and a fresh club are the same item in every other way.
- Alternatives considered: Gear breaking and disappearing (too punishing alongside losing gear on death); condition as separate items per wear level (clutters the catalogue and the save).

### 2026-12-15: Milestone 3 scope and order
- Decision: Milestone 3, "Depth", is planned as six stages, each one reviewed version from 0.3.1 to 0.3.6: the arsenal (dagger, cutlass, war hammer, musket, a dodge, weapon traits, enemy bleeding), the blacksmith and armourer (condition, repairs, reinforcing, medium and heavy armour, accessories with effects), the first boss (the Carrion Abbot), beasts (Tunnel Hounds, Bloated Crawlers, footstep hearing, a dominant faction per floor), quests and trader reputation, and a feedback and build round. Weapon rarity is expressed as traits that change how a weapon plays, as separate named items, rather than bigger numbers. The full design is in `Docs/Roadmap/MILESTONE_3.md`. The owner agreed the plan and decided: include the dodge as an experiment; include condition and repairs (numbers to be tuned, with skills for using and maintaining gear a possible later addition); the Carrion Abbot as the first boss; the player is locked in the boss chamber until the boss is defeated; and the stages in the planned order.
- Reason: The owner asked for milestone 3 to be planned in full. Combat comes first because it is most of the game and has the clearest gap; each later stage builds on it. GDD section 11 asks for rarity to bring meaningful differences rather than higher statistics.
- Alternatives considered: Weapon rarity as stat increases (rejected: against GDD section 11); a Brigand captain or a beast matriarch as the first boss (offered; the owner chose the Abbot); leaving the boss doorway open (rejected by the owner).

### 2026-12-15: Playtest builds
- Decision: Windows builds for playtesters are made by **DEEPFALL > Build Windows**, which builds only the hub and dungeon scenes into `Builds/DEEPFALL-<version>/` (ignored by Git), adds `Docs/Playtesting/How to play.txt` and zips the folder. Testing keys and their hints work only where `Debug.isDebugBuild` is true (the editor and development builds). The game is named DEEPFALL and the company batemade, which moves the save to `LocalLow\batemade\DEEPFALL`; an old save is copied across once. Builds are unsigned, so testers see a SmartScreen warning that the sheet explains. Greybox glow materials are marked real-time emissive so URP keeps their emission keyword, and Git's line-ending conversion warnings are turned off for this repository (`core.safecrlf false`, a local setting).
- Reason: The prototype loop is complete enough for outside playtesting. Builds should be repeatable from one command, contain nothing testers could use to skip the game, and come with enough instructions to report useful feedback.
- Alternatives considered: An installer or a store page (not needed for a handful of testers); code signing (a cost only worth paying for a wider release); committing builds to Git (too large, and always reproducible).

### 2026-12-15: Descending and the expedition modes
- Decision: The exit chamber on each floor has stairs down beside the extraction pad. A new floor is freshly generated and starts one danger level above where the player left the last (capped at 5). Gear, current health and bleeding carry down; only stamina refills. From floor 3, every container gets extra loot rolls, rising every two floors. The hub has three gates: Shallow and Deep expeditions of three floors (from danger 1 and 3), where the last floor has no stairs, and Endless descent from danger 1 with no last floor. The save keeps the floor, the mode, carried health and bleeding, and the deepest floor reached. Each floor reloads the dungeon scene; quitting mid-floor still counts as abandoning the run.
- Reason: GDD section 9 defines a finite expedition mode and an endless survival mode built on the same systems, and section 5 makes "extract or continue" the central decision. Carrying wounds down keeps that decision honest; rising danger and loot with depth is the escalating twist.
- Alternatives considered: Healing between floors (rejected: going deeper would be free); danger above 5 in endless descent (left for when there is more content to scale with); a final boss on an expedition's last floor (milestone 3).

### 2026-12-15: The Grave Warden, the first elite
- Decision: The first elite is the Grave Warden, an armoured undead champion. It is made hard by behaviour rather than health alone: 300 health (three Hollows), armour that stops 25% of each hit, poise that light hits barely dent, and 1.5 times damage while staggered, so heavy hits, the pistol and fire are the answer. Its three attacks each ask for a different response: block or back off the sweep, don't trust distance against the lunge, and get clear of the slam's unblockable shockwave. Below half health it enrages, attacking and moving 30% faster. It waits in an optional dead-end chamber that appears only from danger 3 (50%, 75%, then always at 5), wakes when the player comes within about nine metres in its sight, won't chase more than 16 metres from its post, and heals fully when it gets back there. Its body carries rich loot and an Ancient Relic chance of 50% at danger 3, 75% at 4 and certain at 5.
- Reason: GDD section 7 asks for elites that are tougher through behaviour, not inflated health, and the danger level is meant to make deep runs harder and more rewarding. Keeping the chamber optional and unlocked leaves the choice to fight with the player; healing on return stops hit-and-run fights from the doorway.
- Alternatives considered: Locking the chamber doors like an ambush (rejected: the choice to fight should stay with the player); elites wandering the dungeon (left for later).

### 2026-12-15: Trap, ambush and secret rooms
- Decision: Three new room types. The trap junction is a cross of corridors with pressure plates (darts or spikes, firing half a second after a click) and a swinging blade across the middle; plates leave a gap along one wall. The ambush hall holds dormant enemies (Hollows lying like corpses, Brigands hidden in alcoves from danger 2) that wake when the player reaches the middle, while gates close every doorway until those inside are dead, with a two-minute failsafe. The secret vault is an unguarded dead end behind a breakable wall, with a better chest (an extra roll, twice the relic chance). Trap and ambush rooms appear at most once each, on the main route, in about half of dungeons; a vault appears in about half, only off an ordinary room and never on the route. Traps hurt enemies as well as the player.
- Reason: GDD section 8 lists trap, ambush and secret rooms among the initial room categories, and pillar 2 asks that every room offer opportunities, dangers or discoveries. Every danger has a readable warning (a click and a pause, a visible rhythm, corpses in an unusually quiet hall, a wall that looks and sounds different), so careful players are rewarded rather than punished at random. Keeping vaults off the route preserves the guaranteed path to the exit.
- Alternatives considered: Disarming traps, trap items and puzzles (later). Ambush doors that stay locked until every enemy is dead with no failsafe (risks trapping the player if an enemy gets stuck). Secret rooms reachable only by a hidden switch (less readable than a cracked wall).

### 2026-12-14: Version numbers
- Decision: Versions are numbered 0.MILESTONE.CHANGE. The middle number is the milestone; the last goes up by one with each reviewed set of changes (a roadmap step or a fix), not with roadmap-only updates. The first number stays 0 until a public release. The version lives in Project Settings > Player > Version, is shown in the top-left corner of every scene, and heads its own section in `CHANGELOG.md`; an EditMode test fails if the two disagree. Earlier work was numbered after the fact: 0.1.0 for milestone 1, then 0.2.1 to 0.2.3 for milestone 2's first three steps; this change is 0.2.4.
- Reason: The owner asked for a version number on screen, kept up to date as the game changes, and in the changelog on GitHub. Tying the number to milestones keeps it meaningful, and showing it on screen means playtest notes and screenshots say which build they came from.
- Alternatives considered: Strict semantic versioning (its rules about breaking changes mean little for a game in development). Build numbers or dates (say nothing about progress).

### 2026-12-14: Permanent upgrades cost gold and Ancient Relics
- Decision: The trainer in the hub sells five upgrade tracks of three ranks each: Vitality (+10 max health a rank), Endurance (+10 max stamina and 10% faster recovery), Gunsmithing (reloads 10% shorter), Packing (one more backpack row) and Hidden pocket (pouch 2 by 2, then 3 by 2, 3 by 3, 4 by 3). Ranks cost 1, 3 and 6 gold plus 1, 2 and 3 Ancient Relics, so a full set costs 50 gold and 30 relics. Relics are an Epic artefact found only from danger 3, in chests (15% a chest at danger 3, rising 15% a level) and on Brigands (8%, rising 8%), and are also worth 25 silver to the merchant. Upgrades are kept in the save and applied in the hub and dungeon before the player's gear is loaded.
- Reason: The owner asked for upgrades that are expensive and hard to obtain, to reward clearing dungeons and to sharpen the choice between going deeper and extracting. Gold alone could be ground out safely at danger 1; relics tie upgrades to the rising danger, and selling a relic or spending it is a choice of its own. Effects are modest so early encounters stay dangerous (GDD section 12). Hidden pocket is the GDD's secure storage (section 15) "expanded through progression".
- Alternatives considered: Gold only (too safe). Branching skill trees with exclusive choices (GDD section 12 mentions builds; left for later, once there are more upgrades to choose between).

### 2026-12-14: Coins, rarity and the general merchant
- Decision: Money is copper, silver and gold, 100 of each making one of the next, held everywhere as a single copper total so conversion and change are automatic. Coins found in the dungeon are items: they take backpack space, merge automatically (100 copper become a silver), and are lost on death unless in the pouch; back in the hub they go into a safe purse. Every item has a rarity (Common to Legendary) with a price band its value must sit within (Common 5 to 50 copper, Uncommon to 3 silver, Rare to 20 silver, Epic to 1 gold, Legendary above), and rarer items drop less often. The general merchant replaces the sell box: it buys anything at its value and sells supplies (never running out) and basic gear (one of each per visit) at 2.5 times value. Old saves convert at 20 copper per old silver, which matches the new prices.
- Reason: The owner asked for three coins with automatic exchange and change, and for prices that follow rarity. Keeping coins as loot until extraction keeps them part of the risk of going deeper (pillar 3). One money total avoids any coin-juggling rules. The markup makes selling and buying back a loss, so loot is worth more taken home than bought.
- Detail: A good run is expected to earn roughly 30 silver to 1 gold, leaving room for permanent upgrades (step 3) to cost several gold each.
- Alternatives considered: Coins going straight into a purse in the dungeon (coins would no longer be at risk). Selling only through a sell box with a confirm button (the merchant sells on drop instead, for speed; to be revisited if mis-sales happen).

### 2026-12-14: Milestone 2 scope and generated placeholder sounds
- Decision: Milestone 2, "A reason to go back down", gives silver a purpose: in order, feel and usability, then copper, silver and gold coins with a merchant and rarity-based prices, then expensive permanent upgrades, then trap, ambush and secret rooms, an elite enemy, and descending to deeper floors. For its first step, every sound is generated in code from noise and simple tones when first played, rather than loaded from audio files. The pause menu stops time and sound; settings (mouse sensitivity and volume) are kept in Unity's PlayerPrefs, apart from the save file. Abandoning an expedition counts as a death.
- Reason: Sound carries the tension in the reference games and gives enemies readable warnings (the Brigand's hammer click before a shot), so it is worth having early, but recorded audio is polish. Generated sounds need no files, licences or Git LFS space and are easy to replace one at a time later. Upgrades are to be priced so each takes many successful runs, which makes the choice between going deeper and extracting matter (the owner's direction).
- Alternatives considered: Free sound libraries (licensing to check, files to manage, and they would be replaced anyway). Keeping settings in the save file (they would reset with a new save).

### 2026-12-14: Flintlock pistol, firebomb and the Brigand
- Decision: The first firearm is a one-handed flintlock pistol carried in a new sidearm slot (Q swaps weapons, with a short delay). It fires one heavy shot after a brief flint delay, aims with right click instead of blocking, and reloads by holding R through four stages (about 4 seconds). Letting go or being hit loses only the stage in progress. Each reload uses one Powder and Shot. Gunshots are heard by enemies within 35 metres, who come to look. The throwable is a firebomb, equipped in a throwable slot and thrown with G; it leaves a patch of fire for 6 seconds that burns anything in it, the thrower included. The second enemy is the Brigand: a human with a pistol that aims visibly for about a second before firing an unblockable shot, then takes 5 seconds to reload, and uses a knife up close. Brigands appear in the dungeon from danger 2, more often as danger rises.
- Reason: GDD section 6 asks for firearms with "meaningful reload times and ammunition requirements" and a "deliberate" reload; the Hunt: Showdown reference makes every shot a decision and noise a cost. The Brigand contrasts with the Hollow: rush it while it reloads, rather than trading blows. Mixing enemy types by danger level follows section 7 (difficulty from combinations, not inflated health).
- Alternatives considered: A musket (two-handed, competing with the club rather than complementing it). Blockable bullets (would make the Brigand trivial). Ammunition consumed per shot rather than per reload (the same for a single-shot weapon).

### 2026-12-14: The loop: extraction, death, rising danger and the hub
- Decision: An expedition ends one of two ways. Extracting means using the exit pad, then staying on it for 5 seconds without being hit; you return to the hub with everything. Dying loses the backpack and equipment; only a small 2 by 2 pouch is kept. The danger level rises by one every 4 minutes (tunable, up to 5), bringing reinforcements in rooms out of sight and more loot in unopened containers. The hub has a 10 by 8 stash, a sell box that turns valuables into silver, and two expedition gates: Shallow (starts at danger 1) and Deep (starts at danger 3).
- Reason: Makes staying longer a real risk and reward choice, which is the escalating twist. The countdown makes extraction tense rather than instant. The pouch follows GDD section 10 ("selected items survive") in its simplest form.
- Detail: Quitting mid-expedition counts as a death the next time the hub loads, so closing the game is not a way to keep gear. Items cannot be dropped on the floor in the hub, since they would not be saved.
- Alternatives considered: Keeping nothing on death (harsher; the pouch can be removed later if it proves too forgiving). A menu-only hub (see the walkable hub decision).

### 2026-12-14: Saving by item ID
- Decision: The save is a JSON file in Unity's persistent data folder, written to a temporary file and then moved into place. Items are saved by ID (the item asset's name), looked up through an item catalogue that the level builder rebuilds from the items folder. Unknown IDs are skipped; an unreadable save is set aside as `.broken` and a fresh one started.
- Reason: Readable, simple, and safe against crashes mid-write. IDs keep saves valid as item data is tuned.
- Note: Renaming an item asset changes its ID, so saved copies of it are lost. Fine during prototyping; a fixed ID field can come later.

### 2026-12-14: Perfect block and bleeding
- Decision: Raising the guard just before an attack lands (within a per-weapon window, 0.25 seconds to start) is a perfect block: no damage and no stamina cost, with a brief freeze and a "PERFECT BLOCK" message. It counts from the moment block is pressed, even before the guard is fully up, and still only works facing the attack. Ordinary blocks are unchanged. Separately, an unblocked hit from an attacker has an 8% chance to start bleeding, which drains 0.75 health a second until treated and never stops on its own. Healing items (the bandage) stop bleeding and can be used at full health while bleeding.
- Reason: Owner request after playtesting. Rewards reading enemy wind-ups (GDD section 6, potential mechanics: parrying) and adds a reason to carry bandages (GDD section 11 consumables). The perfect block doesn't stagger the enemy for now; that can be added if blocking alone doesn't feel rewarding enough.
- Alternatives considered: A separate parry button (more to learn, same idea); bleeding that wears off (less pressure to carry bandages); a dedicated "stops bleeding" item property (only one healing item exists, so healing items stop bleeding for now).

### 2026-12-14: Procedural dungeon: room templates and a seeded generator
- Decision: Rooms are designed individually as prefabs on a 12 m grid, and a room can cover more than one cell. Each marks its possible doorways (one in the middle of every outside cell edge) and spots for the player start, enemies, crates, chests and loose items. A doorway that isn't used is closed by a wall plug, so one design works with any number of connections. A plain-code generator lays out a main route from a starting chamber to an exit chamber, adds side branches that end in treasure rooms where there is space, and opens a few extra doorways between neighbouring rooms to make loops. Start, exit and treasure rooms are dead ends with one doorway. The same seed always gives the same layout and contents. Enemy navigation is worked out when the dungeon is generated. The greybox test level stays for testing mechanics.
- Reason: GDD section 8 (rooms designed individually and assembled by rules, guaranteed valid routes, shared logic for future themes). The layout rules are tested on thousands of seeds, and real dungeons are built in tests to check the exit and every treasure room can be reached on foot.
- Alternatives considered: Fully random room shapes (hard to make feel designed); a fixed set of hand-made layouts (no replayability); baking navigation into each room (joining baked pieces is fiddly, and building it at load is quick at this size).

### 2026-12-14: Danger level
- Decision: Each dungeon has a danger level from 1 to 5. It sets how many enemies each room gets (combat rooms: 1 to 2 at danger 1, 3 to 4 at danger 5), how likely corridors and the exit are to be guarded, and how many enemies are roaming rather than standing at their post (10% at danger 1, 70% at danger 5). The starting chamber is always safe and always holds a club. For now the danger level is chosen per run (and with F6 / F7 when testing); making it rise the longer the player stays in is planned with the extraction loop in step 6, where staying longer becomes a real choice.
- Reason: The escalating-difficulty twist, through enemy numbers and behaviour rather than inflated health (GDD section 7).
- Alternatives considered: Scaling enemy health and damage (against the GDD); rising danger now (it only means something once extracting is possible).

### 2026-12-14: Items, grid inventory and equipment
- Decision: Items are data assets (category from GDD section 11, grid size, stack size, sell value, and optional weapon, armour or healing stats). The backpack is an 8 by 6 grid where items take up their size and can be rotated; grid space is the carrying limit for now (no weight). Equipment has a weapon slot and the six armour slots from GDD section 6. Armour absorbs a fraction of damage from attacks (not hazards), capped at 60%. The inventory screen is built in code with placeholder visuals, and the game keeps running while it is open: you can walk but not look, fight or interact.
- Reason: GDD sections 6, 11 and 18. Keeping the rules (grid, equipment, loot tables) free of Unity code makes them easy to test and later to save and sync.
- Alternatives considered: Slot-based inventory (no spatial decisions); weight limits (more to tune, little extra decision-making yet); pausing the game in menus (removes the risk of looting).

### 2026-12-14: Loot containers, loot tables and enemy drops
- Decision: Crates, chests and dead enemies are containers with their own grid, filled from a weighted loot table the first time they are opened. Enemy drops were brought forward from step 7 because they reuse the container code. The temporary weapon pickup is replaced by items lying in the world.
- Reason: GDD section 18 (loot containers, enemy loot drops); makes fighting worth the risk. Loot tables are where the danger level will later push towards better loot.
- Alternatives considered: Enemies dropping loose items on the floor; searching taking time (polish for later).

### 2026-12-14: First enemy (the Hollow) and how enemies are built
- Decision: The first enemy type is the Hollow, a slow undead shambler with a cleaver: an overhead chop with a long, glowing wind-up and a quicker swipe. Enemy types are data (`EnemyDefinition`: health, poise, speeds, senses, attacks), with shared behaviour code. Enemy swings use the same swing tracing and damage pipeline as the player's, so blocking, guard breaks and walls work identically. Enemies don't damage each other.
- Reason: GDD section 7: difficulty from behaviour and readable attacks rather than inflated health; new enemy types should be cheap to add. A contrasting ranged human enemy is planned for the second type.
- Alternatives considered: A human brigand first; separate, simpler hit detection for enemies.

### 2026-12-14: Poise and stagger
- Decision: Enemies have hidden poise. Each hit wears it down by its impact (club light swing 0.4, overhead smash 1.0); the Hollow has 1.2, so a smash plus a light swing, or three light swings, stagger it. A stagger interrupts anything, including an attack, shoves it back and leaves it helpless for 1.2 seconds. Poise recovers after 1.5 seconds without being hit. Ordinary hits don't interrupt enemy attacks.
- Reason: Gives heavy attacks a purpose and rewards pressing an advantage, without letting fast jabs stun-lock everything.
- Alternatives considered: Every hit interrupting (trivialises enemies); stagger on heavy attacks only.

### 2026-12-14: Enemy navigation baked by the level builder
- Decision: Unity's AI Navigation package. The level builder bakes the walkable area from the level's colliders and saves it beside the scene. Doors are left out of the bake; each door panel cuts itself out of the walkable area while it stands in the way, so closed doors stop enemies and open ones don't.
- Reason: Generated rooms (milestone step 5) will need the same runtime-friendly approach, and keeping the bake in the builder keeps the level reproducible.
- Alternatives considered: Baking by hand in the editor; enemies that move in straight lines.

### 2026-12-14: Guard bar limits blocking
- Decision: Blocking has its own guard bar, separate from stamina. It drains while block is held (club: 2.5 seconds from full, fists: 1.5), and each raise costs 10% of it. When it empties the guard drops and can't be raised again until the bar refills to 40% and block is pressed again. It refills 0.5 seconds after lowering, taking 2 seconds from empty to full. Blocked hits still cost stamina as before. All values are per weapon.
- Reason: Owner request: blocking should reward timing rather than holding the button through every encounter (GDD pillar 3, meaningful risk).
- Alternatives considered: Draining stamina while blocking (would tangle blocking with sprinting and attacking).

### 2026-12-14: Two-handed club grip ("ready over the shoulder")
- Decision: The club is held with both hands low on the handle, angled up and forward over the right shoulder. Blocking raises it horizontally across the face, with the support hand sliding up near the head. Weapons record whether they are two-handed and where their movements pivot from, and poses can move the hands (for example up to face height) and position the support hand.
- Reason: Owner playtest feedback: the one-handed hold looked wrong for a club, and the block should visibly protect the face.
- Alternatives considered: Club held across the body; upright vertical guard.

### 2026-12-14: Interaction ignores the player's own body and helps with small objects
- Decision: The interaction check skips the player's own colliders, and if the exact centre of the view misses, a slightly wider sweep (limited to just past the first surface hit) catches small objects.
- Reason: Playtest found the club could only be picked up while crouching. The cause was the check hitting the player's own body capsule when looking down. Covered by tests that aim through the real player's camera.

### 2026-12-14: Melee combat model
- Decision: Attacks have wind-up, active and recovery phases, defined per weapon in data assets. Tap for a light attack, hold for a heavy one. During the active phase the weapon's path is traced through the world (several points along the weapon, swept frame to frame), so reach and angle matter; each target is hit at most once per swing, and scenery stops a swing that hasn't connected yet. The same pose drives both the drawn weapon and the trace.
- Reason: Matches the committed, physical melee of the reference games (Dark and Darker, Hunger) and GDD section 6's "meaningful weapon weight and timing".
- Alternatives considered: A simple hit-anything-in-front check at a fixed moment (easier, but reach and swing direction would not matter).

### 2026-12-14: Blocking rules
- Decision: Holding block raises a guard after a short delay. It stops directional hits from within 75 degrees of straight ahead. Blocked damage is reduced by a weapon-specific fraction and costs stamina in proportion to the damage. If stamina can't cover it, the guard breaks: the full hit lands, stamina empties and the player is briefly unable to act. Environmental damage can't be blocked.
- Reason: Makes stamina the shared resource for attacking and defending (GDD section 6), and makes weapon choice matter for defence as well as offence.
- Deferred: Parrying and dodging, until basic swings and blocks feel right.

### 2026-12-14: Damage pipeline
- Decision: Damage is described by a `DamageInfo` (amount, source, direction, point, impact). Components implementing `IDamageFilter` on the target (blocking now, armour later) adjust it before health is reduced, and `Health` reports every hit afterwards, including fully blocked ones.
- Reason: Gives armour, resistances, stagger and hit reactions one place to plug in.

### 2026-12-14: Hit-stop uses global time scale
- Decision: The brief freeze on impact sets the global time scale.
- Reason: Simple and effective for single-player.
- Note: Co-op (GDD section 17) will need a local alternative that doesn't slow other players.

### 2026-12-14: Temporary weapon pickup
- Decision: Picking up a weapon equips it immediately, replacing the current one. Until the inventory exists (step 4), the player holds one weapon or fists.

### 2026-12-14: Player movement set
- Decision: Walk, sprint (forwards only, costs stamina), crouch (hold) and jump (costs stamina). No leaning for now.
- Reason: Crouching supports the sneaking and listening feel of the reference games; jumping is expected in first person. Leaning can be added later if wanted.

### 2026-12-14: Player architecture
- Decision: The player uses Unity's CharacterController rather than a physics rigidbody. Health and stamina rules live in plain C# classes (`HealthModel`, `StaminaModel`) wrapped by thin components. All input goes through one `PlayerInputHandler`. Movement values live in a `PlayerMovementSettings` asset.
- Reason: The CharacterController gives precise, predictable movement. Plain C# rules can be unit tested and shared with enemies, and keep later co-op networking simpler (GDD section 17). A settings asset lets feel be tuned without code and lets progression modify values (GDD section 12).
- Alternatives considered: Rigidbody-based movement (more physical, but harder to make feel tight).

### 2026-12-14: Generated greybox test levels
- Decision: The player prefab and the player test level are generated by an editor script (**DEEPFALL > Build Player Test Level**) rather than built by hand.
- Reason: Reproducible and reviewable in version control. Tuning lives in the settings asset, which the builder never overwrites. Hand-built content will take over once real level art begins.

### 2026-12-14: Unity version
- Decision: Unity 6.7 LTS (6000.7.0f1), using the URP Blank template.
- Reason: Latest long-term support release (two years of fixes), already installed, and its real-time indirect lighting in URP suits dark, torch-lit dungeons.
- Alternatives considered: Unity 7 preview (too early and unstable for a project foundation).

### 2026-12-14: Git LFS for binary assets
- Decision: Track large binary assets (models, textures, audio, video) with Git LFS from the start.
- Reason: Keeps the repository fast and avoids rewriting history later. Note that GitHub's free LFS storage and bandwidth are limited.

### 2026-12-14: Game feel references
- Decision: Combat and atmosphere should aim for the feel of Dark and Darker, Hunt: Showdown and Hunger. The distinguishing twist is procedural dungeons and enemies that become more dangerous the longer the player survives.
- Implications:
  - Melee uses traced weapon swings with real reach and commitment, so misses carry a cost.
  - Firearms are rare, lethal and slow to reload, with interruptible reloads.
  - Sound and limited light carry much of the tension, so audio matters from early prototypes.
  - A single "danger level" value drives generation and enemy spawning from the start, escalating through enemy combinations and behaviour rather than inflated health (GDD section 7).

### 2026-12-14: Walkable hub with menu stations
- Decision: The hub is a small first-person space the player walks around. Each facility (stash, sell point, expedition entrance, later traders) is a station that opens a menu when interacted with.
- Reason: Supports atmosphere and the relief of returning from an expedition, reuses the player controller and interaction systems, and gives future traders and the quest board a physical place.
- Alternatives considered: Menu-only hub, as in Dark and Darker and Hunt: Showdown. Faster to build and quicker between runs, but less atmospheric.
- Guard rail: Keep the hub compact, with every station a few seconds from spawn. Revisit (for example with a shortcut menu) if playtesting shows it slows the loop.

### 2026-12-14: Hub from the start (minimal version)
- Decision: Build a minimal greybox hub (spawn and return point, expedition entrance, stash, sell point, save/load) alongside the first prototype rather than deferring it. Full hub facilities come later.
- Reason: The hub is foundational to the loop (return after death or extraction, store and sell loot) and forces persistence to be designed early.
- Note: This extends the GDD section 18 prototype scope, which does not list a hub.

### 2026-12-14: Render pipeline and input
- Decision: Universal Render Pipeline (URP) and the new Unity Input System package.
- Open: Unity version is still to be chosen.

### 2026-12-14: Re-establish the design baseline
- Decision: GDD v1.0 is the baseline design for the project, replacing earlier uncommitted work.
- Reason: Earlier documents were not successfully committed to the repository.

### 2026-12-14: Core design direction (from GDD v1.0)
- Decision: First-person, PC (Windows) first, single-player first with co-op as a future stretch goal; expedition and endless modes sharing the same underlying systems.
- Reason: See GDD sections 1, 9 and 17.

### 2026-12-14: Engine
- Decision: Unity (per the agreed repository layout, with the project in `Game/`).
- Open: Unity version is not yet chosen.
