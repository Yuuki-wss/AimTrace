using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AimTrace
{
    public sealed class SessionComparisonData
    {
        public int totalValidRounds { get; set; }
        public int abortedRoundsRemoved { get; set; }
        public string abortedNote { get; set; }
        public bool usedKovaaksStats { get; set; }
        public List<ProjectComparison> projects { get; set; }
    }

    public sealed class ProjectComparison
    {
        public string projectKey { get; set; }
        public string projectName { get; set; }
        public string modeLabel { get; set; }
        public string compareType { get; set; }     // "intra" (played >=2 times), "inter" (played 1 time vs previous), "baseline" (1st time ever)
        public int roundCount { get; set; }
        public List<RoundMetric> rounds { get; set; }
        public double bestScore { get; set; }
        public double worstScore { get; set; }
        public string scoreUnit { get; set; }       // "分" or "游戏内分数"
        public double diffPct { get; set; }         // +X.X% (best vs worst for intra, or current vs previous for inter)
        public string headline { get; set; }
        public string trajectoryAnalysis { get; set; }
        public string habitComparison { get; set; }
        public List<string> keepHabits { get; set; }
        public RoundMetric previousBaseline { get; set; }
    }

    public sealed class RoundMetric
    {
        public int roundIndex { get; set; }
        public string label { get; set; }           // "第 1 轮" or timestamp
        public double startSec { get; set; }
        public double endSec { get; set; }
        public double durationSec { get; set; }
        public int aimScore { get; set; }           // AimTrace 0-100 score
        public double? inGameScore { get; set; }    // KovaaK's official Score if matched
        public double primaryScore { get; set; }    // inGameScore ?? aimScore
        public double straightnessPct { get; set; }
        public double sigOvershootPct { get; set; }
        public double minorCorrectPct { get; set; }
        public double clickTwitchPct { get; set; }
        public double medianDurMs { get; set; }
        public int tensionIndex { get; set; }
        public string tensionLabel { get; set; }
        public int clicks { get; set; }
        public string recordedAt { get; set; }
    }

    public sealed class ProjectHistoryRecord
    {
        public string projectKey { get; set; }
        public string projectName { get; set; }
        public string recordedAt { get; set; }
        public RoundMetric lastRound { get; set; }
        public RoundMetric bestRound { get; set; }
    }

    internal sealed class KovaaksStatRun
    {
        public string Scenario;
        public double Score;
        public DateTime StartLocal;
        public DateTime EndLocal;
        public double DurationSec;
    }

    public static class RoundComparisonEngine
    {
        private const double MinValidRoundSec = 22.0; // Filter out aborted restarts (<22s, e.g. 10s quit & restart)

        public static SessionComparisonData Build(
            List<Sample> allSamples,
            string source,
            DateTime? sessionStartLocal,
            Dictionary<string, ProjectHistoryRecord> historyMap,
            out List<ProjectHistoryRecord> updatedRecords)
        {
            updatedRecords = new List<ProjectHistoryRecord>();
            var result = new SessionComparisonData
            {
                projects = new List<ProjectComparison>()
            };

            if (allSamples == null || allSamples.Count < 80)
            {
                result.abortedNote = "本轮有效轨迹时长不足，暂无法拆分多轮项目对比。";
                return result;
            }

            long maxUs = allSamples[allSamples.Count - 1].TimeUs;
            double totalSec = maxUs / 1000000.0;

            // 1. Try matching real KovaaK's Stats.csv runs within this session window
            var kvRuns = new List<KovaaksStatRun>();
            if (sessionStartLocal.HasValue && (source ?? "").ToLowerInvariant().Contains("kovaak"))
            {
                kvRuns = FindMatchingKovaaksRuns(sessionStartLocal.Value, sessionStartLocal.Value.AddSeconds(totalSec));
            }

            var groupedRaw = new List<Tuple<string, string, string, List<Sample>, double, double, double?>>();
            var abortedDurations = new List<int>();

            if (kvRuns.Count > 0 && sessionStartLocal.HasValue)
            {
                result.usedKovaaksStats = true;
                foreach (var run in kvRuns)
                {
                    double relStart = Math.Max(0.0, (run.StartLocal - sessionStartLocal.Value).TotalSeconds - 1.5);
                    double relEnd = Math.Min(totalSec, (run.EndLocal - sessionStartLocal.Value).TotalSeconds + 1.5);
                    double dur = relEnd - relStart;
                    if (dur < MinValidRoundSec)
                    {
                        abortedDurations.Add((int)Math.Round(Math.Max(1.0, dur)));
                        continue;
                    }
                    var slice = SliceSamples(allSamples, (long)(relStart * 1000000.0), (long)(relEnd * 1000000.0));
                    if (slice.Count < 40) continue;
                    string key = "kv_" + NormalizeKey(run.Scenario);
                    groupedRaw.Add(Tuple.Create(key, run.Scenario, "KovaaK’s 场景", slice, relStart, relEnd, (double?)run.Score));
                }
            }

            // 2. Fallback / Universal Pure-Trajectory Smart Round Splitter (works for Freeplay, Aimlabs, imported CSVs!)
            if (groupedRaw.Count == 0)
            {
                var rawSegs = DetectActiveSegments(allSamples, maxUs);
                int segIdx = 0;
                foreach (var seg in rawSegs)
                {
                    segIdx++;
                    double dur = seg.Item2 - seg.Item1;
                    var slice = SliceSamples(allSamples, (long)(seg.Item1 * 1000000.0), (long)(seg.Item2 * 1000000.0));
                    int segClicks = slice.Count(s => s.Down);

                    // Filter out aborted short runs (< 22s, e.g. 10s restart) or stray menu clicks
                    if (dur < MinValidRoundSec || slice.Count < 45 || (dur < 35.0 && segClicks < 6 && TotalMove(slice) < 3000.0))
                    {
                        if (dur >= 2.0) abortedDurations.Add((int)Math.Round(dur));
                        continue;
                    }

                    // Classify round behavior to group same-project consecutive rounds cleanly
                    string styleKey;
                    string styleName;
                    ClassifySliceBehavior(slice, out styleKey, out styleName);
                    groupedRaw.Add(Tuple.Create(styleKey, styleName, styleName, slice, seg.Item1, seg.Item2, (double?)null));
                }

                // If the entire session was one continuous active round >= 22s with no gaps
                if (groupedRaw.Count == 0 && totalSec >= MinValidRoundSec && allSamples.Count >= 60)
                {
                    string styleKey;
                    string styleName;
                    ClassifySliceBehavior(allSamples, out styleKey, out styleName);
                    groupedRaw.Add(Tuple.Create(styleKey, styleName, styleName, allSamples, 0.0, totalSec, (double?)null));
                }
            }

            result.abortedRoundsRemoved = abortedDurations.Count;
            if (abortedDurations.Count > 0)
            {
                string listTxt = string.Join("s、", abortedDurations.Take(6).Select(d => d.ToString(CultureInfo.InvariantCulture))) + "s";
                if (abortedDurations.Count > 6) listTxt += " 等";
                result.abortedNote = "已自动过滤 " + abortedDurations.Count + " 组中途重开或不足 " + (int)MinValidRoundSec + " 秒的无效片段（" + listTxt + "），仅保留完整有效轮次参与成绩与习惯对比。";
            }
            else
            {
                result.abortedNote = "本轮未发现中途重开的无效短片段，所有有效练习轮次均已纳入分项目统计。";
            }

            // 3. Group valid rounds into logical Projects (A, B, C...) preserving first-appearance order
            var projectOrder = new List<string>();
            var projectBuckets = new Dictionary<string, List<Tuple<string, string, string, List<Sample>, double, double, double?>>>();
            foreach (var item in groupedRaw)
            {
                string key = item.Item1;
                if (!projectBuckets.ContainsKey(key))
                {
                    projectOrder.Add(key);
                    projectBuckets[key] = new List<Tuple<string, string, string, List<Sample>, double, double, double?>>();
                }
                projectBuckets[key].Add(item);
            }

            string nowStr = sessionStartLocal.HasValue
                ? sessionStartLocal.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            char projLetter = 'A';
            foreach (string pKey in projectOrder)
            {
                var bucket = projectBuckets[pKey];
                string baseName = bucket[0].Item2;
                string displayName = result.usedKovaaksStats
                    ? ("项目 " + projLetter + " · " + baseName)
                    : ("项目 " + projLetter + " · " + baseName);
                projLetter++;

                var rounds = new List<RoundMetric>();
                int rNo = 1;
                foreach (var entry in bucket)
                {
                    RoundMetric rm = TraceAnalysis.EvaluateSingleRound(
                        entry.Item4,
                        rNo,
                        entry.Item5,
                        entry.Item6,
                        entry.Item7,
                        nowStr);
                    rounds.Add(rm);
                    rNo++;
                }

                result.totalValidRounds += rounds.Count;
                var pc = BuildProjectComparison(pKey, displayName, bucket[0].Item3, rounds, historyMap);
                result.projects.Add(pc);

                // Prepare updated history entry for cross-session persistence
                var bestR = rounds.OrderByDescending(x => x.primaryScore).First();
                var lastR = rounds[rounds.Count - 1];
                ProjectHistoryRecord existing = null;
                if (historyMap != null && historyMap.ContainsKey(pKey)) existing = historyMap[pKey];
                var bestOverall = (existing != null && existing.bestRound != null && existing.bestRound.primaryScore > bestR.primaryScore)
                    ? existing.bestRound : bestR;

                updatedRecords.Add(new ProjectHistoryRecord
                {
                    projectKey = pKey,
                    projectName = baseName,
                    recordedAt = nowStr,
                    lastRound = lastR,
                    bestRound = bestOverall
                });
            }

            return result;
        }

        private static ProjectComparison BuildProjectComparison(
            string key,
            string displayName,
            string modeLabel,
            List<RoundMetric> rounds,
            Dictionary<string, ProjectHistoryRecord> historyMap)
        {
            bool hasInGame = rounds.All(r => r.inGameScore.HasValue && r.inGameScore.Value > 0);
            var pc = new ProjectComparison
            {
                projectKey = key,
                projectName = displayName,
                modeLabel = modeLabel,
                roundCount = rounds.Count,
                rounds = rounds,
                scoreUnit = hasInGame ? "游戏内得分" : "轨迹评分",
                keepHabits = new List<string>()
            };

            if (rounds.Count >= 2)
            {
                // Mode 1: Played N times in this session -> Compare Best Round vs Worst Round!
                pc.compareType = "intra";
                var best = rounds.OrderByDescending(r => r.primaryScore).First();
                var worst = rounds.OrderBy(r => r.primaryScore).First();
                pc.bestScore = Math.Round(best.primaryScore, 1);
                pc.worstScore = Math.Round(worst.primaryScore, 1);
                double denom = Math.Max(1.0, worst.primaryScore);
                pc.diffPct = Math.Round((best.primaryScore - worst.primaryScore) / denom * 100.0, 1);

                pc.headline = "本次共完成 " + rounds.Count + " 轮有效练习，最高分（第 " + best.roundIndex + " 轮：" + pc.bestScore.ToString("0.#", CultureInfo.InvariantCulture) +
                    "）比最低分（第 " + worst.roundIndex + " 轮：" + pc.worstScore.ToString("0.#", CultureInfo.InvariantCulture) + "）高出 +" +
                    pc.diffPct.ToString("0.0", CultureInfo.InvariantCulture) + "%！";

                // Compare Best vs Worst trajectory kinematics & hand tension
                var diffs = new List<string>();
                double effDiff = best.straightnessPct - worst.straightnessPct;
                double ovDiff = worst.sigOvershootPct - best.sigOvershootPct;
                double tenDiff = worst.tensionIndex - best.tensionIndex;
                double durDiff = worst.medianDurMs - best.medianDurMs;
                double twDiff = worst.clickTwitchPct - best.clickTwitchPct;

                if (effDiff >= 1.2)
                    diffs.Add("路径直度从 " + worst.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "% 提升至 " + best.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "%（拉枪更走直线）");
                if (ovDiff >= 2.0)
                    diffs.Add("有效过冲率从 " + worst.sigOvershootPct.ToString("0.0", CultureInfo.InvariantCulture) + "% 压低至 " + best.sigOvershootPct.ToString("0.0", CultureInfo.InvariantCulture) + "%（刹车明显更稳）");
                if (durDiff >= 20.0)
                    diffs.Add("单次定位节奏加快了约 " + Math.Round(durDiff) + " ms（从 " + Math.Round(worst.medianDurMs) + " ms → " + Math.Round(best.medianDurMs) + " ms）");
                if (twDiff >= 3.5)
                    diffs.Add("点击瞬时压抖减少了 " + twDiff.ToString("0.0", CultureInfo.InvariantCulture) + "%（开火瞬间更干净）");

                pc.trajectoryAnalysis = diffs.Count > 0
                    ? "对比你的最高分轮（第 " + best.roundIndex + " 轮）与最低分轮（第 " + worst.roundIndex + " 轮）：巅峰状态时 " + string.Join("；", diffs) + "。"
                    : "你的 " + rounds.Count + " 轮发挥非常接近（直度 " + best.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "% vs " + worst.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "%），属于稳定性很高的输出，第 " + best.roundIndex + " 轮在整体衔接流畅度上略胜一筹。";

                if (tenDiff >= 5)
                {
                    pc.habitComparison = "手部紧张度对比非常清晰：打出最高分的第 " + best.roundIndex + " 轮手部更松弛（紧张指数 " + best.tensionIndex + " · " + best.tensionLabel.Split('·')[0].Trim() +
                        "），而最低分的第 " + worst.roundIndex + " 轮明显更紧绷（紧张指数 " + worst.tensionIndex + "）。这证明你越放松、越不死捏鼠标，准星控得越好！";
                }
                else if (tenDiff <= -5)
                {
                    pc.habitComparison = "有趣的是，你在第 " + best.roundIndex + " 轮（最高分）专注度更高、发力更果断（紧张指数 " + best.tensionIndex + " vs 第 " + worst.roundIndex + " 轮的 " + worst.tensionIndex +
                        "），说明适度唤醒手部张力能提升爆发节奏，但注意别超过 55 警戒线。";
                }
                else
                {
                    pc.habitComparison = "最高分与最低分轮次的手部紧张度都保持在相近水平（" + best.tensionIndex + " vs " + worst.tensionIndex + "），说明分差主要来自瞄准节奏与预判专注度，而非手部僵硬。";
                }

                // Good habits worth keeping
                if (best.tensionIndex <= 38)
                    pc.keepHabits.Add("【保留好习惯 · 轻握松弛感】第 " + best.roundIndex + " 轮手部紧张度仅 " + best.tensionIndex + "，手指和虎口非常放松，下次开练前先找回这轮轻握鼠标的手感！");
                if (best.straightnessPct >= 90.0)
                    pc.keepHabits.Add("【保留好习惯 · 直线拉枪底子】巅峰轮路径直度达到 " + best.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "%，大臂/手腕发力方向很正，继续坚持“眼先锁定目标、再直线推过去”。");
                if (best.sigOvershootPct <= 9.0)
                    pc.keepHabits.Add("【保留好习惯 · 干脆急停】巅峰轮真正的大幅过冲仅 " + best.sigOvershootPct.ToString("0.0", CultureInfo.InvariantCulture) + "%（其余多为正常二次微调），继续保持提前半拍减速的节奏。");
                if (pc.keepHabits.Count < 2)
                    pc.keepHabits.Add("【保留好习惯 · 可复制的巅峰模板】把第 " + best.roundIndex + " 轮的坐姿、手腕支点位置和呼吸节拍固定下来，尽量让每一轮都贴近这轮的出手流畅度。");
            }
            else
            {
                // Mode 2: Played 1 round of this project -> Pull previous session's record for cross-session comparison!
                var cur = rounds[0];
                pc.bestScore = Math.Round(cur.primaryScore, 1);
                pc.worstScore = pc.bestScore;

                ProjectHistoryRecord prevRec = null;
                if (historyMap != null && historyMap.ContainsKey(key))
                    prevRec = historyMap[key];

                if (prevRec != null && prevRec.lastRound != null && prevRec.lastRound.primaryScore > 0)
                {
                    var prev = prevRec.lastRound;
                    pc.compareType = "inter";
                    pc.previousBaseline = prev;
                    double denom = Math.Max(1.0, prev.primaryScore);
                    pc.diffPct = Math.Round((cur.primaryScore - prev.primaryScore) / denom * 100.0, 1);
                    string trendWord = pc.diffPct > 0.5 ? ("提高了 +" + pc.diffPct.ToString("0.0", CultureInfo.InvariantCulture) + "%")
                        : pc.diffPct < -0.5 ? ("降低了 " + pc.diffPct.ToString("0.0", CultureInfo.InvariantCulture) + "%")
                        : "基本持平（" + (pc.diffPct >= 0 ? "+" : "") + pc.diffPct.ToString("0.0", CultureInfo.InvariantCulture) + "%）";

                    pc.headline = "本次仅完成 1 轮有效练习，已自动调取上次（" + (prev.recordedAt ?? prevRec.recordedAt) + "）同项目数据对比：成绩较上次 " + trendWord +
                        "（" + prev.primaryScore.ToString("0.#", CultureInfo.InvariantCulture) + " → " + cur.primaryScore.ToString("0.#", CultureInfo.InvariantCulture) + "）！";

                    var reasons = new List<string>();
                    double dEff = cur.straightnessPct - prev.straightnessPct;
                    double dOv = cur.sigOvershootPct - prev.sigOvershootPct;
                    double dDur = cur.medianDurMs - prev.medianDurMs;
                    double dTen = cur.tensionIndex - prev.tensionIndex;

                    if (Math.Abs(dEff) >= 1.0)
                        reasons.Add("路径直度" + (dEff > 0 ? "提升 +" : "下降 ") + dEff.ToString("0.0", CultureInfo.InvariantCulture) + "%（" + prev.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "% → " + cur.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "%）");
                    if (Math.Abs(dOv) >= 1.5)
                        reasons.Add("明显过冲率" + (dOv < 0 ? "减少 " : "增加 +") + dOv.ToString("0.0", CultureInfo.InvariantCulture) + "%（" + prev.sigOvershootPct.ToString("0.0", CultureInfo.InvariantCulture) + "% → " + cur.sigOvershootPct.ToString("0.0", CultureInfo.InvariantCulture) + "%）");
                    if (Math.Abs(dDur) >= 18.0)
                        reasons.Add("定位到开火耗时" + (dDur < 0 ? "加快 " : "变慢 +") + Math.Round(Math.Abs(dDur)) + " ms（" + Math.Round(prev.medianDurMs) + " → " + Math.Round(cur.medianDurMs) + " ms）");

                    pc.trajectoryAnalysis = reasons.Count > 0
                        ? "跨次成绩变化归因：" + string.Join("；", reasons) + "。"
                        : "两次练习的底层弹道指标非常接近，整体处于稳态巩固期。";

                    if (dTen <= -4)
                        pc.habitComparison = "与上次相比，你这次手部明显更松弛（紧张指数从 " + prev.tensionIndex + " 降至 " + cur.tensionIndex + "），死捏鼠标的坏习惯正在改善，非常好的趋势！";
                    else if (dTen >= 4)
                        pc.habitComparison = "与上次相比，这次手部紧张度有所抬头（从 " + prev.tensionIndex + " 升至 " + cur.tensionIndex + "），可能是状态偏急或热身不足导致抓鼠偏紧。";
                    else
                        pc.habitComparison = "两次练习的手部紧张度保持稳定（上次 " + prev.tensionIndex + " → 本次 " + cur.tensionIndex + "），发力习惯延续性很好。";

                    if (pc.diffPct >= 0)
                        pc.keepHabits.Add("【延续进步习惯】本次对比上次呈现正向提升，继续保持当前轻握节奏与直度控制，下一次同项目可以连打 3~5 轮进一步拉高上限！");
                    else
                        pc.keepHabits.Add("【找回上次手感】上次你在该项目打出了 " + prev.primaryScore.ToString("0.#", CultureInfo.InvariantCulture) + " 分（紧张度 " + prev.tensionIndex + "，直度 " + prev.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "%），下次先做 2 分钟热身再对标找回那次节奏。");
                }
                else
                {
                    pc.compareType = "baseline";
                    pc.diffPct = 0.0;
                    pc.headline = "本次完成 1 轮有效练习（综合 " + pc.bestScore.ToString("0.#", CultureInfo.InvariantCulture) + " 分），已为你建立该项目的首次个人基准档案！";
                    pc.trajectoryAnalysis = "当前基准数据：路径直度 " + cur.straightnessPct.ToString("0.0", CultureInfo.InvariantCulture) + "%、明显过冲 " + cur.sigOvershootPct.ToString("0.0", CultureInfo.InvariantCulture) + "%、定位耗时 " + Math.Round(cur.medianDurMs) + " ms。";
                    pc.habitComparison = "当前手部紧张度 " + cur.tensionIndex + "（" + cur.tensionLabel.Split('·')[0].Trim() + "）。下次再打同项目（哪怕只打 1 轮），系统就会自动把这次数据拉出来做进步/退步百分比与习惯对比！";
                    pc.keepHabits.Add("【建立个人基线】建议同一项目每次连打 3 轮以上，就能在单份报告里直接看到“最高分比最低分多 X%”以及巅峰手感的拆解！");
                }
            }

            return pc;
        }

        private static List<Tuple<double, double>> DetectActiveSegments(List<Sample> samples, long maxUs)
        {
            int maxSec = Math.Max(1, (int)(maxUs / 1000000L));
            double[] secMove = new double[maxSec + 1];
            int[] secClicks = new int[maxSec + 1];

            foreach (var s in samples)
            {
                int sec = (int)Math.Min(maxSec, Math.Max(0, s.TimeUs / 1000000L));
                if (s.HasMotion) secMove[sec] += Math.Sqrt(s.X * s.X + s.Y * s.Y);
                if (s.Down) secClicks[sec]++;
            }

            var segs = new List<Tuple<double, double>>();
            bool inSeg = false;
            int segStart = 0;
            int quiet = 0;

            for (int s = 0; s <= maxSec; s++)
            {
                bool active = secMove[s] >= 120.0 || secClicks[s] > 0;
                if (active)
                {
                    if (!inSeg) { inSeg = true; segStart = s; }
                    quiet = 0;
                }
                else if (inSeg)
                {
                    quiet++;
                    if (quiet >= 4)
                    {
                        int segEnd = s - quiet;
                        segs.Add(Tuple.Create((double)segStart, (double)(segEnd + 1)));
                        inSeg = false;
                        quiet = 0;
                    }
                }
            }
            if (inSeg) segs.Add(Tuple.Create((double)segStart, (double)(maxSec + 1)));

            // If a single continuous segment is >= 105s (e.g. 2 back-to-back 60s rounds with <4s gap), split at deepest quiet valley near 55..75s
            var refined = new List<Tuple<double, double>>();
            foreach (var seg in segs)
            {
                double start = seg.Item1;
                double end = seg.Item2;
                while (end - start >= 108.0)
                {
                    int searchLo = (int)start + 48;
                    int searchHi = Math.Min((int)end - 35, (int)start + 74);
                    if (searchHi <= searchLo) break;
                    int bestCut = searchLo;
                    double minEnergy = double.MaxValue;
                    for (int t = searchLo; t <= searchHi; t++)
                    {
                        double e = (t < secMove.Length ? secMove[t] : 0) + (t < secClicks.Length ? secClicks[t] * 600.0 : 0);
                        if (e < minEnergy) { minEnergy = e; bestCut = t; }
                    }
                    refined.Add(Tuple.Create(start, (double)bestCut));
                    start = bestCut + 1;
                }
                refined.Add(Tuple.Create(start, end));
            }
            return refined;
        }

        private static List<Sample> SliceSamples(List<Sample> all, long startUs, long endUs)
        {
            var list = new List<Sample>();
            for (int i = 0; i < all.Count; i++)
            {
                long t = all[i].TimeUs;
                if (t < startUs) continue;
                if (t > endUs) break;
                var s = all[i];
                s.TimeUs = t - startUs;
                list.Add(s);
            }
            return list;
        }

        private static double TotalMove(List<Sample> slice)
        {
            double m = 0;
            for (int i = 0; i < slice.Count; i++)
                if (slice[i].HasMotion) m += Math.Sqrt(slice[i].X * slice[i].X + slice[i].Y * slice[i].Y);
            return m;
        }

        private static void ClassifySliceBehavior(List<Sample> slice, out string key, out string label)
        {
            double totalMove = 0, downMove = 0;
            int clicks = 0;
            bool down = false;
            var holds = new List<double>();
            long downUs = -1;
            foreach (var s in slice)
            {
                double d = s.HasMotion ? Math.Sqrt(s.X * s.X + s.Y * s.Y) : 0;
                totalMove += d;
                if (down) downMove += d;
                if (s.Down) { clicks++; down = true; downUs = s.TimeUs; }
                if (s.Up && down)
                {
                    if (downUs >= 0) holds.Add((s.TimeUs - downUs) / 1000.0);
                    down = false;
                    downUs = -1;
                }
            }
            double holdRatio = totalMove > 0 ? downMove / totalMove : 0;
            double durSec = slice.Count > 1 ? Math.Max(1.0, slice[slice.Count - 1].TimeUs / 1000000.0) : 1.0;
            double cps = clicks / durSec;

            if (holdRatio >= 0.45)
            {
                key = "proj_tracking";
                label = "动态跟枪类项目 (Tracking)";
            }
            else if (holdRatio >= 0.18 && clicks >= 12)
            {
                key = "proj_switching";
                label = "目标切换类项目 (Target Switching)";
            }
            else if (cps >= 1.5)
            {
                key = "proj_static_fast";
                label = "高频点射类项目 (Fast Clicking)";
            }
            else
            {
                key = "proj_static_precision";
                label = "精准静态点射项目 (Static Precision)";
            }
        }

        private static List<KovaaksStatRun> FindMatchingKovaaksRuns(DateTime winStart, DateTime winEnd)
        {
            var found = new List<KovaaksStatRun>();
            var statsDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string drive in new[] { "C:", "D:", "E:", "F:", "G:" })
            {
                string d1 = drive + @"\Program Files (x86)\Steam\steamapps\common\FPSAimTrainer\FPSAimTrainer\stats";
                string d2 = drive + @"\SteamLibrary\steamapps\common\FPSAimTrainer\FPSAimTrainer\stats";
                string d3 = drive + @"\Steam\steamapps\common\FPSAimTrainer\FPSAimTrainer\stats";
                if (Directory.Exists(d1)) statsDirs.Add(d1);
                if (Directory.Exists(d2)) statsDirs.Add(d2);
                if (Directory.Exists(d3)) statsDirs.Add(d3);
            }
            string localStats = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"FPSAimTrainer\Saved\SaveGames\stats");
            if (Directory.Exists(localStats)) statsDirs.Add(localStats);

            foreach (string dir in statsDirs)
            {
                try
                {
                    foreach (string file in Directory.GetFiles(dir, "*Stats.csv"))
                    {
                        DateTime endT = File.GetLastWriteTime(file);
                        if (endT < winStart.AddSeconds(-5) || endT > winEnd.AddSeconds(25)) continue;
                        var run = ParseKovaaksStatFile(file, endT);
                        if (run != null) found.Add(run);
                    }
                }
                catch { }
            }
            return found.OrderBy(r => r.StartLocal).ToList();
        }

        private static KovaaksStatRun ParseKovaaksStatFile(string path, DateTime endLocal)
        {
            try
            {
                string scenario = null;
                double score = 0;
                TimeSpan? startTod = null;

                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("Scenario:,", StringComparison.OrdinalIgnoreCase))
                        scenario = line.Substring("Scenario:,".Length).Trim();
                    else if (line.StartsWith("Score:,", StringComparison.OrdinalIgnoreCase))
                        double.TryParse(line.Substring("Score:,".Length).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out score);
                    else if (line.StartsWith("Challenge Start:,", StringComparison.OrdinalIgnoreCase))
                    {
                        TimeSpan ts;
                        if (TimeSpan.TryParse(line.Substring("Challenge Start:,".Length).Trim(), CultureInfo.InvariantCulture, out ts))
                            startTod = ts;
                    }
                }

                if (string.IsNullOrWhiteSpace(scenario)) return null;
                DateTime startLocal = endLocal.AddSeconds(-60);
                if (startTod.HasValue)
                {
                    startLocal = endLocal.Date.Add(startTod.Value);
                    if (startLocal > endLocal.AddMinutes(5)) startLocal = startLocal.AddDays(-1);
                }
                double dur = (endLocal - startLocal).TotalSeconds;
                if (dur <= 0 || dur > 600) dur = 60.0;
                return new KovaaksStatRun
                {
                    Scenario = scenario,
                    Score = score,
                    StartLocal = startLocal,
                    EndLocal = endLocal,
                    DurationSec = dur
                };
            }
            catch { return null; }
        }

        private static string NormalizeKey(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in (text ?? "").ToLowerInvariant())
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.Length > 0 ? sb.ToString() : "scenario";
        }
    }
}
