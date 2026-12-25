# Roadmap

Development proceeds through small, independently testable milestones (GDD section 23). New features are introduced only when the systems beneath them are stable.

## Milestone 1: First playable prototype

Goal: demonstrate the complete basic expedition loop before adding more content. Scope was taken from section 18 of GDD v1.0.

- [x] First-person movement
- [x] Basic interaction
- [x] Fist combat
- [x] One melee weapon
- [x] One flintlock firearm
- [x] One throwable
- [x] Two enemy types
- [x] Basic health and stamina
- [x] Loot containers
- [x] Enemy loot drops
- [x] Basic inventory
- [x] Equipment management
- [x] Five to eight modular dungeon rooms
- [x] A simple extraction point
- [x] Death and restart functionality

### Build order

Each step leaves the project playable.

1. Project setup: Unity 6.7 URP project, Git LFS. **Done.**
2. Player: movement (walk, sprint, crouch, jump), health, stamina, interaction, basic HUD, greybox test level. **Done** (`Tests/M1-02_Player_Checklist.md`).
3. Combat core, in two parts:
   - A. Player combat: fists and a club, light and heavy attacks, traced swings, blocking, stamina costs, hit feel, weapon pickup, training dummies and a sparring post. **Done** (`Tests/M1-03A_Combat_Checklist.md`).
   - B. Test enemy: navigation, the Hollow (an undead melee enemy with telegraphed attacks, poise and stagger), an arena and a lever to summon more. **Done** (`Tests/M1-03B_Enemy_Checklist.md`).
4. Items: data-driven item definitions, loot containers and loot tables, grid inventory and inventory screen, equipment slots with armour, consumables, Hollow drops (brought forward from step 7). **Done** (`Tests/M1-04_Items_Checklist.md`).
5. Dungeon: six greybox room templates assembled by a seeded generator with a guaranteed route, side branches and loops; enemies and loot placed by room type and danger level (`Scenes/Dungeon`). **Done**.
6. The loop: extraction point, death and restart, minimal hub with stash, sell point and save/load. **Done**.
7. Fill out: flintlock with deliberate reload, one throwable, second enemy type (and its loot drops). **Done** (`Tests/M1-07_Firearms_Checklist.md`).

### Minimal hub (proposed addition to the section 18 scope)

A bare-bones hub from the start, because it is foundational to the loop and forces persistence to be designed early. Greybox only: no traders, quests or crafting yet. The hub is a small walkable first-person space whose stations open menus.

- [x] Hub scene as the spawn point, and the return point after extraction or death
- [x] Expedition entrance
- [x] Basic stash for storing items
- [x] Basic sell point for valuables, with a currency balance
- [x] Save and load for stash and currency

## Milestone 2: A reason to go back down (complete)

Goal: give the loop a purpose. Silver earned on expeditions should buy preparation and, slowly, permanent improvement, so every run is a choice between pushing deeper and extracting to bank the loot (GDD pillars 3 and 6). Functionality first; interface polish comes later.

### Build order

1. Feel and usability: placeholder sounds (footsteps, swings, hits, gunshots, reloads, enemy cues), a pause menu (sensitivity, volume, abandon expedition), and the Brigand backing away while it reloads. **Done** (`Tests/M2-01_Feel_Checklist.md`).
2. Currency and merchant: copper, silver and gold coins (100 of each make one of the next, with change given automatically), item values set by rarity, and a general merchant in the hub that buys and sells. **Done** (`Tests/M2-02_Merchant_Checklist.md`).
3. Permanent upgrades: a training area selling expensive, hard-won upgrades (health, stamina, reload speed, backpack space, pouch size). **Done** (`Tests/M2-03_Upgrades_Checklist.md`).
4. Room variety: trap rooms, ambush rooms and secret rooms. **Done** (`Tests/M2-04_Rooms_Checklist.md`).
5. An elite enemy in its own encounter room at higher danger: the Grave Warden (`Tests/M2-05_Elite_Checklist.md`). **Done**.
6. Descending: stairs in the exit chamber lead to deeper floors with higher starting danger and better loot; Shallow, Deep and Endless descent gates (`Tests/M2-06_Descent_Checklist.md`). **Done**.

### Housekeeping (alongside the steps)

7. Housekeeping: the first shareable Windows build (**DEEPFALL > Build Windows**, with a how-to-play sheet for testers and testing keys off), the game named DEEPFALL by batemade, steady greybox glow materials and no more line-ending warnings (`Tests/M2-07_Build_Checklist.md`). **Done**.
- Make a Windows build from time to time to confirm the game runs outside the editor.
- Replace the temporary on-screen overlays with proper HUD elements when the interface is revisited.

## Milestone 3: Depth

Goal: more ways to fight, gear worth investing in, a reason to finish an expedition, more variety in what you meet, and longer-term goals in the hub. Every stage should create new decisions, not just bigger numbers. The full design, with numbers and the decisions still open, is in [MILESTONE_3.md](MILESTONE_3.md).

### Build order

1. Arsenal (0.3.1): dagger, cutlass, war hammer and musket; a dodge; weapon traits as rarity; enemies that bleed. **Done** (`Tests/M3-01_Arsenal_Checklist.md`).
2. Blacksmith and armourer (0.3.2): condition and repairs, reinforcing gear, medium and heavy armour, accessories with effects, iron and hide. **Done** (`Tests/M3-02_Gear_Checklist.md`).
3. The first boss (0.3.3): the Carrion Abbot at the end of every expedition and every fifth floor of endless descent. **Done** (`Tests/M3-03_Boss_Checklist.md`).
4. Beasts (0.3.4): Tunnel Hounds and Bloated Crawlers, footstep hearing, a dominant faction per floor. **Done** (`Tests/M3-04_Beasts_Checklist.md`).
5. Quests and reputation (0.3.5): a quest board, reputation with the merchant, blacksmith and armourer, and what it unlocks. **Done** (`Tests/M3-05_Quests_Checklist.md`).
6. Feedback and build (0.3.6 onwards): first the groundwork (0.3.6): a playtest report form, a run log, an economy report and the reputation level 5 Legendary quests. **Done** (`Tests/M3-06_Groundwork_Checklist.md`). Then playtest reports, fixes, a balance pass and a new shareable build. 0.3.7: Tunnel Hounds toned down. **Done.** 0.3.8: first art pass, the Ultimate Low Poly Dungeon pack laid over the greybox. **Done** (`Tests/M3-07_Dressing_Checklist.md`). 0.3.9: weapon models, inventory icons and recorded sounds. **Done** (`Tests/M3-08_Kit_Checklist.md`). 0.3.10: fixes from the second playtest. **Done** (`Tests/M3-09_Playtest2_Fixes_Checklist.md`).

## Milestone 4: Readable fights

Picked from the second playtest's requests (`Tests/Playtest_Reports/2026-12-15_Playtest_02.md`): make fights easier to read and enemies feel alive. The milestone 3 balance pass carries on alongside, once testers' run logs come in.

### Build order
1. Hit feedback (0.4.1): damage numbers, a hit marker, a hit-direction flash and damage taken by the health bar, with a setting to hide the numbers. **Done** (`Tests/M4-01_Hit_Feedback_Checklist.md`).
2. Hotbar (0.4.2): main weapon, sidearm, throwable and healing item on keys 1 to 4, shown at the bottom of the screen. Also, at the owner's request, perfect blocks leave the attacker open (a gold glow and 50% more damage on your next blow) and bleeding leaves blood on the floor. **Done** (`Tests/M4-02_Hotbar_Checklist.md`). Also any weapon in either slot (now Primary and Secondary), breakable doors that hunting enemies bash down, and people at the hub stations.
3. Patrols (0.4.3): Hollows and Brigands walk set routes through their room and its doorways, or stand guard watching the doors. **Done** (`Tests/M4-03_Patrols_Checklist.md`).
4. Fixes from the third playtest (0.4.4): weapons stay in their slots, the hotbar's own throwable box, quick loot, container glow, Health Potions, cloth for bleeding, held heavy attacks, gentler Brigands and hounds. **Done** (`Tests/M4-04_Playtest3_Fixes_Checklist.md`).
5. Stash and containers (0.4.5): a Storage upgrade for the stash, and sacks, oil barrels and strongboxes at crate spots. **Done** (`Tests/M4-05_Stash_Containers_Checklist.md`).
6. The mega patch (0.4.6): the hub hearth and quest notes, throwing weapons and junk, log piles, urns and coffins, scoring, the death camera, rarity glow, door-bash and crawler-skid animation, pack combat sounds, and a first cut to relic drops. **Done** (`Tests/M4-06_Mega_Patch_Checklist.md`).
7. Review fixes (0.4.7): health carried home so the hearth matters, and crash-safe saving. **Done** (`Tests/M4-07_Review_Fixes_Checklist.md`).

**Important:** Stage 0.3.6 remains the immediate outstanding priority. Phase 2 ideas should not displace it without an explicit planning decision.

## Milestone 5: Co-op for up to four

Decided after the post-0.4.6 review (`Docs/Reviews/2026-12-15_Review_and_Multiplayer.md`, section 9): one player hosts and up to three others join with a code. Solo play stays fully offline throughout.

### Build order
0. Groundwork, with no networking (0.5.0): a list of players instead of "the" player, enemies choosing among players, pause and hit-stop through one game clock, the expedition in its own part of the save, and the three largest files split along their sections. Solo play unchanged. **Done** (`Tests/M5-00_Groundwork_Checklist.md`).
1. First steps together (0.5.1): host a session, others join with a code, up to four players walk the hub. **Done** (`Tests/M5-01_First_Steps_Checklist.md`).
2. A shared dungeon (0.5.2): everyone enters the same dungeon from a shared seed; the host runs the enemies, ambushes and danger, and doors are shared. **Done** (`Tests/M5-02_Together_Checklist.md`).
3. Fighting together (0.5.3): every player's blows land through the host; enemies choose between players. **Done** (`Tests/M5-02_Together_Checklist.md`).
   - Playtest feedback (0.5.4): smiths offer only equipped gear, field repair kits, a board of records, new gear into empty slots, thrown weapons back into their slot, and the Grave Warden's lunge fixed. **Done** (`Tests/M5-03_Feedback_Fixes_Checklist.md`).
4. Loot, death and extraction (0.5.5): shared loot, first come first served; going down and being helped up, or watching once dead, with gear left on the body; extract together or apart. **Done** (`Tests/M5-04_Loot_And_Death_Checklist.md`).
5. The hub and saves (0.5.6): each player trades, stores and trains from their own save; a save of its own for each copy of the game. **Done** (`Tests/M5-05_Sessions_Checklist.md`).
6. Sessions and a co-op build (0.5.6): enemies scale with players, the host leaving ends the run with gear kept, a party list, and a co-op build for testers. **Done** (`Tests/M5-05_Sessions_Checklist.md`).
   - Co-op playtest fixes (0.5.7): a joined player's blows count again, bleeding, damage numbers and teammates' sounds shared, pings, gentler enemy health in groups, storing joins part-filled piles, a wind-up before throws, and common items glow. **Done** (`Tests/M5-06_Coop_Feedback_Checklist.md`).

## Milestone 6: Monsters that move

Started 2026-12-16 at the owner's request, to make the game feel more alive. The monsters take bodies from the Low Poly Monster Character Pack (kept out of Git; the greybox stays when it is missing), animated in code from what each enemy is doing, so attacks line up exactly with the moments that hit. Proper animation clips can replace the code later, one move at a time.

### Build order
0. The Hollow as a skeleton (0.6.0): the rigged pack models exported with Blender, and the Hollow's body animated in code: idle, walk, run, wind-up, strike, recovery, flinch, stagger and death. **Done** (`Tests/M6-00_Animated_Hollow_Checklist.md`).
1. The Brigand as an Orc, the Grave Warden as a Minotaur and the Carrion Abbot as a Skeleton Mage (0.6.1), each sized to its enemy. **Done** (`Tests/M6-01_Animated_Cast_Checklist.md`).
2. The Tunnel Hounds as werewolves on all fours (0.6.2). **Done** (`Tests/M6-02_Werewolf_Hounds_Checklist.md`). The Bloated Crawler stays greybox until a fitting model is found.

3. UI and text polish (0.6.3), following the owner's concept art: one look (charcoal panels, silver frames, serif text) at every screen size; an item tooltip beside the item; framed HUD bars and hotbar; a weapon panel; an objective tracker; a depth plaque; a run-result popup. **Done** (`Tests/M6-03_UI_Polish_Checklist.md`).

4. Welcome popup on launch (0.6.4). Its blank follow-up popup fixed in 0.6.5. **Done** (`Tests/M6-03_UI_Polish_Checklist.md`).

5. Playtest fixes (0.6.6): leaving floors together, one colour each, the same monsters for everyone, solid ambush gates, stash buttons, reputation at each trader. **Done** (`Tests/M6-04_Playtest4_Fixes_Checklist.md`).

6. Player movement (0.6.7): speed that builds, slower sideways and backwards, a slide, damage from long falls, view and weapon motion with a setting, sprint and crouch toggles. **Done** (`Tests/M6-05_Movement_Checklist.md`).

7. Capes earned through achievements, each with a small bonus (0.6.8). **Done** (`Tests/M6-06_Capes_Checklist.md`).
8. Enemy movement, hit reactions and falling bodies (0.6.9). **Done** (`Tests/M6-07_Enemy_Motion_Checklist.md`).
9. Animated players in co-op, showing gear and actions, with gestures (0.6.10). **Done** (`Tests/M6-08_Player_Figure_Checklist.md`).
10. Your own arms, legs and body in first person, swings in a flowing combo, and two-handed reloads (0.6.11). **Playtested: arms glitched and felt choppy; fixed in 0.6.12** (`Tests/M6-09_First_Person_Hands_Checklist.md`).
11. Smoother hands and blows that follow your movement, cloth capes, and quick closing after online play (0.6.12). **Done** (`Tests/M6-10_Smoother_Hands_Checklist.md`).
12. Recorded weapon, enemy and menu sounds, and a softer in-game screen that fades (0.6.13). **Playtested: the left hand misbehaved and reloads were too quick; fixed in 0.6.14** (`Tests/M6-11_Sound_And_Screen_Checklist.md`).
13. The left hand moves with the body, slower reloads, and sounds for doors, homecoming, death, fires and the dungeon's air (0.6.14). **Playtested: works well, but the left hand swung too fast; fixed in 0.6.15** (`Tests/M6-12_Left_Hand_And_Atmosphere_Checklist.md`).
14. One model for each item, used for its picture, in hand and on the ground; a clearer inventory; Hollows with swords and axes (0.6.16). **Done** (`Tests/M6-13_Item_Pictures_Checklist.md`).

## Milestone 7: Deeper combat

New ways to fight, and something new to fight. Fixes from playtests go to the front.

### Build order
1. Tom's notes on 0.7.0 and the settings page (0.7.1). **Done** (`Tests/M7-01_Playtest5_And_Settings_Checklist.md`).
2. The last placeholder shapes, and throws that friends can see in co-op (0.7.2). **Done** (`Tests/M7-02_Shapes_And_Throws_Checklist.md`).
3. A blunderbuss, smoke bomb, powder grenade and holy water (0.7.3). **Done** (`Tests/M7-03_Blunderbuss_And_Flasks_Checklist.md`).
4. The Barrow Knight, a second elite (0.7.4). **Done** (`Tests/M7-04_Barrow_Knight_Checklist.md`).

## Milestone 8: Heights and depths (0.8.x)
Goal: bigger, more varied rooms with height and danger in them, following the owner's concept art (`Docs/Art/Concept/Regions_Cathedral_Fortress.png`). Doorways stay at one level; the height is inside the rooms. There is always a way out.

### Build order
1. Height that works: stairs, balconies, bridges, lower levels and shallow water, in two rooms (0.8.1). **Done** (`Tests/M8-01_Heights_Checklist.md`).
2. Fighting with height: shots from above, knocks over edges both ways, drop attacks (0.8.2). **Done** (`Tests/M8-02_Fighting_With_Height_Checklist.md`).
3. The Sunken Cathedral: about eight rooms, on floors 2 and 3 of an expedition and floors 3 to 5 of an endless descent (0.8.3). **Done** (`Tests/M8-03_Sunken_Cathedral_Checklist.md`).
4. New dangers: collapsing floors, blades over walkways, grates, portcullises, larger floors (0.8.4). **Done** (`Tests/M8-04_New_Dangers_Checklist.md`).
5. Variety: turned rooms, fewer repeats, furniture themes, fire vents and spike plates, four sorts of enemy (0.8.5). **Done** (`Tests/M8-05_Variety_Checklist.md`).
6. Weapons held properly by every armed enemy; four more corridors and four more treasure rooms (0.8.6). **Done** (`Tests/M8-06_Grip_and_Rooms_Checklist.md`).
7. A build and one playtest sheet for everything since 0.7.0 (0.8.7). **Ready; awaiting playtest** (`Tests/Playtest_0.8.7.md`).
8. The Forgotten Fortress, part one: the route, the look and six rooms (0.8.8). **Done** (`Tests/M8-08_Forgotten_Fortress_Checklist.md`).
9. Playtest fixes (0.8.9): co-op stairs, danger and fires shared, Brigand warnings, quieter vents, wall and floor faults. **Done** (`Tests/M8-09_Playtest_Fixes_Checklist.md`).
10. Save slots, a weapons stash and changing trader stock (0.8.10). **Done** (`Tests/M8-10_Saves_Stash_Traders_Checklist.md`).
11. A minimap that fills in as you explore (0.8.11). **Done** (`Tests/M8-11_Minimap_Checklist.md`).
12. A better mix of small and large rooms (0.8.12). **Done** (`Tests/M8-12_Room_Mix_Checklist.md`).
13. Two pistols at once (0.8.13). **Done** (`Tests/M8-13_Two_Pistols_Checklist.md`).
14. The Forgotten Fortress, part two (0.8.14). **Done** (`Tests/M8-14_Fortress_Part_Two_Checklist.md`).

## Milestone 9: New enemies (0.9.x)
1. The Mimic (0.9.1). **Done** (`Tests/M9-01_Mimic_Checklist.md`).
2. The Wraith (0.9.2). **Done** (`Tests/M9-02_Wraith_Checklist.md`).

## Milestone 10: The hideout (0.10.x)
See [HIDEOUT_PLAN.md](../GameDesign/HIDEOUT_PLAN.md).
1. Materials and station levels (0.10.1). **Done** (`Tests/M10-01_Stations_Checklist.md`).
2. Medical and alchemy stations (0.10.2). **Done** (`Tests/M10-02_Medical_Alchemy_Checklist.md`).
3. The room: a larger hub, stations that change as they are upgraded, and the host's hideout shown to the group (0.10.3). **Done** (`Tests/M10-03_Room_Checklist.md`).
4. Your own body: steady arms when looking down, and a figure that shows only what is worn (0.10.4). **Done** (`Tests/M10-04_Own_Body_Checklist.md`).

## Milestone 11: A hub you rebuild, and a longer climb (0.11.x)
1. The plaza (0.11.1). **Built; awaiting playtest** (`Tests/M11-01_Plaza_Checklist.md`).
2. Finding people and restoring their areas (0.11.2). **Built; awaiting playtest** (`Tests/M11-02_Restoring_Checklist.md`).
3. Ten danger levels, the Abyss, shrines and locked portals (0.11.3). **Built; awaiting playtest** (`Tests/M11-03_Danger_Checklist.md`).
4. Item grades, new Epics, loot by danger and the reward chest (0.11.4). **Built; awaiting playtest** (`Tests/M11-04_Gear_Checklist.md`).
5. One upgrade per area (0.11.5). **Built; awaiting playtest** (`Tests/M11-05_Area_Levels_Checklist.md`).
6. The Trophy Hall (0.11.6). **Built; awaiting playtest** (`Tests/M11-06_Trophy_Hall_Checklist.md`).
7. Training: dummies and sparring (0.11.7). **Built; awaiting playtest** (`Tests/M11-07_Sparring_Checklist.md`).
8. The Library's story quests (0.11.8). **Built; awaiting playtest** (`Tests/M11-08_Library_Checklist.md`).
9. Decorations (0.11.9). **Built; awaiting playtest** (`Tests/M11-09_Decorations_Checklist.md`).

Later, planned separately: the Garden, arena trials and the journal.

## Milestone 13: Music and atmosphere (0.13.x)
1. Ember eyes, drowned skin, and a list of unused store packs (0.13.1). **Built; awaiting playtest** (`Tests/M13_Music_and_Atmosphere_Checklist.md`).
2. Music for the hub and the three places, with a slider (0.13.2). **Built; awaiting playtest.**
3. Music for fights that builds with the danger, and the boss's own piece (0.13.3). **Built; awaiting playtest.**
4. The sound of each place, echo by room size, and sudden silences (0.13.4). **Built; awaiting playtest.**
5. First-time hints, one loudness pass and an updated playtest sheet, `Tests/Playtest_0.14.6.md` (0.13.5). **Built; awaiting playtest.**

## Milestone 14: Sound effects to match the music (0.14.x)
1. Footsteps by floor, foot and armour, and walls that muffle (0.14.1). **Built; awaiting playtest** (`Tests/M14_Sound_Checklist.md`).
2. Guns, blows and falls (0.14.2). **Built; awaiting playtest.**
3. A voice for each enemy (0.14.3). **Built; awaiting playtest.**
4. Traps, doors and the dungeon (0.14.4). **Built; awaiting playtest.**
5. The hub, the bag and one loudness pass, with an updated playtest sheet (0.14.5). **Built; awaiting playtest.**
6. Hands and wrists on every weapon, loading steps that touch the gun, and friends seeing them (0.14.6). **Built; awaiting playtest.**

Asked for after trying 0.14.6 and 0.14.7, outside the plan above:

1. New player people, faces and refitted clothes from the MakeHuman base (0.14.7). **Built; awaiting playtest.**
2. Two-handed and dagger holds, the white glow, the hideout's people, paving, portals and music, and a barrel sound (0.14.8). **Built; awaiting playtest.**
3. Aprons, a bounty board, richer wood and nine redesigned capes (0.14.9). **Built; playtested, notes in 0.14.10.**
4. The group's notes on 0.14.9: toxic gas, steps, hands, splitting, repairs, throwing training and rock, paper, scissors (0.14.10). **Built; awaiting playtest.**

## Milestone 15: Lifelike hands (0.15.x)

1. New bare hands, five skins, a fitted grip for every weapon, and swings, holds and recoil that move the whole arm (0.15.1). **Done; approved.**
2. Fitted grips for throwables, potions, bandages and loading tools, with small movements of the fingers, and the last three skins (0.15.2). **Done; approved.**
3. Leather gloves, steel gauntlets, wraps and sleeves refitted (0.15.3). **Done; approved.**
4. Friends and the hideout's people (0.15.4). **Done; awaiting playtest.**
5. Less lag for joining players: friends, enemies, blows and loot (0.15.5). **Built; awaiting playtest.**

Postponed: blood and dirt on the hands, with a setting.

## Milestone 16: Fixes and balance (0.16.x)

No new content: what is there made worth choosing between. The group's notes on 0.15.5 go first whenever they arrive.

1. Small faults (sash, elbows, Bram's and Vey's wraps, Vey's corner), and fresh money and balance reports (0.16.1). **Built; awaiting review.**
2. A job for every weapon (0.16.2). **Built; awaiting review.**
Money and prices, difficulty by depth, and choices for slower PCs moved to the end of Milestone 17, so that they are tuned once with everything in it.

## Milestone 17: Feel, daring and reward (0.17.x)

Better fights, a reason to go deeper and a reason to go again, from what is already there.

1. Weight on every blow, and bodies that react to where they are struck (0.17.1). **Built; awaiting review.**
2. A counter after a perfect block, and clearer danger (0.17.2). **Built; awaiting review.**
3. Wounds and blood that stay (0.17.3). **Built; awaiting review.**
4. Fortune, better finds the deeper you dare, and chests worth opening (0.17.4). **Built; awaiting review.**
5. New traps in the game's own style, better hidden, and a tell on walls that hide a secret room (0.17.5). **Built; awaiting review.**
6. A new inventory screen: your figures, gear laid out as it is worn, and framed item cards (0.17.6). **Built; awaiting review.**
7. Blessings: an altar on most floors, one of three, until you leave (0.17.7). **Built; awaiting review.**
8. A proper end to a run, and always a next goal (0.17.8). **Built; awaiting review.**
9. Weapon mastery: small perks and looks (0.17.9). **Built; awaiting review.**
10. Money and prices (0.17.10). **Built; awaiting review.**
11. Difficulty by depth (0.17.11). **Built; awaiting review.**
12. Graphics choices for slower PCs, and a build for the group (0.17.12). **Built; awaiting review.**
13. Playtest notes: mending and uncovering take time, noise carries two rooms, hidden ambushes, pacing bosses, chest and figure on the inventory screen (0.17.13). **Built; awaiting review.**
14. Enemies hear joined players' gunshots (0.17.14) and beasts their footsteps (0.17.15). **Built; awaiting review.**
15. The nearest co-op server, no accidental use in the hub, and only quests that can be done (0.17.16). **Built; awaiting review.**

## Milestone 18: the cave sanctuary

Asked for by the owner, from two concept pictures: a hub that feels deep underground, with places to unlock.

1. The whole cave in plain shapes (0.18.1). **Layout approved.**
2. One finished corner: fountain, light and smithy (0.18.2). **2 to 7 built; awaiting the owner's playtest. The full checks follow it.**
3. The whole cavern finished (0.18.3).
4. Every room its own place, and the Garden (0.18.4).
5. Barriers, and the cave opening up in stages (0.18.5).
6. The iron gate and the Gambler (0.18.6).
7. Life, sound and the group build (0.18.7).
8. Stonework split into four files, ready for a safe copy (0.18.8). **Built.**

## Milestone 19: one interface

Asked for by the owner, from their gothic interface concept. Approved pictures: `Docs/Art/Concept/UI_*.png`. Each step is played and approved before the next.

1. The sample: frames, shared parts, Inventory and Map tabs, and the bars in play (0.19.1). **Built, and its look approved.**
2. Chests, stash, traders and spoils (0.19.2). **Built and approved.**
3. The rest of the display in play: arrival, goals, messages, hints and bosses (0.19.3). **Built and approved.**
4. Character, Quests and Settings tabs, the pause menu, text size and plain backgrounds (0.19.4). **Built and approved.**
5. Hub menus, part 1: signs, crafting, gates and the other places (0.19.5). **Built and approved.**
6. Hub menus, part 2: boards, mirror, trainer, altar and the end of a run (0.19.6). **Done, approved in play.**
7. One build of the new cutlass animations, the theme music and the interface so far (0.19.7). **Done, approved in play.**
8. The main menu, save slots and a loading screen between the hub and the floors (0.19.8). **Done, approved in play.**
9. Co-op screens and small things; the old drawing code goes (0.19.9). **Done, approved in play.**
10. Full checks (0.19.10). **Done, approved in play.**
11. A mouse pointer, a game icon and a start-up scene of our own, all built on the dagger and briar. **Chosen by the owner (waisted blade, half-cooled, "Struck and forged"); done (0.20.2), and its look approved.**

## Phase 2: World, identity and discovery (proposed direction)

Phase 2 is a design direction, not a fully scheduled production milestone. It strengthens the reasons to descend: wealth, discovery and becoming a legend. See GDD v1.1 and [WORLD_AND_NARRATIVE.md](../GameDesign/WORLD_AND_NARRATIVE.md).

### Agreed design preferences
- Surface world: small, with a few isolated settlements struggling to survive.
- Mystery: both subtle environmental clues and major story revelations.
- Other explorers: friendly, neutral and hostile encounters.
- Atmosphere: grounded dark fantasy; grim, atmospheric, dangerous and believable.

### Proposed work areas (not yet committed)
- [ ] **World premise:** establish surface settlements and the relationship between surface life and underground resources.
- [ ] **Environmental storytelling:** journals, murals, expedition remnants, architecture and visual clues.
- [ ] **Expedition journal / bestiary:** record discovered enemies, regions, bosses and notable events.
- [ ] **Hub identity:** explore a lightweight trophy display and subtle signs of player progress.
- [ ] **Other explorers:** prototype friendly, neutral and hostile encounter patterns.
- [ ] **Legendary equipment:** develop named items with provenance and distinctive effects.
- [ ] **Region identity:** develop the Forgotten Depths and investigate future region concepts.

### Proposed region framework
1. The Forgotten Depths: starting crypts, collapsed passages and fortifications.
2. The Sunken City: flooded streets, homes and marketplaces.
3. The Living Hollows: natural caverns, fungal growth and wildlife.
4. The Buried Sanctum: older civilisation, ritual spaces and unfamiliar architecture.
5. The Abyss: deepest region, increasingly strange and unnatural.

These are working concepts, not a promise to build five regions in the next milestone.

### Suggested order
1. Complete Milestone 3 stage 6.
2. Review feedback and decide what needs improvement.
3. Add a small number of environmental story moments to existing content.
4. Consider a lightweight journal/bestiary.
5. Prototype one other-explorer encounter.
6. Plan additional regions only when current content is stable.

## Later possibilities (unscheduled)

- Broader skill branches for combat, firearms, survival, scavenging and crafting, possibly with experience from using and maintaining weapons and gear.
- Expanded secure storage through progression, quests or purchases (the Smuggler's Satchel quest is the first).
- More bosses, elites, enemy factions (such as supernatural creatures) and dungeon themes.
- More firearms (blunderbuss, flintlock rifle) and throwables (smoke bombs, poison flasks, grenades).
- Full art, audio, menus and HUD pass in place of the greybox and overlays.
- Cooperative multiplayer for two to four players (long-term stretch goal).

## Milestone 12: smooth and consistent

Asked for by the owner: 60 frames a second as the least, and motion that feels smooth and consistent.

0. Smoother motion (0.12.0): feet, limbs, charges and shoves carry on from frame to frame; sounds unpacked ahead of time; even light on the player's hands; a smoothness meter for testing. **Built; awaiting playtest** (`Tests/M12-00_Smooth_Motion_Checklist.md`).
1. Art sample (0.12.1): painted hands with forearm wraps, the Cutlass and the Flintlock Pistol, plain to Exquisite. **Done; look approved** (`Tests/M12-01_Art_Sample_Checklist.md`).
2. All held weapons (0.12.2): a painted model for every weapon and throwable, grades friends can see, and what enemies carry. **Done; look approved** (`Tests/M12-02_Weapons_Checklist.md`).
3. Our own people, clothes and armour (0.12.3): five characters to choose from, ragged clothes and all 17 pieces of armour, with no character pack. **Done; look approved** (`Tests/M12-03_People_Checklist.md`).
4. Loot and small items (0.12.4): a softer ground glow and new inventory pictures. **Built; awaiting playtest**.
5. Hollows and Brigands of our own (0.12.5). **Built; awaiting playtest**.
6. Grave Warden, Barrow Knight and Carrion Abbot of our own (0.12.6). **Built; awaiting playtest**.
7. War Dog, Bloated Crawler, Mimic and Wraith of our own (0.12.7). **Built; awaiting playtest**.
8. The Dungeon rebuilt in our own style, with the same rooms (0.12.8). **Built; awaiting playtest**.
9. The Sunken Cathedral (0.12.9). **Built; awaiting playtest**.
10. The Forgotten Fortress (0.12.10). **Built; awaiting playtest**.
11. The hub and its seven traders (0.12.11). **Built; awaiting playtest**.
12. Final pass, credits page and playtest build (0.12.12). **Built; awaiting playtest**.
13. Fault pass: clipping, missing surfaces and lighting (0.12.13). **Built; awaiting playtest**.

The look all of these follow is in `Docs/Art/STYLE_GUIDE.md`. One checklist covers them: `Tests/M12-04_One_Art_Style_Checklist.md`.

## Development guard rails

- Keep the game playable and testable at each milestone.
- Do not start several major systems at once.
- Prefer small prototypes for uncertain features.
- Treat the roadmap as a living plan; update it when playtesting provides evidence.
- Distinguish implemented features, planned work and exploratory concepts.
