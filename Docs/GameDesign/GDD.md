# PROJECT: DEEPFALL

## Game Design Document — Version 1.2

**Date:** 16 December 2026

**Genre:** First-person dark-fantasy dungeon survival roguelite  
**Perspective:** First-person  
**Platform:** PC (Windows initially)  
**Engine:** Unity 6.7 LTS, URP, C#  
**Visual direction:** Stylised, grounded dark fantasy  
**Combat:** Responsive controls with weighty, deliberate weapon handling  
**Modes:** Finite expeditions and endless descent  
**Multiplayer:** Single-player, plus online co-op for up to four players

## Document purpose and status

This document is the design baseline for PROJECT: DEEPFALL. It records the game's identity, agreed direction, systems and longer-term possibilities; it does not imply that every described feature is implemented, finished or balanced. The repository roadmap and test reports remain the source of truth for delivery status.

Status labels:
- **Implemented:** Present in the project according to repository documentation and milestone records.
- **Implemented — needs playtesting:** Built, but feel, balance or reliability still requires validation.
- **Designed:** Agreed direction, not yet implemented.
- **Exploratory:** A possibility worth investigating, not a commitment or scheduled task.

## 1. Game overview and vision

PROJECT: DEEPFALL is a first-person dark-fantasy dungeon survival roguelite set in a fallen flintlock-era world. Civilisation has contracted into a handful of isolated settlements, while vast and dangerous places lie buried beneath the surface.

The player descends to recover wealth, equipment and lost knowledge. Each expedition is a calculation of risk: explore further for greater rewards, or extract while carrying what has already been found.

The experience combines deliberate melee combat, slow and powerful firearms, scavenging, procedural dungeon exploration, persistent character development and the gradual unravelling of the world's history.

The player pursues three complementary ambitions:
- **Treasure hunter:** recover wealth, rare equipment and valuable artefacts.
- **Explorer:** discover what lies beneath the known world and uncover its history.
- **Survivor becoming a legend:** develop a distinctive fighting style, build an arsenal and earn a reputation.

**Core principle:** Every descent has a purpose. Every discovery has value. Every return makes you stronger.

## 2. Design pillars

1. **Risk and reward:** continually choose between securing gains and risking them for more.
2. **Deliberate combat:** attacks, blocks, reloads and movement have readable timing and consequences.
3. **Rewarding exploration:** rooms offer opportunities, threats, clues or discoveries.
4. **Meaningful equipment:** weapons and armour change decisions and playstyle.
5. **A world worth uncovering:** mystery emerges through places, objects, people and major revelations.
6. **Persistent progress:** successful expeditions improve future opportunities without removing danger.
7. **Replayability with authored identity:** procedural layouts are assembled from designed rooms and encounters.
8. **Manageable development:** build small, testable systems and avoid premature complexity.

## 3. World, setting and atmosphere

The setting is an alternative flintlock-era civilisation diminished by disasters, conflict and dangers emerging from below. The surface is deliberately small in scope: isolated settlements, fortified outposts and trading communities struggle to survive rather than forming a sprawling kingdom.

The underground is older and larger than surviving civilisation understands. It contains abandoned settlements, crypts, fortifications, flooded districts, natural caverns, sanctums and places whose purpose is unclear.

The world should feel grounded through stone, timber, iron, leather, weathered cloth, practical tools and weapons. The supernatural should feel unsettling and consequential, not commonplace decoration.

**Designed direction (Phase 2):**
- A small surface world.
- Mystery delivered through both subtle environmental clues and major revelations.
- Friendly, neutral and hostile explorers.
- A grounded, grim and atmospheric dark-fantasy tone.

## 4. Player identity and progression

The player begins poorly equipped and dependent on scavenging. The intended opening condition is basic clothing, no meaningful weapon, no armour and no consumables, subject to the opening tutorial and current build.

The player is not a chosen hero at the outset. Their standing comes from survival, recovered wealth, discoveries and achievements. Identity develops through equipment choices, permanent upgrades, trader relationships, trophies and records.

**Implemented progression:** currency-based permanent upgrades, a trainer, equipment repair and reinforcement, and trader-reputation unlocks.

**Designed for later consideration:** skill branches such as combat, firearms, survival, scavenging and crafting. They should enable distinct builds rather than impose mandatory passive bonuses.

**Exploratory legendary progression:** named equipment with provenance, a bestiary or expedition journal, lore entries and hints, hub displays and expedition records. These should reinforce wealth, discovery and the player's emerging legend rather than become a distracting checklist.

**Implemented records:** a score for each run, a best score, and expedition records (expeditions, escapes, deaths, deepest floor, quests completed, bosses defeated) on the hub's records board.

## 5. Core gameplay loop

**Expedition loop**

1. Prepare in the hub.
2. Choose a descent and enter the dungeon.
3. Explore, listen, observe and navigate threats.
4. Fight, avoid or manipulate encounters.
5. Search containers and recover equipment, materials, valuables and clues.
6. Decide whether to extract or descend further.
7. Extract with the gains, or die and lose most carried possessions.

**Adventurer loop:** Return to the hub; sort, store and sell recovered items; repair and reinforce equipment; purchase supplies and upgrades; complete quests and improve trader reputation; prepare for the next expedition.

**Long-term loop:** Reach new depths and regions; defeat notable enemies and bosses; recover unique artefacts and named equipment; discover the underground's history; build a collection of trophies and expedition records; unlock greater challenges.

## 6. Combat, survival and enemies

Combat should respond immediately to input while retaining commitment, weight and readable timing. Players should understand why an attack connected, why a block failed and when an enemy is vulnerable.

### Melee

**Implemented:** fists, club, dagger, cutlass and war hammer; light and heavy attacks; blocking and perfect blocks; poise and stagger; dodge; weapon traits; enemy bleeding rules.

Weapons should have distinct reach, speed, stamina cost, impact and tactical purpose.

### Firearms

**Implemented:** flintlock pistol, musket and double-barrel pistol, with deliberate staged reloads and ammunition requirements.

Firearms are powerful but impose costs through reload time, noise, ammunition and vulnerability while reloading. Reload stages may be interrupted. A blunderbuss or flintlock rifle are future possibilities, not immediate commitments.

### Throwables, hazards and armour

**Implemented throwables and hazards:** firebombs, fire patches and poison clouds produced by Bloated Crawlers. Other throwables remain future possibilities and should have distinct tactical roles.

**Implemented (0.4.6):** throwing knives, axes, javelins and spears, which deal damage and can be picked up again, and rocks and bottles, thrown to make noise and lure enemies.

**Implemented armour and condition:** armour slots; light, medium and heavy protection; accessories; weight penalties; item condition; repairs and reinforcement.

Armour should trade protection against mobility, stamina recovery and noise. Condition should create maintenance decisions without becoming tedious.

### Enemies and factions

**Implemented roster:** Hollow, Brigand, Grave Warden, Carrion Abbot, Tunnel Hound and Bloated Crawler.

**Implemented — needs playtesting (Milestone 6):** animated monster bodies, with movement, attacks, hit reactions, staggers and deaths driven by the game's own attack timing: the Hollow as a skeleton, the Brigand as an orc, the Grave Warden as a minotaur, the Carrion Abbot as a skeleton mage, and the Tunnel Hounds as werewolves on all fours. The Bloated Crawler still uses a placeholder body.

Enemies should differ through behaviour, senses, attack patterns, group composition and environmental interaction. Difficulty should not rely solely on inflated health.

**Implemented faction direction:** undead, human Brigands and beasts. Beasts respond to footsteps; other factions respond to different cues. Floors can have a dominant faction. Future factions, creatures, elites and bosses should introduce distinct encounter decisions rather than simply increase the catalogue.

## 7. Dungeons, exploration and descent modes

**Implemented generation:** seeded modular room generation; guaranteed routes; branches and loops; traps and ambushes; secret rooms; elite and boss chambers; exits and stairs.

Rooms are authored building blocks assembled by rules. Generation must preserve navigation, readable connections and a reliable route through each floor. Optional branches can offer better loot, lore, shortcuts, unusual encounters or risks.

**Implemented modes:** Shallow and Deep finite expeditions, plus Endless descent. Deeper floors increase danger and rewards. The Carrion Abbot appears at expedition endpoints and recurring depths in Endless.

Finite expeditions provide a defined challenge and endpoint. Endless descent tests how far the player can survive and when to stop.

## 8. Loot, inventory, equipment and extraction

**Implemented inventory and itemisation:** grid inventory, equipment slots, item rarity, materials, valuables, quest items, containers and loot tables.

Items may have immediate usefulness, sale value, crafting or repair use, quest requirements, collection value or story significance. Inventory space should force meaningful choices without requiring constant rearrangement.

**Extraction and death:** extraction banks carried loot. Death causes the loss of most carried possessions, while a limited protected portion and permanent progression prevent every failure from erasing all progress. The balance of protected storage, pouch capacity and recovery mechanics requires playtesting. Death should not become a convenient shortcut.

**Implemented storage:** hub stash and protected pouch.

**Implemented handling:** a hotbar for the main weapon, sidearm, healing item and throwable (keys 1, 2, 3 and G), quick looting of containers, and a glow on items showing their rarity.

**Exploratory display system:** a trophy display for boss trophies, rare weapons, artefacts and notable discoveries. Prefer a few meaningful display points over a large decorating system.

## 9. Hub, settlements, economy and quests

**Implemented hub:** a walkable hub containing a stash, merchant, blacksmith, armourer, trainer, quest board and expedition gates.

**Implemented additions:** a hearth that restores health, a figure at each trader, quest notes pinned to the board, and a records board.

**Designed settlement direction (Phase 2):** a few isolated settlements struggle to survive. The main hub should feel like a community, with practical work, limited supplies, signs of hardship and small moments of human warmth. This is not a commitment to a settlement-management simulation.

**Implemented quests:** Deliver, Recover, Hunt, Delve and Retrieve.

**Implemented reputation:** separate merchant, blacksmith and armourer reputation tracks, with level-based unlocks.

Quests should give expeditions a purpose beyond generic wealth. Future narrative quests may reveal history, introduce characters and connect discoveries. Avoid building a large branching quest system before the basic loop is well tested.

## 10. Narrative, mystery and other explorers

**Designed narrative direction (Phase 2; not yet a complete implemented narrative):** the underground is more than abandoned dungeons. Its regions, architecture, relics and inhabitants connect to a history predating the surviving settlements.

Use two complementary storytelling layers:
- **Environmental mystery:** journals, expedition remnants, murals, architecture, damaged machinery, ritual spaces and unusual objects.
- **Major revelations:** deliberate story milestones that recontextualise discoveries or create a reason to descend further.

Do not explain every mystery. Avoid relying entirely on long written notes; let spaces and objects carry meaning.

**Exploratory explorer encounters:** friendly explorers may trade, help or share information; neutral explorers may avoid conflict or guard camps; hostile explorers may ambush others or defend resources.

Encounters should be uncommon and memorable. Begin with simple authored patterns and reusable behaviours, not a complex simulated society. Abandoned camps, supplies, notes and bodies can imply the presence of other explorers without requiring living NPCs.

## 11. Bosses and notable encounters

**Implemented:** the Carrion Abbot is the first major boss, with a dedicated chamber, phases, summons, a bell mechanic and rewards.

Future bosses should have a clear identity, readable mechanics, a distinctive environment and a meaningful reward.

## 12. Audio and visual direction

Footsteps, distant movement, water, wind, creaking structures, weapon handling and silence should build tension and communicate information fairly. Quiet spaces provide contrast.

Visual direction favours strong silhouettes, readable materials, restrained lighting and memorable compositions. The result should be stylised and atmospheric, not photorealistic. *Boltgun* is a reference for visual confidence, while DEEPFALL retains its own grounded flintlock-era identity.

**Implemented — needs playtesting (0.6.3):** one interface look across every screen (charcoal panels, silver frames, serif text) that scales to any screen size; item tooltips beside the item; an objective tracker listing active quests; damage numbers and hit feedback; and money shown as coloured coin words (gold, silver, copper).

## 13. Cooperative multiplayer

**Implemented — needs playtesting (Milestone 5):** co-op for two to four players. One player hosts and the others join with a code through Unity's relay. Everyone enters the same seeded dungeon, run by the host. Loot is shared, first come first served. A downed player can be revived by a teammate; otherwise they die and spectate, with their gear left on their body. Enemies grow in number and toughness with each extra player. If the host leaves, the run ends and everyone keeps what they carried. Solo play stays fully offline, and each player keeps their own save.

Steam invites are a later possibility. Further co-op features should build on this foundation rather than add networking complexity ahead of a concrete plan.

## 14. Development status and priorities

The repository roadmap records Milestones 1 to 5 complete: the core loop, depth (arsenal, blacksmith and armourer, the first boss, beasts, quests and reputation), readable fights, and co-op for up to four players. Milestone 6 (monsters that move and interface polish) is in progress at version 0.6.5. Some recent builds (0.5.3 and 0.6.1–0.6.3) are built but still await playtesting.

**Immediate priorities:**

1. Playtest the builds still awaiting it, especially the animated monsters, the interface polish and co-op combat.
2. Gather feedback on combat, difficulty, loot, economy, clarity and expedition pacing.
3. Fix high-impact issues and balance.
4. Reassess the roadmap using playtest evidence.
5. Select a small Phase 2 feature slice.

Phase 2 ideas should not displace playtesting. A lightweight journal or a few authored environmental story moments may be suitable early candidates. The five-region concept is a framework, not a commitment to build five regions immediately.

## 15. Development philosophy

Build small, independently testable milestones; keep the game playable; prioritise feel, clarity and reliability over content volume; avoid premature simulation systems; record decisions; distinguish confirmed scope from exploratory ideas; and use playtesting to validate assumptions.

**Primary objective:** Create a compelling first-person dungeon survival experience built around deliberate combat, meaningful loot decisions, dangerous exploration and a world players want to understand. 
