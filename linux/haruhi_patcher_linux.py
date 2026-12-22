#!/usr/bin/env python3
"""The Reminiscences of Haruhi Suzumiya - English patcher for Linux.

    python3 haruhi_patcher_linux.py                          asks for the game folder
    python3 haruhi_patcher_linux.py "/path/to/game"          patches it
    python3 haruhi_patcher_linux.py --restore "/path/to/game"   puts the Japanese files back

Only needs Python 3.6 or newer. Keep the .hpatch file in the same folder.
Does the same as HaruhiPatcher.exe; the .hpatch format is described in src/PatchFormat.cs.
"""
import argparse
import hashlib
import os
import shutil
import struct
import subprocess
import sys
import zlib

MAGIC = b"HRHPTCH1"
TITLE_ID = "BLJS10109"
BACKUP_DIR = "_Japanese_original_files"
CHUNK = 1 << 20


class PatchError(Exception):
    pass


def read_exact(f, n):
    data = f.read(n)
    if len(data) != n:
        raise PatchError("The .hpatch file is damaged. Download it again.")
    return data


def unpack(f, fmt):
    return struct.unpack(fmt, read_exact(f, struct.calcsize(fmt)))


def read_string(f):
    return read_exact(f, unpack(f, "<H")[0]).decode("utf-8")


class Entry:
    def __init__(self, f):
        self.path = read_string(f)
        self.name = self.path.split("/")[-1]
        self.src_size, self.src_sha1 = unpack(f, "<q20s")
        self.dst_size, self.dst_sha1, self.ops_offset = unpack(f, "<q20sq")


def load_patch(path):
    with open(path, "rb") as f:
        if f.read(8) != MAGIC:
            raise PatchError("This is not a Haruhi patch file: " + path)
        title, version = read_string(f), read_string(f)
        return title, version, [Entry(f) for _ in range(unpack(f, "<I")[0])]


def resolve(root, rel):
    """Joins root and rel, accepting files whose upper/lower case differs (Linux cares, the PS3 dump may not)."""
    path = root
    for part in rel.split("/"):
        exact = os.path.join(path, part)
        if not os.path.lexists(exact) and os.path.isdir(path):
            for name in os.listdir(path):
                if name.lower() == part.lower():
                    exact = os.path.join(path, name)
                    break
        path = exact
    return path


def find_game_root(path):
    """Accepts the game folder, PS3_GAME or USRDIR."""
    path = os.path.abspath(os.path.expanduser(path))
    for _ in range(3):
        if os.path.isfile(resolve(path, "PS3_GAME/PARAM.SFO")):
            return path
        path = os.path.dirname(path)
    return None


def show(fraction, message):
    line = "%3d%%  %s" % (int(fraction * 100), message)
    if sys.stdout.isatty():
        sys.stdout.write("\r\033[K" + line)
        sys.stdout.flush()
    elif message != show.last:
        print(line, flush=True)
    show.last = message


show.last = None


def end_line():
    if sys.stdout.isatty() and show.last is not None:
        print()


def matches(path, size, sha1, progress):
    if not os.path.isfile(path) or os.path.getsize(path) != size:
        return False
    h, done = hashlib.sha1(), 0
    with open(path, "rb") as f:
        while True:
            buf = f.read(CHUNK)
            if not buf:
                break
            h.update(buf)
            done += len(buf)
            progress(done)
    return h.digest() == sha1


def write_entry(patch_path, e, source, output, progress):
    h, done = hashlib.sha1(), 0
    with open(patch_path, "rb") as p, open(source, "rb") as src, open(output, "wb") as dst:
        p.seek(e.ops_offset)
        while True:
            op = read_exact(p, 1)[0]
            if op == 0:
                break
            if op == 1:                                  # COPY from the original file
                offset, length = unpack(p, "<qq")
                if offset < 0 or length < 0 or offset + length > e.src_size:
                    raise PatchError("The .hpatch file is damaged. Download it again.")
                src.seek(offset)
                while length:
                    buf = src.read(min(CHUNK, length))
                    if not buf:
                        raise PatchError("Could not read all of " + source)
                    h.update(buf)
                    dst.write(buf)
                    length -= len(buf)
                    done += len(buf)
                    progress(done)
            elif op == 2:                                # DATA, raw deflate
                raw, packed = unpack(p, "<ii")
                try:
                    buf = zlib.decompress(read_exact(p, packed), -15)
                except zlib.error:
                    buf = b""
                if len(buf) != raw:
                    raise PatchError("The .hpatch file is damaged. Download it again.")
                h.update(buf)
                dst.write(buf)
                done += raw
                progress(done)
            else:
                raise PatchError("The .hpatch file is damaged. Download it again.")
        dst.flush()
        os.fsync(dst.fileno())
    if done != e.dst_size or h.digest() != e.dst_sha1:
        raise PatchError("The patched %s came out wrong (checksum mismatch)." % e.name)


def remove_empty_dirs(top):
    for folder, _, _ in os.walk(top, topdown=False):
        if not os.listdir(folder):
            os.rmdir(folder)


def apply_patch(patch_path, entries, root, keep_backup):
    """Checks every file first and only then changes anything."""
    backup_root = os.path.join(root, BACKUP_DIR)
    total = sum(max(e.src_size, e.dst_size) for e in entries)
    checked, jobs = 0, []
    for e in entries:
        target, backup = resolve(root, e.path), resolve(backup_root, e.path)

        def progress(done, base=checked, name=e.name):
            show(0.25 * (base + done) / total, "Checking %s..." % name)

        if matches(target, e.dst_size, e.dst_sha1, progress):
            pass                                         # already in English
        elif matches(backup, e.src_size, e.src_sha1, progress):
            jobs.append((e, target, backup, False))      # an earlier run was interrupted
        elif not os.path.isfile(target):
            raise PatchError("Missing file: " + e.path)
        elif matches(target, e.src_size, e.src_sha1, progress):
            jobs.append((e, target, backup, True))
        else:
            raise PatchError(
                "%s is not the original Japanese file. Nothing was changed.\n"
                "This patch needs an unmodified copy of Suzumiya Haruhi no Tsuisou (%s, version 01.02)."
                % (e.name, TITLE_ID))
        checked += max(e.src_size, e.dst_size)

    if not jobs:
        show(1, "The game is already patched.")
        return

    total = sum(job[0].dst_size for job in jobs)
    need = total + (64 << 20)
    if shutil.disk_usage(root).free < need:
        raise PatchError("Not enough free space. The patch needs %.1f GB free." % (need / 1073741824.0))

    written = 0
    for e, target, backup, move in jobs:
        def progress(done, base=written, name=e.name):
            show(0.25 + 0.75 * (base + done) / total, "Writing %s..." % name)

        if move:
            os.makedirs(os.path.dirname(backup), exist_ok=True)
            os.replace(target, backup)
        temp = target + ".patching"
        try:
            write_entry(patch_path, e, backup, temp, progress)
            shutil.copymode(backup, temp)
            os.replace(temp, target)
        except BaseException:
            if os.path.exists(temp):
                os.remove(temp)
            if move and not os.path.exists(target):
                os.replace(backup, target)               # leave this file as it was
                remove_empty_dirs(backup_root)
            raise
        written += e.dst_size

    if not keep_backup:
        for e in entries:
            backup = resolve(backup_root, e.path)
            if os.path.isfile(backup):
                os.remove(backup)
        remove_empty_dirs(backup_root)
    show(1, "Done! The game is now in English.")


def restore(entries, root):
    backup_root = os.path.join(root, BACKUP_DIR)
    found = [(e, resolve(backup_root, e.path)) for e in entries]
    found = [(e, b) for e, b in found if os.path.isfile(b)]
    if not found:
        raise PatchError("There is no backup of the Japanese files in this game folder.")
    for e, backup in found:
        if os.path.getsize(backup) != e.src_size:
            raise PatchError("The backup of %s is not the original file, so nothing was changed." % e.path)
    for e, backup in found:
        os.replace(backup, resolve(root, e.path))
    remove_empty_dirs(backup_root)
    show(1, "The Japanese files are back.")


def ask_folder():
    """Uses the desktop's folder picker if there is one, else asks in the terminal."""
    title = "Choose your game folder (the one with PS3_GAME inside)"
    if os.environ.get("DISPLAY") or os.environ.get("WAYLAND_DISPLAY"):
        for cmd in (["kdialog", "--title", title, "--getexistingdirectory", os.path.expanduser("~")],
                    ["zenity", "--file-selection", "--directory", "--title", title]):
            if shutil.which(cmd[0]):
                r = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
                picked = os.fsdecode(r.stdout).rstrip("\n")
                if r.returncode == 0 and picked:
                    return picked
                break
    try:
        return input(title + ":\n> ").strip().strip("'\"")
    except EOFError:
        return ""


def main():
    ap = argparse.ArgumentParser(description="English patcher for Suzumiya Haruhi no Tsuisou (PS3, %s)" % TITLE_ID)
    ap.add_argument("folder", nargs="?", help="game folder (the one with PS3_GAME inside)")
    ap.add_argument("--restore", action="store_true", help="undo the patch: put the Japanese files back")
    ap.add_argument("--no-backup", action="store_true", help="do not keep the Japanese files")
    args = ap.parse_args()
    try:
        here = os.path.dirname(os.path.abspath(__file__))
        patches = sorted(n for n in os.listdir(here) if n.lower().endswith(".hpatch"))
        if not patches:
            raise PatchError("The .hpatch file is missing. Keep it in the same folder as this program.")
        patch_path = os.path.join(here, patches[0])
        title, version, entries = load_patch(patch_path)
        print("%s v%s\nMade by @gxfito on Twitter\n" % (title, version))
        folder = args.folder or ask_folder()
        if not folder:
            raise PatchError("No folder chosen.")
        root = find_game_root(folder)
        if root is None:
            raise PatchError("There is no PS3_GAME folder in " + folder)
        with open(resolve(root, "PS3_GAME/PARAM.SFO"), "rb") as f:
            if TITLE_ID.encode() not in f.read():
                raise PatchError("This is a different game. The patch is for %s." % TITLE_ID)
        print("Game folder: " + root)
        if args.restore:
            restore(entries, root)
        else:
            apply_patch(patch_path, entries, root, not args.no_backup)
        end_line()
        return 0
    except (PatchError, OSError) as ex:
        end_line()
        print("ERROR: %s" % ex, file=sys.stderr)
        return 1
    except KeyboardInterrupt:
        end_line()
        print("Cancelled. Run the patcher again to finish, or use --restore to undo.", file=sys.stderr)
        return 130


if __name__ == "__main__":
    sys.exit(main())
