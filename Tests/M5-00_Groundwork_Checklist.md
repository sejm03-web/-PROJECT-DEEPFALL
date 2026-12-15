# M5-00 Co-op groundwork checklist (0.5.0)

Nothing here is new to see: 0.5.0 rebuilds how the game finds the player, pauses, and saves. The check is that playing alone feels exactly as it did in 0.4.7.

## Saves
- [ ] Load your existing save: purse, stash, upgrades, reputation, quests and best score are all still there.
- [ ] If you quit mid-expedition in 0.4.7, loading now still treats it as abandoned, as before.
- [ ] Go down a floor: the floor number, danger and your health carry down the stairs as before.
- [ ] Extract: the run message, score and run log read as before.

## Enemies
- [ ] Hollows, Brigands, hounds and crawlers notice, chase and attack you as before.
- [ ] Hit an enemy that hasn't seen you: it turns on you.
- [ ] Patrols and guards still walk and watch as in 0.4.3.
- [ ] Ambush rooms still shut their gates when you step in.
- [ ] The Carrion Abbot still throws incense at you, and the boss room still seals.

## Pausing and hit-stop
- [ ] Esc pauses: enemies, fire and sound stop; resuming carries on.
- [ ] Heavy hits still give the brief slow-down.
- [ ] A hit landing as you pause doesn't unpause the game.
- [ ] The score popups and the hotbar ignore input while paused.

## Healing and the screen
- [ ] The hub hearth and lit log piles heal you and stop bleeding.
- [ ] Damage numbers, the hit marker and the red hit-direction flash all still show.
- [ ] The container glow and the hotbar work as before.

## Inventory (its code was split into smaller files)
- [ ] Drag, swap, rotate, quick loot (R), use from a container (Shift + right-click), trade and buy back all work as before.
