# M5-05 Sessions checklist (0.5.6)

Two or more players, ideally on separate PCs. On one PC, start each copy with its own save, for example `DEEPFALL.exe -deepfallSave second`.

## The hub and saves
- [ ] In a session, each player's stash, coin, upgrades, trainer ranks, quests and records board are their own.
- [ ] Buying, selling and buying back at the traders only changes your own coin and stock.
- [ ] After a run together, each player comes home with their own gear and their own hub message.
- [ ] A copy started with `-deepfallSave second` has a separate, fresh save; without it, the usual save is used.

## Party list
- [ ] Everyone in the session is listed on the left in their colour, with "(you)" by your name.
- [ ] Health bars follow each player's health.
- [ ] A downed player shows "DOWN"; a dead one "dead".
- [ ] A player who went home early shows "in the hub" to those below, and the group shows "below" to them.

## Enemies scale with the group
- [ ] Setting out logs the number of players (Player.log: "setting out on ... N players").
- [ ] Rooms hold noticeably more enemies with three or four players than alone.
- [ ] Enemies take longer to kill in a group (a quarter more health per extra player).
- [ ] Alone, floors and enemies are exactly as before.

## Leaving
- [ ] The host quitting mid-run sends everyone home with what they carry.
- [ ] A joined player quitting while searching a chest frees it for the others within a second or two.
- [ ] A joined player quitting in the hub disappears from the party list.

## The build for testers
- [ ] "How to play.txt" in the build folder has the co-op section.
- [ ] A friend on another PC can host, and another join, using only that sheet.
