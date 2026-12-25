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

## One theme for everyone

Approved by the owner in play on 25 December 2026 (0.20.1): the hub's people "look really, really good, and we're starting to build a genuine theme along with the new enemies." They want to keep going in that direction, so everything still to be made follows the enemies and hub people as they now stand in the game:

- **One way of building:** clear planes with a tone each, dark hollows, and a thin light edge where planes meet sharply.
- **One set of colours** (`Game/ArtSource/Tones.txt`). A new colour is added there, not made up for one model.
- **Living and dead belong together:** the same leather, iron, cloth and wear on both. Skin, eyes and posture tell them apart.
- **Everyone is known by outline,** and clothes, plates and jaws move with them.

## The dead

The four remade Hollows set this look, approved on 25 December 2026. Later monsters follow it.

- **Painting:** each facet has its own tone. Eye sockets, armpits and the undersides of straps go dark, and sharp ridges catch a thin light edge.
- **Planes:** large on the body, small on the face, hands and straps, where the eye goes first.
- **Shape:** starved and bent, with ribs, joints and neck cords standing out. Each kind is known by its outline alone.
- **Skin** is one whole, with no ring or step at the neck, wrists or ankles. Teeth stand in gums, and the eyes are small embers set deep.
- **Clothes:** straps and belts pull tight over the body's real shape, and rags hang loose, torn to points.

| Kind | Skin | Known by |
|---|---|---|
| Hollow | Grey-brown | Bent back, straps crossed through an iron ring, skirt of rags, one broken boot |
| Ravenous Hollow | Sallow yellow-grey | Long arms and claws, ridged spine, overlong jaw of needle teeth |
| Drowned Hollow | Blue-grey, with green eyes | Swollen belly, rags of a coat, rope, net and weed |
| Hulking Hollow | Bruised purple-grey | Huge shoulders, small sunken head, iron collar and chain, red cloth |

The approved pictures are `Hollow_Finished*.png` and `Hollows_Concept*.png` in `Builds/Poses`, which isn't kept in Git.

## The other enemies

The same painting and planes as the dead. The owner approved these nine on 25 December 2026, first as concepts and then finished.

| Kind | Colours | Known by |
|---|---|---|
| Brigand | Deep red coat, brown leather, brass | Three-cornered hat, mask, crossed belts, torn coat tails |
| Cutthroat | Charcoal hood, brown leather, red mask | Peaked hood, ragged half-cloak, knives across the chest |
| Barrow Knight | Dark iron, deep red cloth, old bone | Crested helm with the skull showing, layered shoulders, cloth in ribbons |
| Grave Warden | Grey-green skin, old bone, brown shroud | Great horns and iron crown, bare ribs under chains, keys and skulls at the belt |
| Carrion Abbot | Deep red and tarnished gold, pale skin | Split mitre, stole, candle stubs on the shoulders, a bell |
| Tunnel Hound | Dark brown hide, iron | High chest on starved hindquarters, spines, mane, iron over the shoulders |
| Bloated Crawler | Bruised pink-grey, yellow boils | Great split belly with ribs breaking out, long clawed arms, hanging jaw |
| Mimic | Chest wood, dark red gums, pale arms | Crooked fangs, long curling tongue, thin clawed arms |
| Wraith | Teal | Peaked hood, glowing skull and hands, long trailing shreds |

- **The living** (Brigand and Cutthroat) keep natural faces and eyes. Only the dead have embers.
- **Iron** is dark and lies in overlapping plates that follow the body, rusted in patches. It is never an even checker.
- **Cloth** keeps close tones from one fold to the next, so no single dark plane looks like a patch.
- **Thin parts** (rims, rivets, chains, teeth, claws, wax) carry no painted light edge. They are thin enough to be a light line themselves, and it saves weight.

- **In motion** (approved 25 December 2026) the look must hold: plates stay stiff and keep their size, cloth hangs clear of the floor, and outlines stay readable mid-blow.

The pictures are `Enemies_Concept*.png`, `Enemies_Finished*.png` and, in fighting poses, `Enemies_Poses*.png` in `Builds/Poses`.

## The people of the hideout

Approved with Hild the Blacksmith on 25 December 2026 ("exactly what I wanted"). She is the pattern for the other hub people. She has been in the game since 0.20.1.

- **Same person:** build, colouring and marks stay (Hild's red hair, freckles, brow scar and strong jaw), so each is known at a glance.
- **Faces:** their own lifelike head cut in clear planes, the same on both sides, smallest round the eyes and mouth. Living skin keeps soft tones from plane to plane; only folds and the underside of the chin go dark. No hard-edged patches of pink.
- **Eyes** are natural and quiet: white, iris, pupil and one small glint. Never glowing, and never teal.
- **Hair** is long ridged locks, each lock one tone, with a few loose strands to break the outline.
- **Clothes** tell the trade: layers, straps, tools on the belt, patches, and wear where the work falls (Hild's apron is burnt black at the hem, her forearms sooty).
- **Outline:** one strong, lopsided shape each, such as Hild's single shoulder guard.

The pictures are `Hild_New*.png` in `Builds/Poses`.

**The other fifteen** are made to the same pattern, and the owner approved them all on 25 December 2026 ("very happy with the new people"). What they add to it:

- **One thing to know each by from across the square:** Bram's single steel shoulder, Odo's feathered hat and short cape, Maud's red shawl and spectacles, Sable's hood and row of vials, Vey's bright plate and red sash, Ansel's long beard and stole, Osric's cloak and lit lantern, the Gambler's red coat and the cards in his hat.
- **Colour by person:** each has one main colour (teal, red, brown or linen) and one accent, so no two who stand together look alike.
- **Steel and hide** run in broad tones from plane to plane, never chequered.
- **Skin stays each person's own:** the new face is measured against today's in the same light and matched to it, dark and olive skins most of all. The exact colours are in `Builds/ModelWork/folk_colours.txt`.
- **Capes and shawls** are laid over the body with its arms down, as people stand, so they fall from the shoulder and never stick out.

Their pictures are `HubPeople_*.png` and `<name>_New.png` in the same folder.

### The players

The owner approved all five players in their starting rags on 25 December 2026, from pictures: first the red-haired sellsword as the pattern, then the other four. None is in the game yet.

- **Faces and hair** follow the hub people: angular, human, natural eyes, their own scars and colouring.
- **Rags with a story:** torn linen with a thin worn edge, stitched patches, rope at the knee, strips of cloth round forearms and feet. Shirt tails and sash ends swing.
- **One thing to know each by, front and back:** the soldier's neckcloth and rolled sleeves, the sellsword's one torn sleeve, the exile's bare arms and slung cloth, the outcast's torn hood and ankle iron, the huntress's fur shoulder and plait.
- **The sash and armbands** are the player's own colour, and the brightest thing on them.
- **Hands** keep today's exact shape and painting, as they are what a player sees most.

Their pictures are `Player_New*.png` and `Players_New*.png` in the same folder.

### Armour

The owner "absolutely loved" the steel cuirass on 25 December 2026, from pictures, and it became the pattern for the other 16 pieces. Those were approved from pictures the same day: "They look absolutely fantastic. Very good job on the armor."

- **True layers:** separate plates that lie over one another, each with a rolled edge, never one smooth shell with lines drawn on it. Straps, buckles and rivets show how it is held on.
- **Lines that lead:** a keel down the middle, and edges that rise or fall to a point at it. Few level lines.
- **Large facets** in dark steel, each with its own tone, and a thin bright line at the edges that matter.
- **Something soft beneath:** a padded or pleated coat shows between the plates, at the armpits and below the waist.
- **A strong outline:** shoulders that stand out in steps, a raised collar, and plates or cloth that hang below the belt and swing.
- **The player's sash** knots in the middle and falls between the thigh plates, clear of every buckle.
- **Rarity** shows in the trim: iron and cord, then brass and leather, then silver, then dark steel and gold, then gold and a gem.

- **Each set has an outline of its own:** a laced jerkin with a slung strap, mail in overlapping scales with crossed belts, a long coat and pointed hood, a visored knight, a flat-topped templar helm with hanging cloth, and spiked shoulders with gold chains.
- **Leather, wool and mail get the same treatment as steel:** large facets, layers, edges cut to points and a trim in the metal of their rarity.

**Armour close to breaking** has a shape of its own, so that a friend can see it and say so. The owner approved both damaged states of all 17 pieces on 25 December 2026: "exactly the design language that I want".

- **Broken shape, not rust.** Rust already marks Plain gear. Damage is a changed outline: plates lost, bitten, sprung or hanging, cloth torn, straps parted.
- **Something pale beneath:** wadding bursts from the cuts, so that they show by torchlight.
- **From behind as well:** friends often follow, so every state shows on the back too.
- **Near breaking** (a quarter of its condition or less): one bold wound on each side, and one part sprung or half gone.
- **Broken** (nothing left, and it protects nothing): a main part gone, the rest in tatters.

The pictures are `Armour_Worn.png` for the accepted cuirass, `Armour_Damage.png`, `Armour_Damage_Close.png` and `Armour_Damage_Moving.png` for all of it, and `Cuirass_New.png`, `Cuirass_New_Moving.png`, `Armour_New.png`, `Armour_New_Close.png` and `Armour_New_Moving.png` in the same folder.

## The places

| Place | Stone | Shapes | Light | Signs |
|---|---|---|---|---|
| The Dungeon | Brown-grey | Round vaults, thick pillars | Orange torches and braziers | Red banners, bones, cages |
| The Sunken Cathedral | Green-grey, damp | Tall pointed arches, columns | Teal shafts, few candles | Hooded statues, still water |
| The Forgotten Fortress | Cold blue-grey | Battlements, broken walls, timber props | Dim cavern glow, guttering fires | Mud, roots, fallen masonry |
| The hub | Mixed, mended | Homely buildings round a plaza | Warm windows, hearths | Work, trade and trophies |

## Interface

Approved by the owner in play on 25 December 2026, with the whole interface in one look (0.19.1 to 0.20.1). New screens follow it.

- **Menus** are ornate: thorned silver frames on near-black hide, with a pointed star at the corners. **In play** the same parts are slim and quiet, and fade when they don't matter.
- **Gold** is for titles, for what is selected, and in play for news that matters: danger, bosses and the way out. Rarity has its own colours, and small diamonds as well: one for Uncommon up to four for Legendary.
- **Health** is red, **stamina** green and **guard** steel blue, each with its sign beside the bar.
- **Titles** are in Cinzel and everything else in EB Garamond, no smaller than 18 units on a 1080p page unless a long line has to fit.
- **In play, each part has its own place:** goals top left, messages on the left edge, health and stamina bottom left, the hotbar bottom centre, the weapon bottom right, the map top right, and names and bosses top centre. The middle belongs to the fight.
- **Settings, lists and long text** use the shared slider, switch, choice and scrolling list. What is on or chosen is gold.
- **Every word goes through `UiKit.Words`**, so it follows the text size, and words with nothing behind them get a `UiKit.Plate` for plain backgrounds. Check new screens at the largest size too.
- **Hub menus** open on a picture of the place, person or foe, never on words alone. Prices are lists of item pictures with what the player has beside them; what is short is red, what is met has a gold tick, and what is locked is dimmed with a lock and says what it needs.
- **Nothing covers anything else.** Details, messages and buttons each have a place of their own.
- **The mark** is a dagger whose guard runs into a thorned briar, together making the D of DEEPFALL, with forge fire behind. It is the game's icon and the end of the start-up scene. Hot metal is pale gold at its hottest, then orange, then deep red, and cools to silver from the guard down.
- **The name** on the main menu is the forged one, its letters' feet still glowing. Use it wherever the game's name is shown large.
- **The mouse pointer** is a dagger with a waisted blade: silver, and gold with a soft glow over anything that can be clicked.
- **Approved in the game** on 25 December 2026: "UI and start screen and menus look amazing". They are the pattern for any screen, title or film to come.
- **New pieces** go in `Game/ArtSource/uiframes.py`, and screens are put together from the parts in `Runtime/UI/Kit`. The five approved pictures are in `Docs/Art/Concept`.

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
- **Loading, approved with the pistol:** the hand comes to the gun already turned the way it will work, so only the last tip or press is done there. Spare fingers fold away. Whatever it fetches appears out of sight, at the belt.
- **A hand with nothing to do** hangs half closed with its thumb beside the fingers, never flat.
- **The whole body takes part when friends see it.** Eyes go to the work, the head tips back to drink, a wounded arm is held out from the chest to be bound, and a throw starts in the trunk. The free arm balances. Hands alone moving on a still body looks wrong.
- **What heals more takes longer,** and is seen and heard to work: the third swallow, or the wrap pulled tight.
- **A heavy weapon leads the body** (approved with the war hammer). Its head lags behind the hands and whips through late, it hangs behind the shoulder before an overhead blow, and its weight takes the hands down before it is heaved back up. It is drawn from over the shoulder, and the second hand catches it.
- Judge movement by watching it, at full speed and slowed down (`Tools/film.ps1`), never from stills.

## Making new pieces

- Everything is made in the project: in code (`PaintedShape`, `ItemShapes`, `PaintedWeapons`) or by the Blender scripts in `Game/ArtSource`. No store models.
- Use the shared surfaces (`PaintedSurfaces`), so things made months apart still match.
- Compare every new piece beside a finished one, in the game's own light, before calling it done.
