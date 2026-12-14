# Milestone 2, step 3: Permanent upgrades checklist

Open `Game/Assets/_Project/Scenes/Hub.unity` and press Play. Rebuild with **DEEPFALL > Build Player Test Level**.

Automated tests: **Window > General > Test Runner > EditMode > Run All**.

Upgrades are meant to be slow to earn. To try them quickly, press **Shift + F10** in the hub: it adds 10 gold to your purse and 3 Ancient Relics to your stash (testing only). Shift + F9 wipes the save to start again.

## Upgrades

| Track | Each rank | Rank 3 |
|---|---|---|
| Vitality | +10 max health | 130 |
| Endurance | +10 max stamina, 10% faster recovery | 130, 30% faster |
| Gunsmithing | Reloads 10% shorter | 70% of the time |
| Packing | One more backpack row | 8 by 9 |
| Hidden pocket | Bigger pouch | 4 by 3 |

Ranks cost 1, 3 and 6 gold, plus 1, 2 and 3 Ancient Relics.

## Checks

### The trainer
- [ ] The lit post against the south wall, left of where you start, says **Train with the Trainer**.
- [ ] Its menu shows your purse, how many relics you have (backpack, pouch and stash together), and each track with its rank, what it gives now and next, and the cost.
- [ ] Without enough gold or relics the button says what's missing and can't be pressed.
- [ ] Training takes the gold from your purse and the relics (from the stash first), raises the rank and shows a message.
- [ ] Rank 3 shows **Fully trained**.
- [ ] Escape, E, the Leave button or walking away closes it. Escape closes it rather than pausing.

### Effects
- [ ] Vitality: the health bar's maximum goes up straight away (for example "Health 110 / 110").
- [ ] Endurance: the stamina maximum goes up, and it refills faster after sprinting.
- [ ] Gunsmithing: reloading the pistol (hold R in the test level or dungeon) is noticeably quicker.
- [ ] Packing: the backpack gains a row, and its contents stay where they were.
- [ ] Hidden pocket: the pouch grows; its contents stay, and the panels below move down without overlapping.
- [ ] Upgrades are kept after stopping and starting Play, and apply in the dungeon and the test level as well as the hub.
- [ ] Dying keeps everything in the bigger pouch.

### Ancient Relics
- [ ] Shallow expeditions (danger 1) never have relics, even when danger reaches 2.
- [ ] From danger 3 (the Deep gate, or F8 in the dungeon to raise it), chests sometimes hold an Ancient Relic, and Brigands sometimes carry one. Deeper, more often.
- [ ] A relic shows as Epic (purple) and sells to the merchant for 25 silver.

## Notes

Record how many runs the first upgrade took, and whether the costs feel right.
