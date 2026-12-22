# The Reminiscences of Haruhi Suzumiya AI Translated English Patch

An unofficial English fan translation of **Suzumiya Haruhi no Tsuisou** (涼宮ハルヒの追想) for Playstation 3 Japanese copy `BLJS10109`
Works on a PS3 with HEN or CFW and RPCS3.

## Screenshots

| ![Title screen](screenshots/01-title-screen.webp) | ![Profile select](screenshots/02-select-profile.webp) |
| --- | --- |
| ![Main menu](screenshots/03-main-menu.webp) | ![Asahina's Guide](screenshots/04-asahinas-guide.webp) |
| ![Story dialogue](screenshots/05-story-dialogue.webp) | ![Dialogue choices](screenshots/06-dialogue-choices.webp) |
| ![Festival schedule](screenshots/07-festival-schedule.webp) | ![Hint mail](screenshots/08-hint-mail.webp) |
| ![Endless mode](screenshots/09-endless-mode.webp) | ![Yuki's 365 Days](screenshots/10-yukis-365-days.webp) |

## Requirements

-A copy of **Suzumiya Haruhi no Tsuisou** (BLJS10109)

-A Modded Playstation 3 with either HEN or CFW, for RPCS3 the latest release will work just fine

-About 3 GB of free space

## How to install on Windows

1. Download the latest .zip on Releases and unzip it.
2. Open `HaruhiPatcher.exe`.
3. Choose your game folder (the one that contains `PS3_GAME`), or drag it onto the window itself.
4. Press **PATCH THE GAME!**

The patcher checks that your files are the original Japanese ones and writes the English files then checks them again.
Your Japanese files are kept in `_Japanese_original_files` inside the game folder, so **Undo patch** can put them back.

You need an extracted copy of the game (a folder with `PS3_GAME`, not an `.iso`)
Windows may show a SmartScreen warning because the program is not signed: choose *More info → Run anyway*.

## How to install on Linux

1. Download the latest .zip on Releases and unzip it.
2. Open a terminal in that folder and run:

```
python3 haruhi_patcher_linux.py "/path/to/your/game folder"
```

Without a folder it asks you for one. To put the Japanese files back:

```
python3 haruhi_patcher_linux.py --restore "/path/to/your/game folder"
```

It only needs Python 3.6 or newer (most distros already have it) and does the same checks and backup as the Windows version.

## What is translated

The full story and choices, menus, names, hint mails, items, the extras gallery, Endless mode, Yuki's 365 Days, dress up block breaker and images with text

## What ISN'T translated

The main game title, trophies and whatever the AI missed, which should be none.

## For developers

| Path | What it is |
| --- | --- |
| `src/` | The Windows patcher (C# 5, WinForms, .NET Framework 4) |
| `linux/` | The Linux patcher (Python 3, no extra packages) |
| `tests/` | Linux test with a small fake game, run by GitHub Actions |
| `assets/logo.png` | Title logo shown in the patcher (embedded in the exe) |
| `build.bat` | Builds `dist/HaruhiPatcher.exe` with the `csc.exe` that ships with Windows |
| `tools/make_patch.py` | Builds the `.hpatch` file from an original and a translated game folder |

```
python tools/make_patch.py "<original game folder>" "<translated game folder>" dist/Haruhi_Tsuisou_English.hpatch --version 1.0
```

The `.hpatch` file stores the translated data: anything that already exists in the original files is stored as a
reference to it. The exception is `EBOOT.BIN`, which is included whole (modified) because it is signed. The full game
is not included, so you need your own copy. The format is described in `src/PatchFormat.cs`.

## Important Note

This was fully Vibecoded with the help of ChatGPT and Claude, The AI translated the WHOLE game script, UI elements and edited the images with Japanese texto to English ones. I say this because the translation/localization might not be 100% accurate.

## Credits

Made by [@gxfito](https://twitter.com/gxfito) on Twitter.

This is an unofficial fan project, not affiliated with the game's publishers or Sony. You need your own copy of the game.
