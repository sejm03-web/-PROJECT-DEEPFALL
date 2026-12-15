# PROJECT: DEEPFALL
## Game Design Document — Version 1.1
**Date:** 15 December 2026

**Genre:** First-person dark-fantasy dungeon survival roguelite  
**Perspective:** First-person  
**Platform:** PC (Windows initially)  
**Engine:** Unity 6.7 LTS, URP, C#  
**Visual direction:** Stylised, grounded dark fantasy  
**Combat:** Responsive controls with weighty, deliberate weapon handling  
**Modes:** Finite expeditions and endless descent  
**Multiplayer:** Single-player initially; co-op is a long-term stretch goal

## Document status key

- **Implemented:** Present in the project according to repository documentation and milestone records.
- **Implemented — needs playtesting:** Built, but feel, balance or reliability needs external validation.
- **Designed — not implemented:** Agreed or documented direction, not a current feature.
- **Exploratory:** A concept worth investigating; not a commitment or scheduled task.

This is a design baseline, not a claim that every described feature is finished or balanced. The repository roadmap and test reports remain the source of truth for delivery status.

## 1. Game vision

PROJECT: DEEPFALL is a first-person dark-fantasy dungeon survival roguelite set in a fallen flintlock-era world. The remnants of civilisation survive in a handful of isolated settlements while vast, dangerous places lie buried beneath the surface.

The player descends to recover wealth, equipment and lost knowledge. Every expedition is a calculation of risk: explore further for greater rewards, or extract while carrying what has already been found.

The game combines deliberate melee combat, slow and powerful firearms, scavenging, procedural dungeon exploration, persistent character development and a gradual unravelling of the world's history.

Three complementary player ambitions:
1. **Treasure hunter:** recover wealth, rare equipment and valuable artefacts.
2. **Explorer:** discover what lies beneath the known world and uncover its history.
3. **Survivor becoming a legend:** develop a distinctive fighting style, build an arsenal and earn a reputation.

**Design principle:** Every descent has a purpose. Every discovery has value. Every return makes you stronger.

## 2. Core design pillars

1. **Risk and reward:** continually choose between securing gains and risking them for more.
2. **Deliberate combat:** attacks, blocks, reloads and movement have readable timing and consequences.
3. **Rewarding exploration:** rooms contain opportunities, threats, clues or discoveries.
4. **Meaningful equipment:** weapons and armour change decisions and playstyle.
5. **A world worth uncovering:** mystery is revealed through places, objects, people and major revelations.
6. **Persistent progress:** successful expeditions improve future opportunities without removing danger.
7. **Replayability with authored identity:** procedural layouts use designed rooms and encounters.
8. **Manageable development:** build small, testable systems and avoid premature complexity.

## 3. World premise and atmosphere

The setting is an alternative flintlock-era civilisation that has contracted under pressure from disasters, conflict and dangers emerging from below. The surface is not a sprawling kingdom. It is a small number of isolated settlements, fortified outposts and trading communities struggling to survive.

The underground is older and larger than the surviving civilisation understands. It contains abandoned settlements, crypts, fortifications, flooded districts, natural caverns, sanctums and places whose purpose is unclear.

The world should feel grounded: stone, timber, iron, leather, weathered cloth, practical tools and weapons. The supernatural should feel unsettling and consequential rather than commonplace decoration.

**Phase 2 direction — designed, not all implemented:** a small surface world; mystery through subtle environmental clues and major revelations; friendly, neutral and hostile explorers; grounded, grim and atmospheric dark fantasy.

## 4. Player identity and starting conditions

The player begins poorly equipped and dependent on scavenging. The intended opening condition is basic clothing, no meaningful weapon, no armour and no consumables, subject to the opening tutorial and current build.

The player is not a chosen hero at the outset. Their standing comes from survival, recovered wealth, discoveries and achievements. Identity develops through equipment choices, permanent upgrades, trader relationships, trophies and records.

## 5. Core gameplay loop

### Immediate loop — expedition
1. Prepare in the hub.
2. Choose a descent and enter the dungeon.
3. Explore, listen, observe and navigate threats.
4. Fight, avoid or manipulate encounters.
5. Search containers and recover equipment, materials, valuables and clues.
6. Decide whether to extract or descend further.
7. Survive and extract, or die and lose most carried possessions.

### Medium loop — adventurer
Return to the hub; sort, store and sell recovered items; repair and reinforce equipment; purchase supplies and upgrades; complete quests and improve trader reputation; prepare for the next expedition.

### Long loop — legend
Reach new depths and regions; defeat notable enemies and bosses; recover unique artefacts and named equipment; discover the underground's history; build a collection of trophies and expedition records; unlock greater challenges.

## 6. Combat

Combat should be responsive to input but retain commitment, weight and readable timing. The player should understand why an attack connected, why a block failed and when an enemy is vulnerable.

### 6.1 Melee
**Implemented:** fists, club, dagger, cutlass and war hammer; light and heavy attacks; blocking and perfect blocks; poise and stagger; dodge; weapon traits; enemy bleeding rules.

Weapons should have distinct reach, speed, stamina cost, impact and tactical purpose.

### 6.2 Firearms
**Implemented:** flintlock pistol, musket and double-barrel pistol, with deliberate staged reloads and ammunition requirements.

Firearms are powerful but impose costs: reload time, noise, ammunition and vulnerability while reloading. Reload stages may be interrupted. A blunderbuss or flintlock rifle are future possibilities, not immediate commitments.

### 6.3 Throwables and hazards
**Implemented:** firebombs, fire patches and poison clouds produced by Bloated Crawlers. Other throwables remain future possibilities and should have distinct tactical roles.

### 6.4 Armour and condition
**Implemented:** armour slots, light/medium/heavy protection, weight penalties, accessories, item condition, repairs and reinforcement.

Armour should trade protection against mobility, stamina recovery and noise. Condition should create maintenance decisions without tedious management.

## 7. Enemies and inhabitants

**Implemented roster:** Hollow, Brigand, Grave Warden, Carrion Abbot, Tunnel Hound and Bloated Crawler.

Enemies should differ through behaviour, senses, attack patterns, group composition and environmental interaction. Difficulty should not rely solely on inflated health.

**Implemented faction direction:** undead, human Brigands and beasts. Beasts respond to footsteps; other factions respond to different cues. Floors can have a dominant faction.

Future factions, creatures, elites and bosses should support distinct encounter decisions, not merely increase the catalogue.

## 8. Dungeon generation and exploration

**Implemented:** seeded modular room generation, guaranteed routes, branches and loops, traps, ambushes, secret rooms, elite chambers, boss chambers, exits and stairs.

Rooms are authored building blocks assembled by rules. Generation must preserve navigation, readable connections and a reliable route through the floor. Optional branches can offer better loot, lore, shortcuts, unusual encounters or risks.

## 9. Descent modes and expedition structure

**Implemented:** Shallow and Deep finite expeditions, plus Endless descent. Deeper floors increase danger and rewards. The Carrion Abbot appears at expedition endpoints and recurring depths in Endless.

Finite expeditions provide a defined challenge and endpoint. Endless descent tests how far the player can survive and when to stop.

## 10. Death, extraction and item preservation

Extraction banks carried loot. Death causes the loss of most carried possessions, while a limited protected portion and permanent progression prevent every failure from erasing all progress.

The balance of protected storage, pouch capacity and recovery mechanics should be evaluated through playtesting. Death should not become a convenient shortcut.

## 11. Loot and inventory

**Implemented:** grid inventory, equipment slots, item rarity, materials, valuables, quest items, containers and loot tables.

Items can have immediate usefulness, sale value, crafting or repair use, quest requirements, collection value or story significance. Inventory space should force choices without constant rearrangement.

## 12. Permanent progression and equipment development

**Implemented:** currency-based permanent upgrades, trainer, equipment repairs and reinforcement, trader reputation unlocks.

**Designed for later consideration:** skill branches such as combat, firearms, survival, scavenging and crafting. These should support distinct builds rather than mandatory passive bonuses.

## 13. Hub, settlement and economy

**Implemented:** walkable hub with stash, merchant, blacksmith, armourer, trainer, quest board and expedition gates.

**Phase 2 direction:** a few isolated settlements struggle to survive. The main hub should feel like a community, with practical work, limited supplies, signs of hardship and small moments of human warmth. This is not a commitment to a settlement-management simulation.

## 14. Quests and trader reputation

**Implemented:** Deliver, Recover, Hunt, Delve and Retrieve quest types; separate merchant, blacksmith and armourer reputation tracks; level-based unlocks.

Quests should give expeditions a purpose beyond generic wealth. Future narrative quests may reveal history, introduce characters and connect discoveries. Avoid a large branching quest system before the basic loop is well tested.

## 15. Secure storage, trophies and collections

**Implemented:** hub stash and protected pouch.

**Exploratory idea:** a trophy display for boss trophies, rare weapons, artefacts and notable discoveries. Prefer a few meaningful display points over a large decorating system.

## 16. Bosses and notable encounters

**Implemented:** Carrion Abbot as the first major boss, with a dedicated chamber, phases, summons, bell mechanic and rewards.

Future bosses should have a clear identity, readable mechanics, distinctive environment and meaningful reward.

## 17. Narrative, mystery and discovery

**Phase 2 direction — designed, not implemented as a complete narrative:** the underground is more than abandoned dungeons. Its regions, architecture, relics and inhabitants are connected by a history predating the surviving settlements.

Use two complementary layers:
- **Environmental mystery:** journals, expedition remnants, murals, architecture, damaged machinery, ritual spaces and unusual objects.
- **Major revelations:** deliberate story milestones that recontextualise discoveries or create a reason to descend further.

Do not explain every mystery. Avoid relying entirely on long written notes; let spaces and objects carry meaning.

## 18. Other explorers and underground inhabitants

**Exploratory idea:** friendly explorers may trade, help or share information; neutral explorers may avoid conflict or guard camps; hostile explorers may ambush or defend resources.

Encounters should be uncommon and memorable. Start with simple authored patterns and reusable behaviours, not a complex simulated society. Abandoned camps, supplies, notes and bodies can imply other explorers without living NPCs.

## 19. Legendary progression and player records

**Exploratory ideas:** named equipment with provenance; a bestiary or expedition journal; lore entries and hints; hub displays; expedition records. These should reinforce wealth, discovery and becoming a legend, not create a distracting checklist.

## 20. Audio and sensory direction

Footsteps, distant movement, water, wind, creaking structures, weapon handling and silence should build tension and communicate information fairly. Quiet spaces provide contrast.

Visual direction favours strong silhouettes, readable materials, restrained lighting and memorable compositions. The result should be stylised and atmospheric, not photorealistic. Boltgun is a reference for visual confidence, while DEEPFALL retains its own grounded flintlock-era identity.

## 21. Future cooperative multiplayer

Co-op for two to four players remains a **long-term stretch goal**, not a current production requirement. The initial game is single-player. Avoid networking complexity before there is a concrete multiplayer plan.

## 22. Development status and immediate priorities

The repository roadmap records Milestones 1 and 2 complete; Milestone 3 stages 0.3.1–0.3.5 complete. Stage 0.3.6 — feedback, fixes, balance and a new shareable build — remains outstanding.

Immediate priority:
1. Complete 0.3.6.
2. Gather feedback on combat, difficulty, loot, economy, clarity and expedition pacing.
3. Fix high-impact issues and balance.
4. Reassess the roadmap using playtest evidence.
5. Select a small Phase 2 feature slice.

Phase 2 ideas should not displace playtesting. A lightweight journal or a few authored environmental story moments may be good early candidates. The five-region concept is a framework, not a commitment to build five regions immediately.

## 23. Development philosophy

Build small, independently testable milestones; keep the game playable; prioritise feel, clarity and reliability over content volume; avoid premature simulation and multiplayer systems; record decisions and distinguish confirmed scope from exploratory ideas; use playtesting to validate assumptions.

**Primary objective:** Create a compelling first-person dungeon survival experience built around deliberate combat, meaningful loot decisions, dangerous exploration and a world players want to understand.
