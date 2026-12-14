# PROJECT: DEEPFALL
## Game Design Document – Version 1.0

**Genre:** First-person dark fantasy dungeon survival roguelite  
**Perspective:** First-person  
**Platform:** PC (Windows initially)  
**Visual style:** Stylised dark fantasy  
**Combat:** Responsive controls with weighty, deliberate weapon handling  
**Game modes:** Finite expeditions and endless survival  
**Multiplayer:** Single-player initially, cooperative multiplayer planned for a future release

---

## 1. Game vision

PROJECT: DEEPFALL is a first-person dark-fantasy dungeon survival game inspired by the technology and aesthetics of the flintlock era.

Players begin with virtually nothing and must fight, scavenge, explore and survive increasingly dangerous procedurally generated dungeons.

Weapons, armour, consumables and valuables are discovered throughout expeditions. Players must decide what to carry, what to equip, what to sell and when to risk venturing further.

An expedition can end through death or successful extraction. Recovered equipment and valuables contribute towards permanent progression, allowing players to improve their character, expand their capabilities and unlock better equipment.

The ultimate objective is to see how far the player can descend, how much treasure they can recover and how powerful they can become.

## 2. Core design pillars

1. **Start with nothing:** Basic survival and scavenging should be meaningful.
2. **Reward exploration:** Every room should offer potential opportunities, dangers or discoveries.
3. **Meaningful risk:** Better rewards should require players to accept greater danger.
4. **Interesting combat:** Different weapons and enemy types should encourage different approaches.
5. **Replayability:** Procedural generation should make every expedition feel different.
6. **Permanent progression:** Every successful expedition should have the potential to improve future attempts.
7. **Player choice:** Different builds, equipment and decisions should support different playstyles.
8. **Expandable world:** Systems should allow quests, traders, bosses and cooperative play to be introduced progressively.

## 3. Game setting and atmosphere

The game takes place in a dark-fantasy world inspired by an alternative flintlock-era civilisation.

The world contains abandoned underground settlements, forgotten fortresses, ancient ruins, corrupted temples and other dangerous locations.

The visual direction should be stylised dark fantasy rather than photorealism.

Environments should be atmospheric, detailed and recognisable, with strong silhouettes, distinctive architecture, dramatic lighting and memorable enemy designs.

The setting should support both traditional fantasy creatures and human enemies using period-inspired technology.

## 4. Player starting conditions

The player begins with:

- Basic clothing.
- No weapons.
- No armour.
- No consumables.
- A basic inventory.
- A limited amount of health and stamina.

The initial experience should involve finding basic equipment through exploration.

The first weapon might be a discarded knife, an improvised club or a weapon recovered from an enemy.

Starting equipment may eventually be unlocked through permanent progression, but should not remove the importance of scavenging.

## 5. Core gameplay loop

1. Return to the hub.
2. Manage inventory and equipment.
3. Sell recovered valuables.
4. Complete quests and trader requests.
5. Purchase equipment and permanent upgrades.
6. Select an expedition.
7. Enter the procedurally generated dungeon.
8. Explore, fight and collect equipment.
9. Improve the character through temporary discoveries.
10. Decide whether to extract or continue.
11. Escape successfully or die.
12. Apply permanent progression.
13. Begin another expedition.

## 6. Combat system

Combat should combine responsive controls with meaningful weapon weight and timing.

### Melee weapons

- Fists.
- Knives and daggers.
- Shortswords.
- Longswords.
- Cutlasses.
- Axes.
- Warhammers.
- Two-handed weapons.

Potential mechanics:

- Light attacks.
- Heavy attacks.
- Blocking.
- Parrying.
- Dodging.
- Stamina management.
- Weapon-specific attack patterns.

### Firearms

Firearms should reflect the flintlock-era setting.

Initial possibilities:

- Flintlock pistol.
- Musket.
- Blunderbuss.
- Flintlock rifle.
- Double-barrel pistol.

Firearms should deliver significant damage but have meaningful reload times and ammunition requirements.

Reloading should be a deliberate process rather than an instantaneous animation.

### Throwables

- Firebombs.
- Fragmentation grenades.
- Smoke bombs.
- Poison flasks.
- Explosive devices.
- Special magical or alchemical explosives.

### Armour

Equipment slots:

- Head.
- Chest.
- Hands.
- Legs.
- Boots.
- Accessories.

Armour should provide different combinations of protection, mobility and special effects.

## 7. Enemy design

Enemy categories:

- Undead.
- Human hostile factions.
- Beasts.
- Supernatural creatures.
- Elite enemies.
- Bosses.

Enemies should have different behaviours, strengths and weaknesses.

Difficulty should increase through enemy combinations, behaviour, abilities and encounter design, not simply inflated health.

## 8. Procedural dungeon generation

Use a modular room-generation system.

Rooms should be designed individually and assembled according to procedural rules.

Initial room categories:

- Starting chambers.
- Standard combat rooms.
- Treasure rooms.
- Trap rooms.
- Ambush rooms.
- Secret rooms.
- Elite encounters.
- Boss chambers.
- Exit chambers.

Generation must guarantee valid routes, sensible connections and playable layouts.

The system should support multiple dungeon themes using shared underlying generation logic.

## 9. Game modes

### Expedition mode

A finite expedition consisting of a defined number of dungeon levels.

Players work towards a final boss or major objective and have opportunities to extract before reaching the end.

### Endless survival mode

Players continue descending through increasingly dangerous levels.

There is no conventional final level. The objective is to survive as long as possible, collect valuable loot and eventually decide whether to extract.

Both modes should reuse the same underlying combat, loot, enemy and procedural generation systems.

## 10. Death and item preservation

Death should be punishing without necessarily making every expedition completely unrewarding.

The player should lose most equipment carried during an expedition, but selected items or specially protected inventory contents can survive.

Potential preservation systems:

- Secure storage in the hub.
- Limited protected inventory slots.
- Special recovery tokens or equipment.
- Quest rewards that permanently unlock storage capacity.

The exact balance between protected items and lost equipment should be established through playtesting.

The central principle is that successful extraction and sensible preparation should matter.

## 11. Loot and inventory

Loot categories:

- Weapons.
- Armour.
- Consumables.
- Crafting materials.
- Valuables.
- Quest items.
- Rare artefacts.

Use a grid-based inventory where items occupy different amounts of space.

Inventory management should create decisions about carrying capacity, item value and equipment usefulness.

Item rarity should provide meaningful differences rather than simply increasing numerical statistics.

## 12. Permanent progression

The player should have permanent progression across expeditions.

Potential skill branches:

- Combat.
- Firearms.
- Survival.
- Scavenging.
- Crafting.

Examples of upgrades:

- Maximum health.
- Stamina.
- Reload speed.
- Weapon handling.
- Inventory capacity.
- Healing efficiency.
- Loot discovery.

Permanent progression should improve the player's capabilities without removing the challenge of early encounters.

## 13. Hub and economy

The hub acts as the player's safe location between expeditions.

Potential facilities:

- Blacksmith.
- Armourer.
- General merchant.
- Storage.
- Training area.
- Quest board.
- Expedition selection.

Currency is earned primarily through selling recovered valuables and completing objectives.

The economy should give items meaningful value outside their combat usefulness.

## 14. Quests and trader reputation

Planned future progression system.

Players can accept requests from traders and other hub characters.

Examples:

- Recover a particular ancient relic.
- Obtain a quantity of iron or gunpowder.
- Defeat a particular enemy type.
- Recover a weapon from a specific dungeon.
- Deliver rare crafting materials.

Completing requests improves relationships with individual traders.

Higher reputation can unlock:

- Better equipment.
- Special weapons.
- Reduced purchase prices.
- Improved selling prices.
- Rare crafting materials.
- Exclusive quests.
- Specialist equipment upgrades.

Inventory expansion should also be tied to progression and specific quests, giving players a reason to explore and recover particular items.

## 15. Secure storage

A limited-access protected storage system should eventually be available.

The player can store selected equipment, rare materials and valuables in a secure location at the hub.

Items stored there survive death.

Storage capacity should be limited initially and expanded through progression, quests or purchases.

This should create meaningful choices about which valuable items deserve protection.

## 16. Boss encounters

Bosses should introduce distinctive mechanics, attack patterns and combat challenges.

They may appear:

- At the end of finite expeditions.
- At specific depths.
- In optional treasure chambers.
- As random high-difficulty encounters.

Bosses should provide valuable rewards, rare materials and progression opportunities.

## 17. Future cooperative multiplayer

Planned stretch goal.

Potentially support two to four players.

Features may include:

- Shared procedural dungeons.
- Cooperative combat.
- Individual inventories.
- Shared encounters.
- Reviving teammates.
- Cooperative boss battles.
- Party-size difficulty scaling.

The initial game should be designed with future multiplayer compatibility in mind, without allowing it to complicate early development unnecessarily.

## 18. Initial development scope

The first playable prototype should contain:

- First-person movement.
- Basic interaction.
- Fist combat.
- One melee weapon.
- One flintlock firearm.
- One throwable.
- Two enemy types.
- Basic health and stamina.
- Loot containers.
- Enemy loot drops.
- A basic inventory.
- Equipment management.
- Five to eight modular dungeon rooms.
- A simple extraction point.
- Death and restart functionality.

The prototype should demonstrate the complete basic expedition loop before additional content is introduced.

## 19. Long-term development philosophy

Development should proceed through small, independently testable milestones.

New features should only be introduced when their underlying systems are sufficiently stable.

The project should prioritise a playable, enjoyable experience over content volume.

Future features should build upon existing systems rather than requiring fundamental redesigns wherever possible.

**Primary development objective: Create a fun first-person dungeon survival experience with a compelling loot, combat and progression loop.**