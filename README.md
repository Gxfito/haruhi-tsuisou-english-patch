# The Reminiscences of Haruhi Suzumiya — English Patch

Unofficial English fan translation of **Suzumiya Haruhi no Tsuisou** (涼宮ハルヒの追想), PS3, Japan, `BLJS10109`, version 01.02.
Works on a PS3 with HEN or CFW and on RPCS3.

## How to install

1. Download the latest release and unzip it.
2. Open `HaruhiPatcher.exe`.
3. Choose your game folder (the one that contains `PS3_GAME`), or drag it onto the window.
4. Press **PATCH THE GAME!**

The patcher checks that your files are the original Japanese ones, writes the English files and checks them again.
Your Japanese files are kept in `_Japanese_original_files` inside the game folder, so **Undo patch** can put them back.

You need an extracted copy of the game (a folder with `PS3_GAME`, not an `.iso`) and about 3 GB of free space.
Windows may show a SmartScreen warning because the program is not signed: choose *More info → Run anyway*.

## What is translated

The full story and choices, menus, names, hint mails, items, the extras gallery, Endless mode, Yuki's 365 Days,
clock mode, images with text, logos and the game title.

Fixes: condensed font and line wrapping so the English text fits, wider text in Endless mode, and a crash when
changing Yuki's outfit in Yuki's 365 Days. The EBOOT is signed (NON-DRM), so it runs on HEN and CFW.

## For developers

| Path | What it is |
| --- | --- |
| `src/` | The patcher (C# 5, WinForms, .NET Framework 4) |
| `assets/logo.png` | Title logo shown in the patcher (embedded in the exe) |
| `build.bat` | Builds `dist/HaruhiPatcher.exe` with the `csc.exe` that ships with Windows |
| `tools/make_patch.py` | Builds the `.hpatch` file from an original and a translated game folder |

```
python tools/make_patch.py "<original game folder>" "<translated game folder>" dist/Haruhi_Tsuisou_English.hpatch --version 1.0
```

The `.hpatch` file stores only the new data: anything that already exists in the original files is stored as a
reference to it, so neither this repository nor the release contains the game. The format is described in
`src/PatchFormat.cs`.

## Credits

Made by [@gxfito](https://twitter.com/gxfito) on Twitter.

This is an unofficial fan project, not affiliated with the game's publishers or Sony. You need your own copy of the game.
