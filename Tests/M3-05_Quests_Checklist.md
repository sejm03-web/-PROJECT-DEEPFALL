# M3-05 Quests and reputation checklist (0.3.5)

Open `Assets/_Project/Scenes/Hub.unity` and press Play. The quest board is on the south wall, east of where you start (opposite the trainer). Testing keys in the hub: **Shift + F10** adds gold and relics, **Shift + F11** raises every trader by one reputation level.

## The board
- [ ] The board shows each trader's reputation level and what the next level unlocks.
- [ ] Three requests are on offer. Accepting one moves it to "Accepted".
- [ ] A fourth can't be accepted while three are accepted.
- [ ] "Give up" removes an accepted quest.
- [ ] After an expedition (escape or death), new requests are posted and accepted quests stay.
- [ ] The prompt says how many quests are ready to hand in.

## Each kind of quest
- [ ] **Deliver / Recover:** with the items in your stash or backpack, "Hand in" takes them and pays.
- [ ] **Hunt:** kills during an expedition count, and still count if you die.
- [ ] **Delve:** reaching the floor (Endless) or escaping the last floor (Shallow or Deep) completes it.
- [ ] **Retrieve:** on the named floor a message says the item is in a chest. Escape with it and hand it in. Die with it and it's gone; the quest stays.
- [ ] Quest items can't be sold to any trader.

## Reputation unlocks (use Shift + F11)
- [ ] Merchant level 1: twice the limited stock. Level 2: buying is cheaper and selling pays more. Level 4: an Ancient Relic for sale.
- [ ] Blacksmith level 1: the musket for sale. Level 2: repairs 10% cheaper. Level 3: Masterwork reinforcing. Level 4: the double-barrel pistol.
- [ ] Armourer level 1: mail for sale. Level 2: repairs 10% cheaper. Level 3: Masterwork. Level 4: heavy armour.

## Smuggler's Satchel
- [ ] At merchant level 3, "The Smuggler's Satchel (1 of 2)" is offered. The chart is on floor 2 of a Deep expedition.
- [ ] Part 2's satchel is on floor 4 of an Endless descent.
- [ ] Handing in part 2 makes the backpack a column wider, and it stays wider after restarting the game.

## Double-barrel pistol
- [ ] It fires twice before needing a reload; the HUD shows "Loaded (2 shots)".
- [ ] The reload is longer and uses two powder and shot (one if you only carry one).
- [ ] Storing it with both barrels loaded keeps both after leaving and coming back.
