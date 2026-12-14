using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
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
        private readonly string sensFile;
        private readonly string historyFile;
        private readonly string projectHistoryFile;
        private readonly string pbRadarFile;
        public readonly string Spool;
        public readonly string SummaryFile;
        public string ReportFolder { get; private set; }
        public string GripStyle { get; private set; }
        public SensitivityProfile Sensitivity { get; private set; }

        public MonitorSettings()
        {
            string appDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AimTrace");
            Directory.CreateDirectory(appDir);
            configuration = Path.Combine(appDir, "report-folder.txt");
            gripFile = Path.Combine(appDir, "grip-style.txt");
            sensFile = Path.Combine(appDir, "sens-config.json");
            historyFile = Path.Combine(appDir, "sens-history.json");
            projectHistoryFile = Path.Combine(appDir, "project-history.json");
            pbRadarFile = Path.Combine(appDir, "pb-radar.json");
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
            if (string.IsNullOrWhiteSpace(ReportFolder))
            {
                try
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (string.IsNullOrWhiteSpace(desktop))
                        desktop = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string defDir = Path.Combine(desktop, "AimTrace瞄准报告");
                    Directory.CreateDirectory(defDir);
                    ReportFolder = defDir;
                    TraceFiles.AtomicWrite(configuration, path => File.WriteAllText(path, defDir, Encoding.UTF8));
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

            Sensitivity = LoadSensitivityProfile();
        }

        private SensitivityProfile LoadSensitivityProfile()
        {
            try
            {
                if (File.Exists(sensFile))
                {
                    string json = File.ReadAllText(sensFile, Encoding.UTF8);
                    var js = new JavaScriptSerializer();
                    var p = js.Deserialize<SensitivityProfile>(json);
                    if (p != null && p.dpi > 0)
                    {
                        // Refresh auto-detected fields passively
                        var detected = SensitivityDetector.AutoDetect(null);
                        p.kovaaksSens = detected.kovaaksSens;
                        p.kovaaksScale = detected.kovaaksScale;
                        p.aimlabsSens = detected.aimlabsSens;
                        p.aimlabsScale = detected.aimlabsScale;
                        p.aimlabsDpi = detected.aimlabsDpi;
                        p.aimlabsCm360 = detected.aimlabsCm360;
                        return p;
                    }
                }
            }
            catch { }

            var auto = SensitivityDetector.AutoDetect(null);
            SaveSensitivityProfile(auto);
            return auto;
        }

        public void SaveSensitivityProfile(SensitivityProfile profile)
        {
            if (profile == null) return;
            Sensitivity = profile;
            try
            {
                var js = new JavaScriptSerializer();
                string json = js.Serialize(profile);
                TraceFiles.AtomicWrite(sensFile, path => File.WriteAllText(path, json, Encoding.UTF8));
            }
            catch { }
        }

        public List<SensHistoryEntry> LoadSensHistory()
        {
            try
            {
                if (!File.Exists(historyFile)) return new List<SensHistoryEntry>();
                string json = File.ReadAllText(historyFile, Encoding.UTF8);
                var js = new JavaScriptSerializer();
                var list = js.Deserialize<List<SensHistoryEntry>>(json);
                return list ?? new List<SensHistoryEntry>();
            }
            catch { return new List<SensHistoryEntry>(); }
        }

        public void AppendSensHistory(SensHistoryEntry entry)
        {
            if (entry == null) return;
            try
            {
                var list = LoadSensHistory();
                // Avoid duplicate exact timestamp+source entries
                list.RemoveAll(x => x.recordedAt == entry.recordedAt && x.source == entry.source);
                list.Add(entry);
                if (list.Count > 15) list = list.GetRange(list.Count - 15, 15);
                var js = new JavaScriptSerializer();
                string json = js.Serialize(list);
                TraceFiles.AtomicWrite(historyFile, path => File.WriteAllText(path, json, Encoding.UTF8));
            }
            catch { }
        }

        public Dictionary<string, ProjectHistoryRecord> LoadProjectHistory()
        {
            var map = new Dictionary<string, ProjectHistoryRecord>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(projectHistoryFile)) return map;
                string json = File.ReadAllText(projectHistoryFile, Encoding.UTF8);
                var js = new JavaScriptSerializer();
                var list = js.Deserialize<List<ProjectHistoryRecord>>(json);
                if (list != null)
                {
                    foreach (var rec in list)
                        if (rec != null && !string.IsNullOrEmpty(rec.projectKey))
                            map[rec.projectKey] = rec;
                }
            }
            catch { }
            return map;
        }

        public void SaveProjectHistory(List<ProjectHistoryRecord> updated)
        {
            if (updated == null || updated.Count == 0) return;
            try
            {
                var map = LoadProjectHistory();
                foreach (var rec in updated)
                {
                    if (rec != null && !string.IsNullOrEmpty(rec.projectKey))
                        map[rec.projectKey] = rec;
                }
                var js = new JavaScriptSerializer();
                string json = js.Serialize(map.Values.ToList());
                TraceFiles.AtomicWrite(projectHistoryFile, path => File.WriteAllText(path, json, Encoding.UTF8));
            }
            catch { }
        }

        public PersonalBestRadar LoadPersonalBestRadar()
        {
            try
            {
                if (!File.Exists(pbRadarFile)) return null;
                string json = File.ReadAllText(pbRadarFile, Encoding.UTF8);
                var js = new JavaScriptSerializer();
                return js.Deserialize<PersonalBestRadar>(json);
            }
            catch { return null; }
        }

        public void SavePersonalBestRadar(PersonalBestRadar pb)
        {
            if (pb == null) return;
            try
            {
                var js = new JavaScriptSerializer();
                string json = js.Serialize(pb);
                TraceFiles.AtomicWrite(pbRadarFile, path => File.WriteAllText(path, json, Encoding.UTF8));
            }
            catch { }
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

    public sealed class PersonalBestRadar
    {
        // Clicking / Target-Switching 6-dim Personal Best
        public double straightness { get; set; }
        public double stopping { get; set; }
        public double micro { get; set; }
        public double tempo { get; set; }
        public double smoothness { get; set; }
        public double consistency { get; set; }
        public int sessionsCount { get; set; }

        // Dedicated Tracking 6-dim Personal Best (completely isolated from Clicking PB!)
        public double trSmoothness { get; set; }
        public double trStrafeReact { get; set; }
        public double trSpeedControl { get; set; }
        public double trMicroStability { get; set; }
        public double trTensionCtrl { get; set; }
        public double trEndurance { get; set; }
        public int trackingSessionsCount { get; set; }

        public string updatedAt { get; set; }
    }

    public sealed class LatestSummary
    {
        public string source { get; set; }
        public string recordedAt { get; set; }
        public string reportPath { get; set; }
        public string styleLabel { get; set; }
        public int topPercentile { get; set; }   // Best project's Top X%, e.g. 1 => "前 1%"
        public string bestProjectName { get; set; }
        public string bestProjectPraise { get; set; }
        public string bestProjectDetail { get; set; }
        public int overallScore { get; set; }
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
        public readonly DateTime StartedAt;
        private readonly string spoolFolder;
        private readonly Stopwatch clock;
        private StreamWriter writer;
        private long flushAtUs;
        private bool hasBufferedInput;

        public long Samples { get; private set; }

        public GameRecording(Game game, string spoolFolder)
        {
            Game = game;
            StartedAt = DateTime.Now;
            this.spoolFolder = spoolFolder;
            string name = TraceFiles.RecordingName(StartedAt, game.ToString());
            Csv = Path.Combine(spoolFolder, name + ".capture");
            Directory.CreateDirectory(spoolFolder);
            writer = TraceFiles.OpenCsv(Csv);
            clock = Stopwatch.StartNew();
            flushAtUs = 2000000;
        }

        public string CreateSnapshotCsv()
        {
            if (writer == null)
                throw new InvalidOperationException("当前录制已结束。");
            writer.Flush();
            hasBufferedInput = false;

            string snapName = TraceFiles.RecordingName(DateTime.Now, Game.ToString() + "_Live");
            string snapPath = Path.Combine(spoolFolder, snapName + ".snapshot");
            using (var src = new FileStream(Csv, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var dst = new FileStream(snapPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                src.CopyTo(dst);
            }
            return snapPath;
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
            var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            var sw = new StreamWriter(fs, new UTF8Encoding(false), 16384);
            sw.WriteLine(CsvHeader);
            sw.Flush();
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
        public static string Export(string pending, string folder, MonitorSettings settings, out ReportData reportData)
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

            var sensProf = ResolveProfileForSource(settings, sourceLabel);
            var history = settings != null ? settings.LoadSensHistory() : new List<SensHistoryEntry>();
            var projHist = settings != null ? settings.LoadProjectHistory() : new Dictionary<string, ProjectHistoryRecord>();
            var prevPb = settings != null ? settings.LoadPersonalBestRadar() : null;
            List<ProjectHistoryRecord> updatedProj;
            PersonalBestRadar nextPb;

            reportData = TraceAnalysis.Build(
                TraceFiles.ReadCsv(pending),
                sourceLabel,
                recordedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                0,
                settings != null ? settings.GripStyle : "relaxed_claw",
                sensProf,
                history,
                recordedAt,
                projHist,
                prevPb,
                out updatedProj,
                out nextPb);

            if (settings != null && reportData.samples >= 25)
            {
                if (reportData.sensitivity != null)
                {
                    settings.AppendSensHistory(CreateHistoryEntry(reportData));
                    reportData.sensitivity.history = settings.LoadSensHistory();
                }
                settings.SaveProjectHistory(updatedProj);
                if (nextPb != null) settings.SavePersonalBestRadar(nextPb);
            }

            TraceFiles.CopyCsv(pending, csvDest);
            TraceFiles.WriteHtml(htmlDest, reportData);
            try { File.Delete(pending); } catch { }
            return htmlDest;
        }

        public static string ExportSnapshot(string snapshotCsv, Game game, DateTime sessionStart, string folder, MonitorSettings settings, out ReportData reportData)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string sourceLabel = Games.Label(game) + " (实时快照)";
                string outName = TraceFiles.RecordingName(DateTime.Now, game.ToString() + "_Live");
                string htmlDest = Path.Combine(folder, outName + ".html");

                var sensProf = ResolveProfileForSource(settings, Games.Label(game));
                var history = settings != null ? settings.LoadSensHistory() : new List<SensHistoryEntry>();
                var projHist = settings != null ? settings.LoadProjectHistory() : new Dictionary<string, ProjectHistoryRecord>();
                var prevPb = settings != null ? settings.LoadPersonalBestRadar() : null;
                List<ProjectHistoryRecord> updatedProj;
                PersonalBestRadar nextPb;

                reportData = TraceAnalysis.Build(
                    TraceFiles.ReadCsv(snapshotCsv),
                    sourceLabel,
                    sessionStart.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "（实时）",
                    0,
                    settings != null ? settings.GripStyle : "relaxed_claw",
                    sensProf,
                    history,
                    sessionStart,
                    projHist,
                    prevPb,
                    out updatedProj,
                    out nextPb);

                // Do NOT mutate persistent PB/project/sens history mid-session so the final
                // full-session report still compares cleanly against the previous completed session.
                TraceFiles.WriteHtml(htmlDest, reportData);
                return htmlDest;
            }
            finally
            {
                try { if (!string.IsNullOrEmpty(snapshotCsv) && File.Exists(snapshotCsv)) File.Delete(snapshotCsv); } catch { }
            }
        }

        public static string Import(string csv, string folder, MonitorSettings settings, out ReportData reportData)
        {
            Directory.CreateDirectory(folder);
            string rawName = Path.GetFileNameWithoutExtension(csv);
            string sourceLabel = "导入 · " + rawName;
            string recordedAt = "导入于 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            DateTime? parsedStart = null;

            string lower = rawName.ToLowerInvariant();
            if (lower.Contains("kovaak")) sourceLabel = "KovaaK’s (导入)";
            else if (lower.Contains("aimlab")) sourceLabel = "Aimlabs (导入)";

            string[] parts = rawName.Split('_');
            if (parts.Length >= 2)
            {
                DateTime parsed;
                if (DateTime.TryParseExact(parts[0] + "_" + parts[1], TraceFiles.DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                {
                    recordedAt = parsed.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                    parsedStart = parsed;
                }
            }

            string outName = TraceFiles.RecordingName(DateTime.Now, "Import_" + Sanitize(rawName));
            string htmlDest = Path.Combine(folder, outName + ".html");

            var sensProf = ResolveProfileForSource(settings, sourceLabel);
            var history = settings != null ? settings.LoadSensHistory() : new List<SensHistoryEntry>();
            var projHist = settings != null ? settings.LoadProjectHistory() : new Dictionary<string, ProjectHistoryRecord>();
            var prevPb = settings != null ? settings.LoadPersonalBestRadar() : null;
            List<ProjectHistoryRecord> updatedProj;
            PersonalBestRadar nextPb;

            reportData = TraceAnalysis.Build(
                TraceFiles.ReadCsv(csv),
                sourceLabel,
                recordedAt,
                0,
                settings != null ? settings.GripStyle : "relaxed_claw",
                sensProf,
                history,
                parsedStart,
                projHist,
                prevPb,
                out updatedProj,
                out nextPb);

            if (settings != null && reportData.samples >= 25)
            {
                if (reportData.sensitivity != null)
                {
                    settings.AppendSensHistory(CreateHistoryEntry(reportData));
                    reportData.sensitivity.history = settings.LoadSensHistory();
                }
                settings.SaveProjectHistory(updatedProj);
                if (nextPb != null) settings.SavePersonalBestRadar(nextPb);
            }

            TraceFiles.WriteHtml(htmlDest, reportData);
            return htmlDest;
        }

        private static SensitivityProfile ResolveProfileForSource(MonitorSettings settings, string sourceLabel)
        {
            if (settings != null && settings.Sensitivity != null && settings.Sensitivity.sens > 0)
                return settings.Sensitivity;
            return SensitivityDetector.AutoDetect(sourceLabel);
        }

        private static SensHistoryEntry CreateHistoryEntry(ReportData r)
        {
            double revPct = r.usefulShots > 0 ? Math.Round(100.0 * r.reverseShots / r.usefulShots, 1) : 0.0;
            return new SensHistoryEntry
            {
                recordedAt = r.recordedAt,
                source = r.source,
                dpi = r.sensitivity.dpi,
                sens = r.sensitivity.sens,
                scale = r.sensitivity.scale,
                cm360 = r.sensitivity.currentCm360,
                overallScore = r.overallScore,
                topPercentile = r.topPercentile,
                straightnessPct = r.medianEfficiency.HasValue ? Math.Round(r.medianEfficiency.Value * 100.0, 1) : 0.0,
                overshootPct = revPct,
                tensionIndex = r.tension != null ? r.tension.index : 0,
                medianDurMs = r.medianDurationMs.HasValue ? Math.Round(r.medianDurationMs.Value, 0) : 0.0
            };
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
