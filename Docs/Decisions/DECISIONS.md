# Decisions Log

Record of design and technical decisions. Newest first. Add an entry whenever a significant decision is made or changed.

## Template

```
### YYYY-MM-DD: Short title
- Decision:
- Reason:
- Alternatives considered:
```

## Decisions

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
