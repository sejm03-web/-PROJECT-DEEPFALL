# Roadmap

Development proceeds through small, independently testable milestones (GDD section 19). New features are introduced only when the systems beneath them are stable.

## Milestone 1: First playable prototype

Goal: demonstrate the complete basic expedition loop before adding more content. Scope is taken from GDD section 18.

- [x] First-person movement
- [x] Basic interaction
- [ ] Fist combat
- [ ] One melee weapon
- [ ] One flintlock firearm
- [ ] One throwable
- [ ] Two enemy types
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
   - B. Test enemy: navigation, the Hollow (an undead melee enemy with telegraphed attacks, poise and stagger), an arena and a lever to summon more. **Built; awaiting playtest** (`Tests/M1-03B_Enemy_Checklist.md`).
4. Items: data-driven item definitions, loot containers and loot tables, grid inventory and inventory screen, equipment slots with armour, consumables, Hollow drops (brought forward from step 7). **Done** (`Tests/M1-04_Items_Checklist.md`).
5. Dungeon: six greybox room templates assembled by a seeded generator with a guaranteed route, side branches and loops; enemies and loot placed by room type and danger level (`Scenes/Dungeon`). **Done**.
6. The loop: extraction point, death and restart, minimal hub with stash, sell point and save/load. **Done**.
7. Fill out: flintlock with deliberate reload, one throwable, second enemy type (and its loot drops). **Built; awaiting playtest** (`Tests/M1-07_Firearms_Checklist.md`).

### Minimal hub (proposed addition to the section 18 scope)

A bare-bones hub from the start, because it is foundational to the loop and forces persistence to be designed early. Greybox only: no traders, quests or crafting yet. The hub is a small walkable first-person space whose stations open menus.

- [x] Hub scene as the spawn point, and the return point after extraction or death
- [x] Expedition entrance
- [x] Basic stash for storing items
- [x] Basic sell point for valuables, with a currency balance
- [x] Save and load for stash and currency

## Later milestones (not yet scheduled)

Drawn from the GDD; ordering and breakdown to be decided.

- Full hub and economy (blacksmith, armourer, general merchant, training area, quest board)
- Permanent progression
- Secure storage and death item preservation
- Quests and trader reputation
- Boss encounters
- Endless survival mode
- Additional dungeon themes
- Cooperative multiplayer (stretch goal)
