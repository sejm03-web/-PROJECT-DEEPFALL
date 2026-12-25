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

## Interface

Rebuilt in milestone 19. The reasons are in `Docs/Decisions/DECISIONS.md` (0.19.1 to 0.19.10) and the look is in `Docs/Art/STYLE_GUIDE.md`.

- **One drawing system.** Everything is on canvases (uGUI). Nothing uses `OnGUI`, and a test keeps it that way.
- **A page of 1920 by 1080 units**, measured from the top left and scaled to fit the screen, whatever its shape.
- **One picture of parts.** `Game/ArtSource/uiframes.py` draws every frame, bar, slot and sign into one picture and writes the table saying where each lies. `UiArt` cuts it up.
- **Shared parts** are in `Runtime/UI/Kit`:

| Part | For |
|---|---|
| `UiKit` | Boards, frames, rules, words and key signs |
| `UiControls` | Buttons, sliders, switches, choices and scrolling lists |
| `UiTile`, `ItemCard`, `UiParts` | Items, items to choose from, pictures in frames and prices |
| `UiBar` | Health, stamina, guard and progress |
| `UiTabs` | The tabs of the character screen |
| `MenuPage` | A menu on a board of its own: every hub menu, the spoils and the end of a run |
| `Reading` | Text size and plain backgrounds |
| `Screens` | What stands aside while a menu is open |
| `Notices` | Messages, shown at the left in play and at the foot of an open menu |

- **What comes and goes in play** is asked for every frame through `Moments` (progress, banners, being down, watching, the gesture wheel, death) and is gone the moment nobody asks.
- **Names and marks** belong to the hub or floor they were made in. Friends outlive both, so their signs are made afresh on arrival.
- **Mouse and keyboard only.** Controller support is not planned.
- **The mouse pointer** is `DaggerPointer`. Whatever finds something to click under the mouse calls `DaggerPointer.Lit()` each frame, and the dagger is gold for as long as it does. New menus built from `UiControls` need do nothing.
- **The start-up scene** is `Opening`, a silent film over the main menu, with the game's own sounds laid on in code so that they follow the volume settings. If the film can't play, the menu simply opens.
- **The mouse pointer** is `DaggerPointer`, a picture on a canvas above all others. Windows' own pointer is invisible while it shows, as Windows shrinks any pointer of a game's own to 32 dots and Unity's `ForceSoftware` brings back the plain arrow. Whatever can be clicked calls `DaggerPointer.Lit()` each frame the mouse is over it.
- **The icon, the pointer and the film** are made by `Game/ArtSource/mark.py`. Every build sets the icon (`GameIcon`).

### Checking the interface

| Script | What it checks |
|---|---|
| `Tools/screens.ps1 -Part ...` | Photographs the built game: `pages`, `tabs`, `play`, `hub`, `menus`, `boards`, `main`, `mainopening`. Takes `-Width` and `-Height` |
| `Tools/screens.ps1 -Part clicks`, `hubclicks`, `boardclicks`, `mainclicks` | Works the menus by mouse and keyboard, and says how many steps did what they should |
| `Tools/pair.ps1` | Two copies of the game play a trip together. Takes `-Largest` for the largest text |

## People and monsters

- Shapes are text files in `Game/ArtSource/Monsters` and `Game/ArtSource/Townsfolk`. A face written `f Name@0.42 ...` has a tone of its own: `Name` is a colour in `ArtSource/Tones.txt`, and the number runs from its darkest (0) to its lightest (1).
- `PaintedTones` paints every colour as a narrow band on one small sheet and gives the one material they share. `OwnPeople.Tones` lays each facet on its band and cuts a lighter line along every ridge.
- After the shape, `tip` ends a chain of bones that cloth hangs on, `half` is a plate that goes part of the way with the arm, and `open` is a jaw. `OwnPeople.Loosen` reads them and `LooseParts` moves them, after whatever moves the body.
- Players are read from `ArtSource/Players` in the same way (0.20.4): `Frame.txt` has the skeleton and the bare bodies, `Person_n.txt` each person's own rags and head, and one file for each piece of armour in both builds. Bare hands keep their own file and pictures. Everybody shares one skeleton of 74 joints, with six for shoulder plates and sixteen for hanging cloth, so one `LooseParts` serves whatever is worn.
- `PaintedTones.Grades` gives the sheet four times over, one for how well made armour is. The bands are in the same places, so a change of grade is a change of material. `Dye` is grey, and is multiplied by the player's colour.
- Each piece has two more shapes, for close to breaking and broken, on the same bones. They are about two thirds of all the shapes there are, so they're kept apart in `Resources/Figures/Worn` (`WornShapes`) and fetched only when somebody's armour comes to that. `FigureGear.Damage` holds two bits for each piece, and is sent to friends with the rest of what is worn.
- `CrawlerParts`, `MimicParts` and `WraithParts` have skeletons of their own, which `OwnMonsters.Beast` builds into their prefabs. `CrawlerLegs`, `CrawlerSwell`, `Mimic` and `Wraith` move them.
- `Tools/pictures.ps1 -Of FolkSheet.Render` photographs the hub's people, and `-Of MonsterPoses.Render` the enemies.

## Future compatibility

- Cooperative multiplayer is a stretch goal. Early systems should avoid choices that make it unnecessarily hard later, without adding multiplayer complexity now (GDD section 21).

## Open questions

- Networking approach for future co-op
- Save data format
- Data-driven item and enemy definitions (for example ScriptableObjects)
