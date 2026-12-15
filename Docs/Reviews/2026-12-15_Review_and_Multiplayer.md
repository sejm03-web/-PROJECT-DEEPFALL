# Review and multiplayer groundwork (after 0.4.6)

Written 2026-12-15, at v0.4.6, at the owner's request: go back over the work, then plan multiplayer. Nothing in this report has been changed in the project yet; every fix and suggestion waits for the owner's approval.

## 1. Where the code stands

- **Size:** 134 runtime scripts (about 20,000 lines) and the level builder (about 5,800 lines). 396 automated tests, all passing.
- **Shape:** one runtime assembly, folders by system (Combat, Enemies, Dungeon, Items, Hub, Persistence, UI and so on). Game rules that need no scene (prices, upgrades, quests, danger, scoring, generation) are plain C# classes with tests, which is the healthiest part of the codebase.
- **Three files have grown too large to change safely:**

  | File | Lines | What it mixes |
  |---|---|---|
  | `Enemies/EnemyController.cs` | 1,599 | senses, movement, patrols, attacks, firearms, door bashing, dormancy, crawlers, corpses, the gloat |
  | `UI/InventoryScreen.cs` | 1,216 | layout, dragging, swapping, trading, tooltips, quick loot |
  | `Dungeon/DungeonRunner.cs` | 1,200 | generation, spawning, the run's danger clock, extraction, death, descent, scoring, the overlay |

  None of these is broken, but multiplayer touches all three, so splitting them first would make that work far safer (see section 5).

## 2. Fixes recommended

Ordered by how much they matter to players.

1. **The hub hearth never has anything to heal (my mistake in 0.4.6).** Health doesn't carry from the dungeon back to the hub: the hub always starts you at full health, and every new expedition starts at full health too. So the hearth only ever heals a full bar. Krelsis's idea only works if coming home hurt means something. Options:
   - **(a)** carry health and bleeding home from an extraction, and into the next expedition, so the hearth (and bandages bought in the hub) matter. This makes a rough extraction cost you something.
   - **(b)** leave health resetting and turn the hearth into a purely cosmetic fire.

   I recommend (a); it is a small change.
2. **The save can be lost if the game crashes at the wrong moment.** Saving writes a temporary file, deletes the old save, then renames the temporary file. A crash between the delete and the rename leaves no save, and loading doesn't look for the temporary file. A disk error while saving also isn't caught, so it would interrupt play. Fix: replace the file in one step, catch errors, and fall back to the temporary file when loading.
3. **Scoring recognises feats by their English names.** A kill is scored by checking the reason isn't "Perfect block", "Deeper" or "Escaped". It works today, but renaming a message would silently change scoring. Fix: pass a kind of feat alongside the text.
4. **Lookups every frame.** The score display searches the whole scene for a dungeon every frame while you're in the hub, and the container highlight does the same where there's no player. A lit log pile looks up the player every frame. Each is cheap now, but they add up. Fix: look once, or listen for the player and dungeon appearing.
5. **Small gaps:**
   - Perfect blocks are counted for each run but never shown, in the run log or anywhere else.
   - A gloating killer freezes in whatever pose it was in when you died, sometimes mid-swing.
   - The level builder only writes an item's price the first time the economy pass runs, so new items need their prices set separately. The tests caught this on 0.4.6; worth a note in the builder so it isn't missed again.

## 3. Checked and fine

- **The Carrion Abbot fix:** the boss has no wake range and ignores noise while dormant, so the only things that wake him now are the doors sealing or the ambush. He can't be drawn out early again.
- **Static events** (`DamageEvents`, `ScoreEvents`): everything that subscribes also unsubscribes, which matters because domain reload is turned off in the editor.
- **Asset Store packs:** none are tracked by Git, and everything falls back to greybox without them.
- **Dungeon generation** uses its own seeded random numbers, so the same seed always gives the same layout. This is good news for multiplayer (section 5).

## 4. The build against the design

The GDD is the source of truth, so these are proposals; I haven't changed it.

| GDD section | What it says | What's true now | Proposed update |
|---|---|---|---|
| §6.3 Throwables | "Other throwables remain future possibilities" | Throwing knives, axes, javelins, spears, rocks and bottles are in | Mark implemented, with their roles (damage and pick up again; noise to lure) |
| §13 Hub | Lists stash, traders, trainer, board, gates | Also hub figures, a hearth and quest notes | Add them |
| §19 Records | Expedition records are exploratory | A score and best score exist, in the run log too | Note scoring as the first player record |
| §21 Multiplayer | "Long-term stretch goal… avoid networking complexity" | The owner has chosen multiplayer as the next major push | Owner to rewrite: co-op for N players becomes the next milestone |
| §22 Priorities | "0.3.6 remains outstanding" | Milestones 3 and 4 are done; 0.4.6 is out | Bring up to date |

Also:
- **Roadmap:** it still says "Stage 0.3.6 remains the immediate outstanding priority" under milestone 4, which is out of date.
- **Balance pass:** relics have had a first cut, but the rest still needs testers' run logs (the logs now include the score).
- **Still undecided:** what reputation level 5 unlocks, gear experience, Phase 2's first slice, and which container Tom couldn't close with E.

## 5. Multiplayer: what assumes a single player

Every system was built for one player on one machine. Here is what would have to change, roughly in order of effort.

| Area | Today | For co-op | Effort |
|---|---|---|---|
| Finding the player | 13 places in 9 files look up "the" player by tag (enemies, the boss, ambush rooms, the bell, the hearth, log piles, hit feedback) | A list of players; enemies choose a target among them (nearest, last to hit them, loudest) | Medium |
| Enemies | Each decides everything locally | The host runs every enemy; everyone else sees their movement, attacks and deaths | Large |
| The dungeon | Generated from a seed on load | Good already: send the seed and every machine builds the same layout. Spawns, loot rolls and doors must still come from the host | Medium |
| Combat | Hits apply damage directly | The host decides hits; swings show at once for the attacker and are confirmed by the host | Large |
| Items in the world | Containers, dropped items, thrown weapons and their physics are local | The host owns them; taking an item must be granted by the host so two players can't take the same one | Large |
| Inventories | One inventory, one equipment set | One per player, each sent to its owner | Medium |
| Pause and hit-stop | Pause and hit-stop slow the whole game's clock | Can't stop the world online: pause becomes a menu only, hit-stop only on the local camera | Small |
| Saving | One save file holds the stash, purse, upgrades, reputation and the run | Each player keeps their own save (their stash, purse and upgrades); the run belongs to the session | Medium |
| Scenes | Seven direct scene loads (hub, dungeon, descending) | Scene changes go through the network so everyone moves together | Medium |
| Randomness | 14 scripts use Unity's random numbers for loot, sounds, effects and AI | Loot and AI rolls happen on the host only; effects can stay random on each machine | Small |
| Hub | Traders, stash and trainer serve one player | Each player trades with their own save, in a shared hub | Medium |
| Screens | The HUD and menus are local | Mostly fine; add names over other players and a party list | Small |

## 6. Networking options

| Option | For | Against |
|---|---|---|
| **Netcode for GameObjects (NGO) with Unity's Multiplayer Services** | Unity's own, documented for Unity 6, and recommended by Unity for co-op. Multiplayer Services handles sessions, join codes and a relay so nobody needs to open ports. It can migrate the host if the host leaves, and NGO 2 also offers "distributed authority". | Ties online play to Unity's services (free allowances, then paid at scale); NGO changes quickly between versions. |
| **FishNet** | Free, efficient, well regarded for co-op, with a Steam transport | Community-run; we would assemble relay and lobby ourselves or use Steam |
| **Mirror** | The largest community and most co-op examples | Less efficient; also community-run |
| **Steam networking** (with any of the above) | Friends lists, invites and Steam's relay, if the game goes to Steam | Needs a Steam app ID; best added as a transport later rather than built on now |

**Recommendation:** NGO 2 with Multiplayer Services, using a player as the host (a listen server), for 2 to 4 players. It fits Unity 6.7, it has the most first-party documentation for us to follow, and join codes through the relay avoid any networking setup for your testers. Steam can be added later as a transport if the game goes to Steam.

Sources: [Unity: Relay with Netcode for GameObjects](https://docs.unity.com/relay/relay-and-ngo.html), [Unity: Multiplayer Services session connections](https://docs.unity.com/mps-sdk/manage-session-network-connection), [Unity: multiplayer in Unity 6](https://docs.unity3d.com/Manual/multiplayer-new.html), [Unity: choosing a netcode](https://unity.com/blog/games/how-to-choose-the-right-netcode-for-your-game), [Unity: distributed authority for co-op](https://unity.com/vn/blog/how-to-leverage-distributed-authority-for-multiplayer-co-op-games), [Unity forum: NGO, Mirror and FishNet for co-op](https://discussions.unity.com/t/so-what-is-the-difference-between-netcode-for-gameobjects-mirror-and-fishnet-which-one-is-better-for-fast-co-op/1678432), [Comparison of FishNet, Mirror and Photon](https://dev.to/oceanviewgames/cross-platform-multiplayer-networking-in-unity-fishnet-mirror-and-photon-compared-3m36).

## 7. Proposed milestone 5: co-op

Each step stays playable and testable, as the GDD asks. Single-player keeps working throughout: it becomes a session with one player.

1. **5.0 Preparation (no networking yet):** fix section 2's items; split the three large files; add a player list in place of the 13 tag lookups; make enemies choose among players; take pause and hit-stop off the world clock; split the save into "yours" (stash, purse, upgrades, reputation) and "the run's". The game plays exactly as now.
2. **5.1 Spike:** add NGO and Multiplayer Services; host a session from the pause menu and join with a code; two players walk and look around the hub together.
3. **5.2 The dungeon together:** both players descend into the same dungeon from the shared seed; the host spawns the enemies, doors, containers and traps, and everyone sees them.
4. **5.3 Fighting together:** host-confirmed hits, blocking and perfect blocks, firearms and throwing; enemies choose between players; hit feedback for each player.
5. **5.4 Loot, death and extraction:** each player's inventory; shared containers with taking granted by the host; what happens when one player dies; extracting together or apart.
6. **5.5 The hub and saves:** each player trades, stores and trains with their own save in the shared hub; quests and reputation stay per player.
7. **5.6 Sessions and a co-op build:** what happens when the host or a player leaves, a party list and names, then a build for testers.

## 8. Questions for the owner before 5.0

1. How many players: 2, or up to 4?
2. Join by code (works anywhere now), or Steam friends and invites later?
3. When one player dies in co-op: do they watch the others (spectate), can they be revived, or can the others carry their gear out?
4. Loot: does each player see and take from the same containers (first come, first served), or does each player get their own loot?
5. Should danger and enemy numbers scale up with more players?
6. If the host leaves mid-expedition: does the run end for everyone, or does another player take over as host?
7. Should the game still work fully offline for one player?
8. Section 2's fixes: carry health home (option a) for the hearth, and fix the save safety, before or as part of 5.0?

## 9. The owner's answers (2026-12-15)

1. **Players:** up to 4.
2. **Joining:** a join code through Unity's relay now; Steam friends and invites later, if the game goes to Steam.
3. **Death:** a downed player can be revived by a teammate in time; otherwise they die and spectate. Their gear stays on their body for teammates to loot or carry out.
4. **Loot:** shared; everyone sees the same contents and whoever takes an item has it.
5. **Scaling:** more enemies, and somewhat tougher ones, for each extra player.
6. **Host leaves mid-expedition:** the run ends for everyone, who return to their own hubs keeping what they carried, as if extracted. Host migration may come later.
7. **Offline:** solo play stays fully offline; a connection is only needed to host or join.
8. **Fixes:** carry health and bleeding home after extracting, and make saving crash-safe, as 0.4.7 before milestone 5.
