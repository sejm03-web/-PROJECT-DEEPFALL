# Milestone 2, step 7: First shareable build checklist

Version 0.2.8 (shown in the top-left corner).

Make the build with **DEEPFALL > Build Windows** in the editor (or ask Claude to run it with the editor closed). It appears in `Builds/DEEPFALL-0.2.8/`, with `Builds/DEEPFALL-0.2.8.zip` beside it.

## The build

- [ ] The folder holds `DEEPFALL.exe`, its data folder and `How to play.txt`.
- [ ] `DEEPFALL.exe` starts fullscreen at your screen's resolution and opens in the hub.
- [ ] The top-left corner shows "DEEPFALL v0.2.8".
- [ ] The hub's stats line has no testing hints, and Shift + F9 / Shift + F10 do nothing.
- [ ] All three gates work; a dungeon generates and plays as in the editor.
- [ ] The dungeon's corner text shows the floor and danger, but no seed or testing keys; F5 to F9 do nothing.
- [ ] Nothing shows up pink or missing: enemies' eyes still glow when they wind up, the Brigand's muzzle glints, firebomb fire and the slam ring show.
- [ ] Sounds play, the pause menu works and Quit closes the game.
- [ ] Extracting, dying and quitting save as in the editor; restarting the game keeps your stash and coins.

## Saves

- [ ] The save is in `%USERPROFILE%\AppData\LocalLow\batemade\DEEPFALL\deepfall_save.json`.
- [ ] In the editor, your existing progress is still there (it was copied from the old `DefaultCompany\Game` folder).

## Sharing

- [ ] Unzipping `DEEPFALL-0.2.8.zip` somewhere else and running it works.
- [ ] `How to play.txt` reads well to someone who has never seen the game.

## Housekeeping

- [ ] Rebuilding the test level (**DEEPFALL > Build Player Test Level**) no longer shows the three glow materials as changed.
- [ ] Committing no longer prints "LF will be replaced by CRLF" warnings.
