# Milestone 3: Depth (design plan)

Status: **agreed by the owner on 2026-12-15**, with the decisions recorded at the end. Stages are built in order. Each stage is planned in enough detail to build, but as with earlier milestones, every stage is shown to the owner before it is built, and anything here can change, especially once playtest feedback arrives.

Versions: milestone 3 is **0.3.x**. Each stage below is one reviewed version (0.3.1 to 0.3.6), following the numbering rule in the changelog.

## Goal

Milestones 1 and 2 built the loop and gave it a purpose. Milestone 3 gives it **depth**: more ways to fight, gear worth investing in, a reason to finish an expedition, more variety in what you meet, and longer-term goals in the hub.

The test for every stage: does it create a new *decision* for the player, not just more numbers? (GDD pillar 2, section 7: "difficulty should increase through enemy combinations, behaviour, abilities and encounter design, not simply inflated health"; section 11: "item rarity should provide meaningful differences rather than simply increasing numerical statistics".)

## Overview

| Stage | Version | What it adds | GDD sections | Size |
|---|---|---|---|---|
| 1. Arsenal | 0.3.1 | Dagger, cutlass, war hammer, musket, a dodge, weapon traits, enemies that bleed | 6, 11 | Large |
| 2. Blacksmith and armourer | 0.3.2 | Condition and repair, reinforcing gear, medium and heavy armour, accessories with effects, new materials | 6, 11, 13 | Large |
| 3. The first boss | 0.3.3 | The Carrion Abbot at the end of every expedition and every fifth endless floor | 9, 16 | Large |
| 4. Beasts | 0.3.4 | Tunnel Hounds and Bloated Crawlers, hearing footsteps, a dominant faction per floor | 7, 8 | Medium |
| 5. Quests and reputation | 0.3.5 | A quest board, reputation with three traders, unlocks, a quest-only backpack upgrade | 13, 14 | Large |
| 6. Feedback and build | 0.3.6 | Changes from playtest feedback, a balance pass, a new shareable build | 19 | Medium |

Why this order:
- **Combat first.** It's what players spend most of their time doing, and one melee weapon is the clearest gap. Every later stage (repairs, the boss, beasts, quests) is designed around the bigger arsenal.
- **Gear investment second.** Scrap and cloth currently only exist to be sold; the blacksmith and armourer give them a purpose, and make found weapons something to keep.
- **The boss third.** It needs the arsenal to be interesting (it has a weak spot for firearms and a phase that punishes standing still).
- **Beasts fourth.** A new faction makes every floor less predictable, and footstep hearing finally makes crouching matter.
- **Quests fifth.** They tie everything together: kill a boss, bring back hides, reach floor 6.
- **Feedback last**, as a reserved slot; it can also move earlier if testers find something serious.

---

## Stage 1: Arsenal (0.3.1)

### What the player gets

Four new weapons that each change how you fight, a dodge, and rare versions of weapons with traits. Enemies that bleed (beasts, Brigands) now bleed too; undead don't.

### Melee weapons

All numbers are starting points in data files, compared with the existing club (light 20 damage for 12 stamina, heavy 42 for 24).

| | **Dagger** | **Cutlass** | **Club** (existing) | **War hammer** |
|---|---|---|---|---|
| Hands, grid size | One, 1×2 | One, 1×3 | Two, 1×3 | Two, 2×4 |
| Rarity, value | Common, 45c | Uncommon, 220c | Uncommon, 80c | Rare, 900c |
| Reach | Short (0.55 m) | Medium (0.9 m) | Medium | Long (1.1 m) |
| Light attack | Quick jab: 13 dmg, 7 stamina, 0.18 s wind-up | Slash: 18 dmg, 10 stamina, 0.28 s | 20 dmg, 12 stamina | Swing: 30 dmg, 18 stamina, 0.55 s |
| Heavy attack | **Backstab thrust**: 30 dmg, ×2.5 on an enemy that is unaware, dormant, staggered or hit from behind | **Lunging thrust**: 36 dmg, steps 1.5 m forward | Overhead: 42 dmg | **Crushing overhead**: 70 dmg, very high impact, 0.95 s wind-up |
| Special | 25% bleed chance on enemies that bleed | 15% bleed chance | None | **Ignores armour**; breaks poise fast (a heavy plus a light staggers the Grave Warden) |
| Block | Weak (35% reduction) but the widest perfect-block window (0.3 s) | Normal (60%) | Normal (75%) | Strong (85% reduction), slower to raise |
| Movement while attacking | Barely slowed | Slowed | Slowed | Heavily slowed |

What each is for:
- **Dagger:** the sneaking weapon. Dormant ambushers, an enemy facing away, or one you've staggered take huge damage. It's weak in a stand-up fight, and pairs naturally with crouching (and, from stage 4, with beasts that hear footsteps).
- **Cutlass:** the all-rounder, one-handed so it pairs with the pistol without swapping weight. The lunge closes gaps against Brigands reloading.
- **Club:** stays the dependable first find.
- **War hammer:** the answer to armour and elites. Slow and committing: a missed hammer swing against a Hollow pack is dangerous.

### Musket

- Two-handed, **main weapon slot only**, 1×5, Rare, 1,400c.
- 160 damage, falls off from 20 m to 60 m (the pistol: 8 m to 30 m), much tighter aim.
- **Reload about 6 seconds** in five stages (the pistol takes about 4): half-cock, prime the pan, pour powder, ram the ball, return the rod. Each stage can be interrupted.
- Louder than the pistol (enemies hear it from further away).
- Uses the same powder and shot as the pistol.
- With a musket in hand and a pistol as sidearm, you carry two guns and no melee weapon. That's a legitimate, risky build.

### A dodge

The GDD lists dodging as a potential mechanic, and the Warden's slam and the boss in stage 3 need an answer besides running.
- **Left Alt** (rebindable) while moving: a quick 2.5 m sidestep in the direction you're moving, costing 20 stamina.
- About a quarter of a second of not being hittable at its start, then a short recovery where you can't attack.
- Can't be used while exhausted, blocking, attacking or reloading.
- Agreed as an experiment, to be improved with playtest feedback.

### Weapon traits (rarity that changes how a weapon plays)

Weapons found deeper can come as named versions with one trait. A trait is a rule, not a bigger number:

| Trait | Found from | Effect |
|---|---|---|
| **Serrated** | Uncommon | Bleed chance on enemies doubled; can bleed even with the club or hammer |
| **Balanced** | Uncommon | Attacks cost 25% less stamina |
| **Weighted** | Uncommon | Hits wear poise down half as fast again |
| **Warded** | Rare | A perfect block refills the guard bar and gives back 10 stamina |
| **Hallowed** | Epic | Double damage to undead (Hollows, the Warden, the boss) |
| **Quick-loading** (firearms) | Rare | One reload stage removed |

Each named version is its own item ("Serrated Dagger", "Hallowed War Hammer"), so saving needs no change. Better traits turn up deeper and at higher danger. The merchant never sells traited weapons; they have to be found.

### Enemies bleeding

- A new rule on enemy data: **bleeds yes or no**. Brigands (and beasts in stage 4) bleed; the undead don't. That's a strength of the undead and a reason to carry something other than a dagger.
- Bleeding enemies lose a little health over time and leave a visible trail. It uses the same rules as the player's bleeding.

### Where weapons come from

- **Merchant:** dagger and cutlass.
- **Loot:** all four, with the hammer and musket mostly from chests at danger 3 and above, Brigands carrying daggers and cutlasses, and the Warden's body sometimes holding a hammer.
- **Test level:** a weapon rack with every weapon and one of each trait, for quick testing.

### Built on

Weapon data already supports all of this except: the backstab check, ignoring armour, enemy bleeding, the lunge for the player, the dodge and traits. Each weapon needs a greybox model, both in your hands and on the floor.

### Tests

Backstab conditions, armour piercing, each trait's rule, dodge timing and stamina, bleeding on enemies that bleed and not on undead, the musket's slot and reload, and that every weapon's light attack can actually reach a target at its stated range.

---

## Stage 2: Blacksmith and armourer (0.3.2)

### What the player gets

Gear wears out and can be repaired, improved and specialised. Heavier armour protects more but has a cost. Scrap, cloth and two new materials become worth bringing home. Two new hub stations.

### Condition

- Every weapon and armour piece has a **condition** from 0 to 100%, shown on the item and in its details.
- **Wear:** a weapon loses 1% per hit landed and 2% per hit blocked; armour loses 1% per 10 damage it stops. Firearms lose 2% per shot.
- **Broken (0%):** never destroyed. A broken weapon does half damage; broken armour stops nothing; a broken firearm won't fire.
- **Flintlock misfires:** a firearm below 50% condition sometimes misfires (a click, and the shot is wasted): 5% below 50%, 15% below 25%. It's a period-appropriate cost of neglect.
- Found gear comes at 40% to 90% condition; merchant stock is always 100%.
- Agreed. The numbers above are gentle (a weapon lasts about 100 hits) and will be tuned with feedback.

### The blacksmith (weapons) and the armourer (armour)

Two stations in the hub, each a menu like the merchant's:
- **Repair:** restores condition. Costs coin (about 10% of the item's value for a full repair) plus a material: scrap metal for weapons, cloth or hide for armour.
- **Reinforce:** each weapon or piece of armour can be reinforced once.
  - Weapons become **Honed**: +10% damage.
  - Armour becomes **Reinforced**: +25% of its protection.
  - Costs materials and coin.
  - A second level (**Masterwork**) unlocks with reputation in stage 5.
- **Sells:** the blacksmith sells powder and shot and the basic weapons (taking these off the general merchant); the armourer sells leather and mail.
- **Crafting:** the blacksmith can turn scrap metal into powder and shot (5 scrap for 3), so materials have a use beyond selling.

### Medium and heavy armour

Armour gains a **weight class**. Heavier pieces protect more but slow you, slow stamina recovery and (from stage 4) make your footsteps louder. The overall cap of 60% damage stopped stays.

| Piece | Slot | Class | Protection | Cost per piece |
|---|---|---|---|---|
| Leather (existing) | All | Light | 4% to 14% | None |
| Mail coif | Head | Medium | 9% | −2% speed, −4% stamina recovery |
| Mail shirt | Chest | Medium | 20% | −2% speed, −4% stamina recovery |
| Iron helm | Head | Heavy | 12% | −4% speed, −8% stamina recovery |
| Steel cuirass | Chest | Heavy | 26% | −4% speed, −8% stamina recovery |
| Plated gauntlets | Hands | Heavy | 7% | −4% speed, −8% stamina recovery |
| Greaves | Legs | Heavy | 12% | −4% speed, −8% stamina recovery |
| Iron-shod boots | Boots | Heavy | 8% | −4% speed, −8% stamina recovery |

A full heavy set reaches the 60% cap but moves 20% slower and recovers stamina 40% slower: strong against the Warden, risky when you need to run.

### Accessories with effects

The GDD asks for armour with "special effects". The accessory slot gets items that change rules:

| Accessory | Effect |
|---|---|
| Grave-salt pouch | Halves your chance of starting to bleed |
| Powder horn | Firearm reloads 10% faster |
| Wolf's-tooth charm | Beasts take longer to notice you (stage 4) |
| Cat's-eye stone | Dormant enemies don't wake when you pass within their wake range while crouched |
| Bone charm (existing) | Small protection, as now |

### New materials

- **Iron ingot** (Uncommon): from Brigands and chests. Used for reinforcing and heavy armour repairs.
- **Tanned hide** (Common): from beasts in stage 4. Until then, from crates. Used for leather repairs and reinforcing.
- Scrap metal and cloth stay, now with uses.

### Built on

Needs **per-item state**, which the game doesn't have yet: condition and reinforcement are saved for each individual item, not per kind of item. The save format moves to version 3, and old saves upgrade with all gear at full condition.

### Tests

Wear per hit, broken behaviour, misfire chances, repair and reinforce costs, saving and loading condition, the armour cap with heavy sets, speed and stamina penalties, and old saves upgrading.

---

## Stage 3: The first boss (0.3.3)

### What the player gets

Shallow and Deep expeditions end in a boss fight on their last floor, with the extraction pad behind it. Endless descent meets the boss every fifth floor. Beating it is the best source of relics and gold in the game.

### The Carrion Abbot

An undead priest of a drowned monastery, with a great bell hanging over his nave. The fight is about **controlling the room**, not out-trading him.

- **Health 900** (three Wardens), armour 20%, high poise. As with the Warden, he's tough by behaviour, not just health.
- **Phase one (full to 60% health): the bell.**
  - **Toll:** he raises a handbell (1.5 s warning, a rising chime). The ring is an unblockable pulse 6 m around him: 20 damage and a shove. Get clear or dodge.
  - **Raise the dead:** at 85% and 70% health he calls two Hollows out of the coffins along the walls (three at Deep). They wake standing, using the dormant rules from the ambush room.
  - **Crozier sweep:** a wide melee sweep when you're close, blockable.
- **Phase two (below 60%): the censer.** He smashes his staff and swings a burning censer on a chain.
  - **Censer combo:** three swings in a row; the last leaves a fire patch where it lands.
  - **Incense:** from range, he throws burning incense in an arc, like the player's firebomb, leaving fire that denies part of the room.
  - **Faster** and more aggressive, but he stops calling the dead.
- **The weak spot: the great bell.** It hangs above the middle of the room. Shooting it with the pistol or musket (or hitting it with a thrown firebomb) makes it toll and **stuns the Abbot for 3 seconds**, exposed and taking extra damage, like a staggered Warden. Once every 45 seconds. Firearms and attentive players get a big reward; a pure melee player can still win.
- **Deep version:** the same fight, not more health. Three dead per summon instead of two, phase two starts at 70%, and the toll's warning is shorter.

### The boss chamber

- Replaces the exit chamber on an expedition's last floor: a long nave (2×3 cells) with coffins along the walls, the bell in the middle and an altar at the far end.
- **The doorway closes when the fight starts** and opens when he dies (like the ambush gates). This is the one place the player is locked in. The choice not to fight comes earlier: on floor 2, extract or take the stairs. Agreed by the owner: the player is trapped inside until the boss is defeated.
- The extraction pad and a **reliquary chest** are behind the altar, and only open when he's dead.
- The boss health bar from stage 5 of milestone 2 is reused, with a phase marker.

### Rewards

- **His body:** gold, valuables and a guaranteed 2 Ancient Relics (3 at Deep).
- **The reliquary:** a chest with three extra loot rolls, weighted towards Rare and Epic items and traited weapons.
- **The Abbot's Handbell** (Epic accessory, the first time you beat him, and rarely after): once per floor, a perfect block tolls it and staggers every enemy within 4 m.
- **Records:** the hub counts expeditions completed and bosses defeated.

### Endless descent

The Abbot waits on floors 5, 10, 15 and so on, with stairs onward as well as the pad behind him. Floor 10's version uses the Deep rules.

### Built on

Needs a new room category (Boss) that the generator puts at the end of the route on the right floors, phases for enemies, an attack that summons, throwing for enemies (the Brigand already aims; this reuses the firebomb), and something that can be shot to trigger an effect.

### Tests

Boss chamber placement only on the right floors, phases at the right health, summons at the right thresholds and counts, the bell stun and its cooldown, the doorway locking and unlocking, the pad and reliquary staying shut until he dies, and endless floors 5 and 10.

---

## Stage 4: Beasts (0.3.4)

### What the player gets

A third faction that hunts differently: fast, by sound, in packs. Each floor now has a dominant faction, so dungeons feel different from one run to the next. Crouching and armour weight start to matter.

### Tunnel Hound

- Health 45, very low poise (any hit staggers it), and **bleeds**.
- **Fast:** 4.6 m/s, faster than you walk (3.2) and slower than you sprint (5.6). You can outrun it only as long as your stamina lasts.
- **Packs of two or three.** They circle at three to four metres and attack one at a time from different sides, so watching your back matters.
- **Lunging bite:** a short crouch-and-snarl warning, then a 1.8 m lunge, 14 damage, and a **25% chance to start bleeding** (higher than other enemies' 8%).
- **Afraid of fire:** hounds won't cross fire patches and back away from burning ground. A firebomb splits a pack.
- Drops: tanned hide and hound fangs (a Common valuable).

### Bloated Crawler

- A slow (1.2 m/s), swollen thing with 60 health and no ordinary attack.
- **Bursts:** within 2 m of you it swells and hisses for 1.2 seconds, then bursts into a **poison cloud** 4 m across that lasts 6 seconds, dealing 8 damage a second to anyone inside, enemies included. It can't be blocked.
- **Killing it bursts it where it stands.** Shoot it, burn it (fire bursts it at once), or lure it into a group of Hollows.
- A fight against it is a positioning puzzle, and it combines nastily with hounds that push you into it.

### Hearing footsteps

The Hunt-style feature left out of milestone 1:
- **Beasts hear you move.** Walking is heard within 6 m, sprinting within 12 m, crouching within 2 m.
- Heavy armour makes footsteps a third louder; the Wolf's-tooth charm from stage 2 halves how soon beasts react.
- Undead and Brigands still hear only loud noises such as gunshots, as now; they don't notice footsteps. Each faction is detected differently.

### A dominant faction per floor

- Each floor rolls a **dominant faction**: undead, Brigands or beasts. About 60% of its enemies come from it and the rest are mixed.
- The danger rules still decide numbers and roaming, so danger means more enemies and more mixing, not tougher ones.
- The notice on arrival hints at it, for example "Something howls in the dark" for beasts.
- Elite chambers stay the Warden's for now; a beast elite is left for later.

### Built on

Needs pack behaviour (circling and taking turns), fear of fire, a burst attack, an area poison effect and hearing based on movement.

### Tests

Pack size and turn-taking, fear of fire, the burst's timing and that it hurts enemies too, footstep hearing ranges for walking, sprinting, crouching and heavy armour, undead and Brigands ignoring footsteps, the faction mix per floor over many seeds, and beast loot fitting its container.

---

## Stage 5: Quests and reputation (0.3.5)

### What the player gets

A quest board in the hub with requests from the three traders. Completing them earns coin and **reputation**, which unlocks better stock, better prices, special weapons and a backpack upgrade you can only earn by questing.

### The traders

The merchant, the blacksmith and the armourer each have their own reputation, from level 0 to 5 (needing 10, 25, 45, 70 and 100 points).

### The quest board

- Shows **three requests** at a time; up to three can be accepted at once. The board refreshes after each expedition, keeping accepted ones.
- Requests come from a trader, pay coin and 5 to 15 reputation with that trader, and are scaled to what you've unlocked.
- Kinds, from the GDD's examples:

| Kind | Example | How it's completed |
|---|---|---|
| Deliver | "Bring me three tanned hides" | Hand the items in at the board |
| Recover | "Bring back a silver chalice" | Hand the item in |
| Hunt | "Kill five Tunnel Hounds" or "Kill a Grave Warden" | Counted automatically during expeditions |
| Delve | "Reach floor 4 in Endless descent" or "Complete a Deep expedition" | Counted automatically |
| Retrieve | "Recover the Drowned Ledger from a Deep expedition" | A **quest item** appears in a chest on a floor of that expedition; extract with it. Die and it's lost; try again |

Quest items use the quest item category the game already has: they can't be sold and take up space.

### What reputation unlocks

| Level | Merchant | Blacksmith | Armourer |
|---|---|---|---|
| 1 | More stock | Musket in stock | Mail in stock |
| 2 | 10% better prices | 10% cheaper repairs | 10% cheaper repairs |
| 3 | **The Smuggler's Satchel** quest | **Masterwork** reinforcing | **Masterwork** reinforcing |
| 4 | Sells Ancient Relics (one per expedition, expensive) | **Double-barrel pistol** in stock | Heavy armour in stock |
| 5 | Exclusive quest: a Legendary item | Exclusive quest: a Legendary weapon | Exclusive quest: Legendary armour |

- **The Smuggler's Satchel:** a quest chain whose reward permanently adds a backpack column, on top of the trainer's Packing upgrade. GDD section 14 asks for inventory expansion tied to quests.
- **Double-barrel pistol:** two shots before reloading, a longer reload. One of the GDD's listed firearms.
- The Legendary items at level 5 were built in 0.3.6: the Prospector's Lodestone, Ashfall and the Penitent's Mail.

### Built on

Needs quest data (kinds, targets, rewards), tracking kills and depths during runs, reputation in the save, stock that depends on reputation, and a quest board menu.

### Tests

Quest progress for each kind, handing in items, quest items being lost on death, reputation levels and their unlocks, price changes, the board refreshing while keeping accepted quests, and saving and loading quests.

---

## Stage 6: Feedback and build (0.3.6)

A reserved stage for what playtesting finds:
- **Write up playtest feedback** in `Tests/` as reports, starting with the first tester's notes on 0.2.8.
- **Fix and change** what testers find, agreed with the owner first.
- **A balance pass:** weapon numbers, enemy numbers, loot and prices across the whole of milestone 3, using notes from each stage's playtest.
- **A new shareable build** with an updated how-to-play sheet.

If feedback reveals something serious earlier, a fix goes in as its own version between stages, as with milestone 2.

---

## Technical notes

- **Saves:** stage 2 moves the save to version 3 (condition and reinforcement per item); stage 3 adds boss records; stage 5 adds reputation and quests. Each change upgrades older saves, as the coin change did, with a test.
- **Item instances:** condition and reinforcement are the first per-item state. Weapon traits are separate item definitions, so they need none.
- **Enemy behaviour:** the enemy controller is already large. Phases, packs, bursting and summoning may be better as separate behaviour components that plug into it. That decision is made at the start of stage 3, recorded in the decision log.
- **Greybox:** every new weapon, armour piece, enemy and room is built in greybox by the level builder, like everything so far. Art stays out of scope.
- **Tests:** each stage follows the same pattern: rules tested in plain code, data and prefab wiring tested, generation tested across thousands of seeds, and a manual checklist in `Tests/`.

## Deliberately left out of milestone 3

- Co-op (GDD section 17).
- A second dungeon theme, or different looks per depth.
- Other throwables: smoke bombs, poison flasks and fragmentation grenades. The poison cloud in stage 4 would make poison flasks easy later.
- The blunderbuss and flintlock rifle.
- Skill branches for permanent progression (GDD section 12).
- A beast elite or a second boss.
- Proper menus and HUD (the overlays stay functional placeholders).
- Danger above 5 in endless descent.

## Owner's decisions (2026-12-15)

1. **The dodge** (stage 1): included, as an experiment to improve with playtest feedback.
2. **Condition and repairs** (stage 2): included. Numbers will be tuned later; skills and experience for using and maintaining weapons and gear may come with skill branches in a later milestone.
3. **The boss** (stage 3): the Carrion Abbot.
4. **Locking the boss doorway** (stage 3): yes. The player is trapped inside until the boss is defeated.
5. **Order:** stages 1 to 6 as planned.
