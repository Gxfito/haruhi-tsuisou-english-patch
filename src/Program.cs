using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("Haruhi Suzumiya no Tsuisou English Patcher")]
[assembly: AssemblyProduct("Haruhi Suzumiya no Tsuisou English Patcher")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace HaruhiPatcher
{
    static class Program
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        // HaruhiPatcher.exe                         opens the window
        // HaruhiPatcher.exe --apply  <game folder>  [--no-backup] [--log file]
        // HaruhiPatcher.exe --restore <game folder> [--log file]
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length >= 2 && (args[0] == "--apply" || args[0] == "--restore"))
                return RunHeadless(args);
            try { SetProcessDPIAware(); } catch (Exception) { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        static int RunHeadless(string[] args)
        {
            string log = null;
            bool keep = true;
            for (int i = 2; i < args.Length; i++)
            {
                if (args[i] == "--no-backup") keep = false;
                else if (args[i] == "--log" && i + 1 < args.Length) log = args[++i];
            }
            TextWriter w = log != null ? (TextWriter)new StreamWriter(log, false) : Console.Out;
            try
            {
                string[] found = Directory.GetFiles(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "*.hpatch");
                if (found.Length == 0) throw new PatchException("No .hpatch file next to the program.");
                PatchFile patch = PatchFile.Load(found[0]);
                string root = Patcher.FindGameRoot(args[1]);
                if (root == null) throw new PatchException("No PS3_GAME folder in " + args[1]);
                Patcher p = new Patcher(patch, root);
                string last = null;
                p.Progress = delegate(double f, string m) { if (m != last) { w.WriteLine("{0,5:0.0}%  {1}", f * 100, m); w.Flush(); last = m; } };
                if (args[0] == "--apply") p.Apply(keep); else p.Restore();
                w.WriteLine("OK");
                return 0;
            }
            catch (Exception ex)
            {
                w.WriteLine("ERROR: " + ex.Message);
                return 1;
            }
            finally
            {
                w.Flush();
                if (log != null) w.Close();
            }
        }
    }
}
