# M3-02 Blacksmith and armourer checklist (0.3.2)

Start from `Assets/_Project/Scenes/Hub.unity`. Shift + F10 gives 10 gold for testing.

## Condition
- [ ] Hover a weapon or armour piece in the inventory (Tab): its details show its condition.
- [ ] Hitting things wears your weapon down; the HUD shows its condition next to its name once it drops below 100%.
- [ ] Blocking wears it faster than hitting.
- [ ] Taking hits wears your armour.
- [ ] Gear found in the dungeon is worn (40% to 90%); gear bought is perfect.
- [ ] When something breaks, the HUD says so. A broken weapon still works but hits for half; a broken gun won't fire.
- [ ] A worn gun (below half) occasionally misfires: a click and a "Misfire!" notice, and the shot is spent.

## Blacksmith (east wall, north)
- [ ] The counter sells powder and shot, weapons, iron ingots and scrap.
- [ ] The anvil lists every weapon you own (worn, carried or in the stash) with its condition.
- [ ] Repairing costs coin and scrap metal; the buttons say what's missing if you can't.
- [ ] Reinforcing a weapon makes it Honed (+10% damage), costing coin and iron ingots. A second reinforcement says it needs more reputation.
- [ ] "Make" turns 5 scrap metal into 3 powder and shot, put in the stash.

## Armourer (west wall, north)
- [ ] The counter sells leather and mail, tanned hide and cloth.
- [ ] The bench lists your armour; leather is repaired with cloth and reinforced with hide, mail and plate with scrap and iron.
- [ ] Reinforced armour shows a higher armour percentage in the inventory.

## Heavy armour
- [ ] Wearing mail or plate shows it as medium or heavy in its details.
- [ ] A full heavy set (from chests at higher danger, or the Grave Warden) noticeably slows walking and stamina recovery, and the inventory shows 60% armour.

## Accessories
- [ ] Grave-salt pouch: bleeding starts noticeably less often.
- [ ] Powder horn: reloading is a little quicker.
- [ ] Cat's-eye stone: crouch past a dormant ambusher or the sleeping Warden; it doesn't wake (stand up and it does).

## Saves
- [ ] Leave the hub and come back: condition and reinforcement are kept.
- [ ] An old save from 0.2.x loads with everything at 100%.
