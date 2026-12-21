"""Builds the .hpatch file that HaruhiPatcher.exe applies.

    python make_patch.py ORIGINAL_GAME_FOLDER PATCHED_GAME_FOLDER OUTPUT.hpatch [--version 1.0]

Both folders are game roots (the folder that contains PS3_GAME). Only the files listed in FILES go
into the patch. Data that already exists somewhere in the original file is stored as a COPY
(offset + length), so the patch carries only the new bytes, never the game itself.
The format is described in src/PatchFormat.cs.
"""
import argparse, hashlib, os, struct, sys, tempfile, zlib

FILES = [
    'PS3_GAME/PARAM.SFO',
    'PS3_GAME/USRDIR/EBOOT.BIN',
    'PS3_GAME/USRDIR/envps3.dat',
    'PS3_GAME/USRDIR/first.dat',
    'PS3_GAME/USRDIR/resource.dat',
]
BLOCK = 0x800          # resource.dat and first.dat keep every entry aligned to 0x800
CHUNK = 1 << 20        # DATA operations hold at most 1 MiB each
TITLE = 'Suzumiya Haruhi no Tsuisou - English Patch'


def sha1_of(path):
    h = hashlib.sha1()
    with open(path, 'rb') as f:
        for c in iter(lambda: f.read(1 << 22), b''):
            h.update(c)
    return h.digest()


def block_key(data):
    return hashlib.blake2b(data, digest_size=16).digest()


def index_source(path):
    """Hash of every aligned block -> first offset with that content, plus the hash list in order."""
    first, order = {}, []
    with open(path, 'rb') as f:
        off = 0
        for c in iter(lambda: f.read(BLOCK), b''):
            k = block_key(c)
            first.setdefault(k, off)
            order.append(k)
            off += len(c)
    return first, order


def write_ops(src, dst, out):
    """Writes COPY/DATA operations that turn src into dst. Returns (copied bytes, new bytes, packed bytes)."""
    first, order = index_source(src)
    copied = new = packed = 0
    copy_off = copy_len = 0
    literal = bytearray()

    def flush_copy():
        nonlocal copy_len
        if copy_len:
            out.write(struct.pack('<Bqq', 1, copy_off, copy_len))
            copy_len = 0

    def flush_literal():
        nonlocal packed
        for i in range(0, len(literal), CHUNK):
            raw = bytes(literal[i:i + CHUNK])
            c = zlib.compressobj(9, zlib.DEFLATED, -15)
            z = c.compress(raw) + c.flush()
            out.write(struct.pack('<Bii', 2, len(raw), len(z)) + z)
            packed += len(z)
        literal.clear()

    with open(dst, 'rb') as f:
        for c in iter(lambda: f.read(BLOCK), b''):
            k = block_key(c)
            nxt = copy_off + copy_len
            if copy_len and nxt % BLOCK == 0 and nxt // BLOCK < len(order) and order[nxt // BLOCK] == k:
                at = nxt                      # keep extending the current run
            else:
                at = first.get(k)
            if at is None:
                flush_copy()
                literal += c
                new += len(c)
            else:
                flush_literal()
                if not (copy_len and at == copy_off + copy_len):
                    flush_copy()
                    copy_off = at
                copy_len += len(c)
                copied += len(c)
    flush_copy()
    flush_literal()
    out.write(b'\0')
    return copied, new, packed


def pstr(s):
    b = s.encode('utf-8')
    return struct.pack('<H', len(b)) + b


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('original')
    ap.add_argument('patched')
    ap.add_argument('output')
    ap.add_argument('--version', default='1.0')
    a = ap.parse_args()

    entries = []
    with tempfile.TemporaryFile() as body:
        for rel in FILES:
            src = os.path.join(a.original, *rel.split('/'))
            dst = os.path.join(a.patched, *rel.split('/'))
            start = body.tell()
            copied, new, packed = write_ops(src, dst, body)
            entries.append((rel, os.path.getsize(src), sha1_of(src), os.path.getsize(dst), sha1_of(dst), start))
            print(f'{rel}: {copied / 1e6:.1f} MB kept, {new / 1e6:.1f} MB new -> {packed / 1e6:.1f} MB in the patch', flush=True)

        header = b'HRHPTCH1' + pstr(TITLE) + pstr(a.version) + struct.pack('<i', len(entries))
        header_size = len(header) + sum(len(pstr(e[0])) + 8 + 20 + 8 + 20 + 8 for e in entries)
        for rel, ss, sh, ds, dh, start in entries:
            header += pstr(rel) + struct.pack('<q', ss) + sh + struct.pack('<q', ds) + dh + struct.pack('<q', header_size + start)
        assert len(header) == header_size

        with open(a.output, 'wb') as out:
            out.write(header)
            body.seek(0)
            for c in iter(lambda: body.read(1 << 22), b''):
                out.write(c)
    print(f'{a.output}: {os.path.getsize(a.output) / 1e6:.1f} MB')


if __name__ == '__main__':
    sys.exit(main())
