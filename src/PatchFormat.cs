// Patch file format (.hpatch) and the engine that applies it.
// Written for C# 5 so it builds with the csc.exe that ships with Windows (.NET Framework 4.x).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace HaruhiPatcher
{
    // One file the patch rewrites, e.g. PS3_GAME/USRDIR/resource.dat.
    public class PatchEntry
    {
        public string Path;      // relative to the game root, '/' separated
        public long SrcSize;
        public byte[] SrcSha1;   // the original Japanese file
        public long DstSize;
        public byte[] DstSha1;   // the translated file
        public long OpsOffset;   // where this file's operations start in the .hpatch
    }

    // Layout (little endian):
    //   "HRHPTCH1"
    //   u16 len + UTF-8 title, u16 len + UTF-8 version, u32 entry count
    //   per entry: u16 len + UTF-8 path, i64 srcSize, 20 bytes srcSha1, i64 dstSize, 20 bytes dstSha1, i64 opsOffset
    //   per entry, at opsOffset, a list of operations:
    //     1 = COPY  i64 sourceOffset, i64 length      (bytes kept from the original file)
    //     2 = DATA  i32 rawLength, i32 packedLength, raw-deflate bytes   (new bytes)
    //     0 = END
    public class PatchFile
    {
        public const string Magic = "HRHPTCH1";
        public string FilePath;
        public string Title;
        public string Version;
        public List<PatchEntry> Entries = new List<PatchEntry>();

        public static PatchFile Load(string path)
        {
            PatchFile p = new PatchFile();
            p.FilePath = path;
            using (BinaryReader r = new BinaryReader(File.OpenRead(path)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(8)) != Magic)
                    throw new InvalidDataException("This is not a Haruhi patch file.");
                p.Title = ReadString(r);
                p.Version = ReadString(r);
                int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    PatchEntry e = new PatchEntry();
                    e.Path = ReadString(r);
                    e.SrcSize = r.ReadInt64();
                    e.SrcSha1 = r.ReadBytes(20);
                    e.DstSize = r.ReadInt64();
                    e.DstSha1 = r.ReadBytes(20);
                    e.OpsOffset = r.ReadInt64();
                    p.Entries.Add(e);
                }
            }
            return p;
        }

        static string ReadString(BinaryReader r)
        {
            int len = r.ReadUInt16();
            return Encoding.UTF8.GetString(r.ReadBytes(len));
        }
    }

    public delegate void ProgressHandler(double fraction, string message);

    public class PatchException : Exception
    {
        public PatchException(string message) : base(message) { }
    }

    public class Patcher
    {
        public const string BackupFolderName = "_Japanese_original_files";
        public const string TitleId = "BLJS10109";

        readonly PatchFile patch;
        readonly string root;
        public ProgressHandler Progress;

        public Patcher(PatchFile patch, string gameRoot)
        {
            this.patch = patch;
            this.root = gameRoot;
        }

        // Accepts the game folder, PS3_GAME or USRDIR and returns the folder that contains PS3_GAME.
        public static string FindGameRoot(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                DirectoryInfo d = new DirectoryInfo(path.Trim().Trim('"'));
                for (int i = 0; i < 3 && d != null; i++, d = d.Parent)
                {
                    if (!d.Exists) return null;
                    if (File.Exists(System.IO.Path.Combine(d.FullName, "PS3_GAME", "PARAM.SFO"))) return d.FullName;
                }
            }
            catch (Exception) { }
            return null;
        }

        public static bool IsRightGame(string gameRoot)
        {
            byte[] sfo = File.ReadAllBytes(System.IO.Path.Combine(gameRoot, "PS3_GAME", "PARAM.SFO"));
            return IndexOf(sfo, Encoding.ASCII.GetBytes(TitleId)) >= 0;
        }

        public static string GameIconPath(string gameRoot)
        {
            string p = System.IO.Path.Combine(gameRoot, "PS3_GAME", "ICON0.PNG");
            return File.Exists(p) ? p : null;
        }

        string Target(PatchEntry e) { return System.IO.Path.Combine(root, e.Path.Replace('/', '\\')); }
        string Backup(PatchEntry e) { return System.IO.Path.Combine(root, BackupFolderName, e.Path.Replace('/', '\\')); }

        enum State { Done, FromTarget, FromBackup }

        public bool HasBackup()
        {
            foreach (PatchEntry e in patch.Entries)
                if (File.Exists(Backup(e))) return true;
            return false;
        }

        // Checks every file first and only then changes anything.
        public void Apply(bool keepBackup)
        {
            Report(0, "Checking your game files...");
            long hashTotal = 0, hashDone = 0;
            foreach (PatchEntry e in patch.Entries) hashTotal += Math.Max(e.SrcSize, e.DstSize);

            State[] states = new State[patch.Entries.Count];
            for (int i = 0; i < patch.Entries.Count; i++)
            {
                PatchEntry e = patch.Entries[i];
                string t = Target(e), b = Backup(e);
                long before = hashDone;
                ProgressHandler sub = delegate(double f, string m) { Report(0.25 * (before + f * Math.Max(e.SrcSize, e.DstSize)) / hashTotal, m); };
                string name = System.IO.Path.GetFileName(t);
                if (File.Exists(t) && MatchesFile(t, e.DstSize, e.DstSha1, sub, "Checking " + name))
                    states[i] = State.Done;
                else if (File.Exists(b) && MatchesFile(b, e.SrcSize, e.SrcSha1, sub, "Checking backup of " + name))
                    states[i] = State.FromBackup;
                else if (!File.Exists(t))
                    throw new PatchException("Missing file: " + e.Path);
                else if (MatchesFile(t, e.SrcSize, e.SrcSha1, sub, "Checking " + name))
                    states[i] = State.FromTarget;
                else
                    throw new PatchException(name + " is not the original Japanese file.\n\n" +
                        "This patch needs an unmodified copy of Suzumiya Haruhi no Tsuisou (" + TitleId + ", version 01.02).");
                hashDone += Math.Max(e.SrcSize, e.DstSize);
            }

            long writeTotal = 0;
            for (int i = 0; i < states.Length; i++)
                if (states[i] != State.Done) writeTotal += patch.Entries[i].DstSize;
            if (writeTotal == 0)
            {
                Report(1, "The game is already patched.");
                return;
            }
            CheckFreeSpace(writeTotal + (64L << 20));

            long written = 0;
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] == State.Done) continue;
                PatchEntry e = patch.Entries[i];
                string t = Target(e), b = Backup(e), tmp = t + ".patching";
                if (states[i] == State.FromTarget)
                {
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(b));
                    if (File.Exists(b)) File.Delete(b);   // a stale backup that did not match the original
                    File.Move(t, b);                      // same drive, so this is instant
                }
                else if (File.Exists(t))
                {
                    File.Delete(t);                       // a half-written file from an interrupted run
                }
                long start = written;
                string name = System.IO.Path.GetFileName(t);
                ApplyEntry(e, b, tmp, delegate(long done)
                {
                    Report(0.25 + 0.75 * (start + done) / writeTotal, "Writing " + name + "...");
                });
                File.Move(tmp, t);
                written += e.DstSize;
            }

            if (!keepBackup) DeleteBackup();
            Report(1, "Done!");
        }

        public void Restore()
        {
            Report(0, "Restoring the Japanese files...");
            int n = 0;
            for (int i = 0; i < patch.Entries.Count; i++)
            {
                PatchEntry e = patch.Entries[i];
                string t = Target(e), b = Backup(e);
                if (!File.Exists(b)) continue;
                if (new FileInfo(b).Length != e.SrcSize)
                    throw new PatchException("The backup of " + e.Path + " is not the original file, so it was left alone.");
                if (File.Exists(t)) File.Delete(t);
                File.Move(b, t);
                n++;
                Report((double)(i + 1) / patch.Entries.Count, "Restored " + System.IO.Path.GetFileName(t));
            }
            if (n == 0) throw new PatchException("There is no backup of the Japanese files in this game folder.");
            DeleteEmptyDirs(System.IO.Path.Combine(root, BackupFolderName));
            Report(1, "The Japanese files are back.");
        }

        void DeleteBackup()
        {
            foreach (PatchEntry e in patch.Entries)
            {
                string b = Backup(e);
                if (File.Exists(b)) File.Delete(b);
            }
            DeleteEmptyDirs(System.IO.Path.Combine(root, BackupFolderName));
        }

        static void DeleteEmptyDirs(string dir)
        {
            if (!Directory.Exists(dir)) return;
            foreach (string d in Directory.GetDirectories(dir)) DeleteEmptyDirs(d);
            if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
        }

        void CheckFreeSpace(long need)
        {
            try
            {
                DriveInfo d = new DriveInfo(System.IO.Path.GetPathRoot(root));
                if (d.AvailableFreeSpace < need)
                    throw new PatchException(string.Format("Not enough free space on {0}. The patch needs {1:0.0} GB free.",
                        d.Name, need / 1073741824.0));
            }
            catch (ArgumentException) { }   // network paths: just try
        }

        delegate void BytesHandler(long done);

        void ApplyEntry(PatchEntry e, string source, string output, BytesHandler onBytes)
        {
            byte[] buf = new byte[1 << 20];
            using (SHA1 sha = SHA1.Create())
            using (FileStream ps = new FileStream(patch.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            using (BinaryReader pr = new BinaryReader(ps))
            using (FileStream src = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            using (FileStream dst = new FileStream(output, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                ps.Position = e.OpsOffset;
                long done = 0, lastReport = 0;
                while (true)
                {
                    byte op = pr.ReadByte();
                    if (op == 0) break;
                    if (op == 1)
                    {
                        long off = pr.ReadInt64(), len = pr.ReadInt64();
                        if (off < 0 || len < 0 || off + len > src.Length) throw new InvalidDataException("Damaged patch file.");
                        src.Position = off;
                        while (len > 0)
                        {
                            int n = src.Read(buf, 0, (int)Math.Min(buf.Length, len));
                            if (n <= 0) throw new EndOfStreamException();
                            sha.TransformBlock(buf, 0, n, null, 0);
                            dst.Write(buf, 0, n);
                            len -= n; done += n;
                            if (done - lastReport > (16 << 20)) { onBytes(done); lastReport = done; }
                        }
                    }
                    else if (op == 2)
                    {
                        int raw = pr.ReadInt32(), packed = pr.ReadInt32();
                        byte[] data = new byte[raw];
                        using (MemoryStream ms = new MemoryStream(pr.ReadBytes(packed)))
                        using (DeflateStream ds = new DeflateStream(ms, CompressionMode.Decompress))
                        {
                            int got = 0;
                            while (got < raw)
                            {
                                int n = ds.Read(data, got, raw - got);
                                if (n <= 0) throw new InvalidDataException("Damaged patch file.");
                                got += n;
                            }
                        }
                        sha.TransformBlock(data, 0, raw, null, 0);
                        dst.Write(data, 0, raw);
                        done += raw;
                    }
                    else throw new InvalidDataException("Damaged patch file.");
                }
                sha.TransformFinalBlock(buf, 0, 0);
                onBytes(done);
                if (done != e.DstSize || !SameBytes(sha.Hash, e.DstSha1))
                {
                    dst.Close();
                    File.Delete(output);
                    throw new PatchException("The patched " + System.IO.Path.GetFileName(e.Path) +
                        " came out wrong (checksum mismatch). Your original file is safe in " + BackupFolderName + ".");
                }
            }
        }

        static bool MatchesFile(string path, long size, byte[] sha1, ProgressHandler progress, string message)
        {
            if (new FileInfo(path).Length != size) return false;
            byte[] buf = new byte[1 << 20];
            using (SHA1 sha = SHA1.Create())
            using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                long done = 0, last = 0;
                int n;
                while ((n = f.Read(buf, 0, buf.Length)) > 0)
                {
                    sha.TransformBlock(buf, 0, n, null, 0);
                    done += n;
                    if (done - last > (32 << 20)) { progress((double)done / size, message + "..."); last = done; }
                }
                sha.TransformFinalBlock(buf, 0, 0);
                return SameBytes(sha.Hash, sha1);
            }
        }

        static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static int IndexOf(byte[] hay, byte[] needle)
        {
            for (int i = 0; i + needle.Length <= hay.Length; i++)
            {
                int j = 0;
                while (j < needle.Length && hay[i + j] == needle[j]) j++;
                if (j == needle.Length) return i;
            }
            return -1;
        }

        void Report(double f, string m)
        {
            if (Progress != null) Progress(Math.Max(0, Math.Min(1, f)), m);
        }
    }
}
