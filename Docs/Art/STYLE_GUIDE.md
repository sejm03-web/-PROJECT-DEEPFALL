# DEEPFALL style guide

Every model, room and light in the game is judged against this page. The weapons (0.12.2) and people (0.12.3) set the look; everything since follows them. The concept art in `Docs/Art/Concept/` shows the mood to aim for.

## Shape

- Large, clear, angular planes. Flat faces, not smoothed ones.
- Slightly uneven. Nothing is perfectly straight, round or evenly spaced.
- Recognisable by outline alone, in the dark, at ten metres.
- Detail sits where the eye goes first (faces, hilts, locks, doorways) and is left out elsewhere.

## Surface

- Painted, not photographic: dark middle tones, thin bright worn edges, grime in the hollows.
- Things are old and used. New and clean means precious.
- Loot shows its rarity in its materials: iron and cord, then brass and leather, then silver and engraving, then dark steel, gold and a gem.
- Grades show as wear: rusty for Plain, polished for Exquisite.

## Colour

| Use | Colour |
|---|---|
| Stone, iron, night | Charcoal and blue-grey |
| Wood, leather, earth | Browns |
| Banners, sashes, the Church | Deep red |
| Anything burning | Orange |
| Magic, spirits and deep water only | Teal |
| Rarity | White, green, blue, purple, gold: on loot only |

## Light

- Warm pools from things that burn. Cool, dim light everywhere else.
- Every warm light has a flame you can find.
- Stone stays readable between the flames. Enemies, loot and ways out are never lost in black.
- A light may guide the player: a lit doorway, a glow round a corner.

## Horror

- Gaunt faces, bone, torn cloth, dried blood and old wounds.
- No fresh gore.

## The places

| Place | Stone | Shapes | Light | Signs |
|---|---|---|---|---|
| The Dungeon | Brown-grey | Round vaults, thick pillars | Orange torches and braziers | Red banners, bones, cages |
| The Sunken Cathedral | Green-grey, damp | Tall pointed arches, columns | Teal shafts, few candles | Hooded statues, still water |
| The Forgotten Fortress | Cold blue-grey | Battlements, broken walls, timber props | Dim cavern glow, guttering fires | Mud, roots, fallen masonry |
| The hub | Mixed, mended | Homely buildings round a plaza | Warm windows, hearths | Work, trade and trophies |

## Movement

Approved by the owner with the cutlass, which the other weapons follow.

- **Heavy, not slow.** The weight is in the build-up and the follow-through. The times belong to balance.
- **Drawing back:** most of the way early, then it hangs there loaded, still creeping. The body goes first, then shoulder, elbow, wrist and blade.
- **The blow:** the blade lags behind the hand, then whips through, quickest where it hits.
- **Afterwards:** it carries on past, sinks with its own weight and comes back slower. In a run of blows it flows into the next.
- **The rest of the body answers:** the free arm balances, the view leans a degree or two, and a blocked blow runs from the hand down the arm to the trunk.
- **Nothing is stamped out.** Repeated movements have at least two versions, the same where they hit.
- **Nothing jumps.** Everything eases from wherever it was, and can be cut short at any moment.
- **Joints stay human,** and hands and blades keep out of the middle of the view except as they strike.
- Judge movement by watching it, at full speed and slowed down (`Tools/film.ps1`), never from stills.

## Making new pieces

- Everything is made in the project: in code (`PaintedShape`, `ItemShapes`, `PaintedWeapons`) or by the Blender scripts in `Game/ArtSource`. No store models.
- Use the shared surfaces (`PaintedSurfaces`), so things made months apart still match.
- Compare every new piece beside a finished one, in the game's own light, before calling it done.
