#!/bin/bash
# Tests a patcher on a fake game: test_linux.sh WORK_FOLDER python|wine
set -euo pipefail
here=$(cd "$(dirname "$0")/.." && pwd)
work=$1; kind=$2
app="$work/app"; game="$work/My Games/Haruhi 追想"
rm -rf "$work"; mkdir -p "$app" "$work/My Games"
python3 "$here/tests/make_sample_game.py" "$work"
python3 "$here/tools/make_patch.py" "$work/japanese" "$work/english" "$app/test.hpatch" --version test
cp "$here/linux/haruhi_patcher_linux.py" "$app/"
[ -f "$here/dist/HaruhiPatcher.exe" ] && cp "$here/dist/HaruhiPatcher.exe" "$app/"

run() {   # run apply|restore FOLDER [extra options]
  local what=$1 dir=$2; shift 2
  case $kind in
    python) if [ "$what" = apply ]; then python3 "$app/haruhi_patcher_linux.py" "$dir" "$@"
            else python3 "$app/haruhi_patcher_linux.py" --restore "$dir"; fi ;;
    wine)   wine "$app/HaruhiPatcher.exe" "--$what" "$(winepath -w "$dir")" "$@" ;;
  esac
}
same() { diff -r "$1" "$game" && echo "  identical to $(basename "$1")"; }
fails() { if run "$@"; then echo "SHOULD HAVE FAILED: $*"; exit 1; fi; }

echo "== patch";            cp -r "$work/japanese" "$game"; run apply "$game"
diff -r "$work/english/PS3_GAME" "$game/PS3_GAME"
diff -r "$work/japanese" "$game/_Japanese_original_files"
echo "== patch again";      run apply "$game/PS3_GAME/USRDIR"; diff -r "$work/english/PS3_GAME" "$game/PS3_GAME"
echo "== interrupted run";  rm "$game/PS3_GAME/USRDIR/resource.dat"; echo half > "$game/PS3_GAME/USRDIR/resource.dat.patching"
run apply "$game"; diff -r "$work/english/PS3_GAME" "$game/PS3_GAME"
echo "== undo";             run restore "$game"; same "$work/japanese"
echo "== undo twice";       fails restore "$game"; same "$work/japanese"
echo "== without backup";   run apply "$game" --no-backup; same "$work/english"
echo "== modified file";    rm -r "$game"; cp -r "$work/japanese" "$game"
printf X | dd of="$game/PS3_GAME/USRDIR/resource.dat" bs=1 seek=30000000 conv=notrunc status=none
cp -r "$game" "$work/modified"; fails apply "$game"; same "$work/modified"
echo "== not a game";       mkdir "$work/empty"; fails apply "$work/empty"
if [ "$kind" = python ]; then
  echo "== lower-case names"; rm -r "$game"; cp -r "$work/japanese" "$game"
  mv "$game/PS3_GAME/USRDIR/EBOOT.BIN" "$game/PS3_GAME/USRDIR/eboot.bin"; mv "$game/PS3_GAME" "$game/ps3_game"
  run apply "$game"; cmp "$work/english/PS3_GAME/USRDIR/EBOOT.BIN" "$game/ps3_game/USRDIR/eboot.bin"
  cmp "$work/english/PS3_GAME/USRDIR/resource.dat" "$game/ps3_game/USRDIR/resource.dat"
  echo "== damaged patch";  rm -r "$game"; cp -r "$work/japanese" "$game"
  truncate -s -3000 "$app/test.hpatch"; fails apply "$game"; run restore "$game" || true
  same "$work/japanese"
fi
echo "ALL PASSED ($kind)"
