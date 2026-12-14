using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AimTrace
{
    public sealed class ReportData
    {
        public string source { get; set; }
        public string recordedAt { get; set; }
        public double durationMs { get; set; }
        public int samples { get; set; }
        public int clicks { get; set; }
        public int usefulShots { get; set; }
        public int reverseShots { get; set; }         // True significant/severe overshoot (>=14% & >=22 counts)
        public int severeOvershootShots { get; set; } // Heavy overshoot (>=26% & >=45 counts)
        public int minorCorrectShots { get; set; }    // Normal human micro secondary correction (<14%)
        public int longShots { get; set; }
        public int lateShots { get; set; }
        public int curvedShots { get; set; }
        public double? medianEfficiency { get; set; }
        public double? medianDurationMs { get; set; }
        public double? medianPeakSpeed { get; set; }
        public double? medianReverseRatio { get; set; }
        public double? medianLateRatio { get; set; }
        public double? medianHoldMs { get; set; }
        public double holdMoveRatio { get; set; }
        public double smoothnessIndex { get; set; }
        public double spikeRate { get; set; }
        public double consistencyIqr { get; set; }
        public double fatigueDriftPct { get; set; }
        public int trackingReversals { get; set; }
        public double trackingCleanRevPct { get; set; }
        public double trackingSpeedCvPct { get; set; }
        public double trackingEnduranceDrift { get; set; }
        public int normalizedDpi { get; set; }         // DPI used for physical-scale normalization (equivalent to 800-DPI counts)
        public double holdFlickBurstRate { get; set; } // Ballistic flick bursts/sec while M1 held (distinguishes voxTS/Pokeball from Tracking)
        public string primaryProjectKey { get; set; }  // Active isolated focus project key
        public string primaryScopeLabel { get; set; }  // Transparent scope badge (e.g. "主雷达聚焦：Controlsphere · 已隔离其他项目")
        public string fatigueScopeNote { get; set; }   // Explains intra-project fatigue calculation
        public string pbModeLabel { get; set; }
        public long intervalMs { get; set; }
        public double[][] timeline { get; set; }
        public List<ClickTrace> shots { get; set; }

        // v2.4 Percentile & PB-Relative Radar Fields (No A/B/C/D letter grades!)
        public string defaultGrip { get; set; }
        public string styleKey { get; set; }
        public string styleLabel { get; set; }
        public string styleDesc { get; set; }
        public int overallScore { get; set; }          // internal raw composite index
        public int topPercentile { get; set; }         // Best project's Top X% (1..95, lower is better)
        public string percentileLabel { get; set; }    // e.g. "前 4%"
        public string percentileSub { get; set; }      // Best project + other projects breakdown
        public string bestProjectName { get; set; }    // e.g. "ww4t Voltaic"
        public int bestProjectTopPct { get; set; }     // e.g. 4
        public string bestProjectPraise { get; set; }  // e.g. "非常好！本次你的 ww4t Voltaic 位于前 4%"
        public string bestProjectDetail { get; set; }  // e.g. "最佳 134 分 · 命中率 88.2% · 其他：Controlsphere (前 12%)"
        public bool pbIsFirstSession { get; set; }
        public int pbNewRecordCount { get; set; }
        public int pbSessionsCount { get; set; }
        public List<ScoreItem> scoreItems { get; set; }
        public CoachFeedback coach { get; set; }
        public List<DrillRecommendation> recommendedDrills { get; set; }
        public List<RoutineStep> routinePlan { get; set; }
        public TensionAnalysis tension { get; set; }
        public SensitivityAnalysis sensitivity { get; set; }
        public SessionComparisonData comparison { get; set; }
    }

    public sealed class SensitivityAnalysis
    {
        public int dpi { get; set; }
        public double sens { get; set; }
        public string scale { get; set; }
        public string detectedFrom { get; set; }
        public double kovaaksSens { get; set; }
        public string kovaaksScale { get; set; }
        public double aimlabsSens { get; set; }
        public string aimlabsScale { get; set; }
        public int aimlabsDpi { get; set; }
        public double currentCm360 { get; set; }
        public double currentEdpi { get; set; }
        public string bandLabel { get; set; }
        public string direction { get; set; }        // "lower", "keep", "higher"
        public string directionLabel { get; set; }
        public int suggestedDeltaPct { get; set; }   // e.g. -6, 0, +5
        public double recommendedSens { get; set; }
        public double recommendedCm360 { get; set; }
        public double rangeMinSens { get; set; }
        public double rangeMaxSens { get; set; }
        public double rangeMinCm360 { get; set; }
        public double rangeMaxCm360 { get; set; }
        public string summary { get; set; }
        public List<string> reasons { get; set; }
        public List<SensHistoryEntry> history { get; set; }
    }

    public sealed class TensionAnalysis
    {
        public int index { get; set; }           // 0-100 (higher = more tense / over-gripping)
        public string level { get; set; }        // "relaxed", "mild", "high", "severe"
        public string label { get; set; }        // "松弛流畅", "轻度紧绷", "明显绷紧", "过度绷紧预警"
        public string verdict { get; set; }      // Detailed trajectory-based judgment
        public bool isOverTense { get; set; }
        public double microJitterRate { get; set; }
        public double clickTwitchRate { get; set; }
        public double stiffBrakeRate { get; set; }
        public double stictionRate { get; set; }
        public double lateCreepPct { get; set; }
        public int[] segmentTension { get; set; } // 10 segments across session (0-100)
        public List<TensionSignal> signals { get; set; }
        public List<string> relaxationTips { get; set; }
    }

    public sealed class TensionSignal
    {
        public string key { get; set; }
        public string name { get; set; }
        public int score { get; set; }           // 0-100 tension intensity (lower = better/relaxed)
        public string valueText { get; set; }
        public string status { get; set; }       // "good", "warn", "bad"
        public string detail { get; set; }
    }

    public sealed class ScoreItem
    {
        public string key { get; set; }
        public string name { get; set; }
        public string subtitle { get; set; }
        public int score { get; set; }        // raw underlying quality index (internal / comparison)
        public int pbPct { get; set; }        // Personal-Best relative % (100% = previous PB, 50% = half, 125% = new PB!)
        public bool isNewPb { get; set; }
        public string pbDeltaText { get; set; }
        public string metricLabel { get; set; }
        public string metricValue { get; set; }
        public string summary { get; set; }
        public double weight { get; set; }
    }

    public sealed class CoachFeedback
    {
        public string trajectorySummary { get; set; }
        public List<string> profileBadges { get; set; }
        public List<CoachHighlight> encouragements { get; set; }
        public List<CoachIssue> issues { get; set; }
        public List<CoachAdvice> advice { get; set; }
        public string nextSessionGoal { get; set; }
    }

    public sealed class CoachHighlight
    {
        public string title { get; set; }
        public string detail { get; set; }
        public string badge { get; set; }
    }

    public sealed class CoachIssue
    {
        public string title { get; set; }
        public string severity { get; set; } // "high", "medium", "low"
        public string detail { get; set; }
        public string metric { get; set; }
        public List<int> exampleShots { get; set; }
    }

    public sealed class CoachAdvice
    {
        public string step { get; set; }
        public string title { get; set; }
        public string detail { get; set; }
        public string cue { get; set; }
    }

    public sealed class DrillRecommendation
    {
        public string focusKey { get; set; }
        public string focusTag { get; set; }
        public string targetType { get; set; }      // e.g. "长 TTK 恒速移动靶" / "闪烁突发小球靶" / "纯静态固定靶"
        public string diagnosisChain { get; set; }  // Explicit cause -> target-type rationale
        public string kovaaksName { get; set; }
        public string aimlabsName { get; set; }
        public string category { get; set; }
        public string reason { get; set; }
        public string method { get; set; }
        public string duration { get; set; }
        public string difficulty { get; set; }
        public string ttkTag { get; set; }
        public string valorantSens800 { get; set; }
        public string apexSens800 { get; set; }
        public string cm360Range { get; set; }
    }

    public sealed class RoutineStep
    {
        public string phase { get; set; }
        public string minutes { get; set; }
        public string kovaaks { get; set; }
        public string aimlabs { get; set; }
        public string focus { get; set; }
    }

    public sealed class ClickTrace
    {
        public int number { get; set; }
        public double clickMs { get; set; }
        public double durationMs { get; set; }
        public double path { get; set; }
        public double net { get; set; }
        public double? efficiency { get; set; }
        public double? reverse { get; set; }
        public double? reverseRatio { get; set; }
        public double last50 { get; set; }
        public double peakSpeed { get; set; }
        public double maxLateral { get; set; }
        public double holdMs { get; set; }
        public string tag { get; set; }
        public string tagType { get; set; } // "good", "warn", "bad", "neutral"
        public double[] overshootPoint { get; set; } // [x, y] or null
        public List<double[]> points { get; set; }
    }

    public static class TraceAnalysis
    {
        private const long LookbackUs = 650000;     // Look back up to 650ms for true flick start
        private const long PauseUs = 95000;         // Pause > 95ms breaks flick segment
        private const double MinimumPath = 12.0;
        private const int MaximumClickPlots = 500;
        private const long IntervalMs = 20;

        public static ReportData Build(
            IEnumerable<Sample> samples,
            string source,
            string recordedAt,
            long durationUsOverride,
            string defaultGrip,
            SensitivityProfile sensProfile,
            List<SensHistoryEntry> sensHistory,
            DateTime? sessionStartLocal,
            Dictionary<string, ProjectHistoryRecord> projectHistory,
            PersonalBestRadar previousPb,
            out List<ProjectHistoryRecord> updatedProjectHistory,
            out PersonalBestRadar nextPb)
        {
            updatedProjectHistory = new List<ProjectHistoryRecord>();
            nextPb = previousPb;
            var sampleList = samples != null ? samples.ToList() : new List<Sample>();
            int totalSamples = sampleList.Count;
            long maxTimeUs = durationUsOverride;
            if (totalSamples > 0 && sampleList[totalSamples - 1].TimeUs > maxTimeUs)
                maxTimeUs = sampleList[totalSamples - 1].TimeUs;
            double totalSec = maxTimeUs / 1000000.0;

            // 1. Resolve true physical DPI FIRST (KovaaK's Stats DPI -> User/Aimlabs DPI -> 800) so ALL thresholds are 100% DPI-invariant!
            int kvDpi = RoundComparisonEngine.DetectSessionKovaaksDpi(source, sessionStartLocal, totalSec);
            int profDpi = (sensProfile != null && sensProfile.dpi >= 100 && sensProfile.dpi <= 32000) ? sensProfile.dpi : 0;
            int effectiveDpi = kvDpi >= 100 ? kvDpi : (profDpi >= 100 ? profDpi : 800);
            double dpiScale = 800.0 / effectiveDpi;

            // 2. Segment valid rounds & projects FIRST (filtering <22s aborts & isolating each project's samples!)
            Dictionary<string, List<Sample>> projectSampleMap;
            var comparison = RoundComparisonEngine.Build(
                sampleList,
                source,
                sessionStartLocal,
                dpiScale,
                projectHistory,
                out updatedProjectHistory,
                out projectSampleMap);

            // 3. Determine clean Primary Focus Project (eliminates mixed-playlist radar/tension/fatigue contamination!)
            ProjectComparison primaryProj = null;
            List<Sample> analysisSamples = sampleList;
            string primaryArchetypeHint = "";
            string primaryScopeLabel = "";
            string fatigueScopeNote = "同项目内部前后半程对比（已隔离不同场景，杜绝混合清单假疲劳）";
            double? intraProjectFatigueOverride = null;

            if (comparison != null && comparison.projects != null && comparison.projects.Count > 0)
            {
                primaryProj = comparison.projects
                    .OrderByDescending(p => p.totalDurationSec)
                    .ThenBy(p => p.topPercentile)
                    .First();

                List<Sample> isolated;
                if (projectSampleMap.TryGetValue(primaryProj.projectKey, out isolated) && isolated != null && isolated.Count >= 40)
                {
                    analysisSamples = isolated;
                    primaryArchetypeHint = primaryProj.archetype ?? "";
                    if (primaryProj.roundCount >= 2)
                        intraProjectFatigueOverride = primaryProj.intraFatigueDrift;

                    if (comparison.projects.Count >= 2)
                    {
                        primaryScopeLabel = "主雷达与紧张度已隔离聚焦【" + primaryProj.cleanName + "】（共 " + primaryProj.roundCount + " 轮），避免混合歌单交叉污染；点击下方项目标签可切换查看任意项目的独立六维！";
                    }
                    else
                    {
                        primaryScopeLabel = "当前聚焦项目：" + primaryProj.cleanName + "（" + primaryProj.roundCount + " 轮完整有效数据 · DPI " + effectiveDpi + " 物理归一化）";
                    }
                }
            }

            // Build full-session timeline & click plots for the Interactive Replay Lab (using DPI-normalized coordinates)
            double durationMs = maxTimeUs / 1000.0;
            int binCount = Math.Max(1, (int)(maxTimeUs / (IntervalMs * 1000)) + 1);
            if (binCount > 180000) binCount = 180000;

            var fullTimeline = new double[binCount][];
            var fullMoves = new Queue<Sample>();
            var fullClicks = new List<ClickTrace>();
            int fullClickCount = 0;
            long fullDownUs = -1;
            var fullClickHold = new Dictionary<int, double>();
            int fullDownClick = -1;

            foreach (var s in sampleList)
            {
                double sx = s.X * dpiScale;
                double sy = s.Y * dpiScale;
                double step = Length(sx, sy);
                int bin = (int)(s.TimeUs / (IntervalMs * 1000));
                if (bin >= 0 && bin < binCount)
                {
                    if (fullTimeline[bin] == null) fullTimeline[bin] = new double[4];
                    fullTimeline[bin][0] += sx;
                    fullTimeline[bin][1] += sy;
                    fullTimeline[bin][2] += step;
                    if (s.Down) fullTimeline[bin][3] += 1;
                }
                if (s.HasMotion)
                {
                    fullMoves.Enqueue(s);
                    while (fullMoves.Count > 0 && s.TimeUs - fullMoves.Peek().TimeUs > LookbackUs)
                        fullMoves.Dequeue();
                }
                if (s.Down)
                {
                    fullClickCount++;
                    fullDownClick = fullClickCount;
                    fullDownUs = s.TimeUs;
                    fullClicks.Add(AnalyzeClick(fullMoves, s.TimeUs, fullClickCount, dpiScale));
                    fullMoves.Clear();
                }
                if (s.Up && fullDownUs >= 0)
                {
                    double hold = Math.Max(0.0, (s.TimeUs - fullDownUs) / 1000.0);
                    if (fullDownClick > 0) fullClickHold[fullDownClick] = hold;
                    fullDownUs = -1;
                    fullDownClick = -1;
                }
            }
            for (int i = 0; i < fullTimeline.Length; i++)
            {
                if (fullTimeline[i] != null)
                {
                    fullTimeline[i][0] = Math.Round(fullTimeline[i][0], 2);
                    fullTimeline[i][1] = Math.Round(fullTimeline[i][1], 2);
                    fullTimeline[i][2] = Math.Round(fullTimeline[i][2], 2);
                }
            }
            foreach (var ct in fullClicks)
            {
                double h;
                if (fullClickHold.TryGetValue(ct.number, out h)) ct.holdMs = Math.Round(h, 1);
            }

            List<ClickTrace> plotShots;
            if (fullClicks.Count <= MaximumClickPlots)
            {
                plotShots = fullClicks;
            }
            else
            {
                plotShots = new List<ClickTrace>(MaximumClickPlots);
                double stride = (double)(fullClicks.Count - 1) / (MaximumClickPlots - 1);
                for (int i = 0; i < MaximumClickPlots; i++)
                {
                    int idx = (int)Math.Round(i * stride);
                    if (idx >= fullClicks.Count) idx = fullClicks.Count - 1;
                    plotShots.Add(fullClicks[idx]);
                }
            }

            // 4. Analyze Primary Focus Project samples cleanly (DPI-normalized, mode-pure, true intra-project fatigue!)
            var report = BuildCore(
                analysisSamples,
                source,
                recordedAt,
                0,
                string.IsNullOrWhiteSpace(defaultGrip) ? "relaxed_claw" : defaultGrip,
                dpiScale,
                primaryArchetypeHint,
                intraProjectFatigueOverride,
                previousPb,
                out nextPb);

            report.durationMs = Math.Round(durationMs, 2);
            report.samples = totalSamples;
            report.normalizedDpi = effectiveDpi;
            report.intervalMs = IntervalMs;
            report.timeline = fullTimeline;
            report.shots = plotShots;
            report.primaryProjectKey = primaryProj != null ? primaryProj.projectKey : "";
            report.primaryScopeLabel = !string.IsNullOrEmpty(primaryScopeLabel)
                ? primaryScopeLabel
                : ("DPI " + effectiveDpi + " 物理尺度归一化分析");
            report.fatigueScopeNote = fatigueScopeNote;
            report.comparison = comparison;

            // 5. Build isolated per-project RadarView for EVERY project (powers instant project switcher in HTML!)
            if (comparison != null && comparison.projects != null && comparison.projects.Count > 0)
            {
                foreach (var p in comparison.projects)
                {
                    List<Sample> pSamples;
                    if (!projectSampleMap.TryGetValue(p.projectKey, out pSamples) || pSamples == null || pSamples.Count < 40)
                        continue;

                    ReportData pData;
                    if (primaryProj != null && p.projectKey == primaryProj.projectKey)
                    {
                        pData = report;
                    }
                    else
                    {
                        PersonalBestRadar tmpPb;
                        double? pFatigue = p.roundCount >= 2 ? (double?)p.intraFatigueDrift : null;
                        pData = BuildCore(pSamples, source, recordedAt, 0, report.defaultGrip, dpiScale, p.archetype ?? "", pFatigue, previousPb, out tmpPb);
                    }

                    p.radarView = new ProjectRadarView
                    {
                        projectKey = p.projectKey,
                        projectName = p.projectName,
                        styleKey = pData.styleKey,
                        styleLabel = pData.styleLabel,
                        pbModeLabel = pData.pbModeLabel,
                        durationMs = Math.Round(p.totalDurationSec * 1000.0, 1),
                        clicks = pData.clicks,
                        usefulShots = pData.usefulShots,
                        holdMoveRatio = pData.holdMoveRatio,
                        smoothnessIndex = pData.smoothnessIndex,
                        medianEfficiency = pData.medianEfficiency,
                        medianDurationMs = pData.medianDurationMs,
                        trackingReversals = pData.trackingReversals,
                        trackingCleanRevPct = pData.trackingCleanRevPct,
                        fatigueDriftPct = pData.fatigueDriftPct,
                        fatigueNote = p.roundCount >= 2
                            ? ("仅对比本项目 " + p.roundCount + " 轮前后半程（已隔离其他项目）")
                            : "仅对比本轮内部前半程 vs 后半程",
                        tensionIndex = pData.tension != null ? pData.tension.index : 0,
                        tensionLabel = pData.tension != null ? pData.tension.label : "正常",
                        scoreItems = pData.scoreItems
                    };
                }
            }

            // 6. Dynamic Sensitivity Tuner (using DPI-normalized, mode-pure primary project metrics!)
            var effectiveProf = sensProfile ?? SensitivityDetector.AutoDetect(source);
            if (effectiveProf != null && effectiveProf.dpi < 100) effectiveProf.dpi = effectiveDpi;
            report.sensitivity = AnalyzeSensitivity(report, effectiveProf, sensHistory);

            // 7. Highlight the Best-Ranked Project from this session
            ApplyBestProjectSpotlight(report);

            return report;
        }

        private static void ApplyBestProjectSpotlight(ReportData report)
        {
            if (report == null) return;
            if (report.comparison != null && report.comparison.projects != null && report.comparison.projects.Count > 0)
            {
                var ranked = report.comparison.projects
                    .Where(p => p != null && p.topPercentile > 0)
                    .OrderBy(p => p.topPercentile)
                    .ThenByDescending(p => p.bestScore)
                    .ToList();

                if (ranked.Count > 0)
                {
                    var best = ranked[0];
                    string name = !string.IsNullOrEmpty(best.cleanName) ? best.cleanName : best.projectName;
                    int pct = best.topPercentile;

                    report.bestProjectName = name;
                    report.bestProjectTopPct = pct;
                    report.topPercentile = pct;
                    report.percentileLabel = "前 " + pct + "%";
                    report.bestProjectPraise = BuildProjectPraise(name, pct);

                    var detailParts = new List<string>();
                    if (best.scoreUnit == "游戏内得分")
                        detailParts.Add("最佳 " + best.bestScore.ToString("0.#", CultureInfo.InvariantCulture) + " 分" + (best.bestAccuracyPct > 0 ? (" · 命中率 " + best.bestAccuracyPct.ToString("0.0", CultureInfo.InvariantCulture) + "%") : ""));
                    else
                        detailParts.Add("最佳轨迹 " + best.bestScore.ToString("0.#", CultureInfo.InvariantCulture) + " 分");

                    if (ranked.Count > 1)
                    {
                        var others = ranked.Skip(1).Take(3)
                            .Select(p => (!string.IsNullOrEmpty(p.cleanName) ? p.cleanName : p.projectName) + " (前" + p.topPercentile + "%)");
                        detailParts.Add("其他项目：" + string.Join("、", others));
                    }
                    report.bestProjectDetail = string.Join(" · ", detailParts);

                    int beatPct = Math.Max(1, 100 - pct);
                    report.percentileSub = report.bestProjectPraise + "（超越约 " + beatPct + "% 玩家 · " + best.rankBasis + "）" +
                        (ranked.Count > 1 ? (" ｜ " + detailParts[detailParts.Count - 1]) : "");

                    if (report.coach != null && report.coach.profileBadges != null)
                    {
                        report.coach.profileBadges.RemoveAll(b => b != null && b.StartsWith("全网约 "));
                        report.coach.profileBadges.Insert(Math.Min(1, report.coach.profileBadges.Count),
                            "最佳项目：" + name + "（前 " + pct + "%）");
                    }
                    return;
                }
            }

            // Fallback when no >=22s project segment was detected (short test/warmup)
            if (report.topPercentile > 0)
            {
                string fallbackName = !string.IsNullOrEmpty(report.styleLabel) ? report.styleLabel.Split('·')[0].Trim() : "本轮练习";
                report.bestProjectName = fallbackName;
                report.bestProjectTopPct = report.topPercentile;
                report.bestProjectPraise = BuildProjectPraise(fallbackName, report.topPercentile);
                report.bestProjectDetail = report.styleLabel + " · " + report.clicks + " 次点击";
            }
        }

        private static string BuildProjectPraise(string projectName, int topPct)
        {
            if (topPct <= 2) return "太强了！本次你的 " + projectName + " 位于前 " + topPct + "%";
            if (topPct <= 5) return "非常好！本次你的 " + projectName + " 位于前 " + topPct + "%";
            if (topPct <= 15) return "很出色！本次你的 " + projectName + " 位于前 " + topPct + "%";
            if (topPct <= 30) return "表现扎实！本次你的 " + projectName + " 位于前 " + topPct + "%";
            if (topPct <= 55) return "稳步提升！本次你的 " + projectName + " 位于前 " + topPct + "%";
            return "继续加油，本次你的 " + projectName + " 位于前 " + topPct + "%";
        }

        // Fast lightweight evaluator used per individual valid round (>=22s) inside RoundComparisonEngine
        public static RoundMetric EvaluateSingleRound(
            List<Sample> slice,
            int roundIndex,
            double startSec,
            double endSec,
            double? inGameScore,
            double? accuracyPct,
            string scenarioHint,
            double dpiScale,
            string recordedAt)
        {
            string archHint = RoundComparisonEngine.ClassifyScenarioArchetype((scenarioHint ?? "").ToLowerInvariant());
            PersonalBestRadar dummyPb;
            var sub = BuildCore(slice, "Round", recordedAt, 0, "relaxed_claw", dpiScale, archHint, null, null, out dummyPb);
            double sigOvPct = sub.usefulShots > 0 ? Math.Round(100.0 * sub.reverseShots / sub.usefulShots, 1) : 0.0;
            double minorPct = sub.usefulShots > 0 ? Math.Round(100.0 * sub.minorCorrectShots / sub.usefulShots, 1) : 0.0;

            bool isTrackingHint = archHint == "tracking" || (string.IsNullOrEmpty(archHint) && sub.styleKey == "tracking");
            int roundAimScore = sub.overallScore;
            double primary = (inGameScore.HasValue && inGameScore.Value > 0) ? Math.Round(inGameScore.Value, 1) : roundAimScore;

            return new RoundMetric
            {
                roundIndex = roundIndex,
                label = "第 " + roundIndex + " 轮",
                startSec = Math.Round(startSec, 1),
                endSec = Math.Round(endSec, 1),
                durationSec = Math.Round(Math.Max(1.0, endSec - startSec), 1),
                aimScore = roundAimScore,
                inGameScore = inGameScore,
                accuracyPct = accuracyPct,
                isTrackingRound = isTrackingHint,
                smoothnessIndex = Math.Round(sub.smoothnessIndex, 1),
                primaryScore = primary,
                straightnessPct = sub.medianEfficiency.HasValue ? Math.Round(sub.medianEfficiency.Value * 100.0, 1) : 0.0,
                sigOvershootPct = sigOvPct,
                minorCorrectPct = minorPct,
                clickTwitchPct = sub.tension != null ? Math.Round(sub.tension.clickTwitchRate * 100.0, 1) : 0.0,
                medianDurMs = sub.medianDurationMs.HasValue ? Math.Round(sub.medianDurationMs.Value, 0) : 0.0,
                tensionIndex = sub.tension != null ? sub.tension.index : 0,
                tensionLabel = sub.tension != null ? sub.tension.label : "正常",
                clicks = sub.clicks,
                recordedAt = recordedAt
            };
        }

        private static ReportData BuildCore(
            List<Sample> sampleList,
            string source,
            string recordedAt,
            long durationUsOverride,
            string defaultGrip,
            double dpiScale,
            string archetypeHint,
            double? intraFatigueOverride,
            PersonalBestRadar previousPb,
            out PersonalBestRadar nextPb)
        {
            nextPb = previousPb;
            int totalSamples = sampleList.Count;
            long maxTimeUs = durationUsOverride;
            if (totalSamples > 0 && sampleList[totalSamples - 1].TimeUs > maxTimeUs)
                maxTimeUs = sampleList[totalSamples - 1].TimeUs;
            double durationMs = maxTimeUs / 1000.0;
            int binCount = Math.Max(1, Math.Min(180000, (int)(maxTimeUs / (IntervalMs * 1000)) + 1));
            var timeline = new double[binCount][];
            var moves = new Queue<Sample>();
            var allClicks = new List<ClickTrace>();
            int clicks = 0;
            long activeDownUs = -1;
            var holdDurationsMs = new List<double>();
            double totalMove = 0.0, moveWhileDown = 0.0;
            var clickTimesMs = new List<double>();

            foreach (var s in sampleList)
            {
                double sx = s.X * dpiScale;
                double sy = s.Y * dpiScale;
                int bin = (int)(s.TimeUs / (IntervalMs * 1000));
                double step = s.HasMotion ? Length(sx, sy) : 0.0;
                if (bin >= 0 && bin < binCount)
                {
                    if (timeline[bin] == null) timeline[bin] = new double[4];
                    timeline[bin][0] += sx; timeline[bin][1] += sy; timeline[bin][2] += step;
                    if (s.Down) timeline[bin][3] += 1;
                }
                totalMove += step;
                if (activeDownUs >= 0) moveWhileDown += step;
                if (s.HasMotion)
                {
                    moves.Enqueue(s);
                    while (moves.Count > 0 && s.TimeUs - moves.Peek().TimeUs > LookbackUs) moves.Dequeue();
                }
                if (s.Down)
                {
                    clicks++;
                    activeDownUs = s.TimeUs;
                    clickTimesMs.Add(s.TimeUs / 1000.0);
                    allClicks.Add(AnalyzeClick(moves, s.TimeUs, clicks, dpiScale));
                    moves.Clear();
                }
                if (s.Up && activeDownUs >= 0)
                {
                    holdDurationsMs.Add(Math.Max(0.0, (s.TimeUs - activeDownUs) / 1000.0));
                    activeDownUs = -1;
                }
            }

            var efficiencies = new List<double>();
            var durations = new List<double>();
            var peakSpeeds = new List<double>();
            var reverseRatios = new List<double>();
            var lateRatios = new List<double>();
            int usefulShots = 0, reverseShots = 0, severeOvershootShots = 0, minorCorrectShots = 0, longShots = 0, lateShots = 0, curvedShots = 0;
            var firstHalfEff = new List<double>();
            var secondHalfEff = new List<double>();
            for (int i = 0; i < allClicks.Count; i++)
            {
                var ct = allClicks[i];
                if (ct.efficiency.HasValue)
                {
                    usefulShots++;
                    efficiencies.Add(ct.efficiency.Value);
                    durations.Add(ct.durationMs);
                    if (ct.peakSpeed > 0) peakSpeeds.Add(ct.peakSpeed);
                    if (ct.reverseRatio.HasValue) reverseRatios.Add(ct.reverseRatio.Value);
                    if (ct.path > 0) lateRatios.Add(ct.last50 / ct.path);
                    double rv = ct.reverse.HasValue ? ct.reverse.Value : 0.0;
                    double rr = ct.reverseRatio.HasValue ? ct.reverseRatio.Value : 0.0;
                    if (rv >= 45.0 && rr >= 0.26) severeOvershootShots++;
                    if (rv >= 22.0 && rr >= 0.14) reverseShots++;
                    else if (rv >= 6.0) minorCorrectShots++;
                    if (ct.efficiency.Value < 0.82) curvedShots++;
                    if (ct.path >= 25.0) { longShots++; if (ct.last50 >= ct.path * 0.20) lateShots++; }
                    if (i < allClicks.Count / 2) firstHalfEff.Add(ct.efficiency.Value); else secondHalfEff.Add(ct.efficiency.Value);
                }
            }
            double smoothnessIndex, spikeRate;
            AnalyzeSmoothness(timeline, out smoothnessIndex, out spikeRate);
            double effIqr = ComputeIqr(efficiencies);
            double fatigueDriftPct = 0.0;
            if (intraFatigueOverride.HasValue)
            {
                fatigueDriftPct = Math.Round(intraFatigueOverride.Value, 1);
            }
            else
            {
                double? m1 = Median(firstHalfEff), m2 = Median(secondHalfEff);
                if (m1.HasValue && m2.HasValue && firstHalfEff.Count >= 4 && secondHalfEff.Count >= 4)
                    fatigueDriftPct = Math.Round((m2.Value - m1.Value) * 100.0, 1);
            }

            var activeIntervals = new List<double>();
            for (int i = 1; i < clickTimesMs.Count; i++)
            {
                double gap = clickTimesMs[i] - clickTimesMs[i - 1];
                if (gap >= 120.0 && gap <= 1800.0) activeIntervals.Add(gap);
            }
            double rhythmCv = ComputeCv(activeIntervals);

            int holdBursts;
            double holdBurstRate = RoundComparisonEngine.DetectHoldFlickBurstRate(sampleList, dpiScale, out holdBursts);

            double? medEff = Median(efficiencies);
            double? medDur = Median(durations);
            double? medPeak = Median(peakSpeeds);
            double? medRev = Median(reverseRatios);
            double? medLate = Median(lateRatios);
            double? medHold = Median(holdDurationsMs);

            var subReport = new ReportData
            {
                defaultGrip = string.IsNullOrWhiteSpace(defaultGrip) ? "relaxed_claw" : defaultGrip,
                source = source,
                recordedAt = recordedAt,
                durationMs = Math.Round(durationMs, 2),
                samples = totalSamples,
                clicks = clicks,
                usefulShots = usefulShots,
                reverseShots = reverseShots,
                severeOvershootShots = severeOvershootShots,
                minorCorrectShots = minorCorrectShots,
                longShots = longShots,
                lateShots = lateShots,
                curvedShots = curvedShots,
                medianEfficiency = medEff.HasValue ? (double?)Math.Round(medEff.Value, 4) : null,
                medianDurationMs = medDur.HasValue ? (double?)Math.Round(medDur.Value, 1) : null,
                medianPeakSpeed = medPeak.HasValue ? (double?)Math.Round(medPeak.Value, 0) : null,
                medianReverseRatio = medRev.HasValue ? (double?)Math.Round(medRev.Value, 4) : null,
                medianLateRatio = medLate.HasValue ? (double?)Math.Round(medLate.Value, 4) : null,
                medianHoldMs = medHold.HasValue ? (double?)Math.Round(medHold.Value, 1) : null,
                holdMoveRatio = totalMove > 0 ? Math.Round(moveWhileDown / totalMove, 4) : 0.0,
                holdFlickBurstRate = Math.Round(holdBurstRate, 2),
                smoothnessIndex = Math.Round(smoothnessIndex, 1),
                spikeRate = Math.Round(spikeRate, 4),
                consistencyIqr = Math.Round(effIqr, 4),
                fatigueDriftPct = fatigueDriftPct
            };
            subReport.tension = AnalyzeHandTension(sampleList, subReport, allClicks, maxTimeUs, dpiScale);
            BuildCoachingEngine(subReport, timeline, allClicks, rhythmCv, activeIntervals.Count, archetypeHint, holdBurstRate, holdBursts, previousPb, out nextPb);
            return subReport;
        }

        private static ClickTrace AnalyzeClick(Queue<Sample> moves, long clickTime, int number, double dpiScale)
        {
            var raw = moves.ToList();
            var segment = new List<Sample>();

            if (raw.Count > 0)
            {
                long prevTime = clickTime;
                for (int i = raw.Count - 1; i >= 0; i--)
                {
                    Sample s = raw[i];
                    if (clickTime - s.TimeUs > LookbackUs) break;
                    if (prevTime - s.TimeUs > PauseUs) break;
                    segment.Add(s);
                    prevTime = s.TimeUs;
                }
                segment.Reverse();
            }

            // Trim leading micro-jitter (< 3.0 normalized 800-DPI counts/sample) before real flick start
            if (segment.Count > 8)
            {
                int trimStart = 0;
                while (trimStart < segment.Count - 5)
                {
                    double step = Length(segment[trimStart].X * dpiScale, segment[trimStart].Y * dpiScale);
                    if (step >= 3.0) break;
                    trimStart++;
                }
                if (trimStart > 0 && trimStart < segment.Count - 4)
                    segment = segment.GetRange(trimStart, segment.Count - trimStart);
            }

            double path = 0.0;
            double x = 0.0, y = 0.0;
            double last50 = 0.0;
            double peakSpeed = 0.0;
            long startUs = segment.Count > 0 ? segment[0].TimeUs : clickTime;
            var pts = new List<double[]>();
            pts.Add(new[] { 0.0, 0.0, 0.0 });

            long prevSampleUs = startUs;
            for (int i = 0; i < segment.Count; i++)
            {
                Sample s = segment[i];
                double sx = s.X * dpiScale;
                double sy = s.Y * dpiScale;
                double d = Length(sx, sy);
                path += d;
                x += sx;
                y += sy;
                if (clickTime - s.TimeUs <= 50000) last50 += d;
                if (i > 0)
                {
                    long dt = Math.Max(1000, s.TimeUs - prevSampleUs);
                    double spd = d * 1000000.0 / dt;
                    if (spd > peakSpeed && spd < 80000.0) peakSpeed = spd;
                }
                prevSampleUs = s.TimeUs;
                pts.Add(new[] { Math.Round((s.TimeUs - startUs) / 1000.0, 2), Math.Round(x, 1), Math.Round(y, 1) });
            }

            // End at click timestamp
            double durMs = Math.Max(0.0, (clickTime - startUs) / 1000.0);
            if (segment.Count > 0 && clickTime > segment[segment.Count - 1].TimeUs)
                pts.Add(new[] { Math.Round(durMs, 2), Math.Round(x, 1), Math.Round(y, 1) });

            double net = Length(x, y);
            double? efficiency = null;
            double? reverse = null;
            double? reverseRatio = null;
            double maxLateral = 0.0;
            double[] overshootPt = null;

            if (path >= MinimumPath)
            {
                efficiency = Math.Min(1.0, net / path);
                if (net > 1e-6)
                {
                    double ux = x / net;
                    double uy = y / net;
                    double maxProj = net;
                    double bestOx = 0, bestOy = 0;
                    for (int i = 1; i < pts.Count; i++)
                    {
                        double px = pts[i][1];
                        double py = pts[i][2];
                        double proj = px * ux + py * uy;
                        if (proj > maxProj)
                        {
                            maxProj = proj;
                            bestOx = px;
                            bestOy = py;
                        }
                        double lat = Math.Abs(px * (-uy) + py * ux);
                        if (lat > maxLateral) maxLateral = lat;
                    }
                    double rev = Math.Max(0.0, maxProj - net);
                    double rRatio = rev / Math.Max(10.0, net);
                    reverse = Math.Round(rev, 1);
                    reverseRatio = Math.Round(rRatio, 4);
                    // Only mark overshoot peak ring when it exceeds normal human micro-correction (>=14% & >=22 counts)
                    if (rev >= 22.0 && rRatio >= 0.14)
                        overshootPt = new[] { Math.Round(bestOx, 1), Math.Round(bestOy, 1) };
                }
                else
                {
                    reverse = 0.0;
                    reverseRatio = 0.0;
                }
            }

            string tag = "常规命中";
            string tagType = "neutral";
            double revA = reverse.HasValue ? reverse.Value : 0.0;
            double revR = reverseRatio.HasValue ? reverseRatio.Value : 0.0;
            if (!efficiency.HasValue)
            {
                tag = "微小位移";
                tagType = "neutral";
            }
            else if (revA >= 45.0 && revR >= 0.26)
            {
                tag = "重度甩飞";
                tagType = "bad";
            }
            else if (revA >= 22.0 && revR >= 0.14)
            {
                tag = "明显过冲";
                tagType = "bad";
            }
            else if (path >= 25.0 && last50 >= path * 0.20)
            {
                tag = "末段急点";
                tagType = "warn";
            }
            else if (efficiency.Value < 0.82)
            {
                tag = "弧线偏移";
                tagType = "warn";
            }
            else if (revA >= 6.0)
            {
                tag = "正常二次定位";
                tagType = "neutral";
            }
            else if (efficiency.Value >= 0.93 && revA < 6.0 && last50 < path * 0.14)
            {
                tag = "利落直击";
                tagType = "good";
            }

            // Downsample points inside a single shot if > 80 to keep HTML crisp & fast
            if (pts.Count > 80)
            {
                var compact = new List<double[]>(80);
                double step = (double)(pts.Count - 1) / 79.0;
                for (int i = 0; i < 80; i++)
                    compact.Add(pts[(int)Math.Round(i * step)]);
                pts = compact;
            }

            return new ClickTrace
            {
                number = number,
                clickMs = Math.Round(clickTime / 1000.0, 2),
                durationMs = Math.Round(durMs, 1),
                path = Math.Round(path, 1),
                net = Math.Round(net, 1),
                efficiency = efficiency.HasValue ? (double?)Math.Round(efficiency.Value, 4) : null,
                reverse = reverse,
                reverseRatio = reverseRatio,
                last50 = Math.Round(last50, 1),
                peakSpeed = Math.Round(peakSpeed, 0),
                maxLateral = Math.Round(maxLateral, 1),
                tag = tag,
                tagType = tagType,
                overshootPoint = overshootPt,
                points = pts
            };
        }

        private static void AnalyzeSmoothness(double[][] timeline, out double smoothnessIndex, out double spikeRate)
        {
            var runSmoothScores = new List<double>();
            int activeBins = 0;
            int spikeBins = 0;

            var currentSpeeds = new List<double>();
            for (int i = 0; i < timeline.Length; i++)
            {
                double spd = timeline[i] != null ? timeline[i][2] * (1000.0 / IntervalMs) : 0.0;
                if (spd >= 180.0)
                {
                    currentSpeeds.Add(spd);
                    activeBins++;
                }
                else
                {
                    FlushSmoothRun(currentSpeeds, runSmoothScores, ref spikeBins);
                    currentSpeeds.Clear();
                }
            }
            FlushSmoothRun(currentSpeeds, runSmoothScores, ref spikeBins);

            spikeRate = activeBins > 10 ? (double)spikeBins / activeBins : 0.0;
            if (runSmoothScores.Count == 0)
            {
                smoothnessIndex = activeBins > 0 ? 74.0 : 0.0;
            }
            else
            {
                double? med = Median(runSmoothScores);
                smoothnessIndex = med.HasValue ? Clamp(med.Value, 25.0, 99.0) : 74.0;
            }
        }

        private static void FlushSmoothRun(List<double> speeds, List<double> scores, ref int spikeBins)
        {
            if (speeds.Count < 8) return; // >= 160ms continuous movement
            // 2-bin moving average (40ms window) removes 125Hz/250Hz-to-20ms bin aliasing while preserving real hand jitter
            var sm = new List<double>(speeds.Count - 1);
            for (int i = 1; i < speeds.Count; i++)
                sm.Add((speeds[i] + speeds[i - 1]) * 0.5);

            int trim = Math.Max(1, sm.Count / 5);
            int count = sm.Count - trim * 2;
            if (count < 4) return;

            double sum = 0;
            for (int i = trim; i < sm.Count - trim; i++) sum += sm[i];
            double mean = sum / count;
            if (mean < 120.0) return;

            double jitterSum = 0;
            int reversals = 0;
            double prevSlope = 0;
            for (int i = trim + 1; i < sm.Count - trim; i++)
            {
                double slope = sm[i] - sm[i - 1];
                if (i > trim + 1)
                {
                    double accelJump = Math.Abs(slope - prevSlope);
                    jitterSum += accelJump;
                    if ((slope > mean * 0.14 && prevSlope < -mean * 0.14) || (slope < -mean * 0.14 && prevSlope > mean * 0.14))
                    {
                        reversals++;
                        if (accelJump > mean * 0.55) spikeBins++;
                    }
                }
                prevSlope = slope;
            }
            int steps = Math.Max(1, count - 2);
            double relJitter = (jitterSum / steps) / mean;
            double revRatio = (double)reversals / steps;

            double score = 97.0 - relJitter * 26.0 - revRatio * 34.0;
            scores.Add(Clamp(score, 32.0, 98.0));
        }

        private static void AnalyzeTrackingKinematics(
            double[][] timeline,
            out int reversals,
            out double cleanRevRatio,
            out double medianRunCv,
            out double halfSmoothDrift,
            out double smoothSpread)
        {
            reversals = 0;
            int cleanRevs = 0;
            var runCvs = new List<double>();
            var segSmooths = new List<double>();
            var activeSpeeds = new List<double>();

            if (timeline == null || timeline.Length < 10)
            {
                cleanRevRatio = 0.72;
                medianRunCv = 0.28;
                halfSmoothDrift = 0.0;
                smoothSpread = 4.0;
                return;
            }

            // 1. Collect active speeds & within-run CV
            var runBuf = new List<double>();
            for (int i = 0; i < timeline.Length; i++)
            {
                double spd = timeline[i] != null ? timeline[i][2] * (1000.0 / IntervalMs) : 0.0;
                if (spd >= 140.0)
                {
                    activeSpeeds.Add(spd);
                    runBuf.Add(spd);
                }
                else
                {
                    if (runBuf.Count >= 10)
                    {
                        double cv = ComputeCv(runBuf);
                        if (cv > 0.01 && cv < 2.0) runCvs.Add(cv);
                    }
                    runBuf.Clear();
                }
            }
            if (runBuf.Count >= 10)
            {
                double cv = ComputeCv(runBuf);
                if (cv > 0.01 && cv < 2.0) runCvs.Add(cv);
            }

            double? medSpdN = Median(activeSpeeds);
            double medSpd = medSpdN.HasValue && medSpdN.Value > 100.0 ? medSpdN.Value : 600.0;
            double? medCvN = Median(runCvs);
            medianRunCv = medCvN.HasValue ? Clamp(medCvN.Value, 0.08, 0.95) : 0.30;

            // 2. Detect genuine horizontal/vertical target-strafe direction reversals & transition smoothness
            int lastDir = 0;
            int dirStreak = 0;
            for (int i = 2; i < timeline.Length - 2; i++)
            {
                if (timeline[i] == null) { lastDir = 0; dirStreak = 0; continue; }
                double dx = timeline[i][0];
                double dist = timeline[i][2];
                if (dist < 3.0) { lastDir = 0; dirStreak = 0; continue; }
                int curDir = Math.Abs(dx) >= 2.5 ? (dx > 0 ? 1 : -1) : lastDir;
                if (curDir == 0) continue;

                if (lastDir != 0 && curDir != lastDir && dirStreak >= 2)
                {
                    // Confirm new direction persists at least 1 more bin
                    bool persisted = timeline[i + 1] != null && ((curDir > 0 && timeline[i + 1][0] > 1.5) || (curDir < 0 && timeline[i + 1][0] < -1.5));
                    if (persisted)
                    {
                        reversals++;
                        double s0 = timeline[i - 1] != null ? timeline[i - 1][2] * (1000.0 / IntervalMs) : 0.0;
                        double s1 = dist * (1000.0 / IntervalMs);
                        double s2 = timeline[i + 1] != null ? timeline[i + 1][2] * (1000.0 / IntervalMs) : 0.0;
                        double peak = Math.Max(s0, Math.Max(s1, s2));
                        double trough = Math.Min(s1, s2);
                        // Clean reversal = neither wild whip spike (>2.7x median) nor dead stall (<70 counts/s)
                        if (peak <= medSpd * 2.7 && trough >= 70.0)
                            cleanRevs++;
                        dirStreak = 1;
                        lastDir = curDir;
                        continue;
                    }
                }
                if (curDir == lastDir) dirStreak++;
                else { lastDir = curDir; dirStreak = 1; }
            }
            cleanRevRatio = reversals >= 5 ? ((double)cleanRevs / reversals) : 0.72;

            // 3. First-half vs Second-half smoothness endurance (pure tracking endurance, NOT static clicking!)
            int half = timeline.Length / 2;
            var h1 = new double[half][];
            var h2 = new double[timeline.Length - half][];
            Array.Copy(timeline, 0, h1, 0, half);
            Array.Copy(timeline, half, h2, 0, timeline.Length - half);
            double sm1, sp1, sm2, sp2;
            AnalyzeSmoothness(h1, out sm1, out sp1);
            AnalyzeSmoothness(h2, out sm2, out sp2);
            halfSmoothDrift = (sm1 > 20.0 && sm2 > 20.0) ? Math.Round(sm2 - sm1, 1) : 0.0;

            // Compute 4-quarter smoothness spread for consistency
            int qLen = timeline.Length / 4;
            if (qLen >= 10)
            {
                for (int q = 0; q < 4; q++)
                {
                    var qArr = new double[qLen][];
                    Array.Copy(timeline, q * qLen, qArr, 0, qLen);
                    double qSm, qSp;
                    AnalyzeSmoothness(qArr, out qSm, out qSp);
                    if (qSm > 20.0) segSmooths.Add(qSm);
                }
            }
            smoothSpread = segSmooths.Count >= 2 ? (segSmooths.Max() - segSmooths.Min()) : 4.0;
        }

        private static void BuildCoachingEngine(
            ReportData r,
            double[][] timeline,
            List<ClickTrace> allClicks,
            double rhythmCv,
            int rhythmSamples,
            string archetypeHint,
            double holdBurstRate,
            int holdBursts,
            PersonalBestRadar prevPb,
            out PersonalBestRadar nextPb)
        {
            nextPb = prevPb;
            // 1. Identify Training Style (Scenario archetype + Hold-M1 ballistic flick pulse detection!)
            bool noData = r.samples < 25;
            double revRate = r.usefulShots > 0 ? (double)r.reverseShots / r.usefulShots : 0.0;
            double lateRate = r.longShots > 0 ? (double)r.lateShots / r.longShots : 0.0;
            double curveRate = r.usefulShots > 0 ? (double)r.curvedShots / r.usefulShots : 0.0;
            double medEff = r.medianEfficiency.HasValue ? r.medianEfficiency.Value : 0.0;
            double medDur = r.medianDurationMs.HasValue ? r.medianDurationMs.Value : 0.0;
            double medHold = r.medianHoldMs.HasValue ? r.medianHoldMs.Value : 0.0;

            bool isHoldSwitching = archetypeHint == "target_switching" ||
                (string.IsNullOrEmpty(archetypeHint) && r.holdMoveRatio >= 0.45 && holdBurstRate >= 0.50 && holdBursts >= 6);

            if (noData)
            {
                r.styleKey = "insufficient";
                r.styleLabel = "待采集有效样本";
                r.styleDesc = "本次未捕获到足够的前台鼠标轨迹，请进入训练场景并保持游戏处于前台完成一轮训练。";
            }
            else if (isHoldSwitching)
            {
                r.styleKey = "target_switching";
                r.styleLabel = "目标切换 / 扫转 · Target Switching";
                r.styleDesc = "识别到长按左键配合高频爆发转火特征（如 voxTS / controlTS / Pokeball，长按转火脉冲 " + holdBurstRate.ToString("0.0", CultureInfo.InvariantCulture) + " 次/秒），已精准区分于纯跟枪模式。";
            }
            else if (archetypeHint == "tracking" || (string.IsNullOrEmpty(archetypeHint) && (r.holdMoveRatio >= 0.45 || (medHold >= 240.0 && r.usefulShots < 120))))
            {
                r.styleKey = "tracking";
                r.styleLabel = "动态跟枪 · Tracking";
                r.styleDesc = "检测到连续匀速追踪轨迹，已自动切换为【动态跟枪专属六维评估】（平滑度、变向衔接、匀速控速、微抖抑制、握持松弛、续航稳定），不再套用静态点射标准。";
            }
            else if (r.holdMoveRatio >= 0.22 && r.usefulShots >= 15)
            {
                r.styleKey = "target_switching";
                r.styleLabel = "目标切换 / 扫转 · Target Switching";
                r.styleDesc = "检测到高频拉枪叠加短时持续追踪，重点评估快速转火、急停控枪与衔接稳定性。";
            }
            else if (archetypeHint == "static_clicking" || r.usefulShots >= 8)
            {
                r.styleKey = "static_clicking";
                r.styleLabel = "静态点射 / 定位甩枪 · Clicking";
                r.styleDesc = "检测到清晰的“甩枪 → 停稳 → 短按点射”节奏，重点评估弹道直度、防过冲与微调定准。";
            }
            else
            {
                r.styleKey = "mixed";
                r.styleLabel = "热身 / 混合轨迹";
                r.styleDesc = "点击次数偏少但包含连续移动，已综合评估移动平滑度与基础轨迹控制。";
            }

            bool isTrackingMode = r.styleKey == "tracking";
            r.pbModeLabel = isTrackingMode ? "动态跟枪专属六维 · 独立跟枪 PB 100% 基准" : "点击/切靶六维 · 独立点击 PB 100% 基准";

            var items = new List<ScoreItem>();
            double clickTwitchRate = r.tension != null ? r.tension.clickTwitchRate : 0.12;
            double microJitterRate = r.tension != null ? r.tension.microJitterRate : 0.06;
            double severeRate = r.usefulShots > 0 ? (double)r.severeOvershootShots / r.usefulShots : 0.0;
            double minorRate = r.usefulShots > 0 ? (double)r.minorCorrectShots / r.usefulShots : 0.0;

            if (isTrackingMode)
            {
                // === DEDICATED TRACKING 6-DIMENSION ENGINE (Zero static-clicking penalties!) ===
                int trRevs;
                double trCleanRev, trRunCv, trHalfDrift, trSpread;
                AnalyzeTrackingKinematics(timeline, out trRevs, out trCleanRev, out trRunCv, out trHalfDrift, out trSpread);
                r.trackingReversals = trRevs;
                r.trackingCleanRevPct = Math.Round(trCleanRev * 100.0, 1);
                r.trackingSpeedCvPct = Math.Round(trRunCv * 100.0, 1);
                r.trackingEnduranceDrift = trHalfDrift;

                // (T1) 跟枪平滑度
                int trSmooth = noData ? 0 : (int)Math.Round(Clamp(r.smoothnessIndex * 0.90 - r.spikeRate * 38.0, 34.0, 96.0));
                string trSmoothMetric = "平滑指数 " + r.smoothnessIndex.ToString("0.0", CultureInfo.InvariantCulture) + " · 尖峰 " + (r.spikeRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                string trSmoothSummary = trSmooth >= 80
                    ? "连续追踪速度曲线极其丝滑，几乎没有加速尖峰，具备高阶长 TTK 锁头跟枪手感。"
                    : (trSmooth >= 68
                        ? "整体跟枪平顺度扎实，中段偶有轻微速度阶梯，进一步放松握鼠力度即可突破更高上限。"
                        : "跟枪过程中存在明显“加速—急刹—再追”的顿挫感，建议降低手掌捏力并眼睛紧盯目标本体。");

                // (T2) 变向衔接
                int trStrafe = noData ? 0 : (int)Math.Round(Clamp(46.0 + trCleanRev * 46.0 - r.spikeRate * 25.0, 34.0, 95.0));
                string trStrafeMetric = trRevs + " 次变向 · " + (trCleanRev * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 流畅";
                string trStrafeSummary = trStrafe >= 80
                    ? "目标折返变向时的反拉衔接非常利落，既没有死停卡顿，也没有盲目甩飞。"
                    : (trStrafe >= 68
                        ? "大部分变向跟随可控，偶尔在高速折返瞬间出现轻微过甩或微顿，视觉提前预读目标减速能明显提升。"
                        : "目标变向时容易出现甩飞或短暂停滞，建议放缓跟枪心态、先看清目标新方向再顺势反拉。");

                // (T3) 匀速控速
                int trSpeed = noData ? 0 : (int)Math.Round(Clamp(95.0 - trRunCv * 62.0, 34.0, 95.0));
                string trSpeedMetric = "速度波动 CV " + (trRunCv * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                string trSpeedSummary = trSpeed >= 80
                    ? "匀速滑行控制非常稳健，能精准匹配目标移动速度，准星像磁铁一样贴合目标。"
                    : (trSpeed >= 68
                        ? "匀速控制良好，局部存在轻微快慢交替，多用前臂匀速平移减少手腕急扯可更稳。"
                        : "追踪速度忽快忽慢、反复追赶目标，建议练恒速移动靶建立前臂匀速肌肉记忆。");

                // (T4) 微抖抑制
                int trMicro = noData ? 0 : (int)Math.Round(Clamp(93.0 - microJitterRate * 175.0, 34.0, 95.0));
                string trMicroMetric = "微抖占比 " + (microJitterRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                string trMicroSummary = trMicro >= 80
                    ? "细微轨迹极其干净，长按跟枪时几乎没有高频指尖微颤，细节贴合度一流。"
                    : (trMicro >= 68
                        ? "微抖控制在可控范围，长按追踪中偶有细微高频颤动，略微减轻食指按压力度会更稳。"
                        : "长按左键追踪时存在较明显的高频微抖，往往是手指过度绷紧发力或灵敏度偏高导致。");

                // (T5) 握持松弛
                int tenIdx = r.tension != null ? r.tension.index : 35;
                string tenShort = (r.tension != null && !string.IsNullOrEmpty(r.tension.label)) ? r.tension.label.Split('·')[0].Trim() : "正常";
                int trTension = noData ? 0 : (int)Math.Round(Clamp(96.0 - tenIdx * 0.62, 34.0, 95.0));
                string trTensionMetric = "紧张度 " + tenIdx + " (" + tenShort + ")";
                string trTensionSummary = trTension >= 78
                    ? "手部全程保持极佳松弛度，鼠标滑动阻力低，能轻松做出细腻的跟枪微调。"
                    : (trTension >= 64
                        ? "整体握力适中，但在目标急变向时手指会短暂绷紧，注意停住瞬间主动卸力。"
                        : "长按跟枪时存在明显死捏鼠标/手掌发紧，导致垫面静摩擦飙升、容易突然卡顿丢准。");

                // (T6) 续航稳定
                int trEndur = noData ? 0 : (int)Math.Round(Clamp(89.0 - Math.Max(0.0, -trHalfDrift) * 2.6 - Math.Max(0.0, trSpread - 3.0) * 1.1, 36.0, 95.0));
                string trEndurMetric = trHalfDrift >= -1.0
                    ? ("全程稳健 (" + (trHalfDrift >= 0 ? "+" : "") + trHalfDrift.ToString("0.0", CultureInfo.InvariantCulture) + ")")
                    : ("后半程平滑 " + trHalfDrift.ToString("0.0", CultureInfo.InvariantCulture));
                string trEndurSummary = trEndur >= 80
                    ? "长时间连续跟枪依然稳如泰山，后半程平滑度没有疲劳下滑，前臂耐力出色。"
                    : (trEndur >= 66
                        ? "整体续航不错，多轮连续跟枪后略有起伏，每打 2~3 轮甩手腕放松 15 秒可保持巅峰。"
                        : "后半程出现明显平滑度下降或手部疲劳紧绷，建议缩短单次连续时长并增加轮间放松。");

                items.Add(new ScoreItem { key = "tr_smoothness", name = "跟枪平滑", subtitle = "速度顺滑度", score = trSmooth, metricLabel = "速度平滑度", metricValue = trSmoothMetric, summary = trSmoothSummary, weight = 0.24 });
                items.Add(new ScoreItem { key = "tr_strafe_react", name = "变向衔接", subtitle = "折返流畅度", score = trStrafe, metricLabel = "目标变向衔接", metricValue = trStrafeMetric, summary = trStrafeSummary, weight = 0.18 });
                items.Add(new ScoreItem { key = "tr_speed_control", name = "匀速控速", subtitle = "速度一致性", score = trSpeed, metricLabel = "匀速稳定性", metricValue = trSpeedMetric, summary = trSpeedSummary, weight = 0.16 });
                items.Add(new ScoreItem { key = "tr_micro_stability", name = "微抖抑制", subtitle = "指尖稳定度", score = trMicro, metricLabel = "高频微抖率", metricValue = trMicroMetric, summary = trMicroSummary, weight = 0.15 });
                items.Add(new ScoreItem { key = "tr_tension_ctrl", name = "握持松弛", subtitle = "抗绷紧能力", score = trTension, metricLabel = "手部松弛度", metricValue = trTensionMetric, summary = trTensionSummary, weight = 0.14 });
                items.Add(new ScoreItem { key = "tr_endurance", name = "续航稳定", subtitle = "后半程耐力", score = trEndur, metricLabel = "前后半程对比", metricValue = trEndurMetric, summary = trEndurSummary, weight = 0.13 });
            }
            else
            {
                // === CLICKING / TARGET-SWITCHING 6-DIMENSION ENGINE ===
                int straightScore;
                string straightMetric;
                string straightSummary;
                if (r.usefulShots >= 5)
                {
                    double raw = 44.0 + (medEff - 0.80) * 265.0 - curveRate * 18.0 - Math.Max(0.0, r.consistencyIqr - 0.06) * 45.0;
                    straightScore = (int)Math.Round(Clamp(raw, 28.0, 96.0));
                    straightMetric = (medEff * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
                    if (straightScore >= 82) straightSummary = "拉枪路径高度笔直，几乎没有多余弧线，具备高分段大臂与手腕方向协同。";
                    else if (straightScore >= 68) straightSummary = "整体拉枪线路较直，偶发轻度弧线绕路，进一步压缩低直度失误发即可持续刷新个人 100% 纪录。";
                    else straightSummary = "轨迹弯曲度偏高，存在明显弧线绕路，拉枪发力轨迹需要刻意拉直。";
                }
                else
                {
                    straightScore = noData ? 0 : 60;
                    straightMetric = "样本偏少";
                    straightSummary = "有效甩枪点击较少，建议完成一轮静态点射以获得高精度直度评分。";
                }

                int stopScore;
                string stopMetric;
                string stopSummary;
                if (r.usefulShots >= 5)
                {
                    double raw = 89.0 - revRate * 155.0 - severeRate * 120.0 - minorRate * 8.0;
                    stopScore = (int)Math.Round(Clamp(raw, 28.0, 96.0));
                    stopMetric = (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 明显过冲（含 " + (minorRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 正常二次定位）";
                    if (stopScore >= 80) stopSummary = "急停刹得非常干脆，大幅甩飞极少，偶尔的小幅二次定位属于正常人类微调。";
                    else if (stopScore >= 66) stopSummary = "大部分急停在可控区间，但仍有一定比例超过靶距 14% 的明显过冲，提早半拍减速即可拔高个人急停上限。";
                    else stopSummary = "明显/重度过冲比例偏高，初段甩枪惯性过大或接近目标时刹停偏晚。";
                }
                else
                {
                    stopScore = noData ? 0 : 62;
                    stopMetric = "样本偏少";
                    stopSummary = "需要更多带位移的点击样本来精确评估急停防过冲能力。";
                }

                int microScore;
                string microMetric;
                string microSummary;
                if (r.longShots >= 5)
                {
                    double medLate = r.medianLateRatio.HasValue ? r.medianLateRatio.Value : 0.08;
                    double raw = 90.0 - lateRate * 95.0 - clickTwitchRate * 68.0 - Math.Max(0.0, microJitterRate - 0.03) * 80.0 - Math.Max(0.0, medLate - 0.06) * 75.0;
                    microScore = (int)Math.Round(Clamp(raw, 30.0, 96.0));
                    microMetric = (lateRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 急点 · " + (clickTwitchRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 点按偏移";
                    if (microScore >= 82) microSummary = "点击前停得极稳，且按左键瞬间几乎不带偏鼠标，微调定准已达精英水准。";
                    else if (microScore >= 68) microSummary = "点击前停顿纪律较好，但按左键瞬间仍有轻微压抖或微调余量，练好独立食指轻点即可轻松刷新个人纪录。";
                    else microSummary = "末段急点或点击瞬间压抖较明显，存在尚未完全停稳便开火或按键带偏鼠标的问题。";
                }
                else
                {
                    microScore = noData ? 0 : 62;
                    microMetric = "样本偏少";
                    microSummary = "长距离定位样本偏少，建议进行中远距点射测试微调稳定性。";
                }

                int tempoScore;
                string tempoMetric;
                string tempoSummary;
                if (r.usefulShots >= 5)
                {
                    double speedPart = medDur <= 220.0 ? 90.0
                        : medDur <= 340.0 ? 90.0 - (medDur - 220.0) * 0.125
                        : 75.0 - (medDur - 340.0) * 0.105;
                    double cvPenalty = rhythmSamples >= 6 ? Math.Max(0.0, rhythmCv - 0.22) * 24.0 : 4.0;
                    tempoScore = (int)Math.Round(Clamp(speedPart - cvPenalty, 34.0, 95.0));
                    tempoMetric = medDur.ToString("0", CultureInfo.InvariantCulture) + " ms";
                    if (tempoScore >= 80) tempoSummary = "定位与开火节奏紧凑迅猛，出手果断且节拍均匀，具备很强的连续压制力。";
                    else if (tempoScore >= 65) tempoSummary = "节奏偏稳健扎实，初段大甩或确认阶段还有明显提速空间。";
                    else tempoSummary = "单次定位耗时偏长或节拍起伏较大，建议提升初段大甩速度并建立果断出手节奏。";
                }
                else
                {
                    tempoScore = noData ? 0 : 60;
                    tempoMetric = "—";
                    tempoSummary = "点击频率偏低，暂以连续移动节奏估算。";
                }

                double rawSmooth = noData ? 0.0 : (r.smoothnessIndex * 0.84 - r.spikeRate * 32.0);
                int smoothScore = noData ? 0 : (int)Math.Round(Clamp(rawSmooth, 30.0, 95.0));
                string smoothMetric = noData ? "—" : "平滑指数 " + smoothScore.ToString(CultureInfo.InvariantCulture);
                string smoothSummary;
                if (noData) smoothSummary = "暂无连续移动轨迹样本。";
                else if (smoothScore >= 82) smoothSummary = "连续拉动速度曲线极其顺滑，发力均匀如丝，具备高水准匀速控枪质感。";
                else if (smoothScore >= 68) smoothSummary = "速度控制整体平顺，中段偶有细微加速波动，进一步放松握力即可再破个人平滑上限。";
                else smoothSummary = "移动速度波动偏大，存在反复“加速—急刹—再追”的阶梯感，建议降低握鼠紧绷度。";

                int consistScore;
                string consistMetric;
                string consistSummary;
                if (r.usefulShots >= 8)
                {
                    double driftPenalty = Math.Max(0.0, -r.fatigueDriftPct) * 2.8;
                    double raw = 89.0 - r.consistencyIqr * 195.0 - driftPenalty;
                    consistScore = (int)Math.Round(Clamp(raw, 30.0, 95.0));
                    consistMetric = r.fatigueDriftPct >= -1.0
                        ? "稳定 (" + (r.fatigueDriftPct >= 0 ? "+" : "") + r.fatigueDriftPct.ToString("0.0", CultureInfo.InvariantCulture) + "%)"
                        : "后半程 " + r.fatigueDriftPct.ToString("0.0", CultureInfo.InvariantCulture) + "%";
                    if (consistScore >= 80) consistSummary = "全程发挥高度一致，动作复现性出色，后半程依然稳住肌肉记忆。";
                    else if (consistScore >= 66) consistSummary = "整体稳定性良好，偶有失常波动，减少离散发并保持手腕放松即可刷新稳定纪录。";
                    else consistSummary = "轨迹一致性偏低或后半程出现疲劳下滑，建议采用“短轮次 + 间歇放松”练法。";
                }
                else
                {
                    consistScore = noData ? 0 : 60;
                    consistMetric = "样本偏少";
                    consistSummary = "持续完成完整一轮训练（建议 ≥ 60 秒）可更准确评估肌肉记忆稳定性。";
                }

                double wStraight = 0.22, wStop = 0.22, wMicro = 0.18, wTempo = 0.15, wSmooth = 0.10, wConsist = 0.13;
                if (r.styleKey == "target_switching")
                {
                    wStraight = 0.20; wStop = 0.20; wMicro = 0.14; wTempo = 0.16; wSmooth = 0.18; wConsist = 0.12;
                }

                items.Add(new ScoreItem { key = "straightness", name = "路径直度", subtitle = "弹道效率", score = straightScore, metricLabel = "直度中位数", metricValue = straightMetric, summary = straightSummary, weight = wStraight });
                items.Add(new ScoreItem { key = "stopping", name = "急停控枪", subtitle = "防过冲能力", score = stopScore, metricLabel = "过冲回拉率", metricValue = stopMetric, summary = stopSummary, weight = wStop });
                items.Add(new ScoreItem { key = "micro", name = "微调定准", subtitle = "终段稳定性", score = microScore, metricLabel = "末段急点率", metricValue = microMetric, summary = microSummary, weight = wMicro });
                items.Add(new ScoreItem { key = "tempo", name = "甩枪节奏", subtitle = "定位与衔接", score = tempoScore, metricLabel = "移动到点击", metricValue = tempoMetric, summary = tempoSummary, weight = wTempo });
                items.Add(new ScoreItem { key = "smoothness", name = "跟枪平滑", subtitle = "匀速控制", score = smoothScore, metricLabel = "速度平滑度", metricValue = smoothMetric, summary = smoothSummary, weight = wSmooth });
                items.Add(new ScoreItem { key = "consistency", name = "动作稳定", subtitle = "肌肉记忆", score = consistScore, metricLabel = "全程稳定性", metricValue = consistMetric, summary = consistSummary, weight = wConsist });
            }

            // Apply Mode-Isolated Personal-Best 100% Relative Scoring & Ratchet!
            // Tracking sessions ONLY compare against Tracking PB; Clicking sessions ONLY compare against Clicking PB!
            bool hasPrevPb = prevPb != null && (isTrackingMode
                ? (prevPb.trSmoothness > 0 && prevPb.trStrafeReact > 0 && prevPb.trSpeedControl > 0)
                : (prevPb.straightness > 0 && prevPb.stopping > 0 && prevPb.micro > 0));
            r.pbIsFirstSession = !hasPrevPb;
            r.pbSessionsCount = hasPrevPb
                ? ((isTrackingMode ? prevPb.trackingSessionsCount : prevPb.sessionsCount) + 1)
                : 1;
            int newRecords = 0;

            var updatedPb = new PersonalBestRadar
            {
                straightness = prevPb != null ? prevPb.straightness : 0,
                stopping = prevPb != null ? prevPb.stopping : 0,
                micro = prevPb != null ? prevPb.micro : 0,
                tempo = prevPb != null ? prevPb.tempo : 0,
                smoothness = prevPb != null ? prevPb.smoothness : 0,
                consistency = prevPb != null ? prevPb.consistency : 0,
                sessionsCount = prevPb != null ? prevPb.sessionsCount : 0,
                trSmoothness = prevPb != null ? prevPb.trSmoothness : 0,
                trStrafeReact = prevPb != null ? prevPb.trStrafeReact : 0,
                trSpeedControl = prevPb != null ? prevPb.trSpeedControl : 0,
                trMicroStability = prevPb != null ? prevPb.trMicroStability : 0,
                trTensionCtrl = prevPb != null ? prevPb.trTensionCtrl : 0,
                trEndurance = prevPb != null ? prevPb.trEndurance : 0,
                trackingSessionsCount = prevPb != null ? prevPb.trackingSessionsCount : 0,
                updatedAt = r.recordedAt
            };
            if (!noData)
            {
                if (isTrackingMode) updatedPb.trackingSessionsCount = r.pbSessionsCount;
                else updatedPb.sessionsCount = r.pbSessionsCount;
                if (!hasPrevPb)
                {
                    foreach (var it in items) SetPbField(updatedPb, it.key, it.score);
                }
            }

            foreach (var it in items)
            {
                if (noData)
                {
                    it.pbPct = 0;
                    it.pbDeltaText = "待采集";
                    continue;
                }
                if (!hasPrevPb)
                {
                    it.pbPct = 100;
                    it.isNewPb = false;
                    it.pbDeltaText = isTrackingMode ? "首次建档 · 跟枪 100% 基准" : "首次建档 · 点击 100% 基准";
                }
                else
                {
                    double refVal = GetPbField(prevPb, it.key);
                    if (refVal < 15.0) refVal = it.score;
                    int pctVal = (int)Math.Round(Clamp((it.score / refVal) * 100.0, 20.0, 180.0));
                    it.pbPct = pctVal;
                    if (pctVal > 100)
                    {
                        it.isNewPb = true;
                        it.pbDeltaText = "🔥 刷新个人纪录 (+" + (pctVal - 100) + "%) · 将成为下次 100% 基准";
                        newRecords++;
                        SetPbField(updatedPb, it.key, it.score);
                    }
                    else if (pctVal == 100)
                    {
                        it.isNewPb = false;
                        it.pbDeltaText = "持平个人巅峰 (100%)";
                    }
                    else
                    {
                        it.isNewPb = false;
                        it.pbDeltaText = "当前为个人最佳的 " + pctVal + "%（距巅峰 -" + (100 - pctVal) + "%）";
                    }
                }
            }
            r.pbNewRecordCount = newRecords;
            if (!noData) nextPb = updatedPb;

            r.scoreItems = items;

            double weighted = 0.0;
            foreach (var it in items) weighted += it.score * it.weight;
            r.overallScore = noData ? 0 : (int)Math.Round(Clamp(weighted, 0.0, 100.0));
            r.topPercentile = noData ? 0 : ComputeGlobalTopPercentile(r.overallScore);
            r.percentileLabel = noData ? "—" : ("前 " + r.topPercentile + "%");
            if (noData)
            {
                r.percentileSub = "完成一轮有效练习后即可估算你的全网玩家排位百分比";
            }
            else
            {
                int beatPct = 100 - r.topPercentile;
                string tierHint = r.topPercentile <= 10 ? "顶尖硬核水平"
                    : r.topPercentile <= 25 ? "高阶熟练水平"
                    : r.topPercentile <= 45 ? "中上稳健水平"
                    : r.topPercentile <= 68 ? "成长期进阶水平"
                    : "起步打基础阶段（提升空间非常大！）";
                r.percentileSub = "本次练习大约处于所有练枪玩家的「前 " + r.topPercentile + "%」水平（超越约 " + beatPct + "% 玩家 · " + tierHint + "，仅供参考）";
            }

            // 3. Build Coach Feedback: Trajectory Recognition -> Encouragement FIRST -> Problem Analysis -> Actionable Advice
            r.coach = BuildCoachNarrative(r, allClicks, items, revRate, lateRate, curveRate);

            // 4. Build Cause-Driven Strongly Targeted Recommended Scenarios + 20-Min Routine
            BuildTargetedDrillPlan(r, items, revRate, lateRate, curveRate, clickTwitchRate);
        }

        private static CoachFeedback BuildCoachNarrative(
            ReportData r,
            List<ClickTrace> allClicks,
            List<ScoreItem> items,
            double revRate,
            double lateRate,
            double curveRate)
        {
            var coach = new CoachFeedback
            {
                profileBadges = new List<string>(),
                encouragements = new List<CoachHighlight>(),
                issues = new List<CoachIssue>(),
                advice = new List<CoachAdvice>()
            };

            if (r.samples < 25)
            {
                coach.trajectorySummary = "本次记录期间暂未捕获到有效的前台游戏鼠标轨迹。请确认已进入 KovaaK’s 或 Aimlabs 的实际练枪场景（且游戏处于前台焦点）后再进行一轮 60 秒训练。";
                coach.encouragements.Add(new CoachHighlight
                {
                    title = "监控环境已就绪，迈出科学练枪第一步！",
                    badge = "准备就绪",
                    detail = "AimTrace 已经成功连通你的训练记录流程。只要开始练枪并完成一轮，系统就会自动拆解你的每一发弹道，帮你精准定位进步空间。"
                });
                coach.advice.Add(new CoachAdvice
                {
                    step = "01",
                    title = "录制第一轮基准测试",
                    detail = "打开 KovaaK’s 的 1wall6targets small 或 Aimlabs 的 Sixshot Ultimate，专注打完 1 轮（60 秒），退出游戏即可自动弹出完整复盘报告。",
                    cue = "固定 DPI 与灵敏度，保持和平时实战一致的握鼠姿势。"
                });
                coach.nextSessionGoal = "完成 1 轮 60 秒静态点射或跟枪训练，建立你的个人基准能力档案。";
                return coach;
            }

            // A. Trajectory Recognition Summary
            double sec = r.durationMs / 1000.0;
            string effStr = r.medianEfficiency.HasValue ? (r.medianEfficiency.Value * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%" : "—";
            string durStr = r.medianDurationMs.HasValue ? r.medianDurationMs.Value.ToString("0", CultureInfo.InvariantCulture) + " ms" : "—";
            string holdStr = r.medianHoldMs.HasValue ? r.medianHoldMs.Value.ToString("0", CultureInfo.InvariantCulture) + " ms" : "—";

            coach.profileBadges.Add(r.styleLabel);
            coach.profileBadges.Add("全网约 " + r.percentileLabel + " 水平");
            if (r.pbNewRecordCount > 0) coach.profileBadges.Add("刷新 " + r.pbNewRecordCount + " 项个人纪录");
            if (r.usefulShots >= 8) coach.profileBadges.Add(r.usefulShots + " 次有效定位");
            if (r.holdMoveRatio >= 0.35) coach.profileBadges.Add("长按追踪占比 " + Math.Round(r.holdMoveRatio * 100) + "%");
            else if (r.medianHoldMs.HasValue) coach.profileBadges.Add("平均点击时长 " + holdStr);

            if (r.styleKey == "tracking")
            {
                coach.trajectorySummary = "识别到你的本轮轨迹属于【动态跟枪 Tracking】模式（共录制 " + sec.ToString("0.0", CultureInfo.InvariantCulture) + " 秒，长按左键移动占比 " +
                    Math.Round(r.holdMoveRatio * 100) + "%）。你的连续移动平滑指数达到 " + r.smoothnessIndex.ToString("0.0", CultureInfo.InvariantCulture) +
                    "，整体更侧重持续追踪目标时的匀速发力与变向衔接。";
            }
            else if (r.styleKey == "target_switching")
            {
                coach.trajectorySummary = "识别到你的本轮轨迹属于【目标切换 Target Switching】模式（共录制 " + sec.ToString("0.0", CultureInfo.InvariantCulture) + " 秒，" +
                    r.usefulShots + " 次有效拉枪，长按追踪占比 " + Math.Round(r.holdMoveRatio * 100) + "%）。你在高速转火与短时跟枪之间不断切换，路径直度中位数为 " + effStr + "，单次定位耗时中位数 " + durStr + "。";
            }
            else
            {
                int cleanShots = allClicks.Count(c => c.tagType == "good");
                coach.trajectorySummary = "识别到你的本轮轨迹以【静态点射 / 定位甩枪】为主：全程录制 " + sec.ToString("0.0", CultureInfo.InvariantCulture) + " 秒，捕获 " +
                    r.clicks + " 次点击（其中 " + r.usefulShots + " 次有效甩枪，平均按键时长 " + holdStr + "）。整体路径直度中位数达到 " + effStr +
                    "，定位到开火中位数 " + durStr + "，共有 " + cleanShots + " 发打出了非常干净的「利落直击」弹道！";
            }

            // B. ENCOURAGEMENT FIRST (先给予鼓励 — Pick top 2-3 highest scoring dimensions!)
            var rankedBest = items.OrderByDescending(x => x.score).ToList();
            foreach (var best in rankedBest.Take(3))
            {
                if (best.score < 64 && coach.encouragements.Count >= 1) break;
                coach.encouragements.Add(CreateEncouragement(best, r, allClicks));
            }
            if (coach.encouragements.Count == 0)
            {
                coach.encouragements.Add(new CoachHighlight
                {
                    title = "坚持高强度刻意练习，你已经在突破瓶颈的路上！",
                    badge = "扎实起步",
                    detail = "本轮完整记录了 " + r.samples.ToString("N0", CultureInfo.InvariantCulture) + " 条原生鼠标轨迹数据。能主动复盘轨迹的玩家进步速度通常比盲目刷分快 2~3 倍，你的手感基础已经打下，接下来只要逐个拆解细节就会肉眼可见地涨分！"
                });
            }

            // C. PROBLEM ANALYSIS (再分析问题 — Focus on lowest 1-3 dimensions & link real example shots!)
            var rankedWeak = items.OrderBy(x => x.score).ToList();
            foreach (var weak in rankedWeak)
            {
                if (coach.issues.Count >= 3) break;
                if (weak.score >= 86 && coach.issues.Count >= 1) break;
                var issue = CreateIssue(weak, r, allClicks, revRate, lateRate, curveRate);
                if (issue != null) coach.issues.Add(issue);
            }

            if (coach.issues.Count == 0)
            {
                coach.issues.Add(new CoachIssue
                {
                    title = "基础动作已经非常扎实，可向更高难度进阶",
                    severity = "low",
                    metric = "六维均衡 · 全网" + r.percentileLabel,
                    detail = "本轮各项轨迹指标都没有明显硬伤！如果想突破下一个段位，可以尝试缩小目标体积或刻意提高 10% 的出手速度，逼出极限状态下的细微瑕疵再针对性打磨。",
                    exampleShots = allClicks.Where(c => c.efficiency.HasValue).OrderBy(c => c.efficiency.Value).Take(3).Select(c => c.number).ToList()
                });
            }

            // D. ACTIONABLE TRAINING ADVICE (再给出练枪建议 — Specific, concrete, ordered steps)
            var topWeakKeys = rankedWeak.Take(3).Select(x => x.key).ToList();
            int stepNo = 1;
            foreach (var key in topWeakKeys)
            {
                if (stepNo > 3) break;
                coach.advice.Add(CreateAdviceFor(key, stepNo, r, revRate, lateRate));
                stepNo++;
            }
            // Add universal tension & review habit tip as step 4
            coach.advice.Add(new CoachAdvice
            {
                step = "0" + stepNo,
                title = "保持手部松弛感，每 3 轮回看一次回放",
                detail = "很多过冲和抖动并不是准度不够，而是手掌/手腕捏鼠标太死导致微调阻力骤增。每打完 2~3 轮甩甩手腕放松 20 秒，并在下方轨迹回放器里对照你的「利落直击」与「问题轨迹」，强化正确的发力记忆。",
                cue = "口诀：大臂/前臂负责快，手指/手腕负责准，握鼠力度保持在 4~5 分轻握。"
            });

            // Measurable Next-Session Goal
            string weakestKey = rankedWeak[0].key;
            if (r.styleKey == "tracking")
            {
                if (weakestKey == "tr_strafe_react")
                    coach.nextSessionGoal = "下一轮跟枪目标：紧盯目标减速征兆再顺势反拉，把目标变向流畅衔接率推高至 " + Math.Min(95, (int)Math.Round(r.trackingCleanRevPct + 6.0)) + "% 以上！";
                else if (weakestKey == "tr_speed_control")
                    coach.nextSessionGoal = "下一轮跟枪目标：用前臂匀速滑行替代手腕急扯，把追踪速度波动 CV 压低到 " + Math.Max(14, (int)Math.Round(r.trackingSpeedCvPct * 0.85)) + "% 以内！";
                else if (weakestKey == "tr_micro_stability")
                    coach.nextSessionGoal = "下一轮跟枪目标：减轻食指按住左键的下压力，把高频微抖压低 30%，冲击个人跟枪 100%+ 新纪录！";
                else if (weakestKey == "tr_tension_ctrl")
                    coach.nextSessionGoal = "下一轮跟枪目标：大变向后立刻主动松指卸力，把手部紧张度压低到 35 以下保持丝滑跟枪！";
                else if (weakestKey == "tr_endurance")
                    coach.nextSessionGoal = "下一轮跟枪目标：每打 2 轮甩手腕放松 15 秒，让后半程平滑度持平甚至超越前半程！";
                else
                    coach.nextSessionGoal = "下一轮跟枪目标：保持轻握松弛，持续拉高连续追踪平滑指数，刷新跟枪六维个人 100% 基准！";
            }
            else if (weakestKey == "stopping")
            {
                int targetRev = Math.Max(5, (int)Math.Round(revRate * 100.0 * 0.65));
                coach.nextSessionGoal = "下一轮目标：保持当前直度优势，刻意提前半拍减速，把过冲回拉率从 " +
                    (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 压低到 " + targetRev + "% 以内！";
            }
            else if (weakestKey == "straightness")
            {
                int targetEff = Math.Min(93, (int)Math.Round((r.medianEfficiency ?? 0.80) * 100.0 + 4.0));
                coach.nextSessionGoal = "下一轮目标：放慢初段拉枪 10%，专注走两点间最短直线，把路径直度中位数拉升至 " + targetEff + "% 以上！";
            }
            else if (weakestKey == "micro")
            {
                int targetLate = Math.Max(4, (int)Math.Round(lateRate * 100.0 * 0.6));
                coach.nextSessionGoal = "下一轮目标：严格执行“停稳确认 → 再点左键”，把末段 50ms 急点比例降到 " + targetLate + "% 以下！";
            }
            else if (weakestKey == "tempo")
            {
                int targetMs = Math.Max(260, (int)Math.Round((r.medianDurationMs ?? 420.0) - 45.0));
                coach.nextSessionGoal = "下一轮目标：在稳住命中率的前提下果断加速初段大甩，把定位到开火中位数推进到 " + targetMs + " ms 左右！";
            }
            else if (weakestKey == "smoothness")
            {
                int targetSmooth = Math.Min(92, (int)Math.Round(r.smoothnessIndex + 7.0));
                coach.nextSessionGoal = "下一轮目标：放松握鼠力度，练习恒速跟枪，将速度平滑指数提升到 " + targetSmooth + " 以上！";
            }
            else
            {
                coach.nextSessionGoal = "下一轮目标：稳住前后半程节奏一致性，避免后半程手部僵硬，冲击六维刷新更多 100%+ 个人纪录！";
            }

            return coach;
        }

        private static CoachHighlight CreateEncouragement(ScoreItem item, ReportData r, List<ClickTrace> allClicks)
        {
            string pbTag = item.isNewPb ? ("刷新个人纪录 " + item.pbPct + "%") : ("个人最佳 " + item.pbPct + "%");
            if (item.key == "tr_smoothness")
            {
                return new CoachHighlight
                {
                    title = "连续跟枪丝滑流畅，速度控制极有质感！",
                    badge = "跟枪平滑 · " + pbTag,
                    detail = "本轮实测 " + item.metricValue + "，说明你在持续追踪移动目标时几乎没有阶梯状抖动，手腕与前臂的协同滑动非常顺滑，长 TTK 对枪极具压制力！"
                };
            }
            if (item.key == "tr_strafe_react")
            {
                return new CoachHighlight
                {
                    title = "目标变向反拉干脆流畅，反应衔接在线！",
                    badge = "变向衔接 · " + pbTag,
                    detail = "在 " + item.metricValue + " 的高频变向追踪中，你反拉时很少出现僵直卡顿或乱甩，说明眼睛读目标和手部换向的同步率很高！"
                };
            }
            if (item.key == "tr_speed_control")
            {
                return new CoachHighlight
                {
                    title = "匀速锁靶非常扎实，准星贴合度出色！",
                    badge = "匀速控速 · " + pbTag,
                    detail = "本轮 " + item.metricValue + "，说明你的准星能够稳定贴合目标速度匀速滑行，而不是忽快忽慢地盲目追赶。"
                };
            }
            if (item.key == "tr_micro_stability")
            {
                return new CoachHighlight
                {
                    title = "长按微抖控制极干净，指尖稳度拉满！",
                    badge = "微抖抑制 · " + pbTag,
                    detail = "本轮 " + item.metricValue + "，在持续按住左键的高压追踪中依然保持了很低的指尖高频微颤，极有利于细小目标的锁头跟枪。"
                };
            }
            if (item.key == "tr_tension_ctrl")
            {
                return new CoachHighlight
                {
                    title = "全程握鼠松弛自然，抗绷紧能力一流！",
                    badge = "握持松弛 · " + pbTag,
                    detail = "本轮 " + item.metricValue + "，手掌与手指没有出现死捏鼠标导致卡垫的现象，鼠标在垫面上始终保持低阻顺滑状态！"
                };
            }
            if (item.key == "tr_endurance")
            {
                return new CoachHighlight
                {
                    title = "多轮连续跟枪耐力稳健，后半程不掉线！",
                    badge = "续航稳定 · " + pbTag,
                    detail = "本轮 " + item.metricValue + "，长时间高强度跟枪后依然稳住了手部发力质量，肌肉耐力与专注度非常可靠！"
                };
            }
            if (item.key == "straightness")
            {
                return new CoachHighlight
                {
                    title = "弹道笔直干净，拉枪方向感很扎实！",
                    badge = "路径直度 · " + pbTag,
                    detail = "你的路径直度中位数达到 " + item.metricValue + "，说明你从起点到目标的发力路径很干净，很少出现无意义的画弧绕路。这是高水平拉枪最核心的底子，继续保持！"
                };
            }
            if (item.key == "micro")
            {
                return new CoachHighlight
                {
                    title = "急停开火冷静克制，微调纪律性在线！",
                    badge = "微调定准 · " + pbTag,
                    detail = "本轮微调实测 " + item.metricValue + "，说明你在点击前有很强的“确认再开火”意识，而不是盲目边甩边点。这个好习惯能极大提高你的实战爆头稳定性！"
                };
            }
            if (item.key == "stopping")
            {
                return new CoachHighlight
                {
                    title = "急停刹得住，大幅过冲控制得非常稳！",
                    badge = "急停控枪 · " + pbTag,
                    detail = "本轮急停表现 " + item.metricValue + "，大幅甩飞极少，说明你对当前灵敏度和鼠标垫阻尼的距离感非常敏锐。"
                };
            }
            if (item.key == "tempo")
            {
                return new CoachHighlight
                {
                    title = "出手果断利落，节奏衔接很流畅！",
                    badge = "甩枪节奏 · " + pbTag,
                    detail = "移动到点击中位数仅 " + item.metricValue + "，整体拉枪爆发力和开火节奏非常紧凑，具备很强的对枪先手能力！"
                };
            }
            if (item.key == "smoothness")
            {
                return new CoachHighlight
                {
                    title = "拉动丝滑稳定，速度控制很有质感！",
                    badge = "跟枪平滑 · " + pbTag,
                    detail = "你的连续移动平滑度表现亮眼（相对个人最佳 " + item.pbPct + "%），说明手腕和前臂的发力过渡非常协调，打跟枪和架枪会非常有优势。"
                };
            }
            return new CoachHighlight
            {
                title = "全程输出很稳，肌肉记忆在线！",
                badge = "动作稳定 · " + pbTag,
                detail = "整轮训练的轨迹一致性达到个人最佳的 " + item.pbPct + "%（" + item.metricValue + "），前后半程手感保持得很连贯！"
            };
        }

        private static CoachIssue CreateIssue(ScoreItem item, ReportData r, List<ClickTrace> allClicks, double revRate, double lateRate, double curveRate)
        {
            string sev = item.score < 68 ? "high" : (item.score < 82 ? "medium" : "low");

            if (item.key == "tr_smoothness")
            {
                return new CoachIssue
                {
                    title = "连续追踪存在速度阶梯，跟枪平滑度还有拔高空间",
                    severity = sev,
                    metric = item.metricValue,
                    detail = "连续移动片段中存在细微“加速—停顿—再追”波动。多是因为眼睛紧盯准星而非目标，或手掌压垫偏重产生静摩擦粘滞。",
                    exampleShots = new List<int>()
                };
            }
            if (item.key == "tr_strafe_react")
            {
                return new CoachIssue
                {
                    title = "目标高频变向瞬间存在轻微过甩或衔接微顿",
                    severity = sev,
                    metric = item.metricValue,
                    detail = "当移动小球突然折返时，惯性会让手腕稍微甩过头或短暂停顿半拍。练好“看清目标减速→先卸力再顺势反拉”能立竿见影提高命中率。",
                    exampleShots = new List<int>()
                };
            }
            if (item.key == "tr_speed_control")
            {
                return new CoachIssue
                {
                    title = "跟枪匀速一致性有波动，局部出现快慢交替",
                    severity = sev,
                    metric = item.metricValue,
                    detail = "部分长弧跟枪时鼠标速度起伏偏大，常见于手腕行程快到极限时突然加速补救。尝试用前臂承担中大角度平移，手腕只做柔和衔接。",
                    exampleShots = new List<int>()
                };
            }
            if (item.key == "tr_micro_stability")
            {
                return new CoachIssue
                {
                    title = "长按跟枪时存在高频指尖微抖，影响细小目标贴合",
                    severity = sev,
                    metric = item.metricValue,
                    detail = "持续按住左键发力会连带引起侧指紧张微颤，在 Controlsphere 这类细小球上会导致准星反复抖出目标边缘。试着减轻食指按压力度。",
                    exampleShots = new List<int>()
                };
            }
            if (item.key == "tr_tension_ctrl")
            {
                return new CoachIssue
                {
                    title = "跟枪高压阶段手指偏紧绷，增大了鼠标垫阻力",
                    severity = sev,
                    metric = item.metricValue,
                    detail = "大脑越想稳住准星、手指反而越容易死夹鼠标，导致微调发粘甚至突然弹飞。刻意在每次目标平滑移动阶段把握力松回 2~3 分轻握。",
                    exampleShots = new List<int>()
                };
            }
            if (item.key == "tr_endurance")
            {
                return new CoachIssue
                {
                    title = "长时间连续跟枪后半程出现轻微疲劳下滑",
                    severity = sev,
                    metric = item.metricValue,
                    detail = "后半程速度平滑度较前半程有所回落，说明前臂与握鼠肌群出现疲劳累积。每打 2~3 轮强制松手甩腕 15 秒能明显稳住后半程分数。",
                    exampleShots = new List<int>()
                };
            }

            if (item.key == "stopping")
            {
                var ex = allClicks.Where(c => c.reverse.HasValue && c.reverseRatio.HasValue && c.reverse.Value >= 22.0 && c.reverseRatio.Value >= 0.14)
                    .OrderByDescending(c => c.reverse.Value).Take(5).Select(c => c.number).ToList();
                return new CoachIssue
                {
                    title = "部分拉枪出现「大幅过冲 → 明显回拽」（已排除正常二次微调）",
                    severity = sev,
                    metric = r.reverseShots + " / " + r.usefulShots + " 次明显过冲 (" + (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%)",
                    detail = "已排除正常的轻微二次定位（<14% 靶距不计入问题），但本轮仍有 " + r.reverseShots + " 次轨迹大幅冲过目标 14% 以上再往回拽（其中重度甩飞 " + r.severeOvershootShots + " 次）。这通常是初段发力过猛或接近目标时减速偏晚所致，压低这类大幅过冲能明显涨分。",
                    exampleShots = ex
                };
            }
            if (item.key == "straightness")
            {
                var ex = allClicks.Where(c => c.efficiency.HasValue && c.efficiency.Value < 0.84)
                    .OrderBy(c => c.efficiency.Value).Take(5).Select(c => c.number).ToList();
                return new CoachIssue
                {
                    title = "轨迹存在弧线偏移，拉枪路径不够直",
                    severity = sev,
                    metric = "直度中位数 " + item.metricValue + " · " + r.curvedShots + " 次偏弯",
                    detail = "部分长距离定位走成了弧线或 S 型折线，这会拉长到达目标的时间并增加微调难度。常见原因是过度依赖单一手腕支点画圆弧，或者眼睛还没完全锁定下一个目标就提前启动了手部。",
                    exampleShots = ex
                };
            }
            if (item.key == "micro")
            {
                var ex = allClicks.Where(c => c.path >= 25.0 && c.last50 >= c.path * 0.20)
                    .OrderByDescending(c => c.last50 / Math.Max(1.0, c.path)).Take(5).Select(c => c.number).ToList();
                return new CoachIssue
                {
                    title = "点击前 50ms 仍在高速移动（边甩边点）",
                    severity = sev,
                    metric = r.lateShots + " / " + r.longShots + " 次末段急点 (" + (lateRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%)",
                    detail = "有相当比例的长距离拉枪把 20% 以上的路程留在了点击前 50 毫秒，属于“还没停稳就急着开火”。虽然偶尔能蒙中，但极易导致实战中空枪连失。",
                    exampleShots = ex
                };
            }
            if (item.key == "tempo")
            {
                var ex = allClicks.Where(c => c.efficiency.HasValue).OrderByDescending(c => c.durationMs).Take(4).Select(c => c.number).ToList();
                return new CoachIssue
                {
                    title = "单次定位耗时偏长，初段启动或确认略犹豫",
                    severity = sev,
                    metric = "移动到点击中位数 " + item.metricValue,
                    detail = "你的准度控制不错，但从开始移动到最终点下的平均时间偏慢。常见情况是：初段大甩太保守（全程慢速挪动），或者到了目标附近反复确认不敢果断开火。",
                    exampleShots = ex
                };
            }
            if (item.key == "smoothness")
            {
                return new CoachIssue
                {
                    title = "连续移动存在速度尖峰，跟枪顺滑度有提升空间",
                    severity = sev,
                    metric = "平滑度 " + item.score + " 分 · 尖峰占比 " + (r.spikeRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%",
                    detail = "在连续移动片段中检测到速度起伏和“加速—急刹—再追”的阶梯感。这往往源于手指捏鼠标过紧导致静摩擦阻力增大，或眼睛在追着准星看而非死死盯住目标。",
                    exampleShots = new List<int>()
                };
            }
            if (item.key == "consistency")
            {
                return new CoachIssue
                {
                    title = "整轮动作一致性有波动" + (r.fatigueDriftPct < -2.0 ? "（后半程略显疲劳）" : ""),
                    severity = sev,
                    metric = "离散度 IQR " + (r.consistencyIqr * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% · " + item.metricValue,
                    detail = "部分点击发挥极佳，但穿插着明显走形的失误发。如果后半程直度下降，说明手部肌群开始发紧或注意力分散，建议每轮之间留出短暂的放松间隔。",
                    exampleShots = allClicks.Where(c => c.efficiency.HasValue).OrderBy(c => c.efficiency.Value).Take(4).Select(c => c.number).ToList()
                };
            }
            return null;
        }

        private static CoachAdvice CreateAdviceFor(string key, int stepNo, ReportData r, double revRate, double lateRate)
        {
            string step = "0" + stepNo;
            if (key == "tr_strafe_react")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "练「视觉预读 → 柔和反拉」消除变向过甩",
                    detail = "不要去猜目标什么时候变向！死死盯住目标本体轮廓，看到它真的转向后再顺势平稳反拉；切忌用爆发甩枪的方式去硬追近身变向球。",
                    cue = "口诀：不预判、只跟随，看到变向先松指再顺势换向。"
                };
            }
            if (key == "tr_speed_control")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "用前臂匀速平移接管大弧度跟枪",
                    detail = "把前臂重心轻轻搭在桌面上，遇到长时间单向移动时让前臂像滑轨一样匀速推进，把最宝贵的手腕行程留给细微修正和突发变向。",
                    cue = "口诀：前臂负责匀速主航道，手腕和指尖只管贴边微修。"
                };
            }
            if (key == "tr_micro_stability" || key == "tr_tension_ctrl")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "解耦「按住左键」与「侧指夹持力」",
                    detail = "长按左键追踪时最容易食指一用力、拇指和小指跟着死夹。刻意把侧指松到刚好稳住鼠标的 3 分轻握，只靠食指自然搭压微动，让鼠标在垫面上像冰块一样轻滑。",
                    cue = "口诀：左键轻搭不砸死，变向刹那刚绷一下立刻松回轻握。"
                };
            }
            if (key == "tr_endurance")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "采用「2~3 轮 + 15 秒主动甩腕」的耐力节奏",
                    detail = "高强度长 TTK 跟枪极易让前臂屈肌持续充血发僵。每打完 2~3 轮就把手彻底离开鼠标抖一抖、深呼一口气，能把第 8~10 轮的手感保持得跟巅峰轮一样稳。",
                    cue = "口诀：高质量短爆发胜过硬撑死磕，保持松弛才能刷破个人纪录。"
                };
            }
            if (key == "tr_smoothness")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "眼睛盯死目标边缘 + 零压力恒速滑行",
                    detail = "练跟枪时千万别盯着准星，而是把视觉焦点锁在小球边缘的运动矢量上；调低握力 30%，追求连贯不断层的丝滑追踪线。",
                    cue = "口诀：只看球不看准星，把鼠标当画笔匀速描过目标。"
                };
            }
            if (key == "stopping")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "练「故意欠冲 5%」的两段式急停（BardOZ 练法）",
                    detail = "刻意把每一次拉枪拆成两段：① 第一段大甩故意停在目标前 90%~95% 的位置（宁可差一点点，也绝不甩过头）；② 第二段用手指/手腕极轻地补齐最后一点微调并立刻点射。坚持练 3 天，过冲回拉会大幅消失！",
                    cue = "心理暗示：宁可短一毫米再轻推，也不要甩过头再往回拽。"
                };
            }
            if (key == "straightness")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "用「Pokeball 模式」强制拉直初段弹道",
                    detail = "进入静态场景后，先用眼睛死锁下一个目标，再让手臂沿直线平滑推过去；如果是中远距离目标，让前臂/大臂一起带动，不要死钉着手腕画扇形圆弧。",
                    cue = "心理暗示：眼先到、手再动，两点之间只走一条笔直的线。"
                };
            }
            if (key == "micro")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "执行「确认静止 → 点击」的 100ms 定准纪律",
                    detail = "前 5 分钟先不要看分数！强制自己在每一发准星完全贴合目标并静止一瞬间后再按左键，把“稳准”刻进肌肉记忆，等命中率稳定在 92% 以上再逐步加速。",
                    cue = "心理暗示：不确认绝不开枪，宁慢 50ms 也要一发带走。"
                };
            }
            if (key == "tempo")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "分离加速：初段大甩提速 20%，微调保持冷静",
                    detail = "你不需要把整个过程都变慌乱，而是把「初段大甩」的爆发速度提起来！用“快拉 + 轻停 + 果断点”的节拍感去打，就像跟着节拍器一样，拉到目标附近立刻微调开火、不再反复犹豫。",
                    cue = "心理暗示：第一段要像鞭子一样快，第二段像绣花一样轻，确认即刻开火。"
                };
            }
            if (key == "smoothness")
            {
                return new CoachAdvice
                {
                    step = step,
                    title = "眼睛盯死目标本体 + 轻握匀速跟枪",
                    detail = "练跟枪时千万别盯着自己的准星看，而是盯住目标边缘的移动速度；把握鼠力度降低 30%，用整个前臂平稳滑动，尽量避免手腕一顿一顿地“抖着追”。",
                    cue = "心理暗示：只看目标不看准星，像用画笔匀速描线一样拖动鼠标。"
                };
            }
            return new CoachAdvice
            {
                step = step,
                title = "建立固定热身节拍，消除动作随机波动",
                detail = "每次练枪前先打 2 轮低压力热身找回距离感，确保桌面高度、手臂支点位置与平时一致；每打 3 轮放松握鼠手 15 秒，防止后半程肌肉发紧导致轨迹变形。",
                cue = "心理暗示：每一发用同样的发力模板，追求 100% 可复制的手感。"
            };
        }

        private static void BuildTargetedDrillPlan(
            ReportData r,
            List<ScoreItem> items,
            double revRate,
            double lateRate,
            double curveRate,
            double clickTwitchRate)
        {
            var scoreMap = new Dictionary<string, ScoreItem>();
            foreach (var it in items) scoreMap[it.key] = it;

            // Dedicated Tracking-Mode Targeted Drill Plan (100% authentic Long-TTK Tracking drills!)
            if (r.styleKey == "tracking")
            {
                var trCands = new List<Tuple<double, string, DrillRecommendation>>();
                var itSm = scoreMap["tr_smoothness"];
                var itSt = scoreMap["tr_strafe_react"];
                var itSp = scoreMap["tr_speed_control"];
                var itMi = scoreMap["tr_micro_stability"];
                var itTe = scoreMap["tr_tension_ctrl"];
                var itEn = scoreMap["tr_endurance"];

                trCands.Add(Tuple.Create((88.0 - itMi.score) + (r.tension != null ? r.tension.microJitterRate * 90.0 : 0.0), "tr_precise_orb", new DrillRecommendation
                {
                    focusKey = "tr_micro_stability",
                    focusTag = "微抖抑制 → 练超小精准控球靶",
                    targetType = "长 TTK 细小精准控球靶（Control Tracking）",
                    diagnosisChain = "检测到长按跟枪微抖占比 " + (r.tension != null ? (r.tension.microJitterRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) : "5.0") + "%（相对跟枪 PB " + itMi.pbPct + "%）→ 必须练「细小控制跟枪球（Controlsphere / PreciseOrb）」，强迫指尖在极小容错内平滑贴合！",
                    kovaaksName = "Controlsphere / PreciseOrb Voltaic",
                    aimlabsName = "VT Controlsphere / PreciseTrack",
                    category = "长 TTK 精准控球 · Control Tracking",
                    difficulty = "强针对性",
                    duration = "6 分钟（6 轮）",
                    ttkTag = "适合长 TTK 玩家（细腻精准跟枪 · Apex/OW2）",
                    valorantSens800 = "800 × 0.38 ~ 0.62",
                    apexSens800 = "800 × 1.20 ~ 1.98",
                    cm360Range = "26 ~ 43 cm/360°",
                    reason = "超小移动球会放大每一次指尖颤动，是最快打磨微调平滑度与轻握贴合感的黄金场景。",
                    method = "把食指按左键的力度放轻一半，拇指和小指只用 3 分轻握，眼睛锁死小球中心匀速贴合。"
                }));

                trCands.Add(Tuple.Create((88.0 - itSt.score) + (100.0 - r.trackingCleanRevPct) * 0.6, "tr_reactive_strafe", new DrillRecommendation
                {
                    focusKey = "tr_strafe_react",
                    focusTag = "变向衔接 → 练高频反应变向靶",
                    targetType = "长 TTK 急停变向反应靶（Reactive Tracking）",
                    diagnosisChain = "检测到本轮 " + r.trackingReversals + " 次变向中流畅衔接率为 " + r.trackingCleanRevPct.ToString("0.0", CultureInfo.InvariantCulture) + "%（相对跟枪 PB " + itSt.pbPct + "%）→ 必须练「高频不规则变向靶（Air / Ground Plaza）」，专治变向僵直与盲目过甩！",
                    kovaaksName = "Air Angelic 4 Voltaic Easy / Ground Plaza Voltaic Easy",
                    aimlabsName = "VT Air / VT Ground Plaza",
                    category = "长 TTK 反应变向 · Reactive Tracking",
                    difficulty = "强针对性",
                    duration = "6 分钟（6 轮）",
                    ttkTag = "适合长 TTK 玩家（急变向反应跟枪 · Apex/OW2）",
                    valorantSens800 = "800 × 0.44 ~ 0.72",
                    apexSens800 = "800 × 1.40 ~ 2.30",
                    cm360Range = "22 ~ 37 cm/360°",
                    reason = "目标频繁急停折返，能逼出“绝不预判、看清真变向再平滑反拉”的顶级反应神经链路。",
                    method = "忍住提前预判的冲动！目标往哪走手就跟到哪，变向瞬间先卸力再顺势反拉。"
                }));

                trCands.Add(Tuple.Create((88.0 - itSp.score) + r.trackingSpeedCvPct * 0.5, "tr_centering", new DrillRecommendation
                {
                    focusKey = "tr_speed_control",
                    focusTag = "匀速控速 → 练恒速大角度滑行靶",
                    targetType = "长 TTK 恒速平滑移动靶（Smoothness）",
                    diagnosisChain = "检测到连续追踪速度波动 CV " + r.trackingSpeedCvPct.ToString("0.0", CultureInfo.InvariantCulture) + "%（相对跟枪 PB " + itSp.pbPct + "%）→ 必须练「恒速无急停大角度靶（Centering / Smoothbot）」，彻底消除快慢交替的阶梯感！",
                    kovaaksName = "Centering II 180 no strafes / Smoothbot Voltaic Easy",
                    aimlabsName = "Smoothsphere / VT Smoothbot",
                    category = "长 TTK 恒速平滑 · Pure Smoothness",
                    difficulty = "强针对性",
                    duration = "5 分钟（5 轮）",
                    ttkTag = "适合长 TTK 玩家（前臂匀速滑行 · Apex/OW2）",
                    valorantSens800 = "800 × 0.40 ~ 0.66",
                    apexSens800 = "800 × 1.28 ~ 2.10",
                    cm360Range = "25 ~ 41 cm/360°",
                    reason = "剥离了突发变向干扰，让你 100% 专注把前臂平移速度磨成一条完美的水平直线。",
                    method = "用前臂带动整条手臂平滑划过桌面，不要把手腕拧死到极限再突然跳步重置。"
                }));

                trCands.Add(Tuple.Create((88.0 - itTe.score) + (88.0 - itEn.score) * 0.5 + (88.0 - itSm.score) * 0.4, "tr_wrist_relax", new DrillRecommendation
                {
                    focusKey = "tr_tension_ctrl",
                    focusTag = "握持松弛与续航 → 练低压力长弧跟枪",
                    targetType = "低压力柔和弧线长跟枪靶（Tension Control）",
                    diagnosisChain = "检测到手部松弛度 " + itTe.pbPct + "% PB、续航稳定 " + itEn.pbPct + "% PB → 必须用「柔和弧线长跟枪（Smooth Your Wrist / PGTI）」刻意练 3 分轻握与全程耐力不发紧！",
                    kovaaksName = "Smooth Your Wrist / PGTI Voltaic Easy",
                    aimlabsName = "VT PGTI / Smoothbot Precision",
                    category = "松弛与续航 · Tension & Endurance",
                    difficulty = "强针对性",
                    duration = "5 分钟（5 轮）",
                    ttkTag = "适合长 TTK 玩家（抗紧绷/立体抛物线跟枪）",
                    valorantSens800 = "800 × 0.38 ~ 0.64",
                    apexSens800 = "800 × 1.22 ~ 2.04",
                    cm360Range = "25 ~ 42 cm/360°",
                    reason = "平滑抛物线需要上下左右立体柔和过渡，只要手掌一绷紧就会立刻脱靶，最适合练“松弛感”。",
                    method = "每打 2 轮松开鼠标甩腕 15 秒，刻意体验鼠标在垫面上几乎零阻力的轻盈滑行感。"
                }));

                var chosenTr = trCands.OrderByDescending(x => x.Item1).Take(4).Select(x => x.Item3).ToList();
                r.recommendedDrills = chosenTr;

                r.routinePlan = new List<RoutineStep>
                {
                    new RoutineStep { phase = "阶段 1 · 轻握恒速激活", minutes = "4 分钟", kovaaks = "Centering I 180 no strafes", aimlabs = "Smoothsphere", focus = "彻底松开拇指与小指，用 3 分轻握找回前臂匀速滑动手感。" },
                    new RoutineStep { phase = "阶段 2 · 跟枪头号短板攻坚", minutes = "7 分钟", kovaaks = chosenTr[0].kovaaksName, aimlabs = chosenTr[0].aimlabsName, focus = "专攻【" + chosenTr[0].focusTag + "】：" + chosenTr[0].method },
                    new RoutineStep { phase = "阶段 3 · 变向与微调补强", minutes = "6 分钟", kovaaks = chosenTr[1].kovaaksName, aimlabs = chosenTr[1].aimlabsName, focus = "专攻【" + chosenTr[1].focusTag + "】：" + chosenTr[1].method },
                    new RoutineStep { phase = "阶段 4 · 冲击跟枪 100%+ 新纪录", minutes = "3 分钟", kovaaks = chosenTr[2].kovaaksName, aimlabs = chosenTr[2].aimlabsName, focus = "每轮间隔放松 15 秒，完成后点 AimTrace 即时报告看跟枪六维是否刷新 100%+ 个人纪录！" }
                };
                return;
            }

            // Diagnose concrete, ranked root causes for Clicking / Switching (cause -> specific target archetype!)
            var candidates = new List<Tuple<double, string, DrillRecommendation>>();
            double medDur = r.medianDurationMs.HasValue ? r.medianDurationMs.Value : 380.0;
            double medEff = r.medianEfficiency.HasValue ? r.medianEfficiency.Value : 0.90;

            // Cause 1: 平滑跟枪不够 / 速度尖峰 -> 强针对性：长 TTK 恒速移动靶
            var itSmooth = scoreMap["smoothness"];
            double pSmooth = (84.0 - itSmooth.score) + (r.styleKey == "tracking" ? 18.0 : 0.0) + r.spikeRate * 80.0;
            candidates.Add(Tuple.Create(pSmooth, "smooth_tracking", new DrillRecommendation
            {
                focusKey = "smoothness",
                focusTag = "平滑跟枪不足 → 练长 TTK 移动靶",
                targetType = "长 TTK 恒速移动靶（持续追踪）",
                diagnosisChain = "检测到连续移动平滑度为 " + itSmooth.pbPct + "%（相对个人最佳）/ 平滑指数 " + itSmooth.score + "，存在加速-急刹波动 → 必须通过「长血条恒速移动靶」强迫前臂持续匀速滑行，消除手腕阶梯式抖动。",
                kovaaksName = "Smoothbot Voltaic Easy / Centering II 180 no strafes",
                aimlabsName = "Smoothsphere / VT Smoothbot",
                category = "长 TTK 移动靶 · Smooth Tracking",
                difficulty = "强针对性",
                duration = "6 分钟（6 轮）",
                ttkTag = "适合长 TTK 玩家（持续跟枪 · Apex/OW2）",
                valorantSens800 = "800 × 0.41 ~ 0.68",
                apexSens800 = "800 × 1.30 ~ 2.16",
                cm360Range = "24 ~ 40 cm/360°",
                reason = "长血条移动靶不靠单发蒙中，能最直接地把“手部发紧、一顿一顿追目标”的问题练平。",
                method = "降低握鼠力度 30%，眼睛死盯目标移动边缘而不是准星，用前臂像画笔一样匀速跟住目标。"
            }));

            // Cause 2: 动作稳定性不够 / 后半程波动 -> 强针对性：纯静态固定靶固化肌肉记忆
            var itConsist = scoreMap["consistency"];
            double pConsist = (84.0 - itConsist.score) + Math.Max(0.0, -r.fatigueDriftPct) * 3.0 + Math.Max(0.0, r.consistencyIqr - 0.08) * 90.0;
            candidates.Add(Tuple.Create(pConsist, "static_stability", new DrillRecommendation
            {
                focusKey = "consistency",
                focusTag = "稳定性不足 → 练纯静态固定靶",
                targetType = "纯静态固定靶（固化肌肉记忆）",
                diagnosisChain = "检测到动作稳定性为个人最佳的 " + itConsist.pbPct + "%（离散度 IQR " + (r.consistencyIqr * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%，" + itConsist.metricValue + "）→ 必须回到「纯静态固定靶」剥离目标移动干扰，用固定节拍反复打磨可复制的发力模板。",
                kovaaksName = "1wall6targets small / 1w4ts Voltaic",
                aimlabsName = "Sixshot Ultimate / VT 1w4ts",
                category = "纯静态靶 · Static Stability",
                difficulty = "强针对性",
                duration = "6 分钟（6 轮）",
                ttkTag = "适合短 TTK 玩家（静态稳健基石 · 瓦/CS2）",
                valorantSens800 = "800 × 0.28 ~ 0.47",
                apexSens800 = "800 × 0.90 ~ 1.48",
                cm360Range = "35 ~ 58 cm/360°",
                reason = "靶子完全静止，能把你的注意力 100% 集中在「每一发用相同速度、相同松弛度走直线」上，最适合修复波动与后半程掉状态。",
                method = "不追求极限抢分，把命中率稳在 93%+，每打 2 轮松开鼠标甩手腕 15 秒，追求后半程比前半程更稳。"
            }));

            // Cause 3: 甩枪偏慢 / 启动犹豫 -> 强针对性：随机闪烁/突发出现小球（限时消失靶）
            var itTempo = scoreMap["tempo"];
            double pTempo = (84.0 - itTempo.score) + Math.Max(0.0, medDur - 360.0) * 0.08;
            candidates.Add(Tuple.Create(pTempo, "reflex_flick", new DrillRecommendation
            {
                focusKey = "tempo",
                focusTag = "甩枪爆发偏慢 → 练闪烁突发小球",
                targetType = "随机闪烁出现小球（限时消失甩枪靶）",
                diagnosisChain = "检测到单次移动到点击中位数 " + Math.Round(medDur) + " ms（相对个人最佳 " + itTempo.pbPct + "%），初段启动或确认偏保守 → 必须练「随机闪烁、极短时间消失的小球」，逼出瞬间甩枪爆发与果断开火反射！",
                kovaaksName = "Reflex Flick - Fair / Reflex Micro++ Flick",
                aimlabsName = "Microflex / Spidershot Speed",
                category = "闪烁突发靶 · Reflex Flick",
                difficulty = "强针对性",
                duration = "5 分钟（5 轮）",
                ttkTag = "适合短~中 TTK 玩家（瞬间爆发甩枪）",
                valorantSens800 = "800 × 0.36 ~ 0.58",
                apexSens800 = "800 × 1.15 ~ 1.86",
                cm360Range = "28 ~ 45 cm/360°",
                reason = "普通静态靶容易养成“慢吞吞挪过去再瞄半天”的惰性，闪烁限时消失的小球会强迫你在 300ms 内完成识别→大甩→开火。",
                method = "看到小球闪现的第一瞬间大臂/手腕果断弹出，初段提速 20%，一贴合就开火绝不犹豫。"
            }));

            // Cause 4: 点击瞬时压抖 / 按键带偏 -> 强针对性：极小像素头静态点射靶
            var itMicro = scoreMap["micro"];
            if (clickTwitchRate >= 0.16)
            {
                double pTwitch = (85.0 - itMicro.score) + clickTwitchRate * 75.0;
                candidates.Add(Tuple.Create(pTwitch, "click_precision", new DrillRecommendation
                {
                    focusKey = "micro",
                    focusTag = "点按瞬时偏移 → 练极小像素头点射",
                    targetType = "超小像素头静态点射靶（点击稳态）",
                    diagnosisChain = "检测到按下左键前后 28ms 内有 " + (clickTwitchRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 的点击存在瞬时压抖偏移 → 必须练「超小像素头静态靶」，只要食指用力砸键带偏 2 像素就会空枪，专治开火抖鼠！",
                    kovaaksName = "1wall6targets extra small / VT Floating Heads 400%",
                    aimlabsName = "Microshot Precision / Sixshot Ultimate",
                    category = "超小精准靶 · Click Stability",
                    difficulty = "强针对性",
                    duration = "5~6 分钟（5 轮）",
                    ttkTag = "适合短 TTK 玩家（极致微调爆头 · 瓦/CS2）",
                    valorantSens800 = "800 × 0.28 ~ 0.43",
                    apexSens800 = "800 × 0.90 ~ 1.37",
                    cm360Range = "38 ~ 58 cm/360°",
                    reason = "超小靶位对“按下左键瞬间鼠标绝对不动”要求极高，是最快剥离「食指点击发力」与「手掌握鼠张力」的专项练法。",
                    method = "刻意把拇指和无名指松到 30% 轻握，准星停在小球中心后只用食指指肚轻轻点下，感受鼠标纹丝不动。"
                }));
            }

            // Cause 5: 末段 50ms 急点 / 边甩边点 -> 强针对性：移动中小球确认点射（Pasu）
            if (lateRate >= 0.06)
            {
                double pLate = 20.0 + lateRate * 180.0;
                candidates.Add(Tuple.Create(pLate, "dynamic_confirm", new DrillRecommendation
                {
                    focusKey = "micro",
                    focusTag = "边甩边点 → 练移动中小球确认点射",
                    targetType = "移动小球动态点射靶（视觉确认开火）",
                    diagnosisChain = "检测到 " + (lateRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 的长距离拉枪在点击前 50ms 仍在高速移动 → 必须练「移动小球动态点射（Pasu）」，无法靠蒙点命中，强迫眼睛确认贴合再开火！",
                    kovaaksName = "1wall5targets_pasu Reload / Pasu Voltaic Easy",
                    aimlabsName = "VT Pasu / Pentakill",
                    category = "动态确认靶 · Dynamic Clicking",
                    difficulty = "强针对性",
                    duration = "5 分钟（5 轮）",
                    ttkTag = "适合中~短 TTK 玩家（动态确认点射）",
                    valorantSens800 = "800 × 0.34 ~ 0.54",
                    apexSens800 = "800 × 1.08 ~ 1.73",
                    cm360Range = "30 ~ 48 cm/360°",
                    reason = "移动小球会严厉惩罚“盲甩提前开火”，逼出「短跟半拍 → 视觉确认重合 → 点击」的顶级点射习惯。",
                    method = "绝不追着球乱点！先轻跟目标轨迹 50ms 确认准星在球内再轻点，命中率压在 80%+。"
                }));
            }

            // Cause 6: 明显过冲 / 重度甩飞 -> 强针对性：Pokeball 急停防过冲靶
            var itStop = scoreMap["stopping"];
            double pStop = (83.0 - itStop.score) + revRate * 140.0;
            candidates.Add(Tuple.Create(pStop, "pokeball_stop", new DrillRecommendation
            {
                focusKey = "stopping",
                focusTag = "大幅过冲回拉 → 练 Pokeball 急停靶",
                targetType = "Pokeball 急停防过冲靶（碰靶即爆）",
                diagnosisChain = "检测到超过靶距 14% 的明显过冲占 " + (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%（重度甩飞 " + r.severeOvershootShots + " 次）→ 必须练「Pokeball 急停小球」，长按左键滑过即爆但甩飞会明显拖慢节奏，专练提前半拍刹车！",
                kovaaksName = "Pokeball Frenzy Auto Small / Pokeball 1w4ts",
                aimlabsName = "Sixshot Ultimate（欠冲练法） / VT 1w4ts",
                category = "急停防过冲 · Pokeball Stopping",
                difficulty = "强针对性",
                duration = "6 分钟（6 轮）",
                ttkTag = "适合短 TTK 玩家（爆发急停 · 瓦/CS2）",
                valorantSens800 = "800 × 0.30 ~ 0.47",
                apexSens800 = "800 × 0.94 ~ 1.48",
                cm360Range = "35 ~ 55 cm/360°",
                reason = "Pokeball 模式去掉了点击时机干扰，让你把 100% 精力用来练「大甩在目标前 95% 柔和刹停，绝不大幅甩飞」。",
                method = "全程练“宁短一毫米再轻推，绝不甩过头再往回拽”，允许正常的微小二次微调，彻底消灭重度过冲。"
            }));

            // Cause 7: 拉枪画弧 / 直线度偏低 -> 强针对性：宽幅多点直线静态靶
            var itStraight = scoreMap["straightness"];
            double pStraight = (82.0 - itStraight.score) + curveRate * 70.0;
            candidates.Add(Tuple.Create(pStraight, "wide_straight", new DrillRecommendation
            {
                focusKey = "straightness",
                focusTag = "拉枪偏弧 → 练宽幅直线静态靶",
                targetType = "宽幅大间距水平/斜向静态靶",
                diagnosisChain = "检测到路径直度中位数 " + (medEff * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%（弧线偏移 " + r.curvedShots + " 次）→ 必须练「宽幅大间距静态靶（ww3t/ww4t）」，把单纯手腕画圆弧的毛病暴露出来并用前臂拉直！",
                kovaaksName = "ww3t Voltaic / ww4t Voltaic",
                aimlabsName = "VT ww3t / Gridshot Precision",
                category = "宽幅直线靶 · Wide-Wall Straight",
                difficulty = "强针对性",
                duration = "5~6 分钟（5 轮）",
                ttkTag = "适合短~中 TTK 玩家（大角度直线拉枪）",
                valorantSens800 = "800 × 0.34 ~ 0.54",
                apexSens800 = "800 × 1.08 ~ 1.73",
                cm360Range = "30 ~ 48 cm/360°",
                reason = "超宽水平分布能强制大臂与前臂共同平移，是最快拉直弹道、消除“香蕉弧线”的经典场景。",
                method = "眼睛先锁定下一靶位再起手，让前臂沿桌面水平直线推过去，不要把腕骨死钉在一点上硬甩扇形。"
            }));

            // Pick top 4 highest-priority genuine prescriptions (no duplicate focus tags)
            var chosen = new List<DrillRecommendation>();
            var usedIds = new HashSet<string>();
            foreach (var c in candidates.OrderByDescending(x => x.Item1))
            {
                if (chosen.Count >= 4) break;
                if (usedIds.Contains(c.Item2)) continue;
                usedIds.Add(c.Item2);
                chosen.Add(c.Item3);
            }
            r.recommendedDrills = chosen;

            // Build personalized 20-minute routine directly matching the top 3 diagnosed prescriptions!
            var routine = new List<RoutineStep>();
            var w1 = chosen[0];
            var w2 = chosen.Count > 1 ? chosen[1] : chosen[0];
            var w3 = chosen.Count > 2 ? chosen[2] : chosen[0];

            routine.Add(new RoutineStep
            {
                phase = "阶段 1 · 轻握激活热身",
                minutes = "4 分钟",
                kovaaks = "Centering I 180 no strafes",
                aimlabs = "Smoothsphere / VT Centering",
                focus = "放松手腕与前臂，激活匀速滑动手感，不做极限拉枪。"
            });
            routine.Add(new RoutineStep
            {
                phase = "阶段 2 · 头号痛点专项攻坚",
                minutes = "8 分钟",
                kovaaks = w1.kovaaksName,
                aimlabs = w1.aimlabsName,
                focus = "专攻【" + w1.focusTag + "】：" + w1.method
            });
            routine.Add(new RoutineStep
            {
                phase = "阶段 3 · 次要短板精准补强",
                minutes = "5 分钟",
                kovaaks = w2.kovaaksName,
                aimlabs = w2.aimlabsName,
                focus = "专攻【" + w2.focusTag + "】：" + w2.method
            });
            routine.Add(new RoutineStep
            {
                phase = "阶段 4 · 巩固并冲击新 100% 基准",
                minutes = "3 分钟",
                kovaaks = w3.kovaaksName,
                aimlabs = w3.aimlabsName,
                focus = "用实战节奏打完最后 3 轮，退出游戏用 AimTrace 看六维雷达是否突破 100% 个人纪录！"
            });
            r.routinePlan = routine;
        }

        private static double GetPbField(PersonalBestRadar pb, string key)
        {
            if (pb == null) return 0;
            if (key == "straightness") return pb.straightness;
            if (key == "stopping") return pb.stopping;
            if (key == "micro") return pb.micro;
            if (key == "tempo") return pb.tempo;
            if (key == "smoothness") return pb.smoothness;
            if (key == "consistency") return pb.consistency;
            if (key == "tr_smoothness") return pb.trSmoothness;
            if (key == "tr_strafe_react") return pb.trStrafeReact;
            if (key == "tr_speed_control") return pb.trSpeedControl;
            if (key == "tr_micro_stability") return pb.trMicroStability;
            if (key == "tr_tension_ctrl") return pb.trTensionCtrl;
            if (key == "tr_endurance") return pb.trEndurance;
            return 0;
        }

        private static void SetPbField(PersonalBestRadar pb, string key, double val)
        {
            if (pb == null) return;
            if (key == "straightness") pb.straightness = val;
            else if (key == "stopping") pb.stopping = val;
            else if (key == "micro") pb.micro = val;
            else if (key == "tempo") pb.tempo = val;
            else if (key == "smoothness") pb.smoothness = val;
            else if (key == "consistency") pb.consistency = val;
            else if (key == "tr_smoothness") pb.trSmoothness = val;
            else if (key == "tr_strafe_react") pb.trStrafeReact = val;
            else if (key == "tr_speed_control") pb.trSpeedControl = val;
            else if (key == "tr_micro_stability") pb.trMicroStability = val;
            else if (key == "tr_tension_ctrl") pb.trTensionCtrl = val;
            else if (key == "tr_endurance") pb.trEndurance = val;
        }

        // Smooth realistic mapping from composite mechanical quality (25..95) -> Global Top X% (1%..92%, lower = better)
        // Beginners (raw 40..50) -> Top 72%..84%; Average (55..65) -> Top 42%..64%; Solid (68..75) -> Top 20%..36%; Elite (82+) -> Top 3%..12%
        public static int ComputeGlobalTopPercentile(int rawComposite)
        {
            if (rawComposite <= 0) return 0;
            double pct;
            if (rawComposite >= 88) pct = 1.0 + (95.0 - Math.Min(95.0, rawComposite)) * 0.45;
            else if (rawComposite >= 78) pct = 5.0 + (88.0 - rawComposite) * 1.1;
            else if (rawComposite >= 68) pct = 16.0 + (78.0 - rawComposite) * 1.9;
            else if (rawComposite >= 56) pct = 35.0 + (68.0 - rawComposite) * 2.3;
            else if (rawComposite >= 42) pct = 63.0 + (56.0 - rawComposite) * 1.65;
            else pct = 86.0 + (42.0 - Math.Max(26.0, rawComposite)) * 0.5;
            return (int)Math.Round(Clamp(pct, 1.0, 95.0));
        }

        private static TensionAnalysis AnalyzeHandTension(List<Sample> samples, ReportData r, List<ClickTrace> allClicks, long maxTimeUs, double dpiScale)
        {
            var res = new TensionAnalysis
            {
                signals = new List<TensionSignal>(),
                relaxationTips = new List<string>(),
                segmentTension = new int[10]
            };

            if (samples.Count < 40 || maxTimeUs <= 0)
            {
                res.index = 0;
                res.level = "relaxed";
                res.label = "待采集样本";
                res.verdict = "本轮有效轨迹样本不足，完成一轮 60 秒练枪后即可精准评估手部紧张度与是否绷紧过度。";
                return res;
            }

            // 1. Sample-level Micro-Jitter (DPI-normalized to 800-DPI physical scale!) & 10-segment tension tracking
            int finePairs = 0;
            int jitterFlips = 0;
            int firstHalfFine = 0, firstHalfFlips = 0;
            int secondHalfFine = 0, secondHalfFlips = 0;
            int[] segFine = new int[10];
            int[] segFlips = new int[10];
            int[] segClickTotal = new int[10];
            int[] segClickTwitch = new int[10];

            long midUs = maxTimeUs / 2;

            // 2. Click-Impact Twitch (DPI-normalized physical displacement within 0..+28ms after left_down)
            int evaluatedClicks = 0;
            int twitchClicks = 0;

            for (int i = 1; i < samples.Count; i++)
            {
                Sample prev = samples[i - 1];
                Sample cur = samples[i];
                long dt = cur.TimeUs - prev.TimeUs;
                int seg = (int)Math.Min(9, Math.Max(0, (cur.TimeUs * 10) / Math.Max(1L, maxTimeUs)));

                if (dt > 0 && dt <= 35000 && prev.HasMotion && cur.HasMotion)
                {
                    double dPrev = Length(prev.X * dpiScale, prev.Y * dpiScale);
                    double dCur = Length(cur.X * dpiScale, cur.Y * dpiScale);
                    // Fine micro-control range normalized to physical distance (~0.03..0.28 mm per poll)
                    if (dPrev >= 0.8 && dPrev <= 9.0 && dCur >= 0.8 && dCur <= 9.0)
                    {
                        finePairs++;
                        segFine[seg]++;
                        bool flip = (prev.X != 0 && cur.X != 0 && ((prev.X > 0 && cur.X < 0) || (prev.X < 0 && cur.X > 0)))
                                 || (prev.Y != 0 && cur.Y != 0 && ((prev.Y > 0 && cur.Y < 0) || (prev.Y < 0 && cur.Y > 0)));
                        if (flip)
                        {
                            jitterFlips++;
                            segFlips[seg]++;
                        }
                        if (cur.TimeUs < midUs)
                        {
                            firstHalfFine++;
                            if (flip) firstHalfFlips++;
                        }
                        else
                        {
                            secondHalfFine++;
                            if (flip) secondHalfFlips++;
                        }
                    }
                }

                if (cur.Down)
                {
                    evaluatedClicks++;
                    segClickTotal[seg]++;
                    double postDisp = 0.0;
                    for (int j = i; j < samples.Count; j++)
                    {
                        if (samples[j].TimeUs - cur.TimeUs > 28000) break;
                        postDisp += Length(samples[j].X * dpiScale, samples[j].Y * dpiScale);
                    }
                    double preDisp = 0.0;
                    for (int j = i - 1; j >= 0; j--)
                    {
                        if (cur.TimeUs - samples[j].TimeUs > 35000) break;
                        preDisp += Length(samples[j].X * dpiScale, samples[j].Y * dpiScale);
                    }
                    if (postDisp >= 6.0 && (preDisp <= 18.0 || postDisp > preDisp * 0.95))
                    {
                        twitchClicks++;
                        segClickTwitch[seg]++;
                    }
                }
            }

            double microJitterRate = finePairs >= 20 ? (double)jitterFlips / finePairs : 0.06;
            double clickTwitchRate = evaluatedClicks >= 5 ? (double)twitchClicks / evaluatedClicks : 0.08;
            double stiffBrakeRate = r.usefulShots >= 5 ? (double)r.reverseShots / r.usefulShots : 0.10;
            double stictionRate = r.spikeRate;

            double jitter1 = firstHalfFine >= 15 ? (double)firstHalfFlips / firstHalfFine : microJitterRate;
            double jitter2 = secondHalfFine >= 15 ? (double)secondHalfFlips / secondHalfFine : microJitterRate;
            double jitterCreepPct = (jitter2 - jitter1) * 100.0;
            double effDropPct = Math.Max(0.0, -r.fatigueDriftPct);
            double lateCreepPct = Math.Round(jitterCreepPct + effDropPct * 1.2, 1);

            bool isPureTrackTension = r.holdMoveRatio >= 0.45 && r.holdFlickBurstRate < 0.50;
            // Convert each signal to 0-100 Tension Intensity (0 = super relaxed, 100 = death grip)
            int sJitter = (int)Math.Round(Clamp((microJitterRate - 0.06) * 280.0, 6.0, 98.0));
            int sTwitch = (int)Math.Round(Clamp((clickTwitchRate - 0.04) * 210.0, 5.0, 98.0));
            int sStiction = (int)Math.Round(Clamp(stictionRate * 420.0 + Math.Max(0.0, 88.0 - r.smoothnessIndex) * 1.1, 6.0, 98.0));
            int sBrake = isPureTrackTension
                ? sStiction
                : (int)Math.Round(Clamp(stiffBrakeRate * 240.0, 5.0, 98.0));
            int sCreep = (int)Math.Round(Clamp(22.0 + Math.Max(0.0, lateCreepPct) * 8.5, 8.0, 96.0));

            int overallTension = isPureTrackTension
                ? (int)Math.Round(Clamp(sJitter * 0.40 + sStiction * 0.34 + sCreep * 0.16 + sTwitch * 0.10, 5.0, 99.0))
                : (int)Math.Round(Clamp(sJitter * 0.28 + sTwitch * 0.24 + sBrake * 0.22 + sStiction * 0.14 + sCreep * 0.12, 5.0, 99.0));

            // 10-segment session tension curve
            for (int seg = 0; seg < 10; seg++)
            {
                double segJ = segFine[seg] >= 5 ? (double)segFlips[seg] / segFine[seg] : microJitterRate;
                double segT = segClickTotal[seg] >= 2 ? (double)segClickTwitch[seg] / segClickTotal[seg] : clickTwitchRate;
                int segVal = (int)Math.Round(Clamp(
                    Clamp((segJ - 0.05) * 260.0, 8.0, 96.0) * 0.55 +
                    Clamp((segT - 0.03) * 200.0, 8.0, 96.0) * 0.45,
                    10.0, 96.0));
                res.segmentTension[seg] = segVal;
            }

            res.index = overallTension;
            res.microJitterRate = Math.Round(microJitterRate, 4);
            res.clickTwitchRate = Math.Round(clickTwitchRate, 4);
            res.stiffBrakeRate = Math.Round(stiffBrakeRate, 4);
            res.stictionRate = Math.Round(stictionRate, 4);
            res.lateCreepPct = lateCreepPct;

            if (overallTension <= 32)
            {
                res.level = "relaxed";
                res.label = "松弛流畅 · 手感极佳";
                res.isOverTense = false;
                res.verdict = "本轮练习你的手部整体非常放松！细微定位几乎没有对抗性抖动，点击瞬间也很干脆，没有出现死捏鼠标或过度绷紧的迹象，属于高分段最理想的发力状态。";
            }
            else if (overallTension <= 54)
            {
                res.level = "mild";
                res.label = "轻度专注紧绷 · 正常区间";
                res.isOverTense = false;
                res.verdict = "本轮没有严重的过度绷紧问题，属于正常的专注发力区间；不过在部分关键急停或点按瞬间能看到轻微的手部收紧痕迹，练习时提醒自己再放松 15% 握力，微调会更丝滑。";
            }
            else if (overallTension <= 74)
            {
                res.level = "high";
                res.label = "明显绷紧 · 建议降力放松";
                res.isOverTense = true;
                res.verdict = "检测到本轮练习存在【较明显的手部绷紧】！你可能在追求高分或急停时无意识加大了捏鼠标与下压鼠标垫的力度，已经引发了可见的微颤、点按压抖或僵硬回拉，这会直接锁死你的微调上限。";
            }
            else
            {
                res.level = "severe";
                res.label = "过度绷紧预警 · 死捏鼠标";
                res.isOverTense = true;
                res.verdict = "⚠️ 检测到明显的【手部过度绷紧 / 死捏鼠标】状态！高张力导致手腕与手指肌群相互较劲，不仅大幅降低控枪精度，长期这样练还容易引发手腕/小臂酸痛疲劳。强烈建议先暂停 2 分钟做手部拉伸，再以 40% 轻握力度重开！";
            }

            res.signals.Add(new TensionSignal
            {
                key = "jitter",
                name = "微调高频抖动",
                score = sJitter,
                valueText = (microJitterRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 反向微颤",
                status = sJitter <= 36 ? "good" : (sJitter <= 62 ? "warn" : "bad"),
                detail = sJitter <= 36
                    ? "细微定位时方向切换干净，手指与手腕没有发紧发抖。"
                    : "慢速微调时出现高频小幅反向抖动，通常是手指捏鼠标太用力导致拮抗肌发紧。"
            });
            res.signals.Add(new TensionSignal
            {
                key = "twitch",
                name = "点击瞬时压抖",
                score = sTwitch,
                valueText = (clickTwitchRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 点按偏移",
                status = sTwitch <= 36 ? "good" : (sTwitch <= 62 ? "warn" : "bad"),
                detail = sTwitch <= 36
                    ? "按左键瞬间鼠标非常稳，开火发力与移动控制分离得很好。"
                    : "按下左键前后 28ms 内出现明显位移跳动，说明食指砸键过重或整只手同步发力攥紧。"
            });
            res.signals.Add(new TensionSignal
            {
                key = "brake",
                name = "急停僵硬反弹",
                score = sBrake,
                valueText = (stiffBrakeRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 过冲回拉",
                status = sBrake <= 36 ? "good" : (sBrake <= 62 ? "warn" : "bad"),
                detail = sBrake <= 36
                    ? "减速缓冲柔和自然，急停时手臂和手腕没有硬邦邦的反弹。"
                    : "拉枪刹停偏硬偏晚，肌肉骤然锁死产生惯性过冲后再硬拽回来。"
            });
            res.signals.Add(new TensionSignal
            {
                key = "stiction",
                name = "下压粘滞卡顿",
                score = sStiction,
                valueText = (stictionRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% 速度尖峰",
                status = sStiction <= 36 ? "good" : (sStiction <= 62 ? "warn" : "bad"),
                detail = sStiction <= 36
                    ? "鼠标在垫子上滑动阻尼均匀，没有把手掌死压进鼠标垫。"
                    : "轨迹存在粘滞后突然窜动的尖峰，注意不要把掌根或手指往下压进鼠标垫里。"
            });
            res.signals.Add(new TensionSignal
            {
                key = "creep",
                name = "后半程紧绷累积",
                score = sCreep,
                valueText = (lateCreepPct >= 0 ? "+" : "") + lateCreepPct.ToString("0.0", CultureInfo.InvariantCulture) + "% 变化",
                status = sCreep <= 38 ? "good" : (sCreep <= 62 ? "warn" : "bad"),
                detail = sCreep <= 38
                    ? "前后半程松弛度保持一致，长时间练枪依然能稳住手部状态。"
                    : "随着轮次推进，后半程抖动增加或直度下降，说明专注久了手部开始不自觉发紧。"
            });

            // Tailored relaxation tips
            if (sTwitch > 42)
                res.relaxationTips.Add("【独立食指轻点】专门打 2 轮低速静态靶，刻意把拇指和无名指松开到“刚好不会掉鼠”的程度，只用食指指肚轻触点击，消除按左键时整只手一起攥紧的反射。");
            if (sJitter > 42)
                res.relaxationTips.Add("【30% 握力复位法】练枪前先把鼠标当鸡蛋一样轻拿 30 秒，感受小臂和虎口完全不鼓起的状态；每当觉得准星在抖，立刻松手张开五指 3 秒再重新轻握。");
            if (sBrake > 42)
                res.relaxationTips.Add("【呼吸节奏防僵硬】很多玩家打到高连击会无意识憋气导致全身发紧！保持均匀鼻吸口呼，拉枪到目标前提前呼气松肩，急停会瞬间变柔和。");
            if (sStiction > 40)
                res.relaxationTips.Add("【解除垂直下压力】检查是否因为想“稳住准星”而把鼠标往垫子里按。水平滑动时只需要轻贴表面，减少垂直压力能让微调启动顺滑一倍。");
            if (res.relaxationTips.Count < 3)
                res.relaxationTips.Add("【每 3 轮 15 秒松腕仪式】即使当前松弛度很好，也建议每打完 3 轮松开鼠标甩甩手腕、放松肩膀，防止隐性疲劳在不知不觉中积累成死捏习惯。");

            return res;
        }

        private static SensitivityAnalysis AnalyzeSensitivity(ReportData r, SensitivityProfile prof, List<SensHistoryEntry> history)
        {
            var p = prof ?? SensitivityDetector.AutoDetect(r.source);
            int dpi = p.dpi >= 100 ? p.dpi : 800;
            string scale = SensitivityDetector.NormalizeScale(p.scale);
            double sens = p.sens > 0 ? p.sens : 0.0;
            double cm360 = sens > 0 ? SensitivityDetector.ComputeCm360(dpi, sens, scale) : 0.0;
            double edpi = (sens > 0 && scale != "cm360") ? Math.Round(dpi * sens, 1) : 0.0;

            var sa = new SensitivityAnalysis
            {
                dpi = dpi,
                sens = Math.Round(sens, 4),
                scale = scale,
                detectedFrom = p.detectedFrom ?? "手动设置",
                kovaaksSens = Math.Round(p.kovaaksSens, 4),
                kovaaksScale = p.kovaaksScale ?? "valorant",
                aimlabsSens = Math.Round(p.aimlabsSens, 4),
                aimlabsScale = p.aimlabsScale ?? "valorant",
                aimlabsDpi = p.aimlabsDpi,
                currentCm360 = cm360,
                currentEdpi = edpi,
                reasons = new List<string>(),
                history = history ?? new List<SensHistoryEntry>()
            };

            if (cm360 <= 0) sa.bandLabel = "待填写 DPI 与灵敏度";
            else if (cm360 >= 48.0) sa.bandLabel = "低敏臂流 (" + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360°)";
            else if (cm360 >= 33.0) sa.bandLabel = "中低敏均衡 (" + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360°)";
            else if (cm360 >= 23.0) sa.bandLabel = "中高敏腕流 (" + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360°)";
            else sa.bandLabel = "高敏指腕 (" + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360°)";

            // Compute balanced, mode-aware, DPI-normalized bidirectional sensitivity advice (Lower / Keep / Higher)
            double revRate = r.usefulShots > 0 ? (double)r.reverseShots / r.usefulShots : 0.0;
            double sevRate = r.usefulShots > 0 ? (double)r.severeOvershootShots / r.usefulShots : 0.0;
            double medEff = r.medianEfficiency.HasValue ? r.medianEfficiency.Value : 0.88;
            double medDur = r.medianDurationMs.HasValue ? r.medianDurationMs.Value : 380.0;
            double jitterRate = r.tension != null ? r.tension.microJitterRate : 0.08;
            double twitchRate = r.tension != null ? r.tension.clickTwitchRate : 0.10;
            int tensionIdx = r.tension != null ? r.tension.index : 30;
            bool isTracking = r.styleKey == "tracking";

            double delta = 0.0;

            if (r.samples < 25)
            {
                sa.direction = "keep";
                sa.directionLabel = "待采集训练轨迹";
                sa.summary = "完成一轮练枪后，系统将结合 DPI 归一化后的真实物理过冲、微颤与定位节奏动态给出双向微调建议。";
                sa.reasons.Add("先完成一轮 60 秒静态点射或跟枪训练，即可生成个性化灵敏度分析。");
            }
            else if (isTracking)
            {
                // Dedicated Tracking Sensitivity Evaluation (NEVER uses static clicking overshoot!)
                if (jitterRate >= 0.14 || (r.smoothnessIndex < 68.0 && r.spikeRate >= 0.05))
                {
                    delta -= 4.5;
                    sa.reasons.Add("在 DPI " + dpi + " 物理归一化尺度下，跟枪微颤（" + (jitterRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%）或速度尖峰略偏高，小幅放慢灵敏度可提升细小球贴合容错。");
                }
                if (cm360 > 0 && cm360 < 20.0)
                {
                    delta -= 4.0;
                    sa.reasons.Add("当前 " + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 属于极高腕流敏度，中远距离控制跟枪容错偏小。");
                }

                // Symmetric Higher-Sens triggers for Tracking!
                if (jitterRate <= 0.105 && r.spikeRate <= 0.045)
                {
                    if (cm360 >= 50.0)
                    {
                        delta += 6.5;
                        sa.reasons.Add("你的微抖抑制非常干净（" + (jitterRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%），但当前 " + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 属于偏低臂流，打近身大角度变向跟枪容易手腕/手臂跟不上，建议尝试小幅提速。");
                    }
                    else if (cm360 >= 42.0 && r.trackingCleanRevPct < 78.0)
                    {
                        delta += 4.5;
                        sa.reasons.Add("当前跟枪稳度余量充足，但 " + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 下高频变向衔接偏沉（流畅率 " + r.trackingCleanRevPct.ToString("0.0", CultureInfo.InvariantCulture) + "%），可尝试小幅调高灵敏度释放变向反拉速度。");
                    }
                }
            }
            else
            {
                // Balanced Bidirectional Evaluation for Clicking & Target Switching (DPI-normalized!)
                // --- Downward signals (excessive physical overshoot / fine instability) ---
                if (revRate >= 0.22 || sevRate >= 0.08)
                {
                    delta -= 6.0;
                    sa.reasons.Add("按 DPI " + dpi + " 物理归一化后，大幅过冲回拉占 " + (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%（重度甩飞 " + (sevRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%），小幅降低灵敏度有助于把急停刹稳。");
                }
                else if (revRate >= 0.15)
                {
                    delta -= 3.5;
                    sa.reasons.Add("物理归一化后的明显过冲率偏高（" + (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%），可尝试微降 3%~5% 观察刹车是否更干脆。");
                }

                if (jitterRate >= 0.15 || (twitchRate >= 0.32 && tensionIdx >= 52))
                {
                    delta -= 3.5;
                    sa.reasons.Add("物理尺度下的慢速微颤（" + (jitterRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%）或点按压抖偏明显，适度拉长 cm/360° 能提升精细微调容错。");
                }

                // --- Symmetric Upward signals (strong control headroom + sluggish tempo / low cm360) ---
                if (revRate <= 0.10 && jitterRate <= 0.11)
                {
                    if (medDur >= 435.0)
                    {
                        delta += 6.5;
                        sa.reasons.Add("你的急停非常稳（明显过冲仅 " + (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%、微颤低），但单次定位偏慢（" + medDur.ToString("0", CultureInfo.InvariantCulture) + " ms），控枪余量充足，可小幅调高灵敏度加快拉枪与转火节奏！");
                    }
                    else if (medDur >= 375.0 && (cm360 >= 40.0 || cm360 == 0.0))
                    {
                        delta += 4.5;
                        sa.reasons.Add("急停与微调控制扎实（直度 " + (medEff * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%、过冲仅 " + (revRate * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%），节奏仍有提速空间（" + medDur.ToString("0", CultureInfo.InvariantCulture) + " ms），可尝试在适配区间上限小幅加快灵敏度。");
                    }
                    else if (cm360 >= 50.0 && medEff >= 0.90)
                    {
                        delta += 4.5;
                        sa.reasons.Add("当前 " + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 属于较低臂流且你的控枪极稳（直度 " + (medEff * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%），若实战大角度转火吃力，完全有余量小幅提速。");
                    }
                }

                // Symmetric physical cm/360 guardrails
                if (cm360 > 0 && cm360 < 19.0 && delta >= 0)
                {
                    delta -= 4.5;
                    sa.reasons.Add("当前 " + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 属于极高灵敏度区间，小幅降敏通常能显著提升长距离稳定度。");
                }
                else if (cm360 > 62.0 && delta <= 0)
                {
                    delta += 4.5;
                    sa.reasons.Add("当前 " + cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 属于极低臂流灵敏度，如遇到多角度切靶或近身拉枪吃力，可适度加快。");
                }
            }

            if (r.samples >= 25)
            {
                // Multi-session cross-check if history has >= 2 distinct sensitivities
                if (sa.history.Count >= 2)
                {
                    var bestHist = sa.history.Where(h => h.cm360 > 0).OrderByDescending(h => h.overallScore).FirstOrDefault();
                    if (bestHist != null && cm360 > 0 && Math.Abs(bestHist.cm360 - cm360) >= 2.0 && bestHist.overallScore > r.overallScore + 2)
                    {
                        string histRank = bestHist.topPercentile > 0 ? ("全网前 " + bestHist.topPercentile + "%") : ("全网前 " + ComputeGlobalTopPercentile(bestHist.overallScore) + "%");
                        sa.reasons.Add("结合你的历史记录，此前在 " + bestHist.cm360.ToString("0.0", CultureInfo.InvariantCulture) + " cm/360° 附近曾打出更佳状态（" + histRank + "），可作为回测参考基准。");
                    }
                }

                int deltaInt = (int)Math.Round(Clamp(delta, -10.0, 10.0));
                if (Math.Abs(deltaInt) <= 2) deltaInt = 0;
                sa.suggestedDeltaPct = deltaInt;

                if (deltaInt < 0)
                {
                    sa.direction = "lower";
                    sa.directionLabel = "建议小幅调低 " + Math.Abs(deltaInt) + "%（提升控枪稳定）";
                    sa.summary = "基于 DPI " + dpi + " 物理归一化后的过冲/微颤特征，建议尝试把灵敏度小幅下调约 " + Math.Abs(deltaInt) + "%，并在同一场景连续打 3~5 轮对比变化。";
                }
                else if (deltaInt > 0)
                {
                    sa.direction = "higher";
                    sa.directionLabel = "可尝试小幅调高 +" + deltaInt + "%（释放定位/转火速度）";
                    sa.summary = "你在当前灵敏度下的控枪稳度余量非常充足，但拉枪或变向速度偏保守；可尝试把灵敏度小幅上调约 " + deltaInt + "%，在保持精度的同时释放爆发效率。";
                }
                else
                {
                    sa.direction = "keep";
                    sa.directionLabel = "当前灵敏度非常契合（保持即可）";
                    sa.summary = "你当前的灵敏度在精度、急停与节奏之间已经达到很好的平衡（已按 DPI " + dpi + " 物理归一化验证）！无需频繁大改灵敏度，在下方 ±8% 适配区间内随当日手感微调即可。";
                }

                if (sa.reasons.Count == 0)
                    sa.reasons.Add("按 DPI " + dpi + " 物理归一化校验：本轮控枪稳度、急停与手部松弛度均落在健康平衡带，说明当前灵敏度与你的发力习惯契合度很高。");
            }

            if (sens > 0)
            {
                double factor = 1.0 + sa.suggestedDeltaPct / 100.0;
                if (scale == "cm360")
                {
                    // Higher sens = shorter cm/360
                    sa.recommendedCm360 = Math.Round(cm360 / factor, 1);
                    sa.recommendedSens = sa.recommendedCm360;
                    sa.rangeMinCm360 = Math.Round(sa.recommendedCm360 * 0.92, 1);
                    sa.rangeMaxCm360 = Math.Round(sa.recommendedCm360 * 1.08, 1);
                    sa.rangeMinSens = sa.rangeMinCm360;
                    sa.rangeMaxSens = sa.rangeMaxCm360;
                }
                else
                {
                    sa.recommendedSens = Math.Round(sens * factor, 3);
                    sa.recommendedCm360 = SensitivityDetector.ComputeCm360(dpi, sa.recommendedSens, scale);
                    sa.rangeMinSens = Math.Round(sa.recommendedSens * 0.92, 3);
                    sa.rangeMaxSens = Math.Round(sa.recommendedSens * 1.08, 3);
                    sa.rangeMinCm360 = SensitivityDetector.ComputeCm360(dpi, sa.rangeMaxSens, scale);
                    sa.rangeMaxCm360 = SensitivityDetector.ComputeCm360(dpi, sa.rangeMinSens, scale);
                }
            }

            return sa;
        }

        private static double Length(double x, double y)
        {
            return Math.Sqrt(x * x + y * y);
        }

        private static double Clamp(double v, double min, double max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static double? Median(List<double> values)
        {
            if (values == null || values.Count == 0) return null;
            var sorted = new List<double>(values);
            sorted.Sort();
            int mid = sorted.Count / 2;
            if ((sorted.Count & 1) == 1) return sorted[mid];
            return (sorted[mid - 1] + sorted[mid]) * 0.5;
        }

        private static double ComputeIqr(List<double> values)
        {
            if (values == null || values.Count < 4) return 0.08;
            var sorted = new List<double>(values);
            sorted.Sort();
            double q1 = sorted[(int)(sorted.Count * 0.25)];
            double q3 = sorted[(int)(sorted.Count * 0.75)];
            return Math.Max(0.0, q3 - q1);
        }

        private static double ComputeCv(List<double> values)
        {
            if (values == null || values.Count < 4) return 0.30;
            double mean = 0;
            foreach (var v in values) mean += v;
            mean /= values.Count;
            if (mean <= 1e-6) return 0.30;
            double sumSq = 0;
            foreach (var v in values) { double d = v - mean; sumSq += d * d; }
            return Math.Sqrt(sumSq / values.Count) / mean;
        }
    }
}
