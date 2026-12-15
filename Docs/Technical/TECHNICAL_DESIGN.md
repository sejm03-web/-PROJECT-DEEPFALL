# Technical Design

Status: stub. Sections below are to be filled in as technical decisions are made. Record each decision in `Docs/Decisions/DECISIONS.md`.

## Engine and tooling

- Engine: Unity
- Unity version: Unity 6.7 LTS (6000.7.0f1), project created from the URP Blank template
- Render pipeline: Universal Render Pipeline (URP)
- Input system: new Unity Input System package
- Version control: Git, with Git LFS for large binary assets (see `.gitattributes`)

## Systems (from GDD)

Each system should be designed to be independently testable and reusable between expedition and endless modes.

- Player controller (first-person movement, stamina, health)
- Combat (melee, firearms, throwables, blocking/parrying/dodging)
- Enemy AI and behaviours
- Inventory (grid-based) and equipment slots
- Loot (containers, enemy drops, rarity)
- Procedural dungeon generation (modular rooms, guaranteed valid routes, multiple themes)
- Extraction and death handling
- Persistence (permanent progression, hub storage)

## Future compatibility

- Cooperative multiplayer is a stretch goal. Early systems should avoid choices that make it unnecessarily hard later, without adding multiplayer complexity now (GDD section 21).

## Open questions

- Networking approach for future co-op
- Save data format
- Data-driven item and enemy definitions (for example ScriptableObjects)
