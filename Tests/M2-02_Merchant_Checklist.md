# Milestone 2, step 2: Coins and merchant checklist

Open `Game/Assets/_Project/Scenes/Hub.unity` and press Play. The coin checks in the backpack are quickest in `PlayerTestLevel.unity`. Rebuild with **DEEPFALL > Build Player Test Level**.

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

Money is written largest coin first: **1g 04s 35c** is 1 gold, 4 silver and 35 copper. 100 copper make a silver and 100 silver make a gold.

## Checks

### Your save
- [ ] Loading an existing save: the hub shows **Purse:** in coins instead of silver, converted from your old balance (20 copper per old silver).
- [ ] Anything you had left in the old sell box is now in the stash.

### Coins
- [ ] In the test level, pick up the 60 copper on the hall floor: they show as "Copper Coins x60".
- [ ] Get another 40 or more copper (crates and Hollows drop them): as soon as you have 100, they turn into a silver coin, with any extra left as copper.
- [ ] Moving coins between the backpack and pouch merges them the same way.
- [ ] Die with coins in your backpack: they are lost. Coins in the pouch are kept.
- [ ] Extract with coins: back in the hub, the message says how much went into your purse, and the coins are gone from your backpack.

### Rarity
- [ ] Hover an item: its name is coloured by rarity and the line says, for example, "Rare valuable · worth 8s 00c each".
- [ ] Items in the grids have a coloured border: grey (common), green (uncommon), blue (rare).
- [ ] Rarer things (rings, chalices, the pistol) turn up less often than before; cloth, scrap and copper more often.

### The merchant
- [ ] The counter on the east wall says **Trade with Merchant**. Its panel shows bandages, powder and shot, firebombs, a club, a pistol and leather armour.
- [ ] Hovering a ware shows its price ("Buy one for ...") and whether it never runs out or how many are in stock.
- [ ] Right-click a ware with enough money: one goes into your backpack, the price comes out of your purse, and the message shows your purse afterwards (for example, 1s 00c less 63c leaves 37c).
- [ ] Without enough money: a message says what it costs and what you have, and nothing changes.
- [ ] With a full backpack: "No room in your backpack", and no money is taken.
- [ ] Bandages, powder and firebombs never run out. Gear is gone once bought, and back after your next expedition.
- [ ] Wares can't be dragged out of the merchant's panel.
- [ ] Drag one of your items onto the merchant's panel, or right-click it while trading: it sells at its value and the message shows the amount.
- [ ] Selling a stack sells all of it. Selling an equipped item by dragging it from its slot works too.
- [ ] Buying something and selling it straight back loses money.
- [ ] Your purse is kept after leaving and coming back.

## Notes

Record prices that feel wrong, and anything sold by mistake, here.
