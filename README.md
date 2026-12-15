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
