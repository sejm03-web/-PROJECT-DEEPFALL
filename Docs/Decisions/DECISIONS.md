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
