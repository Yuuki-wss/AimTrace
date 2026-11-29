using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace AimTrace
{
    public sealed class SensitivityProfile
    {
        public int dpi { get; set; }
        public double sens { get; set; }
        public string scale { get; set; }       // "valorant", "cs2", "ow2", "r6", "cm360"
        public string detectedFrom { get; set; } // e.g. "自动读取 · KovaaK’s (Valorant)" or "手动设置"
        public double kovaaksSens { get; set; }
        public string kovaaksScale { get; set; }
        public double aimlabsSens { get; set; }
        public string aimlabsScale { get; set; }
        public int aimlabsDpi { get; set; }
        public double aimlabsCm360 { get; set; }
    }

    public sealed class SensHistoryEntry
    {
        public string recordedAt { get; set; }
        public string source { get; set; }
        public int dpi { get; set; }
        public double sens { get; set; }
        public string scale { get; set; }
        public double cm360 { get; set; }
        public int overallScore { get; set; }
        public int topPercentile { get; set; }
        public double straightnessPct { get; set; }
        public double overshootPct { get; set; }
        public int tensionIndex { get; set; }
        public double medianDurMs { get; set; }
    }

    public static class SensitivityDetector
    {
        // Standard yaw (degrees per count at sens=1.0)
        // cm/360 = (360.0 / (dpi * sens * yaw)) * 2.54
        public static double YawForScale(string scale)
        {
            string s = (scale ?? "").Trim().ToLowerInvariant();
            if (s.Contains("val")) return 0.07;
            if (s.Contains("overwatch") || s == "ow" || s == "ow2" || s.Contains("cod")) return 0.0066;
            if (s.Contains("rainbow") || s == "r6") return 0.00572957795;
            if (s == "cm360" || s.Contains("cm/360")) return 0.0; // direct cm/360
            // CS2 / CS:GO / Apex Legends / Quake / Source default
            return 0.022;
        }

        public static string NormalizeScale(string raw)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant();
            if (s.Contains("val")) return "valorant";
            if (s.Contains("overwatch") || s == "ow" || s == "ow2" || s.Contains("cod")) return "ow2";
            if (s.Contains("rainbow") || s == "r6") return "r6";
            if (s.Contains("cm") && s.Contains("360")) return "cm360";
            return "cs2";
        }

        public static string ScaleDisplayName(string scale)
        {
            string norm = NormalizeScale(scale);
            if (norm == "valorant") return "Valorant / 无畏契约";
            if (norm == "ow2") return "Overwatch 2 / COD";
            if (norm == "r6") return "Rainbow Six Siege";
            if (norm == "cm360") return "直接输入 cm/360°";
            return "CS2 / Apex / Quake";
        }

        public static double ComputeCm360(int dpi, double sens, string scale)
        {
            if (sens <= 0) return 0;
            string norm = NormalizeScale(scale);
            if (norm == "cm360") return Math.Round(sens, 2);
            if (dpi <= 0) return 0;
            double yaw = YawForScale(norm);
            return Math.Round((360.0 * 2.54) / (dpi * sens * yaw), 2);
        }

        public static double SensFromCm360(int dpi, double cm360, string scale)
        {
            if (cm360 <= 0) return 0;
            string norm = NormalizeScale(scale);
            if (norm == "cm360") return Math.Round(cm360, 2);
            if (dpi <= 0) return 0;
            double yaw = YawForScale(norm);
            return (360.0 * 2.54) / (dpi * cm360 * yaw);
        }

        public static SensitivityProfile AutoDetect(string preferSource)
        {
            var profile = new SensitivityProfile
            {
                dpi = 800,
                sens = 0,
                scale = "valorant",
                detectedFrom = "未检测到游戏配置（请手动填写）"
            };

            // 1. Detect KovaaK's (weaponsettings.ini across Steam libraries + LocalAppData)
            TryReadKovaaks(profile);

            // 2. Detect Aimlabs (WindowsPlayer_PlayerSettingsData.json in LocalLow)
            TryReadAimlabs(profile);

            if (profile.aimlabsDpi >= 100 && profile.aimlabsDpi <= 32000)
                profile.dpi = profile.aimlabsDpi;

            bool preferAimlabs = !string.IsNullOrEmpty(preferSource) && preferSource.ToLowerInvariant().Contains("aimlab");

            if (preferAimlabs && profile.aimlabsSens > 0)
            {
                profile.sens = Math.Round(profile.aimlabsSens, 4);
                profile.scale = profile.aimlabsScale ?? "valorant";
                profile.detectedFrom = "自动读取 · Aimlabs (" + ScaleDisplayName(profile.scale) + ")";
            }
            else if (profile.kovaaksSens > 0)
            {
                profile.sens = Math.Round(profile.kovaaksSens, 4);
                profile.scale = profile.kovaaksScale ?? "valorant";
                profile.detectedFrom = "自动读取 · KovaaK’s (" + ScaleDisplayName(profile.scale) + ")";
            }
            else if (profile.aimlabsSens > 0)
            {
                profile.sens = Math.Round(profile.aimlabsSens, 4);
                profile.scale = profile.aimlabsScale ?? "valorant";
                profile.detectedFrom = "自动读取 · Aimlabs (" + ScaleDisplayName(profile.scale) + ")";
            }

            return profile;
        }

        private static void TryReadKovaaks(SensitivityProfile profile)
        {
            var candidates = new List<string>();
            string localIni = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"FPSAimTrainer\Saved\SaveGames\weaponsettings.ini");
            candidates.Add(localIni);

            foreach (string lib in FindSteamLibraries())
            {
                candidates.Add(Path.Combine(lib, @"steamapps\common\FPSAimTrainer\FPSAimTrainer\Saved\SaveGames\weaponsettings.ini"));
            }

            string bestFile = null;
            DateTime bestTime = DateTime.MinValue;
            foreach (string path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    if (File.Exists(path))
                    {
                        DateTime t = File.GetLastWriteTimeUtc(path);
                        if (t > bestTime) { bestTime = t; bestFile = path; }
                    }
                }
                catch { }
            }

            if (string.IsNullOrEmpty(bestFile)) return;
            try
            {
                double hSens = 0;
                string sensScale = "valorant";
                foreach (string rawLine in File.ReadAllLines(bestFile, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (line.StartsWith("HorizontalSens=", StringComparison.OrdinalIgnoreCase))
                    {
                        double v;
                        if (double.TryParse(line.Substring("HorizontalSens=".Length).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0)
                            hSens = v;
                    }
                    else if (line.StartsWith("SensScale=", StringComparison.OrdinalIgnoreCase))
                    {
                        string sc = line.Substring("SensScale=".Length).Trim();
                        if (!string.IsNullOrEmpty(sc)) sensScale = NormalizeScale(sc);
                    }
                }
                if (hSens > 0)
                {
                    profile.kovaaksSens = hSens;
                    profile.kovaaksScale = sensScale;
                }
            }
            catch { }
        }

        private static void TryReadAimlabs(SensitivityProfile profile)
        {
            try
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string root = Path.Combine(userProfile, @"AppData\LocalLow\Statespace\aimlab_tb");
                if (!Directory.Exists(root)) return;

                var files = Directory.GetFiles(root, "*PlayerSettingsData.json", SearchOption.AllDirectories)
                    .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                    .ToList();

                foreach (string f in files)
                {
                    string json = File.ReadAllText(f, Encoding.UTF8);
                    var js = new JavaScriptSerializer();
                    js.MaxJsonLength = int.MaxValue;
                    var dict = js.DeserializeObject(json) as Dictionary<string, object>;
                    if (dict == null || !dict.ContainsKey("controlSettings")) continue;
                    var ctrl = dict["controlSettings"] as Dictionary<string, object>;
                    if (ctrl == null) continue;

                    string gameProf = ctrl.ContainsKey("gameProfile") && ctrl["gameProfile"] != null
                        ? ctrl["gameProfile"].ToString() : "VALORANT";
                    string normScale = NormalizeScale(gameProf);

                    int dpi = 0;
                    if (ctrl.ContainsKey("mouseCounts") && ctrl["mouseCounts"] != null)
                        int.TryParse(ctrl["mouseCounts"].ToString(), out dpi);
                    if (dpi >= 100 && dpi <= 32000) profile.aimlabsDpi = dpi;

                    double cm360 = 0;
                    if (ctrl.ContainsKey("convertFromCircumference") && ctrl["convertFromCircumference"] != null)
                        double.TryParse(ctrl["convertFromCircumference"].ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out cm360);

                    if (cm360 >= 5.0 && cm360 <= 160.0)
                    {
                        profile.aimlabsCm360 = Math.Round(cm360, 2);
                        int useDpi = dpi >= 100 ? dpi : 800;
                        double converted = SensFromCm360(useDpi, cm360, normScale);
                        if (converted > 0)
                        {
                            profile.aimlabsSens = Math.Round(converted, 4);
                            profile.aimlabsScale = normScale;
                            return;
                        }
                    }

                    if (ctrl.ContainsKey("mouseSensitivityX") && ctrl["mouseSensitivityX"] != null)
                    {
                        double mx;
                        if (double.TryParse(ctrl["mouseSensitivityX"].ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out mx) && mx > 0)
                        {
                            profile.aimlabsSens = Math.Round(mx, 4);
                            profile.aimlabsScale = normScale;
                            return;
                        }
                    }
                }
            }
            catch { }
        }

        private static IEnumerable<string> FindSteamLibraries()
        {
            var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string steamPath = null;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam", false))
                {
                    if (key != null && key.GetValue("SteamPath") != null)
                        steamPath = key.GetValue("SteamPath").ToString().Replace('/', '\\');
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(steamPath) && Directory.Exists(steamPath))
            {
                libs.Add(steamPath);
                string vdf = Path.Combine(steamPath, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    try
                    {
                        string content = File.ReadAllText(vdf, Encoding.UTF8);
                        foreach (Match m in Regex.Matches(content, "\"path\"\\s+\"([^\"]+)\""))
                        {
                            string p = m.Groups[1].Value.Replace(@"\\", @"\");
                            if (Directory.Exists(p)) libs.Add(p);
                        }
                    }
                    catch { }
                }
            }

            foreach (string drive in new[] { "C:", "D:", "E:", "F:", "G:" })
            {
                string p1 = drive + @"\Program Files (x86)\Steam";
                string p2 = drive + @"\SteamLibrary";
                string p3 = drive + @"\Steam";
                if (Directory.Exists(p1)) libs.Add(p1);
                if (Directory.Exists(p2)) libs.Add(p2);
                if (Directory.Exists(p3)) libs.Add(p3);
            }
            return libs;
        }
    }
}
