# Bringing every model up to the new look

Proposed 25 December 2026. The owner played 0.20.1 the same day and wants the rest to keep going in the same direction. The look itself is in `Docs/Art/STYLE_GUIDE.md`; this page says what is left and how we work through it. Tick things off here as they are approved.

## Where things stand

| Group | Models | State |
|---|---|---|
| Enemies | 13 | Approved, and in the game from 0.20.1 |
| Hild the Blacksmith | 1 | Approved, and in the game from 0.20.1. The pattern for the hub people |
| Player weapons | 21 | **Leave alone.** They are the look everything else follows, and the new animations are fitted to their shapes |
| The other hub people | 15 | Approved, and in the game from 0.20.1 |
| Players and armour | 5 people, 17 pieces | Approved, and in the game from 0.20.4, to be tried. Capes are still to do |
| Everything below | | Still to do |

## What is left, in order

### 1. The other hub people (15)
Made in `Builds/ModelWork/folk` and checked in Blender only. The owner approved all of them on 25 December 2026. Pictures are `HubPeople_*.png` and `<name>_New.png` in `Builds/Poses`.

- [x] Traders: Bram, Odo, Maud, Sable the alchemist, Vey, Ansel
- [x] Survivors: Tam, Iva, Garrick, Nell, Corin, Wen, Osric, Bettany
- [x] The Gambler

*Why first:* the style is approved and the tools are ready. Hild would look out of place beside the old ones.

### 2. Checkpoint: into the game
The owner gave the go-ahead on 25 December 2026: all the new models so far, before any more are made.

- [x] The 13 enemies and the hub people, with their painted surfaces, swinging cloth, jaws and three new skeletons (0.20.1)
- [x] Long skirts, aprons and Osric's cloak swing and clear the legs. Tam and Garrick sit, so their short skirts follow the thighs instead
- [x] The trophies cut from old enemy heads (Barrow Knight, Grave Warden, Tunnel Hound), and the Mimic's
- [x] The weapons enemies carry, looked at beside their new owners
- [x] The owner has played it (25 December 2026): "The new models look absolutely fantastic."
- [x] The full tests once (25 December 2026, with the new pistol in): 1,333 of 1,334 pass, every model test among them; the one failure is the pistol's powder flask, not a model
- [ ] Commit and upload on the owner's yes

*Why here:* the new models have only been seen in Blender. The look and frame rate should be proved in the game before much more is built on them.

### 3. Players and armour
- [x] Five characters: faces, hair and beards, on the man's and the woman's body (approved from pictures 25 December 2026; in the game from 0.20.4, to be tried)
- [x] Starting rags and sashes, each player with their own (approved with them)
- [ ] Capes
- [x] Head (5): leather cap, mail coif, shadowed hood, iron helm, templar helm
- [x] Chest (6): padded jerkin, mail shirt, shadowed coat, steel cuirass, templar plate, penitent's mail. *All 17 pieces in these three lines are approved from pictures (25 December 2026), and in the game from 0.20.4, to be tried*
- [x] Hands, legs and feet (6): leather gloves, plated gauntlets, leather trousers, greaves, worn boots, iron-shod boots
- [x] Damaged versions of the armour, so that friends can see when a piece is about to break (the owner's idea, 25 December 2026). *All 17 are made near breaking and broken, for both builds. All approved by the owner on 25 December 2026 (`Armour_Damage.png`), and in the game from 0.20.4, seen by friends too. To be tried*

*What falls short:* steel looks evenly checkered rather than shaped and layered, and faces are smooth. *Take care:* every piece must fit both bodies and each other. Hands keep their exact shape, or grips and animations would have to be done again.

### 4. Loot and things in the hand (57)
- [ ] Healing and tools: potions, bandage, whetstone, patches, cleaning kit (and the 7 versions held in the hand)
- [ ] Thrown (10): firebomb, smoke bomb, powder grenade, holy water, bottle, rock, throwing knife, throwing axe, javelin, hunting spear
- [ ] Coins, rings, chalice and other treasure
- [ ] Materials: hide, ingot, scrap, saltpetre, blackwood, bitterroot and the rest
- [ ] Books, charts and keepsakes

*What falls short:* plain bottles, bags and lumps beside the weapons. *Take care:* size and grip stay, and each must read well as a small inventory picture.

### 5. Things you use and fear (15)
- [ ] Containers: chest, strongbox, crate, sack, urn, coffin, oil barrel, log pile
- [ ] Altar, danger shrine, door, breakable wall
- [ ] Traps: darts, spikes, flame vent, swinging blades

*Take care:* the Mimic must match the chest exactly. Traps must stay as easy to spot as today.

### 6. Rooms: furniture, stone and landmarks (53 rooms)
- [ ] Furniture and clutter: about 90 pieces, such as tables, shelves, books, candles, cauldrons, bones
- [ ] 12 arranged groups and 6 kinds of ruin
- [ ] Walls, floors, pillars and arches for the Dungeon, then the Sunken Cathedral, then the Forgotten Fortress
- [ ] A few one-off landmarks for each place, so rooms are remembered

*What falls short:* skulls, bread and jars are very simple, and stonework repeats. *Take care:* pieces keep their size and footing, so cover and routes don't change. This group costs the most frame rate.

### 7. The hub itself
- [ ] Cave, square, fountain, gates, great bell and mirror
- [ ] Seven rooms: smithy, merchant, medical, crafting, library, garden, trophy hall
- [ ] Beds, crates, boards, drying racks and the arena
- [ ] Cat, bats and moths

### Set aside until the owner asks
Bone Archer, Cultist, Brute and Leech: they need new behaviour, not only models.

## How each group is done

1. **Look.** Photograph today's models and list what falls short, against the style guide and concept art.
2. **Sample.** Finish one model in `Builds/ModelWork`, shown beside today's in the same light. **The owner says yes or what to change.**
3. **The rest.** Make the others in that style, in small sets with one sheet each. Check bones, size, grip, gaps and weight.
4. **Yes to the set.** The owner looks at the sheet. The approved look goes into the style guide and the box is ticked here.
5. **Into the game.** When the owner gives the word and no other chat is using Unity: add the set, take pictures in the game's own light, and make a build.
6. **The owner plays it.** Then the full tests once, and commit and upload on the owner's yes.

Steps 1 to 4 never touch `Game/`, so they can go on while other chats work. Only steps 2, 4 and 6 need the owner.

## Rules for every model
- No heavier than today's unless there is a good reason, and said so.
- Names, joints, sizes and hit areas stay, so saves, animation and fairness aren't affected.
- Tell the animation chat before changing the shape of any player weapon, hand or skeleton.
- Our own art only.
