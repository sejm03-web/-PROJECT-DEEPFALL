# Changelog

All notable changes to PROJECT: DEEPFALL are recorded here, newest first.

Versions are numbered 0.MILESTONE.CHANGE: the middle number is the milestone, and the last goes up by one with each reviewed set of changes (a roadmap step or a fix). The first number stays 0 until a public release. The version is shown in the top-left corner of the game.

## [0.20.7] - 2026-12-25

Shoulder armour sits properly in big swings.

### Fixed
- A shoulder plate no longer stands on edge beside the neck after a heavy blow, and its hollow inside shows far less when the arms are up or reaching.
- No skin comes out through a coat as it bunches at the shoulder. Skin that armour hides completely isn't drawn at all, which is also a little less work for the PC.
- The padded coat's under-skirt no longer pokes through its outer panels as a dark mark.
- Studs that stayed in the air as an arm, a leg or the head moved now go with the armour they are set in: on the padded coat, the steel chests, the leather trousers, the Templar's helm and the woman's leather cap.
- A few loose threads that hung from nothing on the broken Shadowed Coat are gone.

## [0.20.6] - 2026-12-25

The main menu has a title to match the start-up scene.

### Changed
- The game's name on the main menu is the forged one: the dagger and briar D with silver letters, their feet still glowing from the forge.

## [0.20.5] - 2026-12-25

The war hammer moves with its weight. Attack times, reach and damage are as they were.

### Changed
- War hammer blows: the head trails behind the hands, then whips through. The body leans and sinks further into them, and is slower to straighten.
- The heavy blow, and the overhead one that ends three quick blows, drop the hammer behind the shoulder. Its weight then takes your hands down before you heave it back up.
- The hammer is drawn from over the right shoulder, with the left hand catching the haft, and is put away the same way.
- Your view leans further with a hammer than with lighter weapons, under the view motion setting.

### Fixed
- A friend's left hand no longer jumps when they change to or from the hammer.
- The weapon you change to no longer flashes across the view when one is carried at the shoulder and the other at the belt.

## [0.20.4] - 2026-12-25

The players and all their armour are remade in the style of the new enemies and hub people, and armour shows when it is about to break. Protection, wear, weight and prices are as they were.

### Added
- Armour looks battered once it is below a quarter of its condition, and in ruins when it has broken: dents, splits, hanging straps and missing plates. All 17 pieces do, on both builds, and friends see it on you as you see it on them.
- Coats, skirts and sashes swing as you move, and shoulder plates ride on the arm rather than bending with it.

### Changed
- All five players have new faces, hair and starting rags, each with an outfit of their own.
- All 17 pieces of armour are new models. How well made a piece is shows in its metal, leather and cloth: rusty and dusty when Plain, polished when Exquisite.
- A face can be seen in the iron helm. Only the Templar's helm hides it.
- Armour lying on the ground and in the inventory is the same new model.

## [0.20.3] - 2026-12-25

Healing takes time, and bombs are lit before they fly. Damage and how much each item heals are as they were.

### Changed
- Potions are uncorked with the thumb, drunk in three swallows and thrown aside. You are healed at the third swallow, 2.24 seconds in, and a draught takes 3.1 seconds in all.
- A bandage is wound once round the forearm, pulled tight and tucked in, and stays on the arm for a while. A cloth patch is pressed on hard. Both work as they are pulled or pressed tight, 1.03 seconds in, and take 1.8 seconds.
- Healing that is cut short, by a blow, an attack, a block, a dodge or a change of weapon, does nothing and uses nothing up.
- An item pressed up to half a second before your hands are free is used as soon as they are.
- Firebombs and powder grenades are lit as they are drawn back, and leave the hand after 0.5 seconds rather than 0.35.
- Potions, bandages, cloth patches and bombs have sounds of their own, each heard as the hand does it: the cork, three swallows and the empty bottle on the floor; the cloth wound and pulled tight; the soft catch of a firebomb and the fizz of a grenade's fuse. They stop if you are cut short, and friends close by hear them.
- Friends are seen to take part with the whole body: they look at the work, tip the head back to drink, hold a wounded arm up to be bound, and lean into a throw.

## [0.20.2] - 2026-12-25

The game opens on a scene of its own, with an icon and a mouse pointer to match. Every weapon sounds new, and the pistols move in the approved way. Reload times, damage and aim are as they were.

### Changed
- All three pistols are drawn, put away, fired and loaded with new movements. A shot kicks harder and settles heavily, and the gun gives to the flask, the ball and the ramrod.
- Loading looks different each time in small ways.
- The hand that loads a pistol is new. It steadies the barrel while the other thumb draws back the cock, brings the flask in level, holds the ball between finger and thumb, and keeps its wrist straight.
- The free hand beside a pistol hangs half closed.
- The flask reaches the pan a little later as you prime.
- The pistols have new sounds, "Hard and heavy": one deep, hard blow for the shot, quieter and with far less crackle than before, and firm wooden knocks for the ramrod. Brigands' pistols fire with the same shot.
- The musket and blunderbuss have new sounds, each its own. The musket is a hard crack with a deep roll that carries for two seconds; the blunderbuss a broad, short roar with a little of its lead after. Both are deeper than the pistol and a step louder, and a little quieter than they were.
- The musket's long rod goes down in three pushes and knocks home. The blunderbuss takes a handful of loose lead, which packs down under the rod. Both have heavier locks than the pistol.
- The dagger, club, war hammer and fists have new sounds, so that every weapon is told from the next: the short ting of a small blade, a dull knock of timber, a deep thud with its iron kept short, and the dry smack of bare knuckles.
- Each touch of a pistol's loading is heard as the hand makes it: the flask, the ball, the rod drawn, pushed down, knocked three times and put back.

### Added
- A start-up scene: a long fall down a shaft and through a fire, into a hall of the dungeon's own stone, arches and red banners. There a dagger strikes, a thorned briar grows from it to make the D of DEEPFALL, and the other letters rise red-hot and cool to silver. Any key skips it. Unity's logo no longer shows.
- A game icon: the dagger and briar, still glowing from the forge. The smallest sizes have a plainer picture of their own.
- A mouse pointer: a silver dagger, which turns gold over anything you can click. It is larger on larger screens.
- The lock is heard to snap just before a gun's shot.
- An empty gun snaps dry. A misfire fizzes in the pan instead, so the two can't be confused.
- A loaded gun clicks to full cock as it comes up. An empty one stays silent.
- Putting any weapon away is heard, and so are bare fists coming up.
- Every melee weapon tells what its blow did, as the cutlass does: flesh, bone, armour, wood, stone and a killing blow each sound different. A dagger's backstab sounds like no other blow: in to the hilt, and out again.
- Every melee weapon tells how your guard stands. It is heard going up and giving out, blocks sound looser as you tire, and a perfect block leaves the enemy's blade ringing for as long as you can counter.

### Fixed
- The left hand no longer jumps from the ramrod to the belt, or from one weapon to the next. Friends see the same.
- Loading that is broken off eases back, instead of starting again in a jump.

## [0.20.1] - 2026-12-25

New bodies for every enemy and everyone in the hub, in one look: cut into clear planes, each with a tone of its own.

### Changed
- All thirteen enemies are new: the Hollow, Ravenous, Drowned and Hulking Hollows, Brigand, Cutthroat, Tunnel Hound, Bloated Crawler, Mimic, Wraith, Barrow Knight, Grave Warden and Carrion Abbot. Each kind has its own build, skin and clothes, so you can tell them apart by outline. What they do, how hard they hit and where they can be hit have not changed.
- All sixteen people of the hub are new: the traders, the survivors who move in, and the Gambler. They are the same people in richer clothes, with the tools of their trade about them.
- The heads in the trophy hall are cut from the new enemies.

### Added
- Clothes move: skirts, aprons, capes, rags and the hound's tail swing as they walk, keep off their legs, and lie along the floor when they kneel or fall.
- Jaws move: the dead gape as they strike, reel or notice you, and hang open when they die.
- The Crawler, Mimic and Wraith have skeletons of their own. The Crawler rears up with its jaws wide before it bursts, the Mimic reaches with its arms and draws in its tongue as it bites, and the Wraith bends its whole body into a blow.

## [0.19.10] - 2026-12-25

The full checks of the new interface, and what they turned up.

### Changed
- The line of thanks on the main menu stands on the dark side, under the choices. Over the lit fountain it could hardly be read.

### Added
- A playtest checklist for the whole interface (`Tests/M19_Interface_Checklist.md`), and the interface in the technical design.

### Checked
- Every screen at 1920 by 1080, 2560 by 1440 and ultrawide 2560 by 1080, at the normal and the largest text size.
- Every menu worked by mouse and keyboard: 118 steps.
- The speed against 0.18.7 on the same floor: the same, or a little faster.

## [0.19.9] - 2026-12-25

The co-op screens in the new look, the last of the old interface gone, and a voice of its own for the cutlass.

### Added
- The cutlass has a voice of its own: real steel with the ring of a real sword in every swing, hit and block, in place of the sounds it shared with the dagger.
- You can hear what a blow did. A light cut rings briefly, a heavy one longer and a killing blow longest, and flesh, bone, armour, wood and stone each sound different.
- You can hear how your guard stands: it going up, a clear ring when you are strong, a rattle when you are tiring, and the blade sinking when you have held it too long. After a perfect block the ring lasts for as long as you can counter.
- A sound for putting the cutlass away, and one of its own for a counter.
- For making the game: `-deepfallHeard` writes the name of every sound effect to the log as it plays.

### Changed
- The party list stands above your own health, with each friend's name, colour, health bar and blessings, and is wider and easier to read.
- Friends' names over their heads, and the marks friends point out, are in the new look and follow the text size.
- Being down shows your time left as a bar, which turns green while a friend helps you up.
- Helping a friend up and breaking a captive's lock show how far along you are on the same small slip under the crosshair.
- The gesture wheel, rock, paper, scissors, the countdown to an expedition, watching friends once you are dead, and the words over your death are remade to match. The countdown and a hand being played no longer cover each other.
- Every one of them steps aside for a menu, and follows the text size.
- "You died" comes up with what killed you under it, and your health, hotbar and crosshair step aside.
- The cutlass's rush of air now comes as the blade passes. The heavy's used to come after the blow had landed.

### Fixed
- "You died" no longer stays on the screen while you watch your friends.
- The view no longer sinks through the floor when you bleed out.
- The prompt to help a friend up goes away while you are helping them.

### Removed
- The old way of drawing the interface. Nothing uses it any more.

## [0.19.8] - 2026-12-25

The game opens on a main menu, and a loading screen covers the way between the hub and the floors.

### Added
- A main menu over your own hub by firelight, with the theme playing: Continue (or New game), Save slots, Settings, Credits and Quit. Arrow keys and Enter work as well as the mouse. The music carries on into the hub.
- "Main menu" in the hub's pause menu. Your game is saved first, and Continue puts you back where you stood. It isn't there in a co-op session.
- A loading screen with a picture of where you are going, its floor and danger, and something worth knowing.

### Changed
- The save slots are three cards in the new look, each with the face of who plays it, their purse, deepest floor and expeditions. They follow the text size and plain backgrounds.

### Removed
- The welcome popup, and "Change save slot" in the pause menu: the main menu does both.

## [0.19.7] - 2026-12-25

New cutlass animations and weapon changes, the game's own theme music and the interface so far, together in one build.

### Added
- The game's own theme, "The Long Stair and Embers", played on real instruments: guitar, cellos, harp, double bass and a distant organ. It is now the hub's only music, and is ready for the main menu (0.19.8).
- Changing weapons is now seen: the old one is put away and the new one drawn. The cutlass has a draw of its own, across from the left hip; the others are lowered and raised for now. Friends see it too.
- Each quick blow with the cutlass has two versions, so a run of them never looks stamped out. Where and when it hits is the same in both.
- For making the game: `Tools/film.ps1` films any movement in the built game, and `Builds/Films/compare.html` plays it beside how it was, slowed down or frame by frame. `Tools/moves.ps1` puts movements keyed in Blender into the game.

### Changed
- The cutlass moves with more weight: it is drawn back early and hangs loaded, the blade lags and then whips through, and it carries on past and sinks before it comes back. Its attack times and reach are as they were.
- A heavy blow begins to draw back while the button is held, instead of the weapon hanging still.
- Changing weapons takes as long as the new one is heavy: 0.35 seconds for fists and the dagger, 0.45 for the cutlass and pistols as before, 0.5 for the club and 0.65 for the war hammer and long guns.
- A guard comes up more firmly, and a blow on it jolts the hand, then the arm and the body. Friends see it too.
- Your view leans up to 1.8 degrees with your own blows. It follows the view motion setting and never moves your aim.

### Removed
- The hub's two earlier tunes, a jig and a walking song.

### Fixed
- Hild, Bram, Maud, Ansel, Iva and the Alchemist hold their tools again. They had been empty-handed since 0.19.1.

## [0.19.6] - 2026-12-25

The second half of the hub's menus in the new look: the quest board, records, mirror, trainer and co-op board, the altar's choice and the end of a run.

### Added
- The quest board shows each trader's face with how far they trust you and what the next level brings. Every quest is on a card with its picture, progress and reward.
- The end of a run is laid out on the new board: your haul counting up, your finest find, new records, your company, what you learnt and what is within reach.
- In a co-op session the board lists who is there, in their colours.
- A code can be pasted with Ctrl + V, and Enter joins.

### Changed
- The trainer shows every upgrade at once, with what it gives now, what comes next and its price.
- At the mirror, pointing at a character or cape tries it on, and a click chooses it. The capes and characters stand larger beside the list.
- The altar's three blessings are larger, each in its colour. The game still goes on behind them, and nothing dims it.
- News, such as a cape earned, comes on a small board. Escape or Enter closes it, as they do the end of a run.
- The names over people in the hub are in the new lettering.
- All of these follow the text size and plain backgrounds.

### Fixed
- Typing a name or a code no longer walks you about.
- The altar shows the key you've chosen for "Not now", not always E.
- The co-op board said that expeditions together were still to come.

### Known
- The save slots and the welcome still have the old look, until the main menu. The names, bars and signs of co-op come after it.

## [0.19.5] - 2026-12-25

The first half of the hub's menus in the new look: signs, benches, portals, the Gambler, the weapon rack, decorations, the ring and Ansel's stories.

### Added
- Signs show how a place looks now and how it will look once you've built it, with what it costs as a list: what you need, what you have and how many you are short.
- Portals show themselves broken and restored, with the dangers to choose from, or the price of restoring them.
- Every decoration has a picture of it in place, side by side with the others that fit there.
- The benches show what you are wearing with its wear, the price of repairing and reinforcing beside each, and what you have of everything a recipe takes.
- The Gambler's crates, the ring's opponents and Ansel have pictures. A crate you open shows what was in it.

### Changed
- These menus follow the text size and plain backgrounds.
- What you can't use yet is dimmed with a lock and says what it needs. What you have too little of is red.
- An open menu keeps up by itself when your purse or a friend changes something, and a list stays where you had scrolled it.

### Fixed
- Pressing the use key to close a menu could open it again at once.

### Known
- The quest board, board of records, mirror, trainer, co-op board, conversations, altar and the end of a run still have the old look. They are next.

## [0.19.4] - 2026-12-25

The Character, Quests and Settings tabs, the pause menu, and words that are easier to read.

### Added
- Character tab: how far each sort of weapon is mastered and what its ranks bring, the blessings you hold, and your records.
- Quests tab: every quest you've taken on, how far along it is and what it pays, with what to do next beside them.
- Settings tab. The game goes on behind it; the settings in the pause menu still stop the game when you play alone.
- Text size: normal, large or largest. Lists scroll where larger words need more room.
- Plain backgrounds: words stand on solid dark backs, in play and in menus.
- Each setting says what it does when you point at it.

### Changed
- Settings have sliders, switches and lists in place of buttons that changed when clicked. Graphics has a page of its own.
- The pause menu and the question before abandoning an expedition are in the new look.
- Two things sharing a key are named under the list of keys, as well as shown in red.
- The blessings you hold are listed on the Character tab, not along the foot of the inventory.
- Names, countdowns and other old panels no longer show over the pause menu.

### Fixed
- An item with much to say about it had its words drawn very small, or cut short, under the backpack. They now take up more room first.
- A long hint could reach into the goals at the left. It takes a second line instead.

### Known
- Hub menus and co-op screens still have the old look, and don't follow the text size yet.

## [0.19.3] - 2026-12-25

The rest of the display in play in the new look.

### Added
- On reaching a floor, its name stands across the top for a few seconds, with the floor, danger, Fortune and a word about who lives there.
- Picking something up says what and how many ("Took 12 Shot").
- An elite's or boss's health bar shows what your last blow took, draining away.
- The Map page shows your score.

### Changed
- Messages stack down the left edge, newest on top, and longer ones stay longer. They used to cover the middle of the screen, one at a time.
- Goals show on a soft shade at the top left. They are hidden while you extract, when the countdown says it all.
- The corner map has a silver frame and sits in the corner itself. The floor, danger and score show under it for a few seconds when one of them changes.
- The countdown on the way out, first-time hints, and the reload and mending bars are remade in the new look.
- A blow lights the edge of the screen it came from with a soft glow, not a solid red bar.
- In the hub, the top right corner shows only your purse. Expeditions, escapes and deaths are on the board of records.
- Nothing of the display in play shows behind an open menu.
- The testing keys are listed under the goals, in testing builds only.

### Fixed
- The mending bar lay across the hotbar when gear was mended with the inventory open.

## [0.19.2] - 2026-12-25

Chests, stash, traders and spoils in the new look.

### Added
- The Chest of Spoils shows its three rewards side by side on cards, with each one's picture, figures, traits and worth.
- An emptied chest or body says so.
- Buttons and the stash's tabs light up under the pointer.

### Changed
- In a chest, "Take all that has come to light" becomes "Take all that fits" once everything has.
- Goals, the purse, the party list, names and marks stand aside while a menu in the new look is open, so they no longer lie over it.

### Fixed
- A trader's answers, such as "No room in your backpack" or a price you can't meet, were hidden while trading. They now stand under the trader's goods.

## [0.19.1] - 2026-12-25

The first part of the new interface: a sample to judge the look by.

### Added
- Frames, bars, slots, buttons and small signs in the approved gothic look, all drawn for this game.
- Tabs along the top of the character screen. Inventory and Map work now. Character, Quests and Settings are dim until their pages are made.
- The Map tab: the whole floor, with the floor's name, its danger, what you have found and what each mark means.
- Small diamonds on every item for its rarity: one for Uncommon, two for Rare, three for Epic and four for Legendary.
- Your health, stamina and hotbar show along the foot of the character screen, as the game goes on while it is open.

### Changed
- The inventory: larger slots laid out as they are worn, your condition on the left and you on the right.
- An item's details have a place of their own under the backpack, so they no longer cover anything. They also say what the mouse would do with it. With nothing pointed at, the controls stand there instead.
- M opens the Map tab instead of a map over the game. You can still walk with it open, but not look round or fight. The corner map is unchanged.
- In play, health and stamina are at the bottom left, slimmer, with what ails you beside them. The weapon in hand is named at the bottom right without a box.
- The hotbar stands back when nothing is happening, and comes up when you are hurt, on guard, or something in it changes.
- Something is only dropped when it is let go beyond the board, not in a gap between two parts of it.
- On screens narrower than 16:9, everything is sized to fit across.

### Fixed
- The prompt, crosshair, weapon and hotbar no longer show faintly behind open menus.

## [0.18.8] - 2026-12-25

### Changed
- The carved stonework is kept in four files instead of one, which had grown too big for GitHub.

### Fixed
- Git no longer alters the binary stonework and navigation files when it stores them. Safe copies up to 0.17.12 hold damaged stonework; rebuilding the levels mends it.

## [0.18.7] - 2026-12-25

### Added
- Up to eight survivors come to live in the cave as areas are restored. Each says a line, which changes with your progress.
- Bats round the hole in the roof, moths about the lanterns, a cat by the fire, dust in the daylight, and banners that stir.
- Falling water can be heard at the fountain and the chasm, with drips, far-off stones and a hollow echo. The smith's hammer rings.

## [0.18.6] - 2026-12-25

### Added
- An iron gate shuts a low passage under the western ledge. Its key may be in any chest below, very rarely, and a little less rarely with each expedition that goes without it.
- Behind the gate is the Gambler. After each expedition there are three sealed crates: a weapon, a piece of armour and a curiosity. The odds of each rarity are shown and are the ones used. In-game coin only.

## [0.18.5] - 2026-12-25

### Added
- Each area not yet restored is shut in its own way: a rockfall, boards, a bricked-up arch, a portcullis, or stones and roots. A light shows beyond.
- Restoring one takes about five seconds in your own view: what shut it shakes and falls in dust, the lights come on one after another, and whoever keeps it walks in. Friends see it too.
- The cave changes in three stages, by how many areas are open: dark and bare, lived in, then lit and hung with banners.

## [0.18.4] - 2026-12-25

### Added
- The Garden can be restored and has three levels. After each expedition it gives ingredients for the alchemist, more at higher levels.

### Changed
- Every room has its own walls, roof and front, and looks different at each of its three levels.

## [0.18.3] - 2026-12-25

### Added
- A mirror, where you choose your character, cape and mastery look. The board of records now shows only records, and stands beside the fire.

### Changed
- All decorations have places in the cave. The hooded statue is the standard centrepiece, and today's others remain as choices.

## [0.18.2] - 2026-12-25

### Changed
- The cave has rough, uneven rock, broken paving, boulders, stalactites, mushrooms and gravel, in place of plain shapes.
- A hooded statue pours glowing water into the fountain, under a shaft of daylight. Falls and mist fill the chasm.

## [0.18.1] - 2026-12-25

### Changed
- The hub is now one great cave, in plain shapes for judging its size and routes. Rooms are cut into the rock on three heights: Merchant, Medical, Training and Trophy Hall on the ground; Smithy, Crafting and Library along an upper ledge with a stair at each side; and the Garden above the portals.
- A bridge crosses a chasm at the north end, with falling water and mist beyond. The four portals stand in a row on a raised terrace. An iron gate shuts a low passage under the western ledge.
- Daylight falls through a hole in the roof onto the well. Existing saves keep everything they have opened.
- Falls don't hurt in the hub.

## [0.17.16] - 2026-12-24

### Added
- The co-op board shows which server a session goes through, and how far the host and you are from it.

### Changed
- Hosting now measures the servers itself and uses the nearest. If it can't measure them it goes by the PC's time zone, rather than a fixed server that may be on another continent.
- In the hub, guns don't fire, nothing is thrown, and healing items and repair kits aren't used by a key or a click. The sparring ring still allows everything, and kits can still be dragged onto gear.
- The quest board only offers what you can do: from traders whose place is restored, through portals you have open. Ansel's story waits for the Deep's portal before asking for Grave Wardens.

### Fixed
- An armour piece's tooltip left out its grade and reinforcement, and showed full protection when broken. It now shows what the piece really gives.

## [0.17.15] - 2026-12-24

### Fixed
- Tunnel Hounds and Bloated Crawlers now hear the footsteps of players who joined, as they do the host's. Crouching, armour and blessings count as usual.

## [0.17.14] - 2026-12-24

### Fixed
- Enemies now hear the gunshots of players who joined, as they do the host's.

## [0.17.13] - 2026-12-24

### Changed
- Mending in the field takes time: 4 seconds with a whetstone, 5 with a cleaning kit or armour patches. A blow, or using your weapon, stops it, and nothing is used up until it is done. Friends see you at work.
- Things in a chest or on a body are uncovered one at a time, more slowly, and the rarer they are the longer they take: from about half a second for something common to over three for something legendary. Take what you have found at any time; what you leave covered stays covered until you look again.
- An open chest, stash or trader sits beside your gear, level with its middle, and the two together in the middle of the screen.
- Gunshots, explosions and other loud noises rouse nobody more than two rooms away.
- Ambush rooms look empty. Whoever lies in wait appears out of the dust as the gates slam, and can't strike for the first second.
- Bosses and elites walk about their rooms until the fight starts.

### Fixed
- Your figure on the inventory screen was drawn out thin. It now has its true proportions.
- The line listing your blessings no longer lies over the hints at the bottom of the inventory.

## [0.17.12] - 2026-12-24

### Added
- Graphics choices for slower PCs. Low, Medium and High set everything at once, or choose for yourself: sharpness, shadows, shading in corners, surfaces, and lights and blood. High looks as before.

## [0.17.11] - 2026-12-24

### Changed
- Difficulty by depth. Danger 1 and 2 are gentler: enemies there hit a little less hard and fall a little sooner. Danger 3 is as it was, and 4 to 6 nearly so. From 7, in the Abyss, enemies are much tougher and hit much harder, up to about twice the health and 80% more damage at danger 10.
- In the deepest places enemies gain more health for each friend with you.
- Cutlasses and daggers are held in a proper fist: the handle lies across the palm, all four fingers go right round it with their ends back at the palm, and the thumb closes over them, tight up under the guard. Before, the fingers closed beside the handle and the hand hung off it. Their handles are a little slimmer, and the cutlass's is shorter. Arms and wrists move to suit through every blow, which land where and when they did.

## [0.17.10] - 2026-12-24

### Changed
- The hideout grows more slowly later on. Opening an area and the first rank of training cost what they did; second levels cost about half as much again, third levels more than twice as much, and the higher ranks a third to two thirds more. Everything you have already bought stays yours.
- Mending costs more for good gear, about a sixth of its worth from half condition. Common gear stays cheap to mend.
- From danger 5 down there is less coin, and fewer things that are only good for selling. The Shallows pay nearly as they did.
- Traders give half its worth for used weapons and armour that are rare or better. What an item card says it is worth is what they pay.
- The danger and Fortune in the corner, and ranks still to come on the Mastery page, are easier to read.

## [0.17.9] - 2026-12-24

### Added
- Weapon mastery: daggers, cutlasses, clubs, war hammers, pistols and long guns each have five ranks, earned by fighting with them. Harder foes and higher danger teach more, and what you learn is kept even if you die.
- Ranks two to four each bring a small perk that suits the weapon, such as blows that tire you less, or quicker loading. None adds plain damage. Everyone starts at the first rank.
- The fifth rank brings the master's finish: watered steel, gold and dark wood, which friends see too. Turn it on or off on the new Mastery page of the records board.
- The end of a run says what you learnt.

## [0.17.8] - 2026-12-24

### Added
- A proper end to every expedition: what you brought home or lost, counted up, with your finest find, foes slain, perfect blocks, score, Fortune and blessings. It names any record you broke, and in co-op what each friend did.
- "Within reach": the things you are closest to, what is missing and where to look. They are on that screen and at each portal, and in brief in the corner of the hub.

## [0.17.7] - 2026-12-24

### Added
- Altars of blessings. Most floors have one, in pale stone with a golden flame. Kneel and choose one of three; there are fifteen in all. They add up, and last until you leave the dungeon or die.
- In co-op everyone is offered their own three. Coloured marks beside a friend's name show what they carry.
- Your blessings are listed under the inventory.

### Changed
- An item card shows a weapon's true damage, with its grade, reinforcing and condition counted, as your page of figures does.
- Chests, the stash and traders have a framed board to match the inventory.

## [0.17.6] - 2026-12-24

### Changed
- A new inventory screen, on iron-bound boards drawn for this game. Gear lies as it is worn, with a tall place for each weapon and the backpack and pouch beneath it. Your character stays on the right, and can still be turned.
- Item cards carry the item's name on a band of its rarity's colour.
- An occupied slot shows a larger picture and no name; the name is on its card.
- Notices wait until the inventory is shut, not to lie across it.

### Fixed
- In co-op, a wounded foe's clothes soak on everyone's screen, not only the host's.

### Added
- A page of your own figures: health, stamina, protection, speed, recovery, loading, noise, and what each weapon does in your hands. What helps is green, what hinders is red.

## [0.17.5] - 2026-12-24

### Changed
- Traps are made of the same stone, iron and timber as the rooms they hide in: flagstones that sit slightly proud over a dark hollow, small bores in the wall for darts, iron spikes under rows of holes, and crescent blades on iron rods. What they do is unchanged.
- Traps lie all over a room, not mostly at one end, and larger rooms may hide a second.
- Walls that hide a secret room have a tell: a few stones worked loose, one split across, and grit at the foot.

### Added
- Dart plates in ordinary rooms, their bores set into the nearest wall.

### Fixed
- The Mimic shows its wounds, as every other foe of flesh does.
- Marks on a struck body are made in a mesh that is not being drawn. A precaution after one crash of 0.17.3 in testing, whose cause is not known.

## [0.17.4] - 2026-12-24

Going deeper now builds something up, and leaving gives it away.

### Added

- **Fortune:** explore at least half of a floor's rooms, then take the stairs, and the group's Fortune rises by one, up to five. Each step makes rare things, better grades and better spoils likelier. It ends when you leave or die.
- The corner of the screen shows your Fortune and how many more rooms would raise it. The stairs say what you will gain, and the exit says what you give up.
- **Chests, crates and bodies reveal what they hold one thing at a time,** the best last, with a light and sound to match. It takes about a second at most. A click or E shows everything at once, and R takes it all.

### Changed

- Elites always carry something Rare or better, or a graded piece.
- Containers hold fewer copies of the same thing.

## [0.17.3] - 2026-12-24

Fights now leave their mark: on enemies, on the room and on your weapon.

### Added

- **Wounds:** enemies show a mark where each blow lands: a cut from a blade, a hole from a shot, a bruise and split skin from a club or hammer. Their clothes soak through below two thirds of their health, and again below one third.
- **Blood on floors and walls:** blows leave splashes, and running marks on a wall close behind. They stay for three minutes.
- **Stained weapons:** daggers, cutlasses, clubs and hammers get bloodier as you use them, and are clean again at the hub.
- The undead leave dark, dry stains and pale torn edges in place of fresh blood. The Wraith leaves nothing.

### Changed

- All floor marks of a kind are now drawn together, with a fixed limit, so a long fight costs no more than a short one.
- **The Blood setting** also hides wounds, wall marks and stains.

## [0.17.2] - 2026-12-24

A perfect block now has an answer of its own, and it is easier to see and hear what is coming.

### Added

- **Counter:** press attack within 0.8 seconds of a perfect block for a fast riposte from the guard, different for each melee weapon and for fists. Against the enemy you blocked it hits about as hard as a heavy blow, for a light blow's stamina. Your weapon starts back by itself while it can be used.
- **Danger marks:** a faint glow at the edge of the screen for a blow or shot coming from out of view.
- **Block advice:** a failed block says why, such as "Too late", "From behind" or "Guard broken: no stamina". A block that was nearly perfect says "a little early".
- A setting that hides the marks and advice.

### Changed

- **Heavy enemy attacks are easier to tell from quick ones:** they are drawn back further, creak, and glow brighter. Their timing is unchanged.

## [0.17.1] - 2026-12-24

Every blow has weight, alone or with friends, and bodies answer to where they are struck. How long swings take, what they reach and what they do are unchanged.

### Changed

- **Your weapon bites into what it hits,** drags and pulls free. A dagger snaps in and out, a cutlass drags through, a club bounces and a hammer thuds and stays. Blades glance off plate. Blocking drives your weapon back into your hands.
- **The brief freeze of the world on a hit is gone.** It never worked in co-op, where blows felt lighter; now they feel the same.
- **Enemies react to the part struck:** heads snap round, a free arm is flung aside, a shoulder is wrenched, and a struck leg buckles.
- **Bodies are thrown the way you swung,** and friends see them fall the same way.

### Added

- **Sparks off armour,** and pieces of it broken loose by heavy and killing blows.

## [0.16.2] - 2026-12-24

A job for every weapon, and better grips on the long guns and blades. Swings, timing, reloads and gun damage are unchanged.

### Changed

- **Dagger:** quick blows do 11, down from 13, and it does a quarter less to enemies in armour from the front. Its backstab is unchanged and finds the gaps in armour.
- **Cutlass:** blocking costs a third less stamina, and the moment for a perfect block is longer (0.32 s, up from 0.25).
- **Club:** staggers far sooner. Two quick blows or one heavy send an ordinary Hollow reeling, where it took three or two.
- **War hammer:** heavy blows hit about 11% harder and quick ones 7%, and beats down the Barrow Knight's shield twice as fast. It still ignores armour.
- **Named weapons** follow the plain ones and stay a step above them. The Weighted Club's bonus is 40%, down from 50%, so that it can't hold an elite helpless.
- **Quick-loading Pistol** is worth more than the double-barrel, as it fires more often than any other gun.
- **Item details** say in one line what each weapon is for.
- **Left hand on the blunderbuss and musket:** it lies across under the wood, with the fingers wrapped together up the far side and the thumb up the near side. The thumb used to curl beneath, and the first finger pointed along the barrel.
- **Cutlass grip:** the handle runs slantwise through a closed fist close behind the shell, with the thumb over the fingers and the wrist nearly straight. The brass collar is shorter to make room. The dagger and club sit deeper in the hand too.

## [0.16.1] - 2026-12-24

Known small faults put right, and fresh figures to balance the game by. No numbers have changed yet.

### Added

- **Balance report** (`Docs/Balance/Balance.md`): how long each weapon takes to kill each enemy at dangers 1, 3, 6 and 10, what each shot costs, and how many blows a player survives in each class of armour.

### Changed

- **Sashes and armbands are tied cloth,** with a knot and loose ends, each made to lie on the outfit beneath it. They used to stand off the body like hoops.
- **No more bare elbows.** With rags, a jerkin or a mail shirt, linen runs from the sleeve down to the wraps.
- **Bram and Vey wear the same wound strips as players,** dyed dark, in place of their blocky ones.
- **Vey has a brazier and a warm light,** so you can see who you are talking to.
- **The economy report** counts sacks, oil barrels, strongboxes, urns, coffins and Barrow Knights, which it used to leave out.

## [0.15.5] - 2026-12-24

Less lag for joining players. Everyone in a group needs this version: it can't play with earlier ones.

### Added

- **Each connection's delay, beside the frame counter.** Turn on "Frame rate and connection" in Settings. It shows how long a message takes to reach the host and come back, for every joined player. A high figure is the network, not the game.

### Changed

- **Friends are shown sooner.** Their movement is sent 60 times a second instead of 30 and played back in its own rhythm, only as late as the connection needs. A lost update is skipped rather than waited for.
- **Enemies keep up with the host's.** They are sent 30 times a second instead of 20, carry on at their own speed between updates, and their attacks move every frame rather than in steps.
- **A dodge on your screen counts.** When the host says an enemy struck a joined player, that player's own game checks the blow reaches them where they stand. A friend may now and then see a blow seem to land and do no harm.
- **Chests and pickups respond at once** for joined players: the lid and its sound, and the item leaving the floor. The host still decides what is inside and who gets it, so nothing can be doubled. An item someone else reached first comes back or stays gone, as the host says.

## [0.15.4] - 2026-12-24

The new hands on the hideout's people, and lighter ones for seeing from afar. Blood and dirt are next.

### Changed

- **All seven of the hideout's people have sculpted hands,** in proportion to their bodies, with a joint for every knuckle. Bram, Odo, Maud, Vey and Ansel each have a painted skin of their own; Hild and the alchemist wear the new leather gloves.
- **They hold their tools.** Each finger closes until it touches the hammer, awl, pestle or phial, and the thumb comes round to meet it. Ansel's quill is a feather, held as a pen. Empty hands hang loosely curled and are never quite still.
- **Hands and gloves get simpler with distance,** so friends and traders across a room cost less to draw. Your own are always shown in full.

### Fixed

- Open wrists on the hideout's people, where the arm showed through the end of the hand.
- Tools that floated beside the hand holding them.

## [0.15.3] - 2026-12-24

Gloves, gauntlets, wraps and sleeves to go with the new hands. Friends and traders are next.

### Changed

- **Leather gloves** are made over the new hands, so they bend and grip just as bare ones do. They have stitched seams along the fingers, a quilted pad over the knuckles, a sewn palm, creases where the hand folds, and a turned-back cuff with a strap and a brass buckle.
- **Steel gauntlets** are plates over a leather glove: one for each finger bone, lapping over the back of the hand to the knuckles, with a belled cuff. As a finger closes, more steel slides out from beneath the plate before, so the knuckles stay covered.
- **Better grades look better made.** Plain gloves are scuffed, stained and pale at the knuckles, with rust on the steel. Exquisite ones are dark, clean leather and bright steel.
- **Linen wraps are one long strip**, wound up the forearm with each turn over the last, with a woven texture and torn edges.
- **No bare skin between glove and sleeve:** with gloves on, the linen goes on up the arm from inside the cuff.
- **Steel cuffs go inside the coat's sleeves** instead of cutting through them.
- Gloves on the ground and in the inventory have the same new look.

Protection, price and weight are as they were.

### Fixed

- The arm came through the sleeves of cuirasses, mail and the coat when the elbow was bent.
- The coat's sleeves stopped short of their cuffs, leaving a ring of bare arm.

## [0.15.2] - 2026-12-24

Hands on everything smaller than a weapon. Gloves and sleeves are next.

### Changed

- **Everything you throw is held as it should be:** firebombs, flasks and rocks in the fingers with the thumb over, knives and axes in a hammer grip, a broken bottle by the neck, spears over the shoulder. The arm draws back, whips through and follows on, and the fingers fly open as the thing leaves them.
- **Potions are drunk.** You see the hand bring the bottle up and tip it back.
- **Bandages and cloths are wound round your forearm,** and patches are pressed on. The weapon is put down out of the way meanwhile, and comes back at once if you strike.
- **Whetstones and cleaning kits** are worked along the weapon, which you bring across in front of you.
- **Loading:** the flask, the ball and the ramrod each have their own grip, and the hammer is drawn back between finger and thumb. The hand lets go of one thing before it takes the next.
- **Small signs of life:** an empty hand hangs loosely curled, idle fingers settle now and then, and the grip tightens before a blow and eases after.
- **The sellsword's, exile's and outcast's skins are finished:** freckles and ruddy knuckles, dry weathered backs with paler palms, and old healed burns.
- Friends see all of it.

Items still work at the moment you use them, and loading takes as long as it did.

## [0.15.1] - 2026-12-24

A sample for approval. Gloves, sleeves, throwables, potions and loading tools follow once the hands are right.

### Changed

- **New hands**, sculpted instead of built from tubes: real proportions, nails, knuckles, tendons, veins and palm lines, with no seam at the wrist.
- **Every character has their own skin:** the old soldier's is spotted and scarred, the sellsword's freckled, the exile's weathered, the outcast's burnt and the huntress's finer.
- **Every weapon is held as it should be.** The hand is seated on the handle, each finger wraps round until it meets the wood or metal, and neighbours lie together. This was fitted separately to all 22 weapons, for the men and the woman, and friends see it too.
- **Guns:** the hand sits high on a pistol's grip and round the narrow of a long gun's stock. The first finger goes through the guard to the trigger, and the wrist no longer turns across the gun.
- **Daggers and cutlasses:** the whole hand is behind the guard, with the thumb folded over the fingers.
- **Fists:** the thumb lies across the outside of the fingers, and both are raised in a boxer's guard.
- **Swings rebuilt from how people really strike.** The trunk turns first, then the elbow opens, and the wrist snaps through last. The hand no longer slides round the handle, and the forearm no longer turns further than a real one can. The last fingers ease as a blow is drawn back and close just before it lands. Damage and timing are as they were, and blows reach within 15 cm of as far, along nearly the same path. Blows carry through and slow down instead of stopping dead.
- **Guns are held from the shoulder.** You stand side on, with the forearm in line behind the gun and the wrist nearly straight. Long guns are carried across the body, muzzle a little up, and come level when you aim.
- **Recoil runs up the arm:** the muzzle climbs, the elbow folds, then the shoulder and trunk give. The first finger squeezes the trigger and eases off.
- **Friends' blows and blocks come from the same movements as your own,** so their weapon is where it really is.

### Fixed

- A friend's shoulders crept away from their body with each blow (new in this version, caught by a test).

## [0.14.10] - 2026-12-24

### Added

- **Rock, paper, scissors** for two players. Look at a friend, hold V and move the mouse down and to the right. They accept or decline, both choose a hand, and everyone sees the count of three and who won. A draw is played again.
- **Throwing** can be trained: each of three ranks gives 15% more damage to enemies and one more to a stack of throwables. Friends' screens and the host's count of damage agree. You and your friends are hurt no more than before.
- **Splitting stacks:** Ctrl + drag takes one, Shift + drag takes half.
- **Repair by dragging:** drop a whetstone, cleaning kit or armour patches onto the piece to mend, worn or stored.
- **Your purse** shows above a trader's goods.
- **A frame counter**, with the slowest recent frame, in Settings under Display. Off by default.

### Changed

- **Bloated Crawlers burst into toxic gas:** a rolling green cloud at breathing height in place of a flat green pool. Breathing it poisons you for about 5 seconds after you get out. A bandage or potion cures it. It still harms enemies.
- **Quick-loading pistols** reload in half the time of an ordinary one (3.7 seconds, was 6.1).
- **Nothing wears out in the hub.**

### Fixed

- **Footsteps match the feet.** Figures took about twice as many steps as their player heard. They now take the same longer strides, friends' step sounds slow down with them, and your own feet land on the steps you hear.
- **The chest of spoils** says why it is empty after an escape from floor 1: it only pays from floor 2 down.
- **Bloated Crawlers can be hit along their whole body**, not only in the middle.
- **Pistols and long guns:** the first finger rests on the trigger instead of wrapping round the grip.
- **Clothes no longer stick out behind:** they were still cut for the older, fuller body.
- **The hideout's people** have hands in proportion.
- **Smoke, blasts and gas** no longer show faint squares round each puff.

## [0.14.9] - 2026-12-23

### Changed

- **The quest board** is a proper bounty board: posts and planks under a shingled roof, with a skull over crossed blades. Each quest is a sealed notice nailed flat to it, and turns golden when it is ready to hand in.
- **The records and co-op boards** match it, with written sheets, seals and ribbons in place of blank panels.
- **Wood everywhere** has growth rings, knots, splits and weathering, in twice the detail. Planks vary in colour and are nailed down, weapon handles have a clearer grain, and the stash's lean-to has beams, braces and iron feet.
- **All nine capes are redesigned.** Each has its own cloth, border, emblem, lining, hem and wear, with a hood, fur or shoulder layer over the top and a clasp and chain at the front.
- **Capes are shown on a dressmaker's stand** in place of the box dummy.

### Fixed

- **Men no longer look as if they have a woman's body.** Their shirts, coats and breastplates go straight across the chest and fall straight from it, and are no longer widened at the waist. This covers all players and the men of the hideout.
- **Aprons** are one sheet that hangs straight from the chest, with flat straps and a tied waist, in place of a narrow strip that sank into it. This covers Maud, Hild and Sable.
- **Maud** has a whole gown without gaps at the shoulders, and tied-back grey hair in place of the tight cap.


## [0.14.8] - 2026-12-23

### Changed

- **Clubs, hammers and daggers are held properly.** Both hands sit together low on the handle, the weapon leans up and forward, elbows stay low and out of view, and thumbs close round the grip. The dagger follows the line of the arm. Friends see the same hold.
- **The hideout's people** have new bodies and faces in the same style as the players: Hild, Bram, Odo, Maud, Sable, Vey and Ansel. They blink, glance about and watch you.
- **Hideout paving** mixes light, dark and pale slabs, with some split, chipped, sunken or missing, and moss in the joints.
- **Portals** are weathered stone arches with cracks, moss, rusted iron and rubble. The swirl fills the whole opening, and thin smoke in the portal's own colour drifts from it.
- **New hideout music:** a lively tavern jig and a hopeful walking song, for lute, fiddle, whistle and hand drum, written for this game.
- **Barrels, chests and crates** open with one short, simple sound each.
- The credits name the MakeHuman project.

### Fixed

- **The white glow on muskets, pistols and dropped items.** Tiny facets faced no direction and were drawn as invalid pixels, which the bloom spread into a bright ball.


## [0.14.7] - 2026-12-23

### Changed

- The five player characters have new faces and bodies, shaped and painted for this game from the public-domain MakeHuman base model, in place of the hand-made ones.
- Clothes, armour, sashes, helmets and hoods are refitted to the new bodies.
- Faces are weathered to match the weapons: painted planes, grime, deeper lines and old scars.
- Hair and beards are made of combed strands. The old soldier is older, with swept-back hair and an uncut beard; the sellsword has hacked hair, a drooping moustache and a goatee; the huntress wears a knot with loose strands.
- Steel thigh plates ride clear of the cloth beneath them, and closed helms have a dark slit in place of bare eyes.

### Added

- Players' faces move: they blink, glance about, tighten with effort or pain, and close their eyes when they fall.


## [0.14.6] - 2026-12-23

### Added

- **A painted powder flask and ramrod,** in the same style as the weapons, in place of the plain cylinders.
- **What you throw or use is in the hand.** Friends see the firebomb, bandage or potion, and you see what you are about to throw.

### Changed

- **Weapons are held as a person would.** Fingers close round the handle, and wrists and elbows turn together so neither bends too
  far. This is the same in your own view and in what friends see, for both builds.
- **Both hands stay on clubs and hammers** through every blow. Guns sit a little higher at rest.
- **Each loading step touches the gun:** the hand is on the cock, and the flask's spout meets the pan and the muzzle.
- **Friends see the real loading steps** at the same time as the player makes them. Long guns are stood on their butts to load, and
  shouldered to aim with the left hand under the barrel.
- Damage, reach and timing are unchanged.

## [0.14.5] - 2026-12-23

### Added

- **Each hub station sounds like its work:** hammer on anvil, armour being fitted, a grinding pestle and a bubbling flask. Restoring
  an area, touching a trophy and choosing a reward are heard too.

### Changed

- New recordings for coins, mending, equipping, using items, the menus and the bells. Every sound is now a recording or was made
  for the game, all at matched loudness. The two store sound packs are no longer used; their folders stay on the PC.
- The credits page names everyone whose recordings were used.

## [0.14.4] - 2026-12-23

### Added

- **Every trap has its own warning and its own strike:** plates, darts, spikes, swinging blades, fire vents, loose stone, crumbling
  floors, grates and gates.
- **Things break like what they are.** Doors splinter, walls fall, crawlers burst and heavy blows shake the ground. Chests, levers,
  water, the captive's cage, the Mimic's bite and the dark shrine all have sounds of their own.

## [0.14.3] - 2026-12-23

### Added

- **A voice for every enemy.** All 13 kinds now differ: dry and tired for the Hollow, ragged for the Ravenous, through water for
  the Drowned, a slow chest for the Hulking; the Barrow Knight speaks from inside his helm and the Wraith from nowhere. The
  gunman and the cutthroat no longer share one man's voice. Every cry has at least three takes.

### Fixed

- Rage, the Abbot's summons, a crawler about to burst and an enemy's gloating used one shared shriek; each is now its own voice.

## [0.14.2] - 2026-12-23

### Added

- **Guns with weight.** The pistol, musket and blunderbuss each have a shot of their own: a hard crack, a deep body, and smoke
  rolling off down the hall. The powder grenade has a real blast, and its fuse, smoke and shattering flasks are recordings now.
- **Blows sound like what they land on.** Flesh, bone, armour and wood all differ, for light and heavy blows, with several takes
  of each so that they don't repeat. Bodies, bones and plate each fall with a sound of their own.
- **Friends' blows are heard.** You now hear a friend's weapon land on an enemy or a wall, not only the swing.

## [0.14.1] - 2026-12-23

### Added

- **Footsteps for everyone.** Stone, wood, mud, rubble, metal and water each sound different underfoot, steel clinks and leather
  creaks. Friends are heard by how they move: creeping is hardly heard, running carries far. Each enemy has a tread of its own:
  a Hollow drags its feet, bones click, claws scrape and the Barrow Knight clanks. The Wraith floats, and makes none.
- **Walls muffle.** A sound behind a wall or a closed door is dull and quieter, and clears as you round the corner.

### Fixed

- The Voices slider now changes every enemy cry, not only the last one.

### Technical

- `sounds.py` makes the recordings from public-domain sources. What enemies can hear is unchanged.

## [0.13.5] - 2026-12-23

### Added

- **First-time hints.** One short line appears the first time something matters: bleeding, an empty gun, a caged captive, a dark
  shrine, the stairs, an exit, better-made gear, a waiting reward and more, 15 in all. Each shows once for each save, never in
  a fight unless it helps there, and never about something you can't see. Saves already played skip the earliest ones. In co-op
  each player has their own. They can be turned off in Settings.

### Technical

- Save version 9 keeps which hints have been shown. `-deepfallPart music` records the game's own output for measuring, and
  `-deepfallPart hints` pictures every hint. `-deepfallMusicSync` compares two players' music.

## [0.13.4] - 2026-12-23

### Added

- **Each place has a sound of its own.** Draughts, distant chains and settling stone in the Dungeon; dripping, lapping water and a
  far-off bell in the Cathedral; wind, creaking timber and falling stone in the Fortress. Nothing imitates a step, a voice or
  a door, so real warnings can be trusted.
- **Rooms echo by their size.** Great halls ring, and small rooms and passages sound close.
- **Now and then everything falls silent** for a few seconds. It never means anything.

## [0.13.3] - 2026-12-23

### Added

- **Music for fights that builds with the danger.** One to three enemies bring a low heartbeat; a crowd of four or more, an ambush or an elite
  brings drums. It starts only once an enemy has seen someone, so it never gives an ambush away, and dies away about six
  seconds after the last one falls. The drums, heartbeat and strings were made for this game.
- **The Carrion Abbot has a piece of his own,** muffled at first, which opens out when he is enraged.
- **In co-op, ambushes, elites and the boss are heard by everyone in or near the fight.** Smaller fights follow what is near you.
- **While you are down, the music is muffled,** as if through water.

## [0.13.2] - 2026-12-23

### Added

- **Music in the hub and in all three places.** The hub has two pieces that take turns. Below, it is mostly quiet: a place's own
  piece drifts in as you reach a floor and again after several quiet minutes, never in a fight.
- **A Music slider** in the sound settings, and everyone whose recordings are used on the credits page.

### Technical

- `MusicDirector` plays it and `MusicRules` decides what and when. Pieces are streamed, so starting one never holds up a frame.
  `Game/ArtSource/music.py` makes every file from the original recordings.

## [0.13.1] - 2026-12-23

### Changed

- **Enemies' eyes are small round embers** set deep in their sockets, with a soft glow, in place of little grey-green blocks.
  They burn low while an enemy is calm and bright once it has seen someone. Amber for the dead, a sickly green for the
  drowned and teal for the Wraith. They still flare red before a blow.
- **The Drowned Hollow** has colder, paler skin.

## [0.12.13] - 2026-12-23

### Added

- **Coffins and burial urns have models of their own.** They were plain boxes.
- **A fault finder for artwork** (`LookFaults`) and a photo tour of the real build (`look.ps1`, `LookTour`), so faults like these are
  found by measuring.

### Fixed

- **Strongboxes were giant grey shapes that filled part of a room,** and the lids of strongboxes and chests were invisible.
  A broken point in the lid spoilt the model's size. A model with such a point is now refused.
- **Every round doorway was missing a stone** where its arch meets the wall, for the same reason.
- **Walls, floors and steps had black notches** at the corner of almost every stone.
- **Walls below floor level had no stones,** only a stretched smear: pits, sunken rooms and the stairs in them.
- **Doorways flickered.** The arch lay exactly on the wall's surface, and on the arch of the next room.
- **You could see through barrels,** both from above and when tipped over.
- **Bridges had no underside,** and there was a gap under the edge of every raised floor.
- **Railings, cages, stairwell kerbs, bunks and patches of mud** no longer flicker where two pieces met in the same place.
- **Cracks in the vaulted ceilings** no longer show black.
- **Ambush gates and the way out** were plain slabs. The gate is now a barred portcullis, and the exit has a stone rim.
- **Statues** no longer stand on two plinths set at different angles.

## [0.12.12] - 2026-12-23

### Added

- **A credits page** (Esc, Settings, Credits) names the makers of every typeface and sound that isn't ours.
- **One playtest sheet for everything since 0.10.4:** `Tests/Playtest_0.12.13.md`.

### Changed

- **A last pass over colour and light:** candles by the traders so you can see their faces, older-looking gold, deeper portal
  colours, and darker moss in the Fortress.

### Fixed

- **Enemies can follow you out of the Collapsed Bridge and Fallen Tower.** A crate stood in front of one doorway in each; players could
  squeeze past it, but enemies couldn't.

## [0.12.11] - 2026-12-23

### Added

- **The hideout's seven people have bodies of their own,** in place of the box figures: Hild, Bram, Odo, Maud, Fenn, Captain Vey
  and Ansel. They breathe, get on with their work, and stop to look at you when you come near. Captives below are the same people.

### Changed

- **The hideout matches the rest of the game:** slate roofs, painted stone on the well, steps and pillars, carved mourners, real
  flames, worn cloth and duller, older metal.
- **Portals turn with slow, swirling light** instead of showing a flat panel.
- **Trophies are the foes' own heads and helms.** Armour stands wear armour from the game.

### Fixed

- The cavern behind the hideout and the Fortress could have hidden everything more than 3 metres away in a later build.

## [0.12.10] - 2026-12-23

### Changed

- **The Forgotten Fortress is rebuilt in our own style,** with the same rooms and routes: broken wall tops and battlements,
  rough timber props, heaped rubble, torn banners, hanging roots, moss, mud and puddles.
- **It is colder and poorer than the other places.** Its stone and light are blue-grey, and its fires are smaller and dimmer.

## [0.12.9] - 2026-12-23

### Changed

- **The Sunken Cathedral is rebuilt in our own style,** with the same rooms and routes: pointed stone windows with teal glass,
  hooded mourning statues, carved tombs, pews and altars, and long teal banners.
- **Water looks like water.** It is clearer, with ripples that drift and catch the light. Depth and slowing are unchanged.

## [0.12.8] - 2026-12-23

### Changed

- **The Dungeon has real stonework.** Walls are courses of cut stone, floors are worn flagstones, ceilings are vaulted with
  ribs, and doorways are ringed with cut stone. The rooms are the same size and shape, with the same cover and routes.
- **All furniture and clutter is our own:** 89 pieces, from torches, tables and chests to books, bottles and bones.
- **Warm fire against cool stone.** Torches light more of a room and flicker. The dark between them is a dim, cool blue
  rather than black, so enemies, loot and doors can still be made out. The unexplained lights on ceilings are gone.
- **Colour grading:** bright flames glow a little instead of turning flat white.
- Bare walls and corners now have banners, shackles, bone heaps and rubble, and iron cages hang overhead. None of it is solid.
- Rooms that can turn up in any place take on the stone of the place they are in.

### Technical

- No model from a store pack is used any more. Our models, item pictures and their list now live in `Assets/_Project/Made`,
  which is in Git, so the game no longer needs any pack to look right. Twelve recorded sounds still come from packs.
- Blocks are carved in the editor into binary meshes (`Models/Places/Stonework.asset`).

## [0.12.7] - 2026-12-23

### Changed

- The last four enemies have bodies of our own, so nothing you fight comes from a store pack any more. How they fight has not changed.
  - **Tunnel Hound:** a war dog, long dead and still in its iron, half its ribs bare. It trots and bounds on proper dog's legs.
  - **Bloated Crawler:** a corpse swollen until its back has split, dragging itself on four long arms.
  - **Mimic:** gums, teeth and a long tongue inside the chest, and arms that reach out over the lid once it wakes. Asleep, it still looks like a chest with one tooth showing.
  - **Wraith:** a drowned mourner: a skull in a deep hood, a ragged robe with nothing in it, and long bony hands.

## [0.12.6] - 2026-12-23


### Changed

- The three great foes have bodies of our own. How they fight, and how hard they are to kill, has not changed.
  - **Grave Warden:** a towering, horned dead guardian in rotting grave cloth, with old iron on its shoulders and the skulls of those it buried at its belt.
  - **Barrow Knight:** rusted plate over bare bone, one arm stripped, and a helm broken open on the skull inside. Its shield still breaks and is still thrown away.
  - **Carrion Abbot:** tall and gaunt in a mitre and red vestments, with wide sleeves, a stole, and the bell he calls the dead by.

## [0.12.5] - 2026-12-23

### Changed

- The Hollows and Brigands have bodies of our own, in the same painted style as the weapons and people. Nothing about how they fight has changed.
  - **Hollow:** a long-dead man in half-rotted clothes, one boot lost, ribs showing through an old wound.
  - **Ravenous Hollow:** starved and long-limbed, with claws and a gaping mouth.
  - **Drowned Hollow:** swollen, pale and hung with weed.
  - **Hulking Hollow:** broad and hunched, in belts, wrist irons and an iron collar.
  - **Brigand:** tricorne, long red coat, powder charges and a scarf over the face.
  - **Brigand Cutthroat:** hooded and masked, with knives across the chest.
- Each sort of Hollow now differs in build, not only in size and colour, so you can tell them apart by outline.
- Enemies close their fists round what they carry more naturally.
- The glow under dropped loot is softer.


## [0.12.4] - 2026-12-23

Loot in the new style.

### Changed

- **Every small item is a new model of our own:** potions, relics, coins, keepsakes, books, charts, materials and supplies. They have painted metal, leather, cloth and glass, to match the weapons and armour.
- **A soft pool of colour under loot** shows its rarity. It replaces the coloured light, which tinted everything nearby and hid what things looked like.
- **New inventory pictures for everything,** taken from the new models.
- **Items no longer use any store art.**

### Added

- **A style guide** (`Docs/Art/STYLE_GUIDE.md`) for everything made from now on.

## [0.12.3] - 2026-12-23

People, clothes and armour of our own.

### Added

- **Five characters to choose from:** the Veteran, the Sellsword, the Exile, the Outcast and the Huntress. Choose at the board of records in the hub. Your choice is saved in each slot, and friends see it, also when you fall. It changes looks only.
- **The Huntress has a build of her own,** and all clothes and armour are cut to fit her.
- **Ragged clothes for anyone with no armour:** a torn shirt, short breeches and forearm wraps.

### Changed

- **All 17 pieces of armour are our own models** in the painted style. Each has its own shape instead of sharing one with others, and rarity shows in its fittings.
- **Armour shows its grade,** from rusty to polished, on you and on friends. Everyone in a group needs this version.
- **The character art pack is no longer used.** Bodies, faces, hands, clothes and armour are all made in the project.

## [0.12.2] - 2026-12-23

Every weapon in the new style.

### Changed

- **All 21 weapons have a painted model of their own.** Many used to share one shape in different tints. Length, grip, muzzle, damage and swings are unchanged.
- **Rarity shows on the weapon:** plain iron and cord, then brass and leather, then silver or brass fittings and engraving, then dark steel with gold and a gem. Requiem, Ashfall and Garrison's Word keep a look of their own.
- **Grades show on every weapon, and friends see them.** Plain is rusty and scratched; Exquisite is polished. Dropped weapons and the weapon rack show grades too. Everyone in a group needs this version.
- **Throwables are repainted:** knives, axes, spears, rocks, bottles, bombs and holy water.
- **Enemies carry matching weapons:** the Hollows' swords and axes, Brigand pistols and long knives, the Grave Warden's greatsword, the Barrow Knight's sword and shield, and the Carrion Abbot's staff. Their reach is unchanged.
- **Weapons in your hands no longer depend on the art packs:** they are now made in the project itself.

### Fixed

- **No black line at the wrist** when your hand bends sharply with bare forearms, as in the Dagger's guard.

## [0.12.1] - 2026-12-23

A sample of the new art style, for the owner to judge before it goes further.

### Changed

- **Hands** have shaped fingers and muted, grimy skin, in place of flat orange blocks. With no gloves on, strips of worn linen wrap your forearms. Friends see the same.
- **The Cutlass and Flintlock Pistol are new models** with painted surfaces: dark steel, walnut, leather and aged brass, with bright worn edges. Length, grip, muzzle and swings are unchanged.
- **Grades show on those two weapons in your own hands:** a plain one is rusty and scratched, and an Exquisite one is polished. Friends will see grades from the next version.

## [0.12.0] - 2026-12-23

Smoother motion.

### Added

- **A smoothness meter for testing:** it records frame times, joints that jump in a single frame, and uneven steps.

### Fixed

- **Hands and held weapons keep their shape and colour.** Your lantern hung beside your left hand and burnt it out to yellow. It now sits over your shoulder and lights both hands evenly.
- **Enemy feet roll down after the heel lands.** They used to snap flat by about 14 degrees on every stride.
- **Enemies settle into new poses.** Rising from the floor, letting go of a weapon or starting to reload could move an arm or leg all at once. Joints now blend across in about a tenth of a second. Attack timing and where blows land are unchanged.
- **Players' hips and legs ease round** when stepping sideways turns into stepping back, or when a blow shoves you.
- **Charges and pounces gather speed and pull up,** where they used to start and stop dead. The distance and time are the same.
- **No hitch at the first gunshot, or any other first sound.** Recordings were unpacked in the middle of the frame that first played them. They are now unpacked in the background as the game starts.

## [0.11.9] - 2026-12-23

Make it yours.

### Added

- **Decorations.** A table on the plaza lets you dress each area you have opened: something by the door, a rug and the lights, or standards at the Training Ground.
- **The plaza** has three places of its own: over the well, the paving round it, and lines of lanterns or pennants overhead.
- **Twenty-four styles**, such as Stone Sentinels, Glowcap Planters, the Everflame and the Drowned Bell. Buy one once with coin and a little wood or cloth, then use it anywhere it fits and change it freely.
- Decorations are looks only. In a group, everyone sees the host's.

## [0.11.8] - 2026-12-23

What happened down there.

### Added

- **The Library**, with Ansel the Scholar at his desk among real shelves of books.
- **Three stories**, each told in three parts over several expeditions: the First Expedition, the Drowned Choir and the Last Garrison. Each level of the Library opens one.
- **Three rewards found nowhere else:** the Surveyor's Lantern marks the exit room on your map as you arrive. Requiem is a cutlass that does double damage to the undead. The Garrison's Word is a musket that hits harder and loads faster.
- What Ansel asks for is hidden in chests in the right place, on any expedition that goes there.

### Changed

- Stories show in the quest list on screen, but don't take up places on the quest board.
- In a group, what your own quest needs now stays in the chest for you when a friend's game is hosting.

## [0.11.7] - 2026-12-23

Practice that costs you nothing.

### Added

- **Dummies and a ring** at the Training Ground. Practise on the dummies, which show your damage, or call a bout at the board.
- **Sparring** with foes you have already beaten: Hollow, Brigand, Tunnel Hound, Bloated Crawler, Grave Warden, Barrow Knight and the Carrion Abbot. Better training grounds allow tougher foes.
- **Nothing is lost or gained.** Your gear, ammunition, wear and health are put aside as you step in and given back as you leave, yield or win. There is no loot, coin or credit.
- In a group, everyone in the hub sees the same bout and can join in. Anyone outside the ring can't be hurt.

## [0.11.6] - 2026-12-23

Somewhere to hang what you have beaten.

### Added

- **The Trophy Hall.** Restore it once you have earned your first trophy. Six foes have one: the Carrion Abbot, Grave Warden, Barrow Knight, Mimic, Wraith and Tunnel Hound. Beat one and escape alive, and its trophy goes up by itself.
- **Three feats** have a trophy too: your deepest floor in the endless descent, gold brought home, and escapes with a full group.
- **Bronze, silver and gold.** Trophies improve as you beat a foe more often or go further.
- **A weapon rack** for up to three of your own weapons, one for each level of the hall. A weapon on show is out of your stash until you take it down.
- In a group, everyone sees the host's trophies and rack.

### Changed

- Older saves are credited for the bosses and Wardens they have already beaten.

## [0.11.5] - 2026-12-23

Buildings that grow with you.

### Added

- **Three looks for every area.** At level 1 it is patched up with boards, props and canvas. At level 2 it is a proper workshop with banners, lamps and sound beams. At level 3 it is grand, with a spire over the door, gilding, carpet and a chandelier.
- **The training ground** grows the same way: straw and stakes, then banners and racks, then fires on the walls and spires at the gate.

### Changed

- One upgrade now improves an area's station, its trader's stock and the building together.

## [0.11.4] - 2026-12-23

Better gear to find, and a reason to push further.

### Added

- **Grades.** Weapons and armour can be found Fine (8% stronger, from danger 3), Superior (16%, from danger 5) or Exquisite (25%, from danger 8). The grade shows in the name, the tooltip and the price, and adds to what the smiths can do.
- **Eight Epic pieces**, found from danger 5: the Reaver's Cutlass, Widow's Dagger, Siegebreaker War Hammer, Marksman's Musket, Templar Helm, Templar Plate, Shadowed Hood and Shadowed Coat.
- **The chest of spoils** beside your stash. Go down at least one floor and escape alive, and you choose one of three rewards suited to the danger you reached. In a group, everyone has their own.

### Changed

- **Loot follows danger.** Common gear gives way to Rare and Epic gear as danger rises. Bandages, ammunition and materials are as easy to find as before.
- **Armour can now stop up to 70% of a blow**, up from 60%.
- The Hallowed War Hammer can no longer be bought. It has to be found, from danger 5.
- The Abbot's and elites' best gear also waits for danger 5.

## [0.11.3] - 2026-12-23

Ten danger levels, four expeditions, and more to work towards below.

### Added

- **Danger now goes from 1 to 10.** From 4 upwards enemies grow tougher: up to 60% more health and 40% more damage at 10. They notice you sooner, and special kinds, relics and traps become more common. Danger 1 to 3 plays as before.
- **The Abyss**, a fourth expedition, from danger 6 to 10.
- **Expeditions have ceilings.** The Shallows run from danger 1 to 3, the Deep from 3 to 6, the Abyss from 6 to 10, and the Endless Descent from 1 to 10.
- **Portals to earn and mend.** Finish the Shallows to be able to mend the portal to the Deep, and the Deep for the Abyss and the Endless Descent.
- **Choose your starting danger** at each portal.
- **Dark shrines** on some floors. Waking one raises danger by one, brings more enemies, and improves every chest and crate nobody has opened yet.

### Changed

- **Danger no longer rises with time.** It rises by one with each floor, and with shrines, so you can explore at your own pace.
- Old saves keep the Shallows, the Deep and the Endless Descent open. Everyone must earn the Abyss.
- The plaza is lit from above.

## [0.11.2] - 2026-12-23

The hub starts nearly empty, and you bring it back to life.

### Added

- **People to find.** The blacksmith, the trainer, the alchemist and the scholar are held in cages in the dungeon, one at a time. Break the lock, get home alive, and they come to the hub. They are likely on any floor deep enough, and certain by your third expedition that reaches one. Everyone in the group who gets home is credited.
- **Areas to restore.** Each area has a sign that says what it is, what restoring or upgrading it costs, and what that brings.
- **A medic and an alchemist** with goods, quests and reputation of their own.
- The merchant sells simple weapons, armour and the means to mend them until you have a smithy.

### Changed

- **A new save starts with the merchant and the medic only.** Old saves keep every trader open, and the better of their forge and armour bench.
- **One level for each area** now covers its stations and its traders' stock, instead of a level for each station.
- Requests only come from people you have met.
- In a group, the host's hub decides which areas are open. You use them at your own level, or the first if you have yet to open them yourself.
- The plaza and its buildings are brighter.

## [0.11.1] - 2026-12-23

### Changed

- **A new hub: the plaza.** The hall has become a round plaza on a rock in a great cavern, following the owner's concept art. The fire, stash, boards and portals stand round a glowing well, with eight areas round the edge: the Merchant, Smithy, Crafting Wing, Medical Wing and Training Ground, and the ruins of the Library, Trophy Hall and Garden.
- The medical and alchemy stations each have a building of their own.
- A fourth portal stands dark and broken, for the Abyss.

## [0.10.4] - 2026-12-23

Your own body: arms that behave when you look down, and a figure that shows exactly what you wear.

### Changed
- **An empty slot now looks empty.** With nothing equipped you are bare but for short breeches: on a new save, on the inventory screen, looking down, and to friends. Each piece of armour covers its own part. Before, empty slots showed plain clothes.
- The Padded Jerkin and Leather Gloves have looks of their own, so the lighter pieces no longer look like steel. Their pictures, and the pieces on the ground, match.
- Playing alone, the sash and armbands only appear with chest armour. In a group everyone keeps them, to tell friends apart.

### Fixed
- **Arms twisting when looking down or up.** The hands went with the view but the shoulders and elbows stayed with the body, which wrung the arms round by 70 to 130 degrees. The whole arm now goes with the view.
- A long gun no longer sinks into your chest when you look straight down.

## [0.10.3] - 2026-12-23

The hideout, part three: the room. Everyone in a group needs this version.

### Added
- **Two new bays** open off the ends of the hall: the smithy to the east, for the blacksmith and the armourer, and the still-room to the west, for the medical and alchemy stations.
- **Stations change with every level.** The forge gains a hood, chimney and bellows, then a weapon rack and a hotter fire. The armourer gains a stand of armour each time. The medical station gains a cot, then a stocked shelf. The alchemy station gains a shelf, then a great cauldron.
- **A proper anvil** in place of the blacksmith's table.
- **In a group, everyone sees the host's hideout.** Each player still uses their own levels, stash and unlocks, and the station menus say so.

### Changed
- The merchant is now by the east wall, north of the smithy. The stash is in the south-west corner.

## [0.10.2] - 2026-12-23

The hideout, part two: the medical and alchemy stations. Everyone in a group needs this version.

### Added
- **The medical and alchemy stations** stand between the stash and the trainer. Both are broken at first: repair them with a little coin, Blackwood and everyday finds, then upgrade them to level 3.
- **Medical station:** bandages, then Health Potions, then the new Strong Potion.
- **Alchemy station:** firebombs, then holy water and smoke bombs, then powder grenades.
- **The Strong Potion** heals 110 and stops bleeding. It can only be made, never found or bought.

## [0.10.1] - 2026-12-23

The hideout, part one: stations you can upgrade. Everyone in a group needs this version.

### Added
- **The forge and the armour bench have three levels.** Each upgrade costs coin and materials, and the bench shows what you still need. Both start at level 1, with everything they did before.
- **New recipes.** Forge: throwing knives and whetstones at level 2, a War Hammer at level 3. Armour bench: armour patches at level 2, a Mail Shirt at level 3. Gear made this way starts in perfect condition.
- **Four materials.** Blackwood from chests, for building; Bitterroot, mostly in the Sunken Cathedral; Saltpetre, mostly in the Forgotten Fortress and on Brigands; Grave Dust from Hollows, Wraiths and elites. All but Blackwood are mainly for the medical and alchemy stations, which come next.
- Some quests now pay in materials as well as coin.

### Changed
- Cloth is worth 13 copper instead of 8, so that making bandages to sell no longer earns money.
- At the benches, repairs come first and recipes below them.

## [0.9.2] - 2026-12-23

The Wraith. Everyone in a group needs this version.

### Added
- **The Wraith** haunts the Sunken Cathedral from danger 2, usually alone. It drifts through walls, and blows and shots pass straight through it.
- It takes shape for about a second as it strikes, and that is when to hit it. A perfect block keeps it solid for longer. Fire and holy water harm it at any time.
- It wails when it notices you and glows brighter before it strikes. It never strikes from inside a wall, and gives up if you go far from its haunt.


## [0.9.1] - 2026-12-23

The Mimic. Everyone in a group needs this version.

### Added
- **The Mimic.** Below the first floor, one chest may not be a chest. Open it and it bites for a third of your health (less in good armour) and holds you for up to two seconds. Pull free by pressing Interact or Jump again and again, or have a friend strike it. Then it fights. Look closely: its lid breathes, and one tooth shows. Strike a chest you don't trust, and a Mimic wakes without its bite.
- It holds what the chest would have, and more. There is never more than one on a floor, and always a real chest as well.
- In a group, the host decides who opened it first, and everyone sees who it caught.

## [0.8.14] - 2026-12-22

The Forgotten Fortress, part two. Everyone in a group needs this version, as Fortress floors are different.

### Added
- **Loose masonry.** Stones hang over some spots in the Fortress. Walk beneath, or fire a gun nearby, and they creak and pour dust for a second before they fall. They hurt whoever is under them, enemies too, so they can be used. Everyone in the group sees the same fall.
- **Six more Fortress rooms:** the Broken Battlements, the Collapsed Bridge, the Flooded Undercroft, the Fallen Tower, the Barracks and the Sally Passage.

### Changed
- **Brigands hold the Fortress more often:** about half of its floors, from danger 2, instead of a third.

## [0.8.13] - 2026-12-22

A pistol in each hand. Everyone in a group needs this version.

### Added
- **Two pistols at once.** Put a flintlock pistol in each weapon slot and you hold both. Left click fires the left one (slot 1), right click the right one (slot 2). With both out you can't aim or block.
- **Q** goes between both and one, so you can still take aim. **1** or **2** takes up that pistol alone.
- **One long reload for the pair.** Hold R: one is put away while you load the other, then they change over. It takes about two and a half times as long as loading one. Being hit stops it, but a pistol already loaded stays loaded.
- Friends see both pistols, which one fires, and which is being loaded.

### Changed
- A gun put away part way through a reload remembers the steps it had finished, and the powder and shot already used.

## [0.8.12] - 2026-12-22

Floors that mix tight rooms with great halls. Everyone in a group needs this version, as the same seed now gives a different floor.

### Added
- **Six small fighting rooms,** two for each place: the Guardroom and the Ossuary, the Side Chapel and the Baptistery, the Broken Guardhouse and the Kennels.

### Changed
- **Each floor is made from its own set of designs,** drawn from the seed, instead of any of them. Two floors of the same place now differ in what they're made of, not only in the order.
- **Large rooms are spaced out.** After a great hall comes something smaller, wherever it fits.

## [0.8.11] - 2026-12-22

A map that fills in as the group explores.

### Added
- **A small map in the corner,** which turns with you. It shows only rooms somebody in your group has been in, with gold marks on the doorways nobody has gone through.
- **The whole floor on M.** You can keep walking while it's open, so take care.
- Once found, the way out, the stairs and the boss's chamber are marked. Friends and pings show in their colours. Enemies are never shown, and a secret room gives nothing away until someone is inside it.
- Settings, Gameplay: hide the corner map, or make it small, medium or large.

### Changed
- Score awards appear beside the corner map.

## [0.8.10] - 2026-12-22

Three saves, a stash with room for weapons, and traders whose goods change.

### Added
- **Three save slots.** Choose one after the welcome, each showing its money, deepest floor, expeditions and when it was last played. Each has its own stash, gear, upgrades, quests, reputation, capes and records; settings are shared. Your save so far is slot 1. The hub's pause menu has Change save slot (not while in a co-op group). Deleting asks first.
- **A weapons tab in the stash,** as large as the items tab, and grown by the same Storage training. Weapons already in your stash move there by themselves; any that don't fit stay among the items. Shift + right-click, Stash all and dropping something on the wrong tab all send it to the right one.
- **Traders' goods change after every expedition.** Everyday supplies are always there. The rest is drawn by chance, and stays the same if you restart the game.
- **Reputation improves the goods:** each level adds one more kind, makes fine ones likelier, and lets new things appear, with at least one you have earned always in.
- Traders can now offer things they never did: throwing axes, hunting spears, war hammers, named weapons, a whetstone, a cleaning kit, armour patches, a Bone Charm and a Cat's-eye Stone.

### Changed
- What a trader has sold you no longer reappears when the game is restarted.
- Trader counters are larger, to hold more.

### Fixed
- An empty save no longer picks up a copy of a save from before 0.2.8.

## [0.8.9] - 2026-12-22

Fixes from the 0.8.7 playtest. Everyone in a group needs this version.

### Fixed
- **Groups can take the stairs down.** The game was counting players at the corner of the room instead of at the stairs, so it always said nobody was there.
- **Danger is the same on every screen.** A joined player's timer never followed the host's; now it counts with it, and the level is put right every few seconds if a message is missed. Danger also keeps rising if the host has fallen and the others play on.
- **Log fires are shared.** Lit by one player, a fire burns for everyone, heals whoever stands by it, and is used up together.
- **Brigands give both warnings in every player's game.** The second was only heard by the host.
- **Pushed through walls:** an enemy pressed into a player now gives way, and a player forced past a wall or floor is put back where they last stood. (The original fault never appeared in testing, so please say if it happens again.)
- **Flickering floors** on balconies and round sunken floors.

### Changed
- Log fires have proper flames, and crackle.
- A Brigand about to fire makes a new, sharper sound: two hard clicks and a ring of steel. Drawing the hammer back as he takes aim sounds as before.
- Fire vents are about half as loud, and heard from less far away.

## [0.8.8] - 2026-12-22


The Forgotten Fortress, part one: a second place to go down into.

### Added
- **The Forgotten Fortress:** a stronghold fallen to ruin at the bottom of a great cavern, with mud, moss, standing water, leaning timbers and heaps of fallen stone. Its yards have no ceiling; the cavern and the broken towers of the rest of the fortress show above the walls.
- **Six rooms:** the start, the exit, a forgotten cell, a storeroom, the Fallen Passage, and the Ruined Courtyard with a wall-walk above it.
- **Two routes:** after the dungeon, an expedition goes on to either the Sunken Cathedral or the Fortress, chosen by the first floor's seed. Everyone in a group goes the same way. An endless descent visits one, then the other.
- Rubble, roots, rags and seeping walls take the place of most furniture in the Fortress, and differ from run to run.
- Water drips from the roof into puddles.

## [0.8.7] - 2026-12-22

A build to playtest, covering everything since 0.7.0.

### Added
- **One playtest sheet** for 0.7.1 to 0.8.7 (`Tests/Playtest_0.8.7.md`): 18 checks, alone and then together, in place of ten separate checklists.

### Checked
- The two-player check showed one enemy with less health on the joining player's screen for a moment. It is their own hit, shown at once and counted by the host a moment later, as intended. The check now allows for exactly that and nothing else.

## [0.8.6] - 2026-12-22

Weapons held properly by every armed enemy, and more corridors and treasure rooms.

### Added
- **Four corridor designs:** the Rotunda and Long Passage in the dungeon, and the Mourners' Crossing and Flooded Passage in the Sunken Cathedral.
- **Four treasure rooms:** the Strongroom and Counting Room in the dungeon, and the Reliquary and Drowned Treasury in the Sunken Cathedral. Each place now has three of each kind instead of one.

### Changed
- **Armed enemies stand ready:** blade angled up at you and hand held low in front of them, after the guards in old fencing books. Before a cut from the side, the blade goes up by the shoulder first.
- The Grave Warden holds its greatsword in both hands, letting go with one when a wide swing carries the hilt out of reach. The Carrion Abbot carries his staff upright.
- The Grave Warden carries a proper greatsword, and the Carrion Abbot's crozier has a curled crook with the censer burning inside it. Where and when their blows land is unchanged.

### Fixed
- Enemies' hands now turn with their weapon and close round it, fingers and thumb, through every swing. Before, the hand kept its own angle and the weapon hung off the wrist, pointing at the floor.
- Brigands hold their pistol by its grip instead of by the end.
- The Grave Warden's crossguard was set across the flat of the blade instead of in line with its edges.
- Furniture: things on a bench sit on its seat instead of floating level with its back, and the kitchen has a real cauldron instead of an empty stand.

## [0.8.5] - 2026-12-22

Variety: floors that differ more from one another, all from the seed.

### Added
- **Turned rooms.** Any room can be turned a quarter, a half or three quarters round, so the same design is entered from a different side.
- **Furniture** in 12 arrangements and six themes (library, armoury, kitchen, stores, crypt and camp). Each room rolls a theme and what stands where.
- **Fire vents** that hiss and glow, then burn, and **spike plates**, in ordinary rooms and corridors. More likely as danger rises.
- **Four sorts of enemy**, which count for the same quests as the usual kind:
  - Ravenous Hollow: frail and fast.
  - Hulking Hollow: big, slow, hard to stagger and hits hard. From danger 2.
  - Drowned Hollow: tough, poor sight, but senses you close by. Sunken Cathedral only.
  - Brigand Cutthroat: a long knife that can cause bleeding, and no pistol.
- A floor can have a second trap room, of a different design.

### Changed
- A room design already on the floor is far less likely to be picked again. Treasure rooms and corridors still repeat, as each place has one design of each.

### Fixed
- A body lying on a cracked slab or a grate now falls with it, instead of hanging in the air with its loot.
- A craft that doesn't fit in your stash or backpack no longer leaves part of the result behind for free.

## [0.8.4] - 2026-12-22

New dangers, and one shared world in co-op.

### Added
- **Cracked floors** that groan and shake, then fall away for good. Enemies and items on them fall too.
- **Floor grates** that drop open, **blades** across a walkway and a **dart wall** over a drop.
- **A caged chest**, opened by a lever on a guarded balcony. Once raised, the gate stays up.
- Three rooms: the blade walk, the cracked hall and the gate house.

### Changed
- Larger floors: 5 to 8 rooms on the main route (was 4 to 6), 2 to 4 side branches (was 1 to 3), and more loops between rooms. Trap rooms are more common.
- The Cathedral's statues and great bell are easier to see.

### Fixed
- **Co-op: traps now happen for everyone at once.** Each player's game used to run its own plates and blades, so they could differ. A plate, falling floor, grate or gate is now shared, and blades swing to one clock.
- **Co-op: you see your friends and enemies being hit.** A struck friend shows blood, or clangs if blocking, and leaves a trail while bleeding. Enemies struck by someone else react from the right side.

## [0.8.3] - 2026-12-22

The Sunken Cathedral.

### Added
- **A new place below the dungeon**, in teal light and mist, with statues, pointed arches, tall windows and banners. It is floors 2 and 3 of an expedition, and floors 3 to 5 of an endless descent, which then alternates between the two.
- **Eight new rooms:** the statue nave, flooded crypt, bridge crossing, bell tower, cloister, choir balcony, drowned chapel and treasure vault, plus its own start, exit and hidden reliquary.

### Changed
- Each floor is built from the rooms of one place. The boss, elite, trap and ambush rooms appear in both, lit to match.

## [0.8.2] - 2026-12-22

Fighting with height.

### Added
- **Knock enemies over edges:** stagger one beside an open drop and it goes over, is badly hurt by the fall and lies stunned. Elites and bosses keep their footing.
- **They can do it to you:** heavy blows, such as the Barrow Knight's bash and the Grave Warden's slam, push you back. A guard halves the push and a perfect block stops it.
- **Drop attacks:** strike an enemy as you drop onto it from a balcony for much more damage and a hard stagger.
- **Gunmen on balconies:** Brigands take posts up there, shoot down at you and stay put while they can see you.

### Changed
- Railings stop anyone going over, but can be seen and shot through.

## [0.8.1] - 2026-12-22

Rooms with height: the first step towards the Sunken Cathedral.

### Added
- **The gallery hall:** a tall hall with balconies round three sides and two flights of stairs, with threats above and below.
- **The broken bridge:** a walk round a flooded pit, with a bridge to a stack of stone in the middle. Its far half is broken: jump it, go back, or drop in.
- **Stairs, railings, balconies, bridges and lower levels.** Whatever you can fall into has stairs out of it.
- **Shallow water** slows you and enemies, splashes as you wade, and takes most of the harm out of a fall.

### Changed
- Enemies follow you up and down stairs, and only strike at what is on their own level. A Brigand shoots at someone above or below him instead of drawing his knife.

### Fixed
- Enemies can no longer climb onto barrels and tables.
- You can no longer revive a friend from the floor above or below them.

## [0.7.4] - 2026-12-22

A second elite, so you no longer know who waits in the chamber.

### Added
- **The Barrow Knight:** a skeleton warrior with a sword and shield, who guards the elite chamber half the time in the Grave Warden's place.
  - **His shield** stops most of a blow from the front. Get behind him, strike as he swings his sword, or block him perfectly. Shots, grenades and holy water go through it.
  - **Three heavy blows** on the shield break his guard and leave him helpless for 3 seconds, taking extra damage.
  - **He attacks** with two cuts in a row, a shield bash that eats your guard, and a charge across the room.
  - **Below 40% health** he throws the shield aside: faster and wilder, but open.
- He carries his own loot, with the same chance of an Ancient Relic, and counts under "Elites felled". The Warden's cape and quest still count Wardens only.
- A lever in the test level's arena summons him.

## [0.7.3] - 2026-12-22

A gun for close quarters, and three new things to throw.

### Added
- **Blunderbuss:** 12 pellets that can hit several enemies at once. Deadly within a few steps, feeble across a room, loud, and about 9.5 seconds to load. In chests, on the Grave Warden, and at the blacksmith once he knows you.
- **Smoke bomb:** 8 seconds of smoke that enemies can't see through. They still hear you, and notice you in arm's reach.
- **Powder grenade:** bounces, then bursts after 2.5 seconds. Breaks doors and weak walls, rings the Abbot's bell, and hurts you and your friends too.
- **Holy water:** sears and stuns the undead, and does nothing to the living. Elites and the Abbot are hurt but not stunned.
- All three are found in the dungeon. The merchant sells smoke bombs and holy water; the blacksmith sells grenades once he knows you.

### Changed
- **The musket has a model of its own**, long-barrelled with brass fittings. It used to borrow the blunderbuss's.

## [0.7.2] - 2026-12-22

The last placeholder shapes, and throws everyone can see.

### Added
- **The Bloated Crawler has a body:** a swollen corpse on four bent, clawed limbs that scuttle as it moves, with glowing boils.
- **The Brigand holds a real flintlock**, with a blade under the barrel.
- **Fallen friends lie there as themselves**, in what they wore, instead of a capsule.
- **Co-op: everyone sees throws:** firebombs, knives, axes, javelins, rocks and bottles.

### Fixed
- **Co-op: a joined player's fire did nothing to enemies**, from firebombs or from Ashfall. It burns them now.
- **Co-op: a joined player's rocks and bottles didn't distract enemies**, and their shots at the Abbot's bell didn't stun him.
- **Co-op: the fire left by the Abbot's slam** was only seen by the host.

## [0.7.1] - 2026-12-22

Tom's notes on 0.7.0, and a full settings page.

### Added
- **Settings page** in the pause menu: separate volumes for everything, effects, enemies and atmosphere; resolution, window, vertical sync, frame limit, graphics detail and field of view; and changeable keys for the main controls, with a warning when two share a key. Prompts show the key you chose.
- **Reload bar** in the middle of the screen, step by step, with the time left, and a flashing RELOAD when the gun in hand is empty.
- **Bleeding enemies** say so once and carry a drop of blood above them until it stops. Backstabs with a dagger are named too.
- **Your character on the inventory screen**, in what you are wearing. Drag to turn.
- **Healing slot:** drag a healing item onto it to choose what 3 uses.
- **Repair all equipped** at the blacksmith and armourer, and making things one, five or all at once.
- **Iron ingots from scrap** at the blacksmith: 6 for 1.
- Descriptions for the Bone Charm and twelve pieces of armour.

### Changed
- **Throwing costs stamina:** 12 a throw.
- **Torches and candles are about half as loud.**
- **Boots:** Iron-shod Boots are twice as likely in chests, and the Grave Warden can carry them.
- Switching to another window pauses the game.

### Fixed
- **Tunnel Hounds were hard to hit:** only the middle of the body counted. The whole length does now, and a melee blow also strikes what the crosshair is on, if it is within reach.
- The number on the healing slot counted every healing item, not just the one shown.

## [0.7.0] - 2026-12-22

Gathers versions 0.6.6 to 0.6.16 into one release, with no further changes to play: fixes from the fourth playtest, weightier movement, capes, animated enemies and players, first-person hands and reloads, recorded sounds, a softer screen, and one model for each item.

## [0.6.16] - 2026-12-22

### Changed
- **Item pictures match the items:** all 62 items have a new picture, in the inventory, stash, traders, hotbar, weapon panel and tooltips. Armour is pictured from the piece your character wears, guns and swords from the one in your hand, and treasure from its model in the dungeon. Clubs, daggers, hammers, throwing weapons, coins, charms, supplies and materials have simple shapes made for them, in the style of the concept art.
- **Clearer inventory:** pictures fill their squares and turn when you rotate an item. Names no longer cover them: worn items have their name underneath, and everything else shows it in its tooltip. Counts sit in the bottom right corner. Rarity is a thin coloured edge and a soft glow instead of a solid block of colour.
- **Tidier layout:** the equipment slots have a frame like the grids, titles line up with their grids, the pouch's title no longer touches the backpack, and the background is darker so text stands out.
- **One model for each item:** what you wear or hold, its picture, and what lies on the ground or flies when thrown are now the same thing. Dropped armour is the piece you were wearing, and dropped weapons are the one from your hand.
- **Clubs, daggers and hammers in hand** match their pictures instead of being plain blocks, for you and for friends in co-op. The Weighted Club, Serrated Dagger and Hallowed War Hammer each have their own look.
- **Hollows carry real weapons:** a rusted sword or an old battle axe instead of a makeshift cleaver. Their reach, speed and damage are unchanged.
- **Plated Gauntlets** now cover your hands with armoured gloves. They were a cuff round the wrist.

## [0.6.15] - 2026-12-22

### Fixed
- **The left hand swung too fast** for the speed you were moving. It now keeps time with your footsteps, one swing for every two steps, walking or sprinting.

## [0.6.14] - 2026-12-22

### Added
- **Doors** creak open, and close with a thud and a latch.
- **Coming home:** bells and a warm chord when you return safely, a low drone when you don't. A bell also tolls as you die, and extracting has a new chime.
- **Fire you can hear:** wall torches, candles and the hub's hearth burn and crackle softly when you are close.
- **The dungeon's air:** a faint draught, and water dripping somewhere out of sight.

### Changed
- **Slower reloads, to suit the hands:** flintlock pistol 7.3 seconds (was 3.9), quick-loading pistol 6.1 (was 3.2), double-barrel 9.6 (was 5.5), musket 11.1 (was 5.9). Training still shortens them. Brigands reload as before.
- **Loading view:** the gun is held further away, so the loading hand and arm cover less of the screen.

### Fixed
- **The left hand** hung in one place and flipped over while you moved and attacked. It was pinned to the view while the shoulder behind it turned. It now goes with its shoulder, swings as you walk and run, and balances each blow.

## [0.6.13] - 2026-12-22

### Added
- **Recorded sounds** (public domain recordings, trimmed and layered) in place of most generated ones:
  - **Flintlocks:** deep pistol and musket shots with an echo, and each step of a reload heard as the hands do it: powder, ramming, the pan, the lock.
  - **Melee:** blades, blunt weapons and fists each have their own swing and hit. Steel rings when it blocks. Skeletons crack rather than squelch.
- **Enemy voices:** the Hollow, Brigand, Tunnel Hound, Bloated Crawler, Grave Warden and Carrion Abbot each have their own. They cry out when they notice you, attack, are hurt, hurt you, are staggered and die. Individuals differ slightly in pitch.
- **Items and menus:** items sound like what they are made of. The stash, containers, traders, coins, repairs, training and quest papers have their own sounds, and there is a dull knock when something can't be done.
- **Health lost** shows as a pale strip that drains away, and the bar jolts when you are hit.

### Changed
- **A softer in-game screen:** rounded, see-through panels. Menus and the inventory keep their framed look.
- **Health, stamina and guard** sit just above the hotbar. Health rests faint and comes up when it changes, is low or you are bleeding. Stamina and guard appear only while in use.
- **Fading:** the weapon panel, objectives and the floor, danger and score corner fade when nothing changes, and return when it does. Opening and closing the backpack brings the objectives back.
- **Swings and reloads sit higher in view.** Side-to-side swings now cut diagonally across it. Damage, speed and stamina are unchanged; what a swing hits follows its new path.

## [0.6.12] - 2026-12-22

### Changed
- **Smoother, heavier blows:** weapons gather speed, are fastest as they land, carry on past and come back, with no stops in between. Each blow itself takes about 20 to 45% longer and the recovery is shorter by the same, so attack rate, damage and stamina are unchanged.
- **Hands follow your movement:** they trail as you set off and settle as you keep going, tilt as you go sideways, and carry the weapon lower and angled when sprinting.
- **Reloading on the move:** a musket's butt rests on the floor while you stand. Walking, you pick it up, hug it in and lean it the way you are going, and the loading hand goes with it. Pistols lean too.
- **Capes** are now cloth: gathered over the shoulders, fitted to the armour underneath, folding towards the hem and swinging as you move.

### Fixed
- **Arms twisting and flipping over:** the wrist turned over whenever a blade crossed the line of the arm, and arms and legs slowly wound up the longer you played. Friends' figures had the same faults.
- **Slow closing:** after hosting or joining an online game, closing took about 12 seconds. The game now leaves the session, saves and ends at once.

## [0.6.11] - 2026-12-22

### Added
- **Your own arms and body:** arms and hands hold your weapon, wearing the gloves and armour you have on. Look down to see your chest, legs and feet walking, running, crouching and sliding.
- **Varied swings:** quick attacks in a row follow on from each other. Swords, clubs and hammers go right to left, back again, then down; the dagger thrusts and slashes both ways; fists go right, left, then a hook. A short pause starts the run again.
- **Two-handed reloads:** pistols are loaded with the left hand and the musket is stood up and loaded with the right: powder from a flask, the ball, the ramrod, the pan and the flint.
- **The left hand** steadies long weapons, balances swings and throws what you throw.
- **Friends see** which way each blow goes.

### Changed
- **Quick attacks flow:** clicking again as a blow ends goes straight into the next, rather than back to rest first.
- Damage, speed, stamina and reload times are unchanged. What a swing hits follows its new path.

## [0.6.10] - 2026-12-22

### Added
- **Animated players:** in co-op, friends are now people rather than blocks. They walk, run, sprint, crouch, jump, land, slide and dash, and lean, swing their arms and look where the player looks.
- **What they wear is what you see:** helmets, chest armour, gloves, leggings and boots show on the figure, with plain clothes where nothing is worn, and the weapon in hand. Capes hang from the shoulders.
- **What they are doing:** winding up, striking, blocking, aiming, firing, reloading, throwing, using a bandage or potion, searching a container, busy at a trader or menu, helping a friend up, and flinching when hit.
- **Down and dead:** a downed player is on hand and knees holding their side; a dead one goes limp and stays where they fell, instead of vanishing.
- **Gestures:** in co-op, hold V and move the mouse to wave, point, beckon or cheer. A quick tap waves.

### Changed
- **Player colours** are now on a sash and armbands, rather than all the clothes.

## [0.6.9] - 2026-12-22

### Added
- **Bodies that fall:** a defeated enemy goes limp from the pose it was in, carried by its own movement and the killing blow, and folds onto the floor or against a wall. A light cut drops it; a heavy swing or a shot throws it back a little. You search it where it lies.
- **Dropped weapons:** what an enemy held falls beside it. For show only: its loot is still on the body.
- **Blood and bone:** blows throw blood, or chips and dust from a Hollow's bones, the way they went, and mark the floor. "Blood" in the pause menu turns all blood off.
- **Wounded enemies** sag, limp and hold their side below about a third of their health. Their speed doesn't change.

### Changed
- **Fluid enemy movement:** hips and shoulders lead each swing, feet stay planted and step to keep up, heads stay on you while the body turns, and hounds bound when they run.
- **Every hit shows:** the part you strike jolts away from the blow.
- **Staggers stumble:** a staggered enemy reels back 1.2 to 1.5 metres (0.6 for the Grave Warden, 0.4 for the Carrion Abbot) and slams to a stop against a wall. How often they stagger, and for how long, is unchanged.
- **Heavy blows and kills** freeze a moment longer (not online) and jolt the view a little; the jolt follows "View motion".
- **The dead never block you:** players walk through corpses, looted or not.

## [0.6.8] - 2026-12-22

### Added
- **Capes:** nine capes, each earned by an achievement and giving a small bonus. Wear one at a time, chosen at the board of records, which shows each cape on a figure as you look at it. Capes are never lost and take no room. Your friends see yours in the hub and the dungeon.
- **Past deeds count** where they were already recorded: the Carrion Abbot, Grave Wardens, escapes, wealth and reputation. The Endless descent, the Deep expedition, helping friends up and full-group escapes count from this version.

### Fixed
- **Endurance training:** faster stamina recovery from the trainer was lost as soon as your equipment was put on. It now works, and heavy armour slows the trained rate.
- **Free healing:** a quest reward that enlarged your backpack also healed you fully. It no longer does.

## [0.6.7] - 2026-12-22

### Added
- **Slide:** crouch while sprinting to slide low and fast for a moment. It costs 15 stamina, can't be steered, and you can't use a melee weapon until it ends. Enemies hear it like a sprinting step.
- **Fall damage:** falls of more than about 2.5 metres hurt, more the further you fall, and slow you for a moment.
- **View and weapon motion:** a small sway in time with your footsteps, a dip when you land, a slight lean when moving sideways, a weapon that trails quick turns and drops low when sprinting. Your aim is unaffected. "View motion" in the pause menu goes from off to full.
- **Toggle sprint and toggle crouch** in the pause menu. Both are still held by default.

### Changed
- **Weightier movement:** speed builds and runs down instead of arriving at once, and a sprint takes about half a second to build from a walk. Moving sideways is 85% and backwards 70% of forward speed.
- **Crouching** eases down and up a little more slowly.

## [0.6.6] - 2026-12-22

### Fixed
- **E opening only the inventory:** a trader or container used from a little further off closed again at once, leaving the inventory open by itself. It now stays open where you opened it, and closes with the inventory when you walk away.
- **Different monsters on each player's screen:** the boss room skipped a dice roll for players who had never beaten a boss, which changed every monster chosen after it. The roll is now always made. The log also records a number for each floor's monsters, to compare between players.
- **Enemies walking through ambush gates:** shut gates now block enemies as well as players, until they lift. Reinforcements also no longer appear in a room that any player is in.
- **Two players with the same colour:** the host gives each player the lowest free colour.

### Changed
- **Leaving together:** in co-op, extracting needs everyone alive on the pad and on their feet, and the stairs need everyone near them. Any player can start either. A downed friend must be helped up first (or bleed out); dead players don't block it. The group stays together in the hub afterwards.
- **Smoother enemies for joined players:** the host sends enemy positions twice as often, and enemies carry on moving between updates.

### Added
- **Shift + right-click** moves an item straight into the open stash or container.
- **Stash all** and **Stack matching** buttons under the stash. Stash all leaves healing, repair kits, ammunition and throwables in the backpack.
- **Reputation at each trader:** their window shows the level and what the next one brings, and their name label shows the level.
- **Revive progress for the downed player:** who is helping, and how far along they are.

### Documents
- **Game Design Document v1.2:** the owner's updated GDD replaces v1.1, tidied into proper lists. Co-op is described as built (Milestone 5), section 14 reflects the project at 0.6.5, and short "Implemented" notes cover throwing weapons, animated monsters, the hotbar, hub additions, records and the interface. CLAUDE.md now points to the new section numbers (14 for priorities, 15 for development philosophy).

## [0.6.5] - 2026-12-16

### Fixed
- **Empty popup after the welcome:** pressing OK on the welcome opened a second, blank popup. The save stores "no last run" as empty text rather than nothing, and the hub took that as a result to show. A popup now needs both a title and some text, so only a real expedition result follows the welcome.

## [0.6.4] - 2026-12-16

### Added
- **Welcome popup:** when the game starts, a framed popup in the hub says "Welcome to Deepfall Alpha 0.6.4. Your feedback is appreciated, enjoy the playtest!" with an OK button (or Enter). It appears once per launch. If the last expedition's result is waiting, that popup follows when you press OK.

## [0.6.3] - 2026-12-16

The screens get one look, following the owner's concept art.

### Changed
- **One look:**
  - **Panels:** charcoal, framed in thin silver double lines with diamond studs at the corners.
  - **Text:** serif throughout. Cinzel for titles and headings, EB Garamond for everything else, in parchment, gold and grey.
  - **Scaling:** everything is sized from a 1080-line screen, so text and panels stay the same size at 1440p and 4K instead of shrinking. The hub boards, pause menu and co-op messages were fixed pixel sizes before.
- **Item tooltip:**
  - **Where:** beside the item you point at, instead of one long line at the top of the screen.
  - **What it shows:** the item's icon; its name in its rarity's colour; its kind and rarity; a table of stats; a condition bar; traits and effects in gold; flavour in italic; what it's worth; and, at the merchant, the price.
  - **On screen:** it flips sides near the screen's edges, so it stays on screen.
- **Inventory:** framed grids, slots and button, with gold titles.
- **HUD:**
  - **Bars:** health (red) and stamina (green) on a framed plate in the bottom-left corner, labelled, with the numbers centred.
  - **Hotbar:** framed slots, with the item in hand edged in gold.
  - **Interact prompt:** sits on a plate, with the key first in gold.
- **Hub boards and pause menu:** framed panels with a title, a divider and framed buttons. The co-op messages, name tags and boss bar match.
- **Version label:** in the bottom-left corner, under the bars, reading "Development Build   Alpha 0.6.3".

### Added
- **Weapon panel:** bottom right, with the weapon in hand's picture and name, and its state: loaded or empty, powder and shot, throwables, and notices.
- **Objective tracker:**
  - **Where:** top left.
  - **What it shows:** your name and what to do next: find the stairs or an exit, slay the boss to open the way, extracting, or a warning at the height of danger.
  - **In the hub:** it points to the gates.
  - **Quests:** every quest you've taken on, with its progress. It says "Completed" in green once you can hand it in, and drops off the list when you do.
- **Depth plaque:** top right, with the floor and the danger and when it rises. The score sits under it.
- **Coins in words and colour:** wherever money appears on screen it reads "4 Silver 15 Copper" instead of "4s 15c", with each coin in its own colour (gold, silver, copper), as in the owner's reference from Hunger. Coins worth nothing are left out ("1 Gold 5 Copper"). The run log keeps the short form.
- **Run result:** coming home shows a framed popup ("You've escaped", "You died", "Expedition abandoned" or "Home safe") with what happened, and an OK button.
- **Testing switch:** `-deepfallUiShots` photographs the main screens and quits, using a save of its own.

### Notes
- **Fonts:** Cinzel and EB Garamond are free fonts under the SIL Open Font Licence, included with their licences in `Resources/Fonts`.
- **Frames:** drawn in code. A UI art pack can replace them in one place, `UiTheme`.

## [0.6.2] - 2026-12-16

The Tunnel Hounds become werewolves.

### Added
- **The Tunnel Hounds are werewolves running on all fours**, with glowing eyes. The pack's werewolf stands on two legs, so it's posed in code as a beast: back pitched forward from the waist, arms walking as front legs, and head turned to face its bite.
- **Hound animation:**
  - a trot that keeps pace with the ground, each front foot moving with the opposite hind foot;
  - a breathing bob when still;
  - its head swings into the lunging bite on the game's own attack timing;
  - a flinch when hit, rearing up when staggered, and limp limbs once dead.
- **Their size is unchanged:** the hounds are as fast as before, with the same hit area and bite reach.

### Notes
- Without the Monster Pack, the hounds keep their greybox bodies.
- The Bloated Crawler is the only enemy still in greybox; nothing in the pack suits it.

## [0.6.1] - 2026-12-16

Three more monsters move: the Brigand, the Grave Warden and the Carrion Abbot.

### Added
- **The Brigand is an orc raider**, with its pistol and blade in its hand.
- **The Grave Warden is a minotaur**, about 2.25 m tall, with glowing eyes and its greatblade.
- **The Carrion Abbot is a robed skeleton mage**, grown to 2.5 m, with glowing eyes under its hat and its crozier and censer in hand.
- All three are animated in the same way as the Hollow: idle, walking and running strides paced to the ground, wind-up, strike and recovery on the game's own attack timing, a flinch when hit, a reel when staggered, and limp limbs once dead. The Brigand's arm follows its aim and reload too.
- **Each monster is sized to its enemy:** the model is scaled to the height the enemy has always had, so its reach, hit area and doorways are unchanged.

### Notes
- Without the Monster Pack, all three keep their greybox bodies.
- The Tunnel Hounds come next, as werewolves.

## [0.6.0] - 2026-12-16

The first animated monster: the Hollow is now a skeleton that moves.

### Added
- **The Hollow is a skeleton** from the Low Poly Monster Character Pack, in place of its grey boxes. Its glowing eyes sit in the skull, and it still flashes when hit and glows when it's open to a blow.
- **Animation, driven by what the Hollow is doing:**
  - a sway and a slump while it stands, a stride while it walks, and a longer, faster stride while it chases, paced so its feet keep up with the ground rather than running on the spot;
  - its head follows where it's looking;
  - on an attack, the chest draws back and the weapon arm rises on the wind-up, then turns through the strike and settles on the recovery;
  - a flinch when hit, a reel when staggered, and limp limbs once dead.
- **Attacks look as they hit:** the animation follows the same timing the game uses for blows, so the moment the blade swings through is the moment it can hit you. Blocking and dodging work exactly as before.
- **Glowing eyes in the sockets:** where the eyes go is measured from each monster's skull when it is built.
- **For the editor:** DEEPFALL > Render Monster Poses saves pictures of a monster in each pose, in `Builds/Poses`.

### Notes
- The pack stays out of Git, like the other packs. Without it, the Hollow keeps its greybox body.
- The skeleton's arms are shorter than the reach its blows are traced with, so its blade is carried in its hand at the angle the game traces it. Where it can be hit from is unchanged.
- In co-op the same animation plays on every screen, from the enemy updates the host already sends.

## [0.5.8] - 2026-12-16

### Changed
- **The version in the top-left corner now says Alpha**, for example "DEEPFALL Alpha v0.5.8", so screenshots and playtest notes show the stage of development. The run log and version number themselves are unchanged.

## [0.5.7] - 2026-12-16

Fixes and additions from the first co-op playtest.

### Fixed
- **A joined player's blows did no damage.** Since 0.5.3 their game sent each blow to the host after it had already set the damage to nothing, so only the host's blows counted. This is why enemies felt far too tough in co-op. Blows now arrive at full strength.
- **Enemy bleeding is shown to everyone:** the trail of blood under a bleeding enemy now appears on every player's screen, not only the host's.
- **Damage numbers for everyone:** every player now sees the numbers for blows anyone lands on an enemy, not only their own.
- **Teammates are heard:** your swings, gunshots, reloads and throws play where you stand for the others nearby. Gunshots carry 70 m; the rest 25 m.
- **Leaving a session** no longer throws an error from the network as it shuts down.

### Added
- **Pings:** press the middle mouse button to mark the spot under your crosshair for your teammates, in your colour, for 8 seconds. Marking an item or enemy shows its name; every mark shows how far away it is, through walls. One mark per player at a time.
- **Common items glow too**, a dim white, like the coloured glow of rarer items.

### Changed
- **Enemy health in groups:** 15% more per extra player, down from 25%, now that every player's blows count.
- **Storing joins part-filled piles:** putting something into the stash, or any other container, adds it to a part-filled pile of the same thing first, so one firebomb on top of another makes a pile of two.
- **Throws have a short wind-up:** the item leaves your hand 0.35 seconds after pressing throw, so a throw is a commitment. Starting a swing, a block or a weapon swap during the wind-up cancels it and keeps the item.

## [0.5.6] - 2026-12-16

Milestone 5, steps 5 and 6: the hub and saves, and sessions ready for testers.

### Added
- **Enemies scale with the group.** The number who set out together is fixed for the whole run. Each player beyond the first brings about a third more enemies to each room (never more than it has places for), a quarter more enemy health, and one more enemy in each wave of reinforcements. Playing alone is unchanged.
- **The party list:** everyone in the session down the left of the screen, in their own colour, with their health, or whether they are down, dead, in the hub or below.
- **A save of its own for each copy:** starting the game with `-deepfallSave NAME` uses its own save file, so two copies on one PC can test co-op without sharing a save. Each slot keeps its own run log. The automated co-op test switches now always use test saves of their own.
- **Co-op in the testers' sheet:** "How to play.txt" in the build explains hosting, joining and what is shared.

### Changed
- The hub in a session was already each player's own (stash, coin, upgrades, quests and reputation come from their own save, as since 0.5.1); this is now confirmed by its own checklist.
- Leaving: as before, the host leaving sends everyone else home with what they carry, and a joined player leaving frees anything they were searching.

## [0.5.5] - 2026-12-16

Milestone 5, step 4: shared loot, going down and watching.

### Added
- **Shared loot, first come first served.** Chests, crates, coffins, urns, sacks and enemy bodies hold the same things for everyone: the host's game keeps what is in each, and what one player takes is gone for the others. One player searches a container at a time; anyone else trying is told who is searching it. Items on the floor are shared too: whoever reaches one first gets it, and items dropped, or thrown weapons that come to rest, appear for everyone.
- **Going down.** A blow that would kill you while a friend is still on their feet on the same floor leaves you down instead: on the floor, unable to act, ignored by enemies, with 60 seconds before you bleed out. A friend who looks at you and presses E, then stays beside you for 3.5 seconds, helps you up with 30% of your health. If nobody is left standing, you die after a few seconds. Bleeding stops when you go down. Going down interrupts extracting.
- **Bodies and watching.** A player who dies on the group's floor leaves a body with the gear they carried (not the pouch), which anyone can search. The loss counts as a death as usual. They then watch the group: click to move to the next player, Enter to go home. A joined player who goes home stays in the session and meets the group in the hub. The host's game keeps the floor running while the host watches; the host going home ends the run for everyone else, who keep what they carry. With nobody left to watch, you go home.
- Other players' figures show only when they are in the same place as you (the hub, or the same floor), and lie down when they are down.

### Changed
- A joined player who dies no longer leaves the group at once, and the host dying no longer ends the run for everyone.

## [0.5.4] - 2026-12-16

Fixes and additions from playtest feedback.

### Added
- **Field repair kits**, rare finds you can use anywhere, even in the dungeon: right-click one to restore condition to your most worn equipped piece of its kind, broken ones included. A **Whetstone** mends a melee weapon (35%), a **Cleaning Kit** a firearm (40%), and **Armour Patches** a piece of armour (35%). Found in chests, and now and then in crates, on Hollows (whetstones) and on Brigands (cleaning kits). A kit with nothing to mend isn't used up.
- **The board of records** in the hub, on the south wall by the quest board: expeditions, escapes and deaths, expeditions completed, deepest floor, bosses beaten, elites felled, enemies slain, coin and loot value brought home, the richest escape, best score, quests completed and time spent below. Counting starts with this version; earlier escapes and kills aren't included in the new totals.

### Changed
- **New gear goes straight into an empty slot.** Picking up or looting a weapon, piece of armour, accessory or throwable equips it if its slot is free: the first weapon in your main slot, a second in the other. Anything else goes to the backpack as before.
- **Thrown weapons go back where they came from.** Throw your last javelin and the throwable slot is kept for javelins: picking them back up puts them straight into the slot, even if you pick up something else throwable first. Equipping something else there, or taking the slot's item off yourself, ends this.
- **The blacksmith and armourer only offer your equipped gear**, so the list is short and you know what you're paying for. Equip a weapon or put on armour to have it worked on.

### Fixed
- **The Grave Warden's lunging thrust** often did nothing: its blade is held from the right shoulder and the hit was traced along that thin line, so it missed anyone not standing exactly on it. A long lunge (the Warden's, and the Carrion Abbot's crozier thrust) is now traced down the middle of the enemy and a little thicker, and keeps turning towards you as it comes, so a sidestep still helps but standing slightly off its line doesn't. Short lunges, like a hound's bite, are unchanged.

## [0.5.3] - 2026-12-16

Fighting together (milestone 5, step 3): every player's blows now land on enemies.

### Added
- **Every player hurts enemies.** A joined player's blows and shots are passed to the host's game, which lands them on the real enemy: armour, staggered enemies taking extra, a heavy blow throwing a Bloated Crawler back, and the bonus after a perfect block all work as for the host. The damage number and hit marker show at once on your own screen; the enemy is only killed when the host's game says so, a moment later.
- **Enemies turn on whoever hurts them**, joined players included, as they already did for the host.

### Not yet
- A joined player's firebombs and fire don't hurt enemies yet; thrown weapons, swings and gunshots do.
- Points for kills go to everyone in the group, not only to whoever landed the blow.

## [0.5.2] - 2026-12-16

Into the dungeon together (milestone 5, step 2): the group sets out together and shares one dungeon.

### Added
- **Setting out together.** In a session the host chooses an expedition at the gates; everyone sees "Setting out..." count down from 5 and goes down together, each with their own gear, health and save. Other players' gates say the host chooses. While the group is away, nobody new can join ("The group is on an expedition").
- **The same dungeon.** Every player's game builds the floor from the host's seed, so the rooms, doors, containers and enemies are the same for everyone. Players start side by side.
- **The host runs the enemies.** On the host's game enemies think, chase and fight; everyone else's copies follow what the host sends ten times a second, attacks and staggers included. Enemies hunt any player, and an enemy's blow on a joined player lands on that player's own game, so blocking, perfect blocks and bleeding work as usual.
- **Shared world.** Doors opened, closed, battered or broken by anyone change for everyone, and so do cracked walls broken through. Ambush rooms and the Carrion Abbot's chamber seal and clear by the host's game. Rising danger comes from the host's clock, and reinforcements and the Abbot's risen dead appear for everyone. Brigand gunshots and the Abbot's thrown incense are seen by all.
- **Ending a floor.** When the host takes the stairs, everyone follows to the same next floor, carrying everything, wounds included; other players' stairs say the host leads the way down. When the host escapes, everyone on the pad escapes with them; anyone elsewhere is left behind, out of the group, to find their own way out.
- **When things go wrong.** A joined player who dies, gives up or escapes alone leaves the group, with the usual losses. If the host dies or gives up, everyone else comes home with everything they carried. If the host leaves the session, the others come home with their gear too.
- **Testing:** starting the host with `-deepfallCoopSetOut` sets out on the first expedition once a second player has joined.

### Changed
- The session no longer ends when you leave the hub, and players' figures go with them between the hub and the dungeon.

### Not yet
- Containers, bodies and loose items are still each player's own, so two players can both loot the same chest (step 4).
- Scores, quests and run logs are still each player's own.
- Traps fire on each player's own game for whoever steps on them.

## [0.5.1] - 2026-12-15

First steps together (milestone 5, step 1): up to four players can walk the hub together.

### Added
- **The co-op board**, between the Shallow and Deep gates. *Host a session* gives you a join code to share; friends type it in under *Join a friend* and appear in your hub. Up to four players; a fifth is turned away. Connections go through Unity's relay, so nobody needs to open ports (the game must first be linked to a Unity Cloud project: see `Docs/Technical/COOP_SETUP.md`).
- **Testing without a code:** tick *Testing* on the board to host on this PC or network, and join by address (blank for this PC). Starting the game with `-deepfallCoopHost` (this PC only) or `-deepfallCoopJoin [address]` does the same, for automated tests; `-deepfallCoopHostOnline` and `-deepfallCoopJoinCode CODE` do it through the relay with a join code.
- **Other players** appear as greybox figures in their own colour (rust, teal, ochre or violet), with their name above them. You see them walk, turn, look up and down, crouch and jump. Your own figure follows you unseen.
- **Your name** is set on the co-op board and remembered.
- **The pause menu** shows the session and its code, copies the code, and leaves or ends the session. In co-op, pausing opens the menu but the world keeps running.

### Changed
- In a session the expedition gates stay shut, saying expeditions together arrive in a later update. Leaving the session (or the host ending it) returns you to playing alone, where you are. Leaving the hub ends the session.
- Everything else in the hub (trading, the stash, training, quests, the hearth) is still each player's own, from their own save.
- If the connection to the host drops, you are told plainly ("Lost the connection to the host.") rather than shown the network's own message.

### Fixed
- **DEEPFALL > Build Windows** now appears in the editor's menu. The menu item had been attached to the wrong method, so the build could only be run from the command line.

## [0.5.0] - 2026-12-15

Groundwork for co-op (milestone 5, step 0). Nothing is networked yet, and playing alone should feel exactly the same.

### Changed
- **A list of players:** everything that looked for "the" player now asks a list of players: the ambush rooms, the Carrion Abbot's incense, the hub hearth, log piles, hit feedback, the hotbar, the container glow and where players start in the dungeon. Fires heal everyone close by; your screen only shows your own wounds and blows.
- **Enemies choose a target:** about once a second an enemy looks again at which player to go after: whoever last hurt it, if they are within 20 m, otherwise the nearest living player. It only switches when another player is clearly closer, so it won't flicker between two players standing together.
- **One game clock:** the pause menu and hit-stop now go through one game clock. Playing alone, pausing still stops the world and heavy hits still slow it; online, from 5.1, the world will keep running.
- **The expedition in its own part of the save:** where the expedition is, its danger and floor, the health and bleeding carried down the stairs, and the run's stats now sit together, apart from your own purse, stash, upgrades and reputation. Older saves are converted when they load.
- **Smaller files:** the enemy, dungeon and inventory screen code is split along its existing sections into smaller files. Nothing about how they work has changed.

## [0.4.7] - 2026-12-15

The two fixes from the post-0.4.6 review.

### Changed
- **Wounds come home with you.** You return to the hub from an extraction with the health you had, and set out on your next expedition with whatever health you have then. Rest by the hearth to recover; the message on returning reminds you when you're hurt. Bleeding still stops once you're out, and dying or abandoning a run still sends you home at full health. Training an upgrade no longer heals you.

### Fixed
- **The hub hearth had nothing to heal**, because health always reset to full on returning to the hub.
- **A badly timed crash could lose the save.** Saving deleted the old save before renaming the new one into place. Now the new save replaces the old in one step and the old one is kept as a backup; an interrupted save is finished the next time the game loads; an unreadable save falls back to the backup; and a failed save (a full disk, say) is logged instead of interrupting play.

## [0.4.6] - 2026-12-15

The mega patch: everything left over from the playtests and earlier discussions that could be built without new design calls, before work turns to multiplayer.

### Added
- **The hub's hearth:** a fire burns in the fireplace. Standing by it heals you quickly and stops bleeding, so you never set out still hurt.
- **Paper notes on the quest board:** one note for each quest on offer or taken. Taken quests show darker, a quest ready to hand in shows gold, and an empty board means there is nothing to do.
- **Throwing weapons:** Throwing Knives, Throwing Axes, Javelins and the Hunting Spear go in the throwable slot and are thrown with G. They hit for damage, staggering by weight, and drop where they land to be picked up again. Knives and javelins are sold by the blacksmith; all turn up in crates, chests and on Brigands.
- **Junk to throw:** Rocks and Empty Bottles hit lightly and break with a noise that draws enemies to look, so you can lure them away. Found in crates and on Hollows.
- **Log piles:** dry logs at some empty crate spots. Light one with E: while it burns, standing by it restores a little health (30 at most) and stops bleeding, then it falls to ash. Lighting it makes noise.
- **Burial urns and coffins:** two more kinds of container at crate spots, each with its own loot. They are greybox shapes, as the dungeon art pack has no models for them.
- **Scoring:** points for kills (tougher enemies and higher danger are worth more; elites and the Carrion Abbot most), perfect blocks, each floor deeper and getting out alive. The score shows in the top-right corner with each award popping up beneath it, and the end-of-run message and run log give the score and your best.
- **The death camera:** when you die, the view sinks towards the floor and turns to whatever killed you. It stops, faces your body and rears up with a cry, and a line on screen says so ("Hollow stands over your body").
- **Rarity glow:** anything better than common lying on the floor gives off a faint, pulsing glow in its rarity's colour.

### Changed
- **Enemies bashing doors** now visibly lunge at the door on each blow and rear back for the next, instead of standing still.
- **A Bloated Crawler thrown back by a heavy blow** skids there over a moment instead of jumping instantly.
- **Combat sounds:** hits on flesh, blocks and enemy deaths use the RPG Essentials pack's sounds when it is present; swings and the rest stay generated.
- **Ancient Relics are about a third rarer** in chests and on Brigands (30% and 15% at danger 5, from 45% and 24%), as relics were too common on Deep and Endless runs. Elite and boss drops are unchanged. To be revisited with run logs.

## [0.4.5] - 2026-12-15

The owner's picks from the third playtest's ideas.

### Fixed
- **Carrion Abbot stuck invulnerable:** shooting the Abbot from outside his chamber woke him, he followed you out, and when you went back in the chamber saw nobody inside: the doors never sealed and he stayed untouchable for the rest of the fight. Now a hit before the doors seal neither wakes nor staggers him, and if he is ever drawn out, the chamber waits and seals the moment he is back inside with you.

### Added
- **Storage upgrade:** a sixth track at the trainer. Each rank adds two rows to the hub stash (10 by 8, up to 10 by 14), for gold and Ancient Relics like the others. Items keep their places when the stash grows.
- **More containers:** crate spots now hold a sack (cloth, bandages, copper, some powder), an oil barrel (firebombs, powder, scrap) or, rarely, a strongbox (silver, rings, a chalice, potions, now and then gold) instead of the usual barrel. Roughly a quarter are sacks, one in seven an oil barrel and one in twelve a strongbox. A searched oil barrel tips over.

### Changed
- Picking a container kind uses the dungeon's seed, so the same seed gives a slightly different set of rooms' contents than before.

## [0.4.4] - 2026-12-15

Fixes and tweaks from the third playtest.

### Fixed
- **Floating on an invisible box:** a Bloated Crawler that burst left its solid corpse behind, invisible. Nothing is left now.
- **Weapons trading slots on Q:** Q (and keys 1 and 2) now bring up the other weapon without moving either: a weapon stays in the slot you put it in for the whole run.
- **Hub figures inside barrels:** the two barrels where the blacksmith and armourer stand now sit in the south corners.

### Added
- **Quick loot:** R takes everything that fits from an open container (not a trader's counter), topping up stacks you already carry.
- **Container glow:** the container you can open glows softly.
- **Health Potion:** restores 60 health and stops bleeding. Uncommon: found in chests, on Brigands and occasionally in crates, and two a visit at the merchant.
- **Cloth binds wounds:** right-click cloth to stop bleeding (it heals nothing). The armourer's bench makes a bandage from two cloth.
- **Heavy attacks are held:** let go of attack during a heavy wind-up to call it off; half its stamina comes back.
- **Crawlers thrown back:** a heavy blow throws a Bloated Crawler up to 3.5 m away from you, so if it bursts its cloud goes up away from you.
- **Empty bodies:** a searched, emptied body no longer blocks you, and disappears after a minute.

### Changed
- **Hotbar:** 1 and 2 are your primary and secondary weapons, 3 heals, and the throwable has its own box marked G, set apart.
- **Brigand:** aims for 1.4 s (was 1.1), follows you at 70° a second while aiming (was 180°), then holds still for the last 0.4 s with a bright glow and a chime, so a late sidestep dodges the shot. His knife attacks wind up slower (0.6 and 0.75 s) and he waits longer between them.
- **Knife reach:** both daggers reach a little further (blade 0.42 m, was 0.3) with a wider sweep.
- **Tunnel Hound bite:** a shorter, narrower bite (starts from 1.9 m, was 2.1).

## [0.4.3] - 2026-12-15

Milestone 4, readable fights: patrols. This completes milestone 4.

### Added
- **Patrols:** Hollows and Brigands that haven't noticed you now walk a route through their room: from their post to the middle and just inside each open doorway in turn, stopping at each point to look around. 35% patrol at danger 1, rising to 75% at danger 5.
- **Guards:** most of the rest stand at their post and turn to watch each doorway in turn, so slipping past one means timing it.
- Patrollers and guards see and hear you exactly as before. Hound packs, Bloated Crawlers, the Grave Warden and the Carrion Abbot are unchanged.

### Changed
- Hollows and Brigands no longer wander at random around their post; patrols take its place. The same seed now gives a slightly different dungeon population.

## [0.4.2] - 2026-12-15

Milestone 4, readable fights: the hotbar, plus two requests from the owner.

### Added
- **Hotbar:** four boxes along the bottom of the screen. 1 and 2 bring up your primary and secondary weapons (the one in hand is outlined in gold, and each keeps its box when you swap with Q). 3 shows your throwable and how many are left (G still throws). 4 uses a healing item from your pouch, then your backpack, and shows how many you carry. Binding a wound this way lowers your weapon for just under a second.
- **Perfect blocks leave the attacker open:** the enemy whose attack you perfectly blocked glows a pulsing pale gold, and your next blow on it does 50% more damage. The opening lasts until you strike it or for 4 seconds.
- **Blood trails:** anything bleeding (Brigands, Tunnel Hounds and you) leaves drops of blood on the floor, which fade after about half a minute. Undead don't bleed, so Hollows and the Warden leave none.

### Changed
- **Primary and secondary weapon slots:** the main weapon and sidearm slots are now called Primary and Secondary, and any weapon fits either one. The musket could only go in the main slot before, though swapping weapons still moved it to the sidearm slot.
- **Doors can be broken down:** a door takes 40 damage to break, a few blows from you or a Hollow. A hunting enemy with a closed door between it and you walks up to it and bashes it down instead of giving up, so you can't hide behind a door for long. Crawlers leave doors alone. A broken door is gone for good.
- **People in the hub:** a simple figure stands beside each trader and the trainer: Odo the Merchant, Hild the Blacksmith, Bram the Armourer and Captain Vey. Their name and trade float above them when you are near, they turn their heads to watch you, and using them opens their counter or the training menu.

## [0.4.1] - 2026-12-15

Milestone 4, readable fights: hit feedback.

### Added
- **Damage numbers:** a number floats up from whatever you hit. White is a normal hit, yellow is extra damage on a staggered, exposed enemy, and grey is damage reduced by armour.
- **Hit marker:** a brief cross at the crosshair when your swing, shot or firebomb lands.
- **Where you were hit from:** the edge of the screen flashes red on the side the hit came from, and the damage you took floats up beside your health bar.
- **Setting:** "Show damage numbers" in the pause menu turns the numbers off. It is kept between sessions.

## [0.3.10] - 2026-12-15

Fixes and small requests from the second playtest (Krelsis; `Tests/Playtest_Reports/2026-12-15_Playtest_02.md`).

### Changed
- **Looted items join stacks you already carry:** walking over loot or right-clicking it in a body or container tops up matching stacks first, wherever they are (an equipped throwable, coins in the pouch, the backpack), and only then uses free backpack space.
- **Use items straight from a body or container:** Shift + right-click a bandage or potion there to use it without moving it first.
- **Swap items by dragging one onto another:** in the backpack, the pouch or between them and an open container, if each fits where the other was (such as a bandage onto powder and shot).
- **The Carrion Abbot can only be fought locked in:** the doors now seal as soon as you are a couple of metres inside the nave (not when you reach its middle), and until then the Abbot can't be hurt, so it can no longer be worn down from the doorway.
- **Item details sit lower on the inventory screen,** clear of the screen's top edge.
- **Accessories are described as accessories** in their details (the Grave-salt Pouch said "armour").
- **Equipped items show their rarity:** each equipment slot has the same rarity-coloured border as items in the grids, and the item's name is in its rarity colour, so you can tell whether a find is an upgrade.
- **Buy back what you sold:** every trader keeps what you sell on their counter, and you can buy it back for exactly what they paid you until you next set out. Its details say so.

### Fixed
- **Gaps between walls and at doorways:** a plain stone backing now sits just behind every art wall, so seams show stone rather than the black beyond; outside corners of corridors are capped with a stone pillar; and doors fill their arches, with no gap above or beside them.
- **The swinging blade swung over your head:** it hung from the ceiling, which rose to 5 m in 0.3.8. It now swings through at chest height whatever the room's height.
- **Dragging a tall item from one of its lower cells** left the item floating above the cursor. The whole item now follows the cursor from where you grabbed it.

## [0.3.9] - 2026-12-15

Weapon models, inventory icons and recorded sounds from four more Asset Store packs, over the greybox as before. Apart from the Tunnel Hounds, gameplay is unchanged.

### Added
- **Searched containers look it:** once you've opened a chest its lid stays open, and a searched barrel lies on its side, so you can tell looted containers apart at a glance. Without the art pack a searched box turns dark.
- **Weapons in hand:** the flintlock pistols, cutlasses and musket use models from Low Poly Caribbean Pirate Weapons (Poly Ronin), fitted to the greybox shapes, so swings, aiming and the muzzle are unchanged. The musket is the pack's blunderbuss, stretched, until a musket model is found. Weapons that share a model are tinted apart: the double-barrel pistol darker, the quick-loading pistol brass, the Warded Cutlass pale and Ashfall ember-dark. The club, dagger and hammers stay greybox.
- **Weapons and trinkets on the floor:** dropped pistols, cutlasses and the musket, and treasures such as the Silver Chalice, Powder Horn, Smuggler's Satchel and Ancient Relic, lie as their models instead of coloured boxes, and can still be picked up.
- **Inventory icons:** items show icons from Fantasy Inventory Icons (Hippo) on a dark square, with their rarity colour as the border, in the grid, the equipment slots and while dragging. Items the pack has nothing for (guns, powder, relics, treasures) use pictures of the matching pack models, taken by the builder. Items with neither (coins, crafting materials, a few accessories) keep their coloured squares.
- **Recorded sounds:** stone footsteps, jumping and landing from Footsteps - Essentials, and equipping, unequipping, buying and selling, using an item and opening and closing the pause menu from RPG Essentials Sound Effects (leohpaz). Equipping, trading, using items, jumping and pausing are new sounds; without the packs they are generated like the rest.

### Changed
- **A little more clutter in the dungeon:** a long table with a meal, a chair and a stool in the pillared hall, with a weapon rack of spears and shields on the walls; a writing table and chair in the alcoves; and a weapon rack, shields and buckets in the start and exit rooms. All of it sits against walls, clear of doorways and of where enemies, chests and loot appear.
- **The inventory screen fills more of the screen:** it now enlarges itself to fit your monitor (up to a third bigger), with the item details along the top and the hints along the bottom. It shrinks back as needed for big containers like the stash and for an upgraded backpack.
- **Melee weapons rest in a natural hold:** at rest your hand is low on the right with the blade or head angled up and forward towards the middle of the view, instead of the weapon standing upright at the edge of the screen. Applies to cutlasses, daggers, clubs and war hammers; swings, blocks and guns are unchanged.
- **Tunnel Hounds are easier to sidestep:** they turn much more slowly while winding up a bite (110 degrees a second, from 200), the bite reaches less far (attack range 2.1 m from 2.4 m, lunge 1.1 m from 1.4 m), and its jaws are narrower.
- Concept art for the look of the game is in `Docs/Art/Concept/`, as the reference for tints, lighting and icons.

### Fixed
- **Walls clipping into each other:** art walls now stop where the wall meeting them begins, so they no longer run through arches and corners. In the narrow crossroads and trap rooms the doorways are plain openings with a stone band above, since the archway is wider than the corridor.
- **Making a build while the game is open:** DEEPFALL > Build Windows now stops with a message if that version of the game is running, instead of overwriting it mid-play (which broke loading the hub after extracting).

## [0.3.8] - 2026-12-15

The first art pass: the dungeon and hub are dressed with the Ultimate Low Poly Dungeon pack (Broken Vector) over the greybox. Gameplay is unchanged.

### Added
- Art dressing laid over the greybox when the game starts. Greybox walls, floors and blocks keep their colliders, so layouts, routes, enemy navigation and doorways behave exactly as before; only what you see changes.
  - **Rooms:** stone floor tiles, stone walls, an archway over every doorway (bricked up while the doorway is closed), wall torches, and pack pillars in the pillared hall, elite chamber, boss nave and ambush hall. The junction and trap rooms' solid corners have stone faces.
  - **Set dressing:** barrels, bones and skulls, banners, candles in treasure rooms and the vault, a throne, carpet and weapon racks in the elite chamber, an altar with candles and chandeliers in the boss nave.
  - **Containers and doors:** crates are barrels, chests are the pack's chest, dungeon doors are wooden round doors.
  - **Hub:** stone walls and floor, torches, a fireplace, a chandelier, a carpet, chests for the stash, tables for the traders and benches, a weapon rack for the trainer and shelves for the quest board.
- Without the pack (a fresh clone of the repository), everything stays greybox and works the same. Committed scenes and prefabs only name the pieces; the list that finds them is built from the pack into `Game/Assets/_PackDressing/`, which Git ignores.

### Changed
- Rooms and the hub are 5 m high instead of 4, to fit the pack's walls. The great bell hangs on a longer rope at the same height as before.
- Asset Store packs are kept out of the repository (listed in `.gitignore`), because it is public and their licence forbids redistributing the files. The first is Ultimate Low Poly Dungeon (`Game/Assets/BrokenVector/`).

## [0.3.7] - 2026-12-15

Balance from playtesting: Tunnel Hounds were too strong, too fast and hit too hard.

### Changed
- Tunnel Hounds:
  - **Speed:** chase at 3.9 m/s instead of 4.6, still a little faster than you walk but well short of your sprint, so you can break away.
  - **Bite:** 8 damage instead of 14, and a 12% chance to start bleeding instead of 25%.
  - **Warning:** the crouch before the lunge lasts 0.75 seconds instead of 0.55, and the lunge is shorter (1.4 m instead of 1.8).
  - **Pace:** each hound waits a second between bites instead of 0.6, and a pack leaves 1.2 seconds after any bite before the next hound goes.
  - **Health:** 35 instead of 45.
  - **Packs:** usually two hounds; three a quarter of the time instead of half.

## [0.3.6] - 2026-12-15

Milestone 3, stage 6, first part: groundwork for playtest feedback, and the reputation level 5 rewards.

### Added
- A playtest report form (`Tests/Playtest_Report_Template.md`), included in the Windows build as "Playtest report.txt". It asks about combat, difficulty, loot, economy, clarity and pacing.
- A run log: each expedition adds a line to "DEEPFALL run log.txt" beside the save, with the expedition, floors reached, highest danger, time in the dungeon, kills, how it ended, what killed you, the value carried out or lost, your purse and your upgrade ranks. Game data only; nothing is sent anywhere.
- An "Open save folder" button in the pause menu, so testers can find the log.
- DEEPFALL > Economy Report: writes `Docs/Balance/Economy.md` with every price, cost and reward, and an estimate of what each floor of each expedition is worth.
- Reputation level 5 now offers each trader's exclusive quest, paying a Legendary item once:
  - **Merchant: the Prospector's Lodestone** (reach floor 6 of an Endless descent). An accessory: chests and crates you open hold an extra roll of loot.
  - **Blacksmith: Ashfall** (kill the Carrion Abbot twice). A cutlass whose heavy attacks leave a small fire at the target's feet.
  - **Armourer: the Penitent's Mail** (kill twelve Tunnel Hounds). Mail you can't start bleeding in.
  The reward goes to the stash, or the backpack if the stash is full.

### Changed
- The message after a death names what killed you, such as "You were killed by a Tunnel Hound on floor 2". Traps, fire, poison and bleeding are named too.
- The how-to-play sheet lists the dodge key, the hub's newer stations, the report form and the run log.
- The Game Design Document is now version 1.1. It marks what is built, designed or exploratory, and adds the Phase 2 world and story direction. A new `Docs/GameDesign/WORLD_AND_NARRATIVE.md` covers the surface settlements, mystery, other explorers, five proposed regions and legendary equipment. The roadmap gains a proposed Phase 2 section; stage 0.3.6 stays the priority. Documentation only.
- Quest rewards no longer mention reputation when none is given.

## [0.3.5] - 2026-12-15

Milestone 3, stage 5: quests and reputation.

### Added
- A quest board in the hub, on the south wall east of the start. It posts three requests from the merchant, blacksmith and armourer, and you can take on up to three at once. New requests are posted after each expedition; accepted ones stay.
- Five kinds of quest:
  - **Deliver:** bring materials, such as three tanned hides.
  - **Recover:** bring a valuable, such as a silver chalice.
  - **Hunt:** kill a number of one enemy, such as five Tunnel Hounds or a Grave Warden. Counted during expeditions, even if you die.
  - **Delve:** reach floor 4 of an Endless descent, or finish a Shallow or Deep expedition.
  - **Retrieve:** a quest item, such as the Drowned Ledger, is put in a chest on a particular floor of an expedition. Get out with it to hand it in; die and it's lost, so try again.
  Finished quests are handed in at the board for coin and reputation.
- Reputation with each trader, from level 0 to 5 (10, 25, 45, 70 and 100 points). The board shows each level and what the next one unlocks:
  - **Merchant:** level 1 doubles the limited stock; level 2 buys for 10% less and pays 10% more; level 3 offers the Smuggler's Satchel quest; level 4 sells one Ancient Relic per visit.
  - **Blacksmith:** level 1 sells the musket; level 2 repairs for 10% less; level 3 does Masterwork reinforcing; level 4 sells the double-barrel pistol.
  - **Armourer:** level 1 sells mail; level 2 repairs for 10% less; level 3 does Masterwork; level 4 sells heavy armour.
  - Level 5 is a placeholder for later (filled in 0.3.6).
- The Smuggler's Satchel: a two-part quest from the merchant at level 3. It ends with a backpack one column wider, for good.
- The double-barrel pistol: two shots before reloading, a longer reload that uses two powder and shot. The HUD shows "Loaded (2 shots)".
- Testing: Shift + F11 in the hub raises every trader by one reputation level.

### Changed
- Mail moved from the armourer's starting stock to reputation level 1.
- Quest items can't be sold.
## [0.3.4] - 2026-12-15

Milestone 3, stage 4: beasts.

### Added
- The Tunnel Hound: 45 health, staggered by any hit, and faster than you walk (4.6 m/s) though slower than you sprint. Hounds come in packs of two or three that circle you about 3.5 metres out and bite one at a time, each waiting its turn. The lunging bite does 14 damage with a 25% chance to start you bleeding. Hounds bleed, won't cross or stand in fire, and drop tanned hide and hound fangs (a new Common valuable).
- The Bloated Crawler: slow, 60 health and no attack. Close to you it swells and shudders for 1.2 seconds, then bursts into a poison cloud 4 metres across that lasts 6 seconds and does 8 damage a second to anyone inside, enemies included. Killing it bursts it where it stands, and fire or a trap bursts it at once.
- Beasts hear footsteps: walking within 6 metres, sprinting within 12, crouching within 2. Medium and heavy armour make footsteps louder. Undead and Brigands still only hear loud noises such as gunshots. The wolf's-tooth charm makes beasts twice as slow to react to you.
- Each floor has a dominant faction (undead, Brigands or beasts; Brigands only from danger 2). About 60% of a floor's enemies are from it and the rest are mixed. A message on arrival hints at which: "Something howls in the dark" for beasts.
- Testing: Shift + F6 in the dungeon rebuilds the floor with the next dominant faction. The corner shows the current faction.

### Changed
- Enemy placement now goes through the floor's faction, so the same seed gives a different mix of enemies than before. Ambush rooms, elite chambers and the boss are unchanged.
- The player's gunshots are now marked as unblockable, like the Brigands' (it changes nothing in play; the boss's bell uses it to tell a gunshot from a swing).
## [0.3.3] - 2026-12-15

Milestone 3, stage 3: the first boss.

### Added
- The Carrion Abbot, an undead priest with 900 health and 20% armour, waiting on the last floor of every Shallow and Deep expedition and on every fifth floor of Endless descent (5, 10, 15 and so on).
- Phase one, the bell: every few seconds he raises a handbell with a rising chime and a ring on the floor that grows over 1.5 seconds, then tolls an unblockable pulse 6 metres around him (20 damage and a shove; dodging through it works). At 85% and 70% health he calls two Hollows from the coffins along the walls. He fights with a crozier sweep and a lunging thrust.
- Phase two, the censer, below 60% health: he moves and attacks faster, swings a burning censer, slams it down leaving fire, and lobs burning incense at you from range. He stops calling the dead.
- The great bell over the nave is his weak spot: shoot it (or break a firebomb on it) and he is stunned for 3 seconds and exposed, once every 45 seconds. Swung weapons don't ring it.
- The Deep version (a Deep expedition, or Endless descent from floor 10): three Hollows per summon, phase two from 70% and a shorter toll warning. Same health.
- His nave: a long hall entered only from the south, with coffins, the bell, an altar, and the extraction pad, reliquary chest and (on Endless descent) stairs down behind it. The doorway seals when you are well inside and opens only when he dies; the pad, reliquary and stairs stay shut until then.
- Rewards: his body always holds 2 Ancient Relics (3 at Deep) plus gold and good gear; the reliquary has three extra loot rolls; the Abbot's Handbell (Epic accessory) is on him the first time you beat him and occasionally after. With the Handbell worn, once a floor a perfect block tolls it and staggers every enemy within 4 metres.
- The boss health bar shows which phase he is in.
- Records in the hub: expeditions completed (escaping from an expedition's last floor) and bosses defeated.
- Bell and chime sounds.
- Testing: Shift + F5 in the dungeon generates a boss floor.

### Changed
- Saves record expeditions completed and bosses defeated; older saves start both at 0.
## [0.3.2] - 2026-12-15

Milestone 3, stage 2: the blacksmith and armourer.

### Added
- Condition: every weapon and piece of armour wears with use (a weapon loses 1% per hit landed and 2% per hit blocked, a gun 2% per shot, armour 1% per 10 damage it stops). Broken gear is never lost: a broken weapon does half damage, broken armour stops nothing and a broken gun won't fire. Guns below half condition can misfire. Found gear turns up at 40% to 90%; bought gear is perfect.
- The blacksmith (east wall, north) and armourer (west wall, north) in the hub, each with a counter to trade at and a bench to work at. The benches repair gear for coin and material, and reinforce it once (Honed weapons do 10% more damage; Reinforced armour protects 25% more). A second level, Masterwork, will come with reputation. The anvil also makes 3 powder and shot from 5 scrap metal.
- Medium armour (mail coif and mail shirt) and heavy armour (iron helm, steel cuirass, plated gauntlets, greaves and iron-shod boots). Each medium piece slows you by 2% and your stamina recovery by 4%; each heavy piece by 4% and 8%. A full heavy set reaches the 60% protection cap but moves a fifth slower.
- Accessories with effects: grave-salt pouch (halves your chance of starting to bleed), powder horn (firearms reload 10% faster), wolf's-tooth charm (for the beasts to come) and cat's-eye stone (dormant enemies don't wake while you creep past crouched).
- Iron ingots and tanned hide: new materials for repairs and reinforcing. Scrap metal and cloth are now used too.
- The HUD shows the held weapon's condition and tells you when something breaks.

### Changed
- The general merchant now sells bandages, firebombs and accessories; weapons, powder and shot moved to the blacksmith, and armour to the armourer.
- Chests and the Grave Warden's remains hold 8 by 6 instead of 6 by 5, and Brigands 5 by 3, so the new larger items always fit.
- Saves are now version 3, recording each item's condition and reinforcement. Older saves load with everything in perfect condition.

### Fixed
- Adding an item to a grid (picking it up, taking it from a container) no longer forgets whether a gun was loaded.
## [0.3.1] - 2026-12-15

Milestone 3, stage 1: the arsenal.

### Added
- Milestone 3 design plan (`Docs/Roadmap/MILESTONE_3.md`): six stages covering new weapons and a dodge, the blacksmith and armourer, the first boss, beasts, quests and reputation, and a feedback round.
- Dagger: quick and short, with a heavy backstab that does 2.5 times the damage to an enemy that is unaware, staggered or facing away. Can cause bleeding. Weak guard but the widest perfect-block window.
- Cutlass: a one-handed slash and a heavy thrust that lunges 1.5 m forward. Can cause bleeding.
- War hammer: two-handed, slow and heavy-hitting; ignores armour and breaks poise fast.
- Musket: a two-handed firearm with a 160-damage shot that keeps its power to 20 m, and a five-step reload of about six seconds. Main weapon slot only.
- A dodge on Left Alt: a quick 2.5 m sidestep in the direction you are moving (backwards if standing still), costing 20 stamina. Nothing can hurt you for its first quarter of a second.
- Named weapons with traits, found in chests and never sold: Serrated Dagger (bleeding twice as likely), Balanced Cutlass (attacks cost a quarter less stamina), Weighted Club (breaks poise faster), Warded Cutlass (a perfect block refills your guard and gives back stamina), Hallowed War Hammer (double damage to the undead) and Quick-loading Pistol (one reload step fewer).
- Enemies that bleed: Brigands can now be made to bleed by blades. The undead (Hollows and the Grave Warden) can't.
- The merchant sells the dagger and cutlass. Chests can hold every new weapon, Brigands carry daggers and cutlasses, and the Grave Warden can drop a hammer or musket.
- A weapon rack along the west wall of the test level's start room with every new weapon and named weapon.

### Changed
- Item details show a weapon's special rules, a firearm's shot damage, and whether it fits only the main weapon slot.
## [0.2.8] - 2026-12-15

Milestone 2, step 7: the first shareable build.

### Added
- **DEEPFALL > Build Windows**: makes a Windows build of the hub and dungeon in `Builds/DEEPFALL-<version>/` with a zip ready to send, and includes `How to play.txt` for testers (controls, goal, gates, what to report, where the save lives). `Builds/` is not kept in Git.
- A Playtesting section in the README.

### Changed
- The game is named DEEPFALL, by batemade. Saves now live in `AppData\LocalLow\batemade\DEEPFALL\`; an existing save from the old folder is copied across the first time the game starts.
- Testing keys and their on-screen hints (F5 to F9 in the dungeon, Shift + F9 and Shift + F10 in the hub) only work in the editor and development builds, not in builds for playtesters.

### Fixed
- Warning glows (enemy eyes, the Brigand's muzzle glint, rust and effects) could be stripped from builds, because Unity turned off their glow setting while their colour was black. They are now always able to glow, which also stops those materials showing as changed after every rebuild.
- Git no longer prints line-ending warnings on every commit.

## [0.2.7] - 2026-12-15

Milestone 2, step 6: descending to deeper floors.

### Added
- Stairs down in the exit chamber, beside the extraction pad: reaching the exit now means choosing whether to get out or go deeper. A new floor is freshly generated and starts one danger level higher than you left the last one (up to 5).
- You arrive on the next floor as you left: everything you carry, your current health and any bleeding come with you. Only stamina refills.
- From floor 3, every crate and chest holds more, rising every two floors.
- Three gates in the hub: Shallow (3 floors from danger 1), Deep (3 floors from danger 3) and Endless descent (from danger 1, no last floor). On an expedition's last floor the stairs are gone, leaving only extraction.
- The dungeon shows the floor ("Floor 2 of 3", or "Floor 4" in endless descent) beside the danger level; run summaries say which floor you escaped or died on; the hub records your deepest floor.
- Testing key F9 in the dungeon takes the stairs at once.
- EditMode tests for floor danger, stairs, the depth loot bonus, carrying health and bleeding, and saving the descent.
- Descending checklist in `Tests/`.

## [0.2.6] - 2026-12-15

Milestone 2, step 5: the first elite enemy.

### Added
- The Grave Warden: a tall, armoured undead with a two-handed greatblade and 300 health. Its armour stops a quarter of each hit, and its high poise shrugs off light hits; heavy hits, a pistol shot or fire break its guard, and while staggered it is exposed and takes half again as much damage. It has three telegraphed attacks: a wide sweep, a lunging thrust that closes about three and a half metres, and a ground slam whose shockwave can't be blocked. Below half health it is enraged: red eyes and faster attacks.
- The Warden guards its own chamber: a pillared hall with a throne it stands motionless beside until you come close, and a reward chest (an extra loot roll) behind it. It won't follow you far from its chamber, and recovers fully if you lead it away and it returns.
- Elite chambers are optional dead ends off the route, never at danger 1 or 2, in half of dungeons at danger 3, three quarters at danger 4 and every dungeon at danger 5. The Warden carries coin, valuables and a good chance of an Ancient Relic (certain at danger 5).
- A health bar with the elite's name across the top of the screen while fighting it.
- A third lever in the test level's arena that summons a Grave Warden.
- EditMode tests for the elite chamber rules, the Warden's data and its armour.
- Elite checklist in `Tests/`.

## [0.2.5] - 2026-12-15

Milestone 2, step 4: trap, ambush and secret rooms.

### Added
- Trap junction: a cross of corridors with a pressure plate in every arm. Plates click, then half a second later fire darts from a wall slot (north and south arms) or spikes from the floor (east and west arms); a narrow gap along one wall lets careful players step round them. A blade swings across the crossing on a steady rhythm. Traps hurt enemies too, and darts can cause bleeding.
- Ambush hall: Hollows lie on the floor like corpses and, from danger 2, Brigands stand hidden in the alcoves. Reaching the middle wakes them and slams gates across every doorway until they are dead (with a failsafe after two minutes). A chest at the far end is the reward. Two ambushers at danger 1, rising to five at danger 5.
- Secret vault: an unguarded room hidden off a side room behind a cracked wall that sounds hollow when struck. A few melee hits, a pistol shot or a firebomb break it. Its chest has an extra loot roll and twice the usual Ancient Relic chance.
- The generator puts at most one trap room and one ambush room on the main route (each in about half of all dungeons), and hides a secret vault in about half, always as a dead end off an ordinary room so the route never depends on it.
- Enemies can lie dormant, blind and deaf, until woken by an ambush or by being hurt.
- EditMode tests for the special room rules over thousands of layouts, ambush sizes, breakable walls and trap damage.
- Special rooms checklist in `Tests/`.

## [0.2.4] - 2026-12-15

### Added
- The game's version is shown in the top-left corner of every scene.
- The changelog is split into versions, and an EditMode test checks the version in the game matches the newest one here.

## [0.2.3] - 2026-12-14

Milestone 2, step 3: permanent upgrades.

### Added
- Permanent upgrades, bought rank by rank from the trainer in the hub: Vitality (max health), Endurance (max stamina and recovery), Gunsmithing (reload speed), Packing (backpack rows) and Hidden pocket (a bigger protected pouch). Three ranks each; each rank costs gold (1, 3 and 6 gold) and Ancient Relics (1, 2 and 3). Costs and effects are in `Data/UpgradeSettings`.
- Ancient Relic: an Epic artefact found only from danger 3, in chests and on Brigands, more often the higher the danger.
- Testing key in the hub: Shift + F10 adds 10 gold and 3 Ancient Relics.
- EditMode tests for upgrade costs and effects, resizing the backpack and pouch, and relic chances.
- Upgrades checklist in `Tests/`.

### Changed
- Inventory cells are slightly smaller, and the item details line now sits above the panels, so an upgraded backpack and pouch fit on screen.

## [0.2.2] - 2026-12-14

Milestone 2, step 2: coins and the merchant.

### Added
- Copper, silver and gold coins: 100 of each make one of the next. Coins carried are exchanged automatically (100 copper become a silver), are lost on death unless in the pouch, and go into a safe purse on returning to the hub. Money is held as one copper total, so change is automatic.
- Item rarity (Common, Uncommon, Rare, Epic, Legendary): each tier has a price band that item values sit within, rarer items drop less often, and names and borders in the inventory show the tier's colour.
- The general merchant in the hub: right-click its wares to buy (supplies never run out; one of each piece of gear per visit, restocked after each expedition), and drop or right-click your own items to sell them at their value. Buying costs 2.5 times the value.
- EditMode tests for coins, change, rarity and prices.
- Coins and merchant checklist in `Tests/`.

### Changed
- Item values are now in copper and set by rarity; loot tables drop copper, silver and gold coins in place of the old silver coins. Existing saves convert their silver balance to the new purse (20 copper per old silver, matching the new prices).
- The merchant replaces the sell box. Anything left in the old sell box is moved to the stash.

## [0.2.1] - 2026-12-14

Milestone 2, step 1: feel and usability.

### Added
- Placeholder sounds, generated by the game itself: footsteps, landing, swings, hits, blocks (with a distinct ring for a perfect block), guard breaks, being hurt and dying; the pistol's shot, dry click and reload stages; the firebomb's throw, smash and crackling fire; Hollow groans, shrieks and growls; the Brigand's shout, hammer click (a warning before it shoots), gunshot and reload; doors, levers, containers, pickups, the extraction countdown, rising danger. Enemy sounds come from where the enemy is.
- Pause menu on Escape: resume, mouse sensitivity and volume (kept between sessions), abandon expedition (in the dungeon; counts as a death) and quit. Time and sound stop while paused.
- The Brigand backs away while it reloads if you are close, and still draws its knife if you catch it.
- EditMode tests for the sounds and for pausing.
- Feel and usability checklist in `Tests/`.

### Changed
- Escape now opens the pause menu instead of only freeing the mouse.

## [0.1.0] - 2026-12-14

Milestone 1: the playable prototype, from project setup to the full extraction loop with combat, items, a procedural dungeon and the hub.

### Added
- Repository structure and documentation scaffold.
- Game Design Document v1.0.
- Unity 6.7 LTS project (URP) in `Game/`.
- Git LFS tracking for binary assets.
- Decisions: walkable hub with menu stations, game feel references, Unity version, Git LFS.
- Player: first-person movement (walk, sprint, crouch, jump), health, stamina with exhaustion, interaction system with doors and a lever, prototype HUD, temporary death and restart.
- DEEPFALL control scheme (keyboard and mouse), replacing the template's input actions.
- Greybox player test level and player prefab, generated by **DEEPFALL > Build Player Test Level**.
- Unity Test Framework with EditMode tests for health and stamina rules and player prefab wiring.
- Player test checklist in `Tests/`.
- Melee combat: fists and a club as weapon data assets, tap and hold attacks with wind-up, active and recovery phases, traced swings, blocking with guard breaks, hit-stop and camera jolts, weapon in view.
- Damage pipeline: `DamageInfo` and damage filters, used by blocking.
- Club pickup, training dummies with damage readouts and a sparring post in the test level.
- HUD: held weapon name and red flash when hurt.
- EditMode tests for attack timing, blocking, the damage pipeline and weapon data.
- Combat test checklist in `Tests/`.
- Two-handed club grip, with a block that raises the club across the face.
- Guard bar: blocking drains it over time and each raise costs a little; when empty the guard drops until it partly refills. Shown on the HUD while blocking or refilling.
- Navigation package; the level builder bakes where enemies can walk, and closed doors block them.
- The Hollow: an undead melee enemy, defined as data, that notices, chases, attacks with a glowing wind-up, staggers when its poise breaks, gives up and returns home, and dies.
- Swing tracing shared by the player and enemies, so blocking and walls work the same against both.
- Arena north of the hall with a Hollow guarding it, and a lever in the hall that summons up to three more.
- EditMode tests for swing tracing, poise, enemy senses, attack choice and reach, and enemy navigation in the test level.
- Enemy test checklist in `Tests/`.
- Items as data: name, category, grid size, stack size, value, and weapon, armour or healing stats. Fourteen starter items (club, bandage, valuables, crafting materials, six armour pieces).
- Grid inventory: an 8 by 6 backpack where items take up their size, can be rotated and stack.
- Equipment slots (weapon, head, chest, hands, legs, boots, accessory); worn armour absorbs part of each attack.
- Inventory screen (Tab or I): drag and drop, rotate, equip, use, drop on the floor, and take from containers. You can still walk while it is open.
- Loot containers (crates and chests) filled from weighted loot tables when first opened; dead Hollows can be searched.
- Items lying in the level to pick up; dropped items fall to the floor.
- EditMode tests for the inventory grid, equipment, loot tables, and that rolled loot always fits its container.
- Items test checklist in `Tests/`.
- HUD: health, stamina and guard bars show their values (for example "Health 76 / 100", "Guard 65%").
- Procedural dungeon (`Scenes/Dungeon`): six greybox room templates (starting chamber, exit chamber, pillared hall, alcove room, corridor junction, treasure room) assembled by a seeded generator. A main route runs from start to exit, with side branches ending in treasure rooms and occasional loops; unused doorways are walled off and some doorways get doors.
- Danger level (1 to 5): more enemies at higher danger, and more of them roaming rather than standing guard. Treasure rooms always have a chest and a guard; the starting chamber always holds a club.
- Enemies can roam around their post.
- Prototype exit: leaving through the exit chamber starts a fresh dungeon, keeping what you carry (extraction comes in step 6).
- Testing keys in the dungeon: F5 new dungeon, F6 / F7 lower or raise the danger level; the seed and danger level are shown in the corner.
- EditMode tests that generate thousands of layouts, check the population rules, and build real dungeons to check the exit and every treasure room can be reached on foot.
- Dungeon test checklist in `Tests/`.
- Perfect block: raising the guard just before an attack lands (within a quarter of a second, per weapon) stops all the damage at no stamina cost. "PERFECT BLOCK", "Blocked" and "Guard broken" messages show under the crosshair.
- Bleeding: an unblocked enemy hit has a small chance (8%) to cause bleeding, which drains 0.75 health a second until a bandage stops it; the health bar pulses and says so.
- The loop: an extraction point with a 5 second countdown (leaving the pad or being hit interrupts it), death that loses everything except a protected 2 by 2 pouch, and a return to the hub either way.
- Danger rises the longer an expedition lasts: one level every 4 minutes, with reinforcements spawning out of sight and unopened containers holding more. F8 raises it immediately for testing.
- Greybox hub scene: stash (10 by 8), sell box with a sell button, and Shallow and Deep expedition gates. Silver and run statistics are shown; Shift + F9 wipes the save for testing.
- Save and load: what you carry, the stash, the sell box, silver and run statistics, saved by item ID through a new item catalogue.
- Inventory screen: the pouch panel, an action button under containers (used by the sell box), and the value at risk if you die.
- EditMode tests for saving and loading, the loadout and death, extraction, the danger clock and the hub scene.
- Loop test checklist in `Tests/`.
- Sidearm and throwable equipment slots; Q swaps the main weapon and sidearm. A weapon in either slot works on its own; with both, the main weapon is in hand and Q swaps.
- Flintlock pistol: delayed, high-damage shot with falloff, aiming down the sights, smoke and flash, and a four-stage reload (hold R) that uses Powder and Shot. Gunshots draw enemies within earshot.
- Firebomb: thrown with G, leaving a patch of fire that burns anything in it.
- The Brigand: a human enemy that aims visibly, fires an unblockable shot, reloads slowly and fights with a knife up close. Appears in the dungeon from danger 2.
- New items (Flintlock Pistol, Powder and Shot, Firebomb) in the crate, chest and Hollow loot tables, and a Brigand loot table.
- Test level: a shooting range with targets at 5, 12 and 22 metres, a lever in the arena that summons a Brigand, and the pistol, ammunition and firebombs in the start room.
- HUD: the pistol's loaded state, reload stage and ammunition, and the equipped throwable.
- EditMode tests for reloading, damage falloff, weapon slots, ammunition, throwing and the Brigand.
- Firearms checklist in `Tests/`.

### Changed
- The club is now an item that is picked up into the backpack and equipped, replacing the temporary weapon pickup.
- The hub is now the first scene in the build. The dungeon's exit pad starts extraction instead of generating a new dungeon, and death in the dungeon returns to the hub instead of restarting the scene.

### Fixed
- Silenced new Unity 6.7 warnings about static fields by marking how each should behave when play mode starts.
- Container loot could occasionally fail to fit (and be lost): items are now packed biggest first, and chests are 6 by 5.
- Objects below eye level (such as the club on the table) could only be targeted while crouching, because the interaction check hit the player's own body.
