# PROJECT: DEEPFALL

A first-person dark fantasy dungeon survival roguelite set in a flintlock-era world.

Start with nothing. Scavenge, fight and descend through procedurally generated dungeons, then decide whether to extract with your loot or push deeper. Recovered equipment and valuables feed permanent progression between expeditions.

## Status

Early prototype (see the [changelog](CHANGELOG.md) for the current version). The full loop is playable in greybox: hub, procedural dungeons over several floors, melee and flintlock combat, loot, extraction, coins, a merchant and permanent upgrades.

## Playtesting

1. In the Unity editor, choose **DEEPFALL > Build Windows** (or ask Claude to run it with the editor closed).
2. The build appears in `Builds/DEEPFALL-<version>/`, with a zip of it beside it. `Builds/` is not kept in Git.
3. Send the zip. Testers unzip it and run `DEEPFALL.exe`; `How to play.txt` inside explains the controls, the goal, what to report and where their save lives.

Testing keys (F5 to F9 in the dungeon, Shift + F9 and Shift + F10 in the hub) only work in the editor, not in builds for testers.

## Art packs

The game uses Asset Store packs that are licensed for use in the game but not for sharing, so they are not in this repository (see `.gitignore`). Without them the game builds and plays in greybox. To get the art, add each pack to your Unity account and import it into `Game/Assets/`, then run **DEEPFALL > Build Player Test Level**, which also converts the pack's materials to URP:

- [Ultimate Low Poly Dungeon](https://assetstore.unity.com/packages/3d/environments/dungeons/ultimate-low-poly-dungeon-143535) by Broken Vector (free).
- [Low Poly Caribbean Pirate Weapons Pack](https://assetstore.unity.com/packages/3d/props/weapons/low-poly-caribbean-pirate-weapons-pack-310626) by Poly Ronin (free).
- [Fantasy Inventory Icons [Free]](https://assetstore.unity.com/packages/2d/gui/icons/fantasy-inventory-icons-free-143805) by Hippo (free). No longer used since 0.6.16.
- [RPG Essentials Sound Effects - FREE!](https://assetstore.unity.com/packages/audio/sound-fx/rpg-essentials-sound-effects-free-227708) by leohpaz (free).
- Footsteps - Essentials (free), for stone footsteps.

Each pack is optional: whatever is missing stays greybox, a coloured square or a generated sound. Concept art for the intended look is in `Docs/Art/Concept/`.

## At a glance

- **Genre:** First-person dark fantasy dungeon survival roguelite
- **Platform:** PC (Windows initially)
- **Modes:** Finite expeditions and endless survival
- **Players:** Single-player first, co-op planned as a future stretch goal

## Documentation

| Document | Purpose |
|---|---|
| [Game Design Document](Docs/GameDesign/GDD.md) | Vision, systems and scope (source of truth for design) |
| [Technical Design](Docs/Technical/TECHNICAL_DESIGN.md) | Architecture and technical decisions |
| [Roadmap](Docs/Roadmap/ROADMAP.md) | Milestones and prototype scope |
| [Decisions](Docs/Decisions/DECISIONS.md) | Log of design and technical decisions |
| [Changelog](CHANGELOG.md) | Notable changes to the project |

## Repository layout

```
Docs/     Design, technical, roadmap and decision documents
Game/     Unity project
Tests/    Test plans and playtest notes
```
