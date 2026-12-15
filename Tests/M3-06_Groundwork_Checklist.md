# M3-06 Playtest groundwork checklist (0.3.6)

Start from `Assets/_Project/Scenes/Hub.unity`. Testing keys: **Shift + F10** (hub) adds gold and relics, **Shift + F11** (hub) raises every trader one reputation level, **Shift + F5** (dungeon) jumps to the boss floor.

## Run log and cause of death
- [ ] Esc in the hub or dungeon shows "Open save folder", which opens the save folder.
- [ ] After an expedition, `DEEPFALL run log.txt` is in that folder, with two header lines and one line for the run.
- [ ] Extracting: the line says "extracted from floor N", the value carried out and your kills.
- [ ] Dying to an enemy: the hub message and the log both say "killed by a ..." (for example "a Hollow" or "the Grave Warden").
- [ ] Dying to a trap, fire, poison or bleeding names that instead.
- [ ] Abandoning from the pause menu, and stopping Play mid-expedition, each add a line ("abandoned" / "game closed").
- [ ] Taking the stairs doesn't add a line; the run's line comes when it ends, with the highest floor and danger.

## Economy report
- [ ] **DEEPFALL > Economy Report** writes `Docs/Balance/Economy.md` and the tables read sensibly.

## Level 5 Legendaries (Shift + F11 five times)
- [ ] The board offers each trader's exclusive quest at level 5, and not before.
- [ ] **Penitent's Mail:** kill 12 Tunnel Hounds, hand in; the mail appears in the stash. Wearing it, hound bites never start bleeding.
- [ ] **Ashfall:** kill the Carrion Abbot twice (Shift + F5), hand in. Heavy hits that land leave a small fire under the target; you aren't burnt standing where you hit from.
- [ ] **Prospector's Lodestone:** reach floor 6 of an Endless descent, hand in. Wearing it, chests and crates hold noticeably more.
- [ ] Each quest is never offered again once handed in.
- [ ] With a full stash, the reward goes to the backpack; with both full, the hand-in waits and says why.

## Build
- [ ] **DEEPFALL > Build Windows** makes the 0.3.6 zip, containing "How to play.txt" and "Playtest report.txt".
- [ ] The build runs, shows v0.3.6, and the run log is written in the build's save folder.
