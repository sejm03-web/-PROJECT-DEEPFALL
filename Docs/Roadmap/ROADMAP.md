# Roadmap

Development proceeds through small, independently testable milestones (GDD section 19). New features are introduced only when the systems beneath them are stable.

## Milestone 1: First playable prototype

Goal: demonstrate the complete basic expedition loop before adding more content. Scope is taken from GDD section 18.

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
6. Feedback and build (0.3.6): playtest reports, fixes, a balance pass and a new shareable build.

## Later milestones (not yet scheduled)

Drawn from the GDD; ordering and breakdown to be decided. (Endless survival mode, the basic hub, permanent upgrades and the protected pouch were built in milestone 2; quests, the blacksmith and armourer, and the first boss are planned for milestone 3.)

- Skill branches for permanent progression (combat, firearms, survival, scavenging, crafting), possibly with experience from using and maintaining weapons and gear
- Expanding secure storage through progression, quests or purchases
- More bosses, elites and enemy factions (supernatural creatures)
- More throwables (smoke bombs, poison flasks, grenades) and firearms (blunderbuss, flintlock rifle)
- Additional dungeon themes
- Art, audio and proper menus and HUD in place of the greybox and overlays
- Cooperative multiplayer (stretch goal)
