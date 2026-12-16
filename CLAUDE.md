# CLAUDE.md

Guidance for Claude when working in this repository.

## Project

PROJECT: DEEPFALL is a first-person dark fantasy dungeon survival roguelite for PC, built in Unity. The Game Design Document at `Docs/GameDesign/GDD.md` is the source of truth for design intent.

## Working rules

- **Do not make any changes until you have 95% confidence in what you need to build.** Ask the owner follow-up questions until you reach that confidence.
- **Keep work lean on tokens.** Combine tool calls; read only the lines needed (grep or line ranges, not whole files); build and run tests once per change; take screenshots only for visual changes; batch questions; keep replies short.
- **Always ask the owner to review changes before committing.** Show what changed (file list and contents or a diff) and wait for approval. Never commit or push without it.
- Do not rewrite or reinterpret the GDD without being asked. Propose changes and let the owner decide.
- Record notable design or technical decisions in `Docs/Decisions/DECISIONS.md`.
- Update `CHANGELOG.md` for notable changes.
- Keep to the agreed roadmap and the immediate priorities in GDD section 14; do not add features outside them unprompted. Phase 2 ideas in the GDD and `Docs/GameDesign/WORLD_AND_NARRATIVE.md` are proposals, not commitments.
- Build in small, independently testable milestones (GDD section 15).

## Structure

- `Docs/` design, technical, roadmap and decision documents
- `Game/` the Unity project (automated tests live inside it)
- `Tests/` test plans and playtest notes

## Conventions

- Documents are Markdown, written in British English.
- Commit messages: short imperative summary line, optional body explaining why.
