# Changelog

All notable changes to PROJECT: DEEPFALL are recorded here, newest first.

Versions are numbered 0.MILESTONE.CHANGE: the middle number is the milestone, and the last goes up by one with each reviewed set of changes (a roadmap step or a fix). The first number stays 0 until a public release. The version is shown in the top-left corner of the game.

## [Unreleased]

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
