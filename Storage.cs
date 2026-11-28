using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace AimTrace
{
    public sealed class MonitorSettings
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "AimTrace";

        private readonly string configuration;
        private readonly string gripFile;
        public readonly string Spool;
        public readonly string SummaryFile;
        public string ReportFolder { get; private set; }
        public string GripStyle { get; private set; }

        public MonitorSettings()
        {
            string appDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AimTrace");
            Directory.CreateDirectory(appDir);
            configuration = Path.Combine(appDir, "report-folder.txt");
            gripFile = Path.Combine(appDir, "grip-style.txt");
            Spool = Path.Combine(appDir, "Pending");
            SummaryFile = Path.Combine(appDir, "latest-summary.json");
            Directory.CreateDirectory(Spool);

            if (File.Exists(configuration))
            {
                try
                {
                    string saved = File.ReadAllText(configuration, Encoding.UTF8).Trim();
                    if (!string.IsNullOrWhiteSpace(saved))
                        ReportFolder = saved;
                }
                catch { }
            }

            GripStyle = "relaxed_claw";
            if (File.Exists(gripFile))
            {
                try
                {
                    string g = File.ReadAllText(gripFile, Encoding.UTF8).Trim();
                    if (!string.IsNullOrWhiteSpace(g))
                        GripStyle = g;
                }
                catch { }
            }
        }

        public void SelectGrip(string gripKey)
        {
            if (string.IsNullOrWhiteSpace(gripKey)) return;
            GripStyle = gripKey.Trim();
            try
            {
                TraceFiles.AtomicWrite(gripFile, path => File.WriteAllText(path, GripStyle, Encoding.UTF8));
            }
            catch { }
        }

        public void SelectFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                throw new ArgumentException("请选择有效的文件夹路径。");
            string full = Path.GetFullPath(folder.Trim());
            Directory.CreateDirectory(full);
            string tmp = configuration + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, full, Encoding.UTF8);
            if (File.Exists(configuration)) File.Delete(configuration);
            File.Move(tmp, configuration);
            ReportFolder = full;
        }

        public static string StartupCommand(string executable)
        {
            return "\"" + executable + "\" --tray";
        }

        public bool StartsAtLogon(string executable)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, false))
            {
                if (key == null) return false;
                object val = key.GetValue(RunName);
                if (val == null) return false;
                return string.Equals(val.ToString().Trim(), StartupCommand(executable), StringComparison.OrdinalIgnoreCase);
            }
        }

        public void SetStartup(string executable, bool enabled)
        {
            string cmd = StartupCommand(executable);
            if (enabled && cmd.Length > 260)
                throw new InvalidOperationException("程序路径太长。请先把 AimTrace.exe 移到较短的路径。");

            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key == null) throw new InvalidOperationException("无法写入注册表启动项。");
                if (enabled)
                    key.SetValue(RunName, cmd, RegistryValueKind.String);
                else
                    key.DeleteValue(RunName, false);
            }
        }

        public void SaveLatestSummary(LatestSummary summary)
        {
            if (summary == null) return;
            try
            {
                var js = new JavaScriptSerializer();
                string json = js.Serialize(summary);
                TraceFiles.AtomicWrite(SummaryFile, path => File.WriteAllText(path, json, Encoding.UTF8));
            }
            catch { }
        }

        public LatestSummary LoadLatestSummary()
        {
            try
            {
                if (!File.Exists(SummaryFile)) return null;
                string json = File.ReadAllText(SummaryFile, Encoding.UTF8);
                var js = new JavaScriptSerializer();
                return js.Deserialize<LatestSummary>(json);
            }
            catch { return null; }
        }
    }

    public sealed class LatestSummary
    {
        public string source { get; set; }
        public string recordedAt { get; set; }
        public string reportPath { get; set; }
        public string styleLabel { get; set; }
        public int overallScore { get; set; }
        public string grade { get; set; }
        public int clicks { get; set; }
        public double durationSec { get; set; }
        public string topStrength { get; set; }
        public string topFocus { get; set; }
        public string topDrill { get; set; }
        public int tensionIndex { get; set; }
        public string tensionLabel { get; set; }
    }

    public sealed class GameRecording : IDisposable
    {
        public readonly Game Game;
        public readonly string Csv;
        private readonly Stopwatch clock;
        private StreamWriter writer;
        private long flushAtUs;
        private bool hasBufferedInput;

        public long Samples { get; private set; }

        public GameRecording(Game game, string spoolFolder)
        {
            Game = game;
            string name = TraceFiles.RecordingName(DateTime.Now, game.ToString());
            Csv = Path.Combine(spoolFolder, name + ".capture");
            Directory.CreateDirectory(spoolFolder);
            writer = TraceFiles.OpenCsv(Csv);
            clock = Stopwatch.StartNew();
            flushAtUs = 2000000;
        }

        public long TimeUs()
        {
            return (long)(clock.ElapsedTicks * 1000000.0 / Stopwatch.Frequency);
        }

        public void Record(int dx, int dy, bool down, bool up)
        {
            if (writer == null) return;
            long t = TimeUs();
            var s = new Sample { TimeUs = t, X = dx, Y = dy, Down = down, Up = up };
            if (!s.HasInput) return;
            TraceFiles.AppendCsv(writer, s);
            Samples++;
            hasBufferedInput = true;
            if (t >= flushAtUs)
            {
                writer.Flush();
                hasBufferedInput = false;
                flushAtUs = t + 2000000;
            }
        }

        public void Checkpoint()
        {
            if (writer != null && hasBufferedInput)
            {
                writer.Flush();
                hasBufferedInput = false;
            }
        }

        public void Dispose()
        {
            if (writer != null)
            {
                try
                {
                    writer.Flush();
                    writer.Dispose();
                }
                catch { }
                writer = null;
            }
        }
    }

    public static class TraceFiles
    {
        public const string CsvHeader = "time_us,dx,dy,left_down,left_up";
        public const string DatePattern = "yyyy-MM-dd_HH-mm-ss";

        public static string RecordingName(DateTime start, string name)
        {
            string id = Guid.NewGuid().ToString("N").Substring(0, 8);
            return start.ToString(DatePattern, CultureInfo.InvariantCulture) + "_" + name + "_" + id;
        }

        public static StreamWriter OpenCsv(string path)
        {
            var sw = new StreamWriter(path, false, new UTF8Encoding(false), 16384);
            sw.WriteLine(CsvHeader);
            return sw;
        }

        public static void AppendCsv(StreamWriter writer, Sample sample)
        {
            writer.Write(sample.TimeUs.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(sample.X.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(sample.Y.ToString(CultureInfo.InvariantCulture));
            writer.Write(sample.Down ? ",1" : ",0");
            writer.WriteLine(sample.Up ? ",1" : ",0");
        }

        public static IEnumerable<Sample> ReadCsv(string path)
        {
            using (var reader = new StreamReader(path, Encoding.UTF8))
            {
                string line;
                long lineNumber = 0;
                long previous = -1;
                while ((line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    if (lineNumber == 1)
                    {
                        if (line.Trim().StartsWith("time_us", StringComparison.OrdinalIgnoreCase))
                            continue;
                    }
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] cols = line.Split(',');
                    if (cols.Length < 5) continue;

                    long time;
                    int dx, dy, d, u;
                    if (!long.TryParse(cols[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out time)) continue;
                    if (!int.TryParse(cols[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out dx)) continue;
                    if (!int.TryParse(cols[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out dy)) continue;
                    if (!int.TryParse(cols[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out d)) continue;
                    if (!int.TryParse(cols[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out u)) continue;

                    if (time < previous) time = previous;
                    previous = time;
                    yield return new Sample
                    {
                        TimeUs = time,
                        X = dx,
                        Y = dy,
                        Down = d != 0,
                        Up = u != 0
                    };
                }
            }
        }

        public static void CopyCsv(string source, string destination)
        {
            AtomicWrite(destination, tmp => File.Copy(source, tmp, true));
        }

        public static void WriteHtml(string path, ReportData report)
        {
            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            string json = serializer.Serialize(report)
                .Replace("<", "\\u003c")
                .Replace(">", "\\u003e")
                .Replace("&", "\\u0026")
                .Replace("\u2028", "\\u2028")
                .Replace("\u2029", "\\u2029");

            string template;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AimTrace.Report"))
            {
                if (stream == null)
                    throw new InvalidOperationException("缺少内置报告模板 AimTrace.Report。");
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    template = reader.ReadToEnd();
            }

            string html = template.Replace("/*__TRACE_DATA__*/null", json);
            AtomicWrite(path, tmp => File.WriteAllText(tmp, html, new UTF8Encoding(false)));
        }

        public static void AtomicWrite(string path, Action<string> write)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                write(tmp);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }
    }

    public static class Reports
    {
        public static string Export(string pending, string folder, string defaultGrip, out ReportData reportData)
        {
            string baseName = Path.GetFileNameWithoutExtension(pending);
            string[] parts = baseName.Split('_');
            if (parts.Length < 3)
                throw new InvalidOperationException("无法识别待保存记录的日期或游戏。");

            DateTime recordedAt;
            string dateStr = parts[0] + "_" + parts[1];
            if (!DateTime.TryParseExact(dateStr, TraceFiles.DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out recordedAt))
                recordedAt = File.GetLastWriteTime(pending);

            Game game;
            string sourceLabel;
            if (Enum.TryParse(parts[2], true, out game))
                sourceLabel = Games.Label(game);
            else
                sourceLabel = parts[2];

            Directory.CreateDirectory(folder);
            string csvDest = Path.Combine(folder, baseName + ".csv");
            string htmlDest = Path.Combine(folder, baseName + ".html");

            reportData = TraceAnalysis.Build(
                TraceFiles.ReadCsv(pending),
                sourceLabel,
                recordedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                0,
                defaultGrip);

            TraceFiles.CopyCsv(pending, csvDest);
            TraceFiles.WriteHtml(htmlDest, reportData);
            try { File.Delete(pending); } catch { }
            return htmlDest;
        }

        public static string Import(string csv, string folder, string defaultGrip, out ReportData reportData)
        {
            Directory.CreateDirectory(folder);
            string rawName = Path.GetFileNameWithoutExtension(csv);
            string sourceLabel = "导入 · " + rawName;
            string recordedAt = "导入于 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            string lower = rawName.ToLowerInvariant();
            if (lower.Contains("kovaak")) sourceLabel = "KovaaK’s (导入)";
            else if (lower.Contains("aimlab")) sourceLabel = "Aimlabs (导入)";

            // Try parse timestamp if filename follows AimTrace naming
            string[] parts = rawName.Split('_');
            if (parts.Length >= 2)
            {
                DateTime parsed;
                if (DateTime.TryParseExact(parts[0] + "_" + parts[1], TraceFiles.DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    recordedAt = parsed.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            string outName = TraceFiles.RecordingName(DateTime.Now, "Import_" + Sanitize(rawName));
            string htmlDest = Path.Combine(folder, outName + ".html");

            reportData = TraceAnalysis.Build(TraceFiles.ReadCsv(csv), sourceLabel, recordedAt, 0, defaultGrip);
            TraceFiles.WriteHtml(htmlDest, reportData);
            return htmlDest;
        }

        private static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Trace";
            var sb = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
                if (sb.Length >= 28) break;
            }
            return sb.Length > 0 ? sb.ToString() : "Trace";
        }
    }
}
