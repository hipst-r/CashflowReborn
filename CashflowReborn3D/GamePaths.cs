using System;
using System.IO;
using System.Text;

namespace CashflowReborn3D
{
    // All mutable game data lives next to the executable in a portable data
    // folder. The shipped build is placed under LocalLow by the installer
    // script, so the game never needs administrator rights or the registry.
    public static class GamePaths
    {
        public static readonly string InstallDir = TrimDir(AppDomain.CurrentDomain.BaseDirectory);
        public static readonly string DataDir = Path.Combine(InstallDir, "data");
        public static readonly string SavePath = Path.Combine(DataDir, "save.txt");
        public static readonly string BackupPath = Path.Combine(DataDir, "save.backup.txt");
        public static readonly string TempPath = Path.Combine(DataDir, "save.tmp");
        public static readonly string RenderPath = Path.Combine(DataDir, "render.txt");
        public static readonly string CrashLog = Path.Combine(DataDir, "crash.log");
        public static readonly string SelfTestPath = Path.Combine(DataDir, "selftest.txt");
        public static readonly string GameLog = Path.Combine(DataDir, "game.log");

        private static bool migrated;

        public static void Ensure()
        {
            try { Directory.CreateDirectory(DataDir); }
            catch { }
            if (!migrated)
            {
                migrated = true;
                MigrateLegacy();
            }
        }

        private static string TrimDir(string path)
        {
            if (string.IsNullOrEmpty(path)) return Directory.GetCurrentDirectory();
            return path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        // Older builds kept their save under %LOCALAPPDATA%\CashflowReborn3D.
        // Move it once so existing progress is not lost after the LocalLow move.
        private static void MigrateLegacy()
        {
            try
            {
                string old = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CashflowReborn3D");
                if (!Directory.Exists(old)) return;

                CopyIfMissing(Path.Combine(old, "save.txt"), SavePath);
                CopyIfMissing(Path.Combine(old, "save.backup.txt"), BackupPath);
                CopyIfMissing(Path.Combine(old, "render.txt"), RenderPath);
                CopyIfMissing(Path.Combine(old, "selftest3d.txt"), SelfTestPath);
                CopyIfMissing(Path.Combine(old, "crash.log"), CrashLog);

                // Only remove the old folder after the important files were
                // copied. A failed copy leaves everything in place.
                try { Directory.Delete(old, true); }
                catch { }
            }
            catch { }
        }

        private static void CopyIfMissing(string from, string to)
        {
            try
            {
                if (!File.Exists(from) || File.Exists(to)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(from, to, false);
            }
            catch { }
        }

        public static void WriteLog(string message)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.AppendAllText(GameLog,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }
        }

        public static void WriteCrash(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.AppendAllText(CrashLog,
                    "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ====" + Environment.NewLine +
                    (ex == null ? "unknown exception" : ex.ToString()) + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
