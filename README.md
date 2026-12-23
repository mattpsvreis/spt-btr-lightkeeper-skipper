# Skipper - Extended

Skipper-style **SKIP** buttons for SPT 5.0, covering:

- **BTR Driver** and **Lightkeeper** quests in **Character → Tasks**, where Skipper does nothing because those screens have no handover button. An optional **FINISH** button completes the quest and delivers rewards through the normal trader **message/mail** flow.
- The native **STORY** tab (**Character → Tasks → STORY**). Hold **Left Ctrl** and a SKIP button appears next to every objective that is still open, including objectives that appear after the chapter progresses. Visiting a trader starts a short narrate raid; when that visit ends, the STORY tab is scanned once so the new objectives get SKIP buttons too.

This build is for SPT 5.0.x only (EFT 1.3.5 / Unity 6 / IL2CPP / BepInEx 6). It is not compatible with SPT 4.x.

A skip can't be undone. STORY tab buttons don't appear in raid, on chapters that are over, or on objectives that are already done.

## Requirements

- SPT **5.0.x**
- [Skipper](https://sp-mod.com/mod/1343/skipper) **1.1.6+** (`com.terkoiz.skipper`)

## Install

1. Install Skipper first.
2. Extract this zip into your SPT root (the folder with `EscapeFromTarkov.exe`).

If you previously installed **Dark-BTRLightkeeperSkipper** or **Story Skipper**, remove those plugins first so only Skipper - Extended is loaded.

## Usage

1. Open **Character → Tasks**.
2. For BTR Driver or Lightkeeper, expand the quest. For story chapters, open the **STORY** tab.
3. Hold **Left Control** (configurable in F12) to reveal **SKIP** on each open objective — same workflow as Skipper.
4. When a BTR/Lightkeeper quest is ready to turn in, a **FINISH** button appears on the description (can be disabled in F12). Confirm it to complete the quest, refresh the Tasks list, and receive rewards in messages.

## How a STORY tab skip works

Story Skipper, originally created by **Kaz**, sets the objective's progress to its target through the game's own quest code. On top of that:

- an objective with a strict comparison (for example "more than 0") gets a value that passes it, where the target value alone would leave it open;
- the objective's required sub-objectives are skipped with it;
- optional sub-objectives skipped with it are marked done too, because some chapters only show their next objective after them;
- if the stored progress already equals the target, the quest is checked again so the step doesn't stay stuck.

## Settings

Press F12 and open **Skipper - Extended**.

| Setting | Default | What it does |
|---|---|---|
| 1. Enabled | on | Show Skip/Finish buttons for BTR Driver and Lightkeeper, and Skip buttons on the STORY tab |
| 2. Always display buttons | off | Show the buttons all the time instead of only while the hotkey is held |
| 3. Display hotkey | Left Ctrl | Hold to show the buttons (the same key Skipper uses) |
| 4. Show Finish button | on | When a BTR/Lightkeeper quest is ready to turn in, show Finish on the Tasks description |

## Known limitations

- Same as Skipper: skipped BTR/Lightkeeper objective progress may not persist across raids/restarts until you actually finish the quest. Prefer skipping when you are ready to complete.
- BTR/Lightkeeper Tasks-menu buttons only appear for those two traders. Trader screens with a handover button stay with Skipper.
- STORY tab skip follows Story Skipper: client only, and not tested with Fika.

## Credits

- **Kaz** — original creator of [Story Skipper](https://kaze.moe/kaz/story-skipper) (also published as Skipper - Story Mode). The STORY tab SKIP buttons, skip logic, and related behaviour in Skipper - Extended come from that work.
- **Terkoiz** / **acidphantasm** — Skipper, including the hold-a-key button, confirm window, and quest skip technique.
- **Dark** — BTR/Lightkeeper Tasks-menu skip and finish, and this combined Skipper - Extended build.

## License

GPL-3.0-or-later. See `LICENSE`.

Skipper - Extended includes Story Skipper by Kaz, which is GPL-3.0-or-later. The combined work is therefore released under the GNU General Public License version 3 or later. Earlier BTR/Lightkeeper Skipper releases were MIT; this combined release is GPL so Kaz's Story Skipper code can be included.
