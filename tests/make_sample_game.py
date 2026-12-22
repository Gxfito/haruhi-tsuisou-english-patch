"""Makes a small fake game (random data, nothing from the real one) to test the patchers with.

    python make_sample_game.py OUTPUT_FOLDER     writes OUTPUT_FOLDER/japanese and OUTPUT_FOLDER/english
"""
import os, random, sys

rnd = random.Random(10109)
out = sys.argv[1]
SIZES = {'PARAM.SFO': 1000, 'USRDIR/EBOOT.BIN': 700001, 'USRDIR/envps3.dat': 5000,
         'USRDIR/first.dat': 3 << 20, 'USRDIR/resource.dat': 40 << 20}
for rel, size in SIZES.items():
    jp = bytearray(rnd.getrandbits(8 * size).to_bytes(size, "little"))
    if rel == 'PARAM.SFO':
        jp[100:109] = b'BLJS10109'
    en = bytearray(jp)
    for _ in range(6):                                   # changed text
        at = rnd.randrange(200, size - 300)
        en[at:at + 80] = b'The Reminiscences of Haruhi Suzumiya'.ljust(80)
    if size > 1 << 20:                                   # moved, grown and brand new parts
        en[0x80000:0x80000] = jp[0x100000:0x140000] + b'English ' * (300 << 10)
    for lang, data in (('japanese', jp), ('english', en)):
        path = os.path.join(out, lang, 'PS3_GAME', *rel.split('/'))
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, 'wb') as f:
            f.write(data)
