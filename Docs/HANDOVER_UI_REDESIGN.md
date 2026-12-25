# PROJECT: DEEPFALL: handover for the UI redesign

Written 25 December 2026, at version 0.18.7. Paste all of this into a new chat opened on `F:\Unity\PROJECT-DEEPFALL`.

**What I want from this chat:** redesign the game's user interface. Start in planning mode: look at the current screens and my reference, ask me questions, show me concept pictures, and write a plan for my approval. Don't write code before I approve it.

---

## 1. The game

A first-person dark fantasy dungeon survival roguelite for PC, with flintlocks, melee and co-op for up to four. Players set out from an underground hub, fight and loot their way down, and choose when to leave. Dying loses what they carry. The feel to aim for is Dark and Darker and Hunt: Showdown.

- **Engine:** Unity 6.7 LTS, URP, at `F:\Unity\6000.7.0f1\Editor\Unity.exe`. The Unity project is in `Game/`.
- **Blender:** `F:\Blender\blender.exe`, used by scripts in `Game/ArtSource` to make models, pictures and sounds.
- **Co-op:** Netcode for GameObjects, joined by code.

## 2. How to work with me

- Plan first. Ask questions until you are 95% sure what to build.
- Keep it lean: short replies, few tool calls, read only the lines you need.
- For anything visual, show me one finished sample, then do the rest in that style once I approve. Show before and after pictures.
- While we are working on looks: compile, photograph the changed screens, build, and hand over. **I test first. Run the full automated tests once, after I'm happy**, not after every step.
- Never commit or push without my yes. Group work into larger commits.
- Our own art only: no store assets and no copied designs. The existing store packs stay on disk for testing but must never go into Git.
- Stay inside `F:\Unity\PROJECT-DEEPFALL` (and `F:\Blender`). Ask before downloading anything.
- Everything must look the same for every player in co-op.
- At least 60 fps, on an older gaming PC (GTX 1060 class) at the Low setting.
- Plain British English, in documents and in the game.

`CLAUDE.md` holds the project's rules and is loaded automatically.

## 3. Where things stand

- **Version 0.18.7** is built: `Builds/DEEPFALL-0.18.7.zip`. It holds the new cave hub (0.18.1 to 0.18.7).
- **I haven't playtested 0.18.7 yet.** Restoring an area, picking from the Garden, the iron gate and the Gambler's crates have been checked only in code and still pictures. My playtest notes come before UI work when they arrive.
- **The automated tests haven't been run since 0.18.1**, when all 1,212 passed.
- **Nothing since 0.17.12 is in Git.** Everything from 0.17.13 on exists only on this PC. The branch is `untested/0.12.13`, last commit `cbfed51`, and GitHub matches it. `main` stays at 0.10.4 until the group playtest.

**Before the next commit:**
1. `Game/Assets/_Project/Models/Places/Stonework.asset` is about 106 million bytes, over GitHub's 100 MB limit. Split or slim it first, or the push will fail.
2. Never commit `Game/Assets/feedback.txt` (it's mine), `Builds/`, `__pycache__` or any store pack.

**Set aside until I ask:** new enemies, journal and story, arena trials, blood and dirt on hands, sparks at the forge.

## 4. Where to look

| Path | What it holds |
|---|---|
| `Docs/GameDesign/GDD.md` | The design. Don't rewrite it; put ideas in `GDD_PROPOSED_CHANGES.md` |
| `Docs/Art/STYLE_GUIDE.md` | The approved look: angular, painted, worn, warm firelight on cool stone |
| `Docs/Art/Concept/` | My concept art, including the interface |
| `Docs/Decisions/DECISIONS.md` | Why things are as they are, newest first |
| `Docs/Roadmap/ROADMAP.md`, `CHANGELOG.md` | What was done and when |
| `Docs/Playtesting/How to play.txt` | Player guide, with every control |
| `Game/Assets/_Project/Scripts/Runtime/` | The game's code, in folders by subject |
| `Game/Assets/_Project/Scripts/Editor/` | Code that **builds** the scenes, prefabs and models |
| `Game/Assets/_Project/Tests/EditMode/` | Automated tests |

**The scenes are made by code.** `PlayerTestLevelBuilder` (many files) creates every scene and prefab. Changes made by hand in the Unity editor are lost at the next rebuild, so change the builder instead.

## 5. Building, testing and photographing

Close the Unity editor first. Run these from the project folder. Only one Unity job can use the project at a time, and nothing under `Game/` should be edited while one runs.

```powershell
powershell -ExecutionPolicy Bypass -File Tools/level.ps1
```

| Script | What it does | When |
|---|---|---|
| `Tools/level.ps1` | Rebuilds every scene, prefab and model | After changing `Scripts/Editor` |
| `Tools/hub.ps1` | Rebuilds the hub only, with pictures in `Builds/Poses` | Quick hub work |
| `Tools/build.ps1` | Makes the game and zip in `Builds/DEEPFALL-<version>` | To play or photograph changes |
| `Tools/screens.ps1` | Photographs the built game's screens into its `UiShots` folder | After every UI change |
| `Tools/tests.ps1` | Runs all automated tests | Once I'm happy |

`screens.ps1` options:
- `-Part pages`: inventory, stash, traders and the end-of-run screen. The quick one.
- `-Part hub`: every hub menu, pause, settings and save slots, then the first dungeon screens, map and altar.
- `-Width 2560 -Height 1440`: another screen size. Check a 1440p and an ultrawide size as well as 1080p.

It plays on a save of its own, so real saves are safe. `UiShots.cs` decides what is photographed; add new screens there.

**Each version:** set `bundleVersion` in `Game/ProjectSettings/ProjectSettings.asset`, add a matching `## [x.y.z] - date` entry at the top of `CHANGELOG.md` (a test checks they agree), and update the version in `How to play.txt`. Numbers go 0.MILESTONE.CHANGE, so the UI redesign would be **0.19.1** onwards. Record notable decisions in `DECISIONS.md`.

## 6. The interface today

See `Builds/Poses/UI_Now_0.18.7.png` for ten screens on one sheet, and `Builds/DEEPFALL-0.18.7/UiShots/` for all of them.

**Two drawing systems are mixed:**
- **uGUI (canvas):** `InventoryScreen` (nine files), `PlayerHud` (health, stamina, prompt, held weapon), `Minimap`. The HUD is laid out in `Editor/PlayerTestLevelBuilder.cs`, from about line 1040.
- **IMGUI (`OnGUI`), written as placeholders:** everything else, in about 30 files.

**The shared look is `Runtime/UI/UiTheme.cs`:** colours, fonts, text styles, frames, bars, dividers and popups, for both systems. Its frames are drawn in code. Change it and most screens follow. Some screens still have colours of their own, `PlayerHud` most of all.
- Fonts: **Cinzel** for titles, **EB Garamond** for text. Both are free to use, with licences beside them in `Resources/Fonts`.
- Colours: charcoal `#121113`, panel `#1b191c`, silver `#8f8a86`, parchment `#e6dccb`, grey `#9a9188`, gold `#d9b45a`, health `#9c1f1a`, stamina `#3f8a55`, danger `#d0503c`.
- Everything is sized for 1080p and scaled by `UiTheme.U(size)`. Keep 40 px clear at the edges.

| Screens | Files |
|---|---|
| Inventory, gear, stash, traders, chests, tooltips | `UI/InventoryScreen*.cs`, `CharacterSheet`, `FigurePreview`, `ItemArt`, `ItemTooltipText`, `BoardArt` |
| In play | `UI/PlayerHud`, `Hotbar`, `Minimap`, `ObjectiveTracker`, `ScoreDisplay`, `EliteHealthBar` |
| Fight feedback | `UI/HitFeedback`, `CombatHints`, `DangerMarks` |
| Hints and choices | `UI/FirstHints`, `HintRules`, `BlessingPanel` |
| Pause, settings, saves, credits | `UI/PauseMenu`, `SettingsPanel`, `SaveSlotScreen`, `Credits` |
| End of a run | `UI/RunSummary` |
| Hub menus on a shared base, `Hub/HubMenu.cs` | `AreaSign`, `DecorTable`, `ExpeditionGate`, `GamblerTable`, `RewardChest`, `SparringRing`, `StationMenu`, `StoryDesk`, `WeaponRack` |
| Hub menus drawn on their own | `Hub/HubController`, `HubNpc`, `QuestBoard`, `RecordsBoard` (also the mirror), `Trainer`, `CoopBoard` |
| Co-op | `Net/CoopPartyList`, `CoopAvatar` (names), `CoopPings`, `CoopReviver`, `CoopSpectator`, `CoopDirector`, `PlayerDowned`, `GestureWheel`, `HandGame` |
| Small things | `UI/VersionLabel`, `FrameCounter`; `Dungeon/Captive`, `Player/DeathCamera` |

**Must keep working:**
- Drag and drop, R to rotate, right-click to use or move, Shift + right-click to stash, Ctrl or Shift drag to split a stack, dragging a repair kit onto gear, and dragging out to drop.
- Items in a chest coming to light one at a time, rarer ones slower.
- Menus set `PlayerInputHandler.MenuOpen` while open, and close with Esc, the use key or by walking away.
- The game carries on behind the altar's blessing choice.
- Changed keys (Settings, Controls) must show correctly in prompts.
- HUD parts fade when they don't matter (`UiFade`).
- The bottom-left label reads "Development Build   Alpha x.y.z".
- Text stays readable from a couch or laptop: don't go below today's sizes.

**Weak points I can see in the pictures:**
- Two looks side by side: the inventory has metal-cornered boards, while quest board, settings, signs and pause are plain dark boxes.
- Hub menus are mostly text and wide grey buttons, with large empty areas and no pictures of the item, person or place.
- Settings are rows of buttons that change when clicked, not sliders, switches or lists.
- Messages overlap other things: a notice covers the quest board's text, long banners run across the map, and the tooltip hides the backpack, pouch and help text.
- Parts of the HUD show faintly behind open menus.
- The inventory's help is two long lines of small text.
- No main menu: the game opens with a welcome popup in the hub.
- Mouse and keyboard only. Controllers aren't supported.

## 7. The direction

My main reference is `Docs/Art/Concept/Project_ Deepfall Gothic Inventory UI.png`: ornate, thorned silver frames on near-black, tabs along the top (Character, Inventory, Quests, Map, Journal, Settings), gear laid out round the body, a stats column, item categories, framed bars and hotbar, and purse in the corner. The 0.17.6 inventory was a first step towards it, and I asked then to keep the live character figure on the right.

It differs from the game in ways that need my answer:
- It is drawn as pixel art; the game is painted 3D.
- It uses green for what is selected; the game uses gold. Green is also the Uncommon rarity colour.
- It shows levels, strength, agility, intellect, luck and a weight limit, none of which exist in the game. Don't add them without asking.
- It shows a Journal, which doesn't exist yet.

## 8. Questions to settle first

1. How close to the reference: ornate thorned frames everywhere, or ornate for menus and minimal in play?
2. Gold, green or another colour for selected things?
3. One tabbed screen for character, quests, map and settings, or separate screens as now?
4. How much should show on screen during play?
5. Should there be a proper main menu?
6. Which screens first? I'd suggest the inventory and the in-play HUD as the sample.
7. Is controller support wanted, now or later? It affects how every menu is built.
8. Any text size, colour-blind or other accessibility options?

**Technical suggestion, to confirm in the plan:** move the placeholder menus to uGUI one group at a time, on a shared set of parts (board, tab, button, slot, bar, slider, notice), since the inventory, HUD and map already use it. IMGUI limits animation and controller support. Keep the game playable after every step.

**Possible order:** shared parts and sample → inventory and tooltips → in-play HUD and notices → hub menus → pause, settings, saves and main menu → co-op screens → full checks.

## 9. First steps for the new chat

1. Read `CLAUDE.md` and this file. Check `git status` and the version, in case things have moved on.
2. Look at `Builds/Poses/UI_Now_0.18.7.png` and the interface concept picture.
3. Ask me whether I have playtest notes from 0.18.7.
4. Go into planning mode, ask me the questions in section 8, and show me concept pictures before any code.
