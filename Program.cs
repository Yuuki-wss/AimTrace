using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace AimTrace
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Native.EnableDpiAwareness();

            // Utility CLI mode for batch CSV analysis: AimTrace.exe --analyze <csvPath> [outFolder]
            if (args != null && args.Length >= 2 && string.Equals(args[0], "--analyze", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    string csv = Path.GetFullPath(args[1]);
                    string outDir = args.Length >= 3 ? Path.GetFullPath(args[2]) : Path.GetDirectoryName(csv);
                    ReportData data;
                    var tmpSettings = new MonitorSettings();
                    string html = Reports.Import(csv, outDir, tmpSettings.GripStyle, out data);
                    Console.WriteLine("OK|" + html + "|" + data.overallScore + "|" + data.overallGrade + "|" + data.styleLabel);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("ERR|" + ex.Message);
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool inTray = false;
            if (args != null)
            {
                foreach (var a in args)
                {
                    if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase))
                        inTray = true;
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\AimTrace.Recorder", out createdNew))
            using (var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\AimTrace.ShowSettings"))
            {
                if (!createdNew)
                {
                    if (!inTray)
                    {
                        try { showRequest.Set(); } catch { }
                    }
                    return 0;
                }

                try
                {
                    var settings = new MonitorSettings();
                    using (var window = new RecorderWindow(settings, showRequest))
                    {
                        window.FormClosed += (s, e) => Application.ExitThread();
                        window.Start(inTray);
                        Application.Run();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "AimTrace 启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }
            return 0;
        }
    }
}
