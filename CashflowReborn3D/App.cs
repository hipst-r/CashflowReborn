using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace CashflowReborn3D
{
    public class App : Application
    {
        public static string RenderConfigPath()
        {
            GamePaths.Ensure();
            return GamePaths.RenderPath;
        }

        public static bool ReadSoftware()
        {
            try
            {
                return File.Exists(RenderConfigPath()) &&
                       File.ReadAllText(RenderConfigPath()).IndexOf("software", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch { return false; }
        }

        public static void SetSoftware(bool on)
        {
            try
            {
                GamePaths.Ensure();
                File.WriteAllText(RenderConfigPath(), on ? "software" : "hardware");
            }
            catch { }
            RenderOptions.ProcessRenderMode = on ? RenderMode.SoftwareOnly : RenderMode.Default;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            GamePaths.Ensure();
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                GamePaths.WriteCrash(e.ExceptionObject as Exception);
            };

            if (args.Length > 0 && string.Equals(args[0], "--selftest", StringComparison.OrdinalIgnoreCase))
            {
                List<string> lines = new List<string>();
                bool ok = GameModel.RunSelfTest(lines);
                lines.Insert(0, ok ? "SELFTEST: PASS" : "SELFTEST: FAIL");
                try
                {
                    File.WriteAllLines(GamePaths.SelfTestPath, lines.ToArray(), new UTF8Encoding(false));
                }
                catch { }
                Console.WriteLine(lines[0]);
                return;
            }

            // Hardware is fast. If a GPU driver brings back the see-through bug,
            // F8 writes "software" into data\render.txt.
            SetSoftware(ReadSoftware());

            App app = new App();
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
            {
                GamePaths.WriteCrash(e.Exception);
                e.Handled = true;
                MessageBox.Show("Cashflow Reborn 3D caught an error.\n\n" + e.Exception.Message +
                                "\n\nDetails were written to:\n" + GamePaths.CrashLog,
                                "Cashflow Reborn 3D", MessageBoxButton.OK, MessageBoxImage.Error);
            };
            app.Run(new MainWindow());
        }
    }
}
