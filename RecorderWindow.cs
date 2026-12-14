using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AimTrace
{
    public sealed class RecorderWindow : Form
    {
        private const int WM_INPUT = 0x00FF;

        private readonly MonitorSettings settings;
        private readonly EventWaitHandle showRequest;

        private readonly StatusPill statusPill;
        private readonly Label activityDetail;
        private readonly Label saveStatus;

        // Latest summary telemetry card controls
        private readonly ScoreRingControl scoreRing;
        private readonly Label summaryHeader;
        private readonly Label summaryStyle;
        private readonly Label summaryStrength;
        private readonly Label summaryFocus;
        private readonly Label summaryDrill;

        // Storage & settings card controls
        private readonly TextBox locationBox;
        private readonly ModernButton selectFolderBtn;
        private readonly ComboBox gripCombo;
        private readonly TextBox dpiBox;
        private readonly TextBox sensBox;
        private readonly ComboBox scaleCombo;
        private readonly ModernButton autoSensBtn;
        private readonly ModernToggle autoStartToggle;
        private bool changingGrip;
        private bool changingSens;

        private sealed class ScaleOption
        {
            public string Key;
            public string Label;
            public override string ToString() { return Label; }
        }

        private static readonly ScaleOption[] ScaleOptions = new[]
        {
            new ScaleOption { Key = "valorant", Label = "Valorant" },
            new ScaleOption { Key = "cs2", Label = "CS2 / Apex" },
            new ScaleOption { Key = "ow2", Label = "OW2 / COD" },
            new ScaleOption { Key = "r6", Label = "R6 Siege" },
            new ScaleOption { Key = "cm360", Label = "cm/360°" }
        };

        private sealed class GripOption
        {
            public string Key;
            public string Label;
            public override string ToString() { return Label; }
        }

        private static readonly GripOption[] GripOptions = new[]
        {
            new GripOption { Key = "palm", Label = "标准趴握（全掌贴合 · 稳健臂流）" },
            new GripOption { Key = "relaxed_claw", Label = "混合趴抓握（下掌贴合 · 均衡万金油）" },
            new GripOption { Key = "forward_claw", Label = "前抓握（手掌靠前高拱 · 爆发急停）" },
            new GripOption { Key = "back_claw", Label = "后抓握（仅靠尾部留空 · 灵活拉枪）" },
            new GripOption { Key = "pincer_claw", Label = "内扣前抓握（小鱼际贴尾+指尖内扣夹持）" },
            new GripOption { Key = "tilted_claw", Label = "倾腕抓握（手腕微倾外侧贴垫 · 横拉顺滑）" },
            new GripOption { Key = "fingertip", Label = "纯指握（掌心悬空 · 极致微调）" },
            new GripOption { Key = "claw_131", Label = "1-3-1 三指抓握（食中无名分键 · 夹持稳）" }
        };

        // Action bar buttons
        private readonly ModernButton liveReportBtn;
        private readonly ModernButton openReportBtn;
        private readonly ModernButton importCsvBtn;
        private readonly ModernButton openFolderBtn;
        private readonly ModernButton retryBtn;
        private readonly ToolStripMenuItem trayLiveReportItem;

        private readonly System.Windows.Forms.Timer timer;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip trayMenu;
        private readonly Icon appIcon;

        private byte[] inputBuffer = new byte[64];
        private readonly Dictionary<Game, GameRecording> active = new Dictionary<Game, GameRecording>();
        private readonly HashSet<Game> failed = new HashSet<Game>();
        private readonly Queue<string> queued = new Queue<string>();
        private Dictionary<int, Game> processes = new Dictionary<int, Game>();

        private IntPtr foreground;
        private GameRecording foregroundRecording;
        private bool rawRegistered;
        private bool changingAutoStart;
        private bool checkedPending;
        private bool saving;
        private bool quitting;
        private bool stopped;
        private string reportPath;
        private LatestSummary latestSummary;

        public RecorderWindow(MonitorSettings settings, EventWaitHandle showRequest)
        {
            this.settings = settings;
            this.showRequest = showRequest;

            Text = "AimTrace · 练枪轨迹教练";
            BackColor = Theme.Bg;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 660);
            DoubleBuffered = true;

            appIcon = AppIconFactory.CreateAppIcon(48);
            Icon = appIcon;

            // --- Header ---
            var logoPic = new PictureBox
            {
                Image = AppIconFactory.RenderLogoBitmap(40),
                Size = new Size(40, 40),
                Location = new Point(22, 18),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };

            var brandTitle = new Label
            {
                Text = "AimTrace",
                Font = new Font("Segoe UI", 16.5f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                Location = new Point(70, 14),
                AutoSize = true
            };

            var brandSub = new Label
            {
                Text = "KovaaK’s & Aimlabs 轨迹复盘教练",
                UseMnemonic = false,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Bg,
                Location = new Point(72, 43),
                AutoSize = true
            };

            statusPill = new StatusPill
            {
                Location = new Point(342, 22),
                Size = new Size(196, 28)
            };

            Controls.Add(logoPic);
            Controls.Add(brandTitle);
            Controls.Add(brandSub);
            Controls.Add(statusPill);

            // --- Card 1: Latest Session Summary & Coach Telemetry ---
            var summaryCard = new RoundedCard
            {
                Location = new Point(22, 74),
                Size = new Size(516, 152),
                FillColor = Theme.Card,
                BorderColor = Theme.Border
            };

            scoreRing = new ScoreRingControl
            {
                Location = new Point(16, 30),
                Size = new Size(92, 92),
                BackColor = Theme.Card
            };

            summaryHeader = new Label
            {
                Text = "等待首轮训练数据",
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.Card,
                Location = new Point(122, 16),
                Size = new Size(378, 24)
            };

            summaryStyle = new Label
            {
                Text = "开启 KovaaK’s 或 Aimlabs 自动录制 · 退出即刻生成六维评分与教练建议",
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                ForeColor = Theme.Cyan,
                BackColor = Theme.Card,
                Location = new Point(122, 42),
                Size = new Size(380, 20)
            };

            summaryStrength = new Label
            {
                Text = "◆ 亮点鼓励：自动识别你的弹道优势并给出正向反馈",
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                ForeColor = Color.FromArgb(167, 243, 208),
                BackColor = Theme.Card,
                Location = new Point(122, 70),
                Size = new Size(380, 20)
            };

            summaryFocus = new Label
            {
                Text = "▲ 问题诊断：精准定位过冲、弧线偏移、末段急点与抖动",
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                ForeColor = Color.FromArgb(253, 230, 138),
                BackColor = Theme.Card,
                Location = new Point(122, 94),
                Size = new Size(380, 20)
            };

            summaryDrill = new Label
            {
                Text = "▸ 推荐项目：动态匹配 KovaaK’s / Aimlabs 专属训练场景与 20 分钟课表",
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Card,
                Location = new Point(122, 118),
                Size = new Size(380, 20)
            };

            summaryCard.Controls.Add(scoreRing);
            summaryCard.Controls.Add(summaryHeader);
            summaryCard.Controls.Add(summaryStyle);
            summaryCard.Controls.Add(summaryStrength);
            summaryCard.Controls.Add(summaryFocus);
            summaryCard.Controls.Add(summaryDrill);
            Controls.Add(summaryCard);

            // --- Card 2: Monitor Status, Grip, Sensitivity & Folder Settings ---
            var configCard = new RoundedCard
            {
                Location = new Point(22, 238),
                Size = new Size(516, 288),
                FillColor = Theme.Card,
                BorderColor = Theme.Border
            };

            var folderLabel = new Label
            {
                Text = "报告与轨迹保存目录",
                UseMnemonic = false,
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Card,
                Location = new Point(16, 14),
                AutoSize = true
            };

            var inputWrap = new RoundedCard
            {
                Location = new Point(16, 36),
                Size = new Size(382, 34),
                CornerRadius = 8,
                FillColor = Theme.InputBg,
                BorderColor = Theme.Border,
                BackColor = Theme.Card
            };

            locationBox = new TextBox
            {
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.InputBg,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Microsoft YaHei UI", 9.2f),
                Location = new Point(10, 8),
                Size = new Size(362, 20)
            };
            inputWrap.Controls.Add(locationBox);

            selectFolderBtn = new ModernButton
            {
                Text = "更改目录",
                Location = new Point(406, 36),
                Size = new Size(94, 34),
                BackColor = Theme.Card
            };
            selectFolderBtn.Click += (s, e) => ChooseFolder();

            var gripLabel = new Label
            {
                Text = "我的鼠标握法（报告内配有 8 种图示，可随时切换分析）",
                UseMnemonic = false,
                Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Bold),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Card,
                Location = new Point(16, 80),
                AutoSize = true
            };

            gripCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                DrawMode = DrawMode.OwnerDrawFixed,
                BackColor = Theme.InputBg,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Microsoft YaHei UI", 9f),
                ItemHeight = 24,
                Location = new Point(16, 102),
                Size = new Size(484, 30)
            };
            foreach (var g in GripOptions) gripCombo.Items.Add(g);
            gripCombo.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                Color bg = sel ? Color.FromArgb(24, 54, 72) : Theme.InputBg;
                Color fg = sel ? Theme.Cyan : Theme.TextPrimary;
                using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
                string txt = gripCombo.Items[e.Index].ToString();
                var textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, txt, gripCombo.Font, textRect, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            gripCombo.SelectedIndexChanged += (s, e) =>
            {
                if (changingGrip) return;
                var opt = gripCombo.SelectedItem as GripOption;
                if (opt != null)
                {
                    settings.SelectGrip(opt.Key);
                    saveStatus.Text = "已设置默认握法：" + opt.Label.Split('（')[0] + "（新报告将自动带入该握法分析）";
                    saveStatus.ForeColor = Theme.Cyan;
                }
            };

            var sensLabel = new Label
            {
                Text = "灵敏度调试配置（支持自动读取 KovaaK’s / Aimlabs，也可手动填写）",
                UseMnemonic = false,
                Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Bold),
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Card,
                Location = new Point(16, 140),
                AutoSize = true
            };

            var dpiTag = new Label
            {
                Text = "DPI",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Theme.TextDim,
                BackColor = Theme.Card,
                Location = new Point(16, 169),
                AutoSize = true
            };
            var dpiWrap = new RoundedCard
            {
                Location = new Point(46, 162),
                Size = new Size(76, 32),
                CornerRadius = 7,
                FillColor = Theme.InputBg,
                BorderColor = Theme.Border,
                BackColor = Theme.Card
            };
            dpiBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.InputBg,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(8, 7),
                Size = new Size(60, 19)
            };
            dpiBox.TextChanged += (s, e) => SaveSensFromInputs();
            dpiWrap.Controls.Add(dpiBox);

            var sensTag = new Label
            {
                Text = "灵敏度",
                Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold),
                ForeColor = Theme.TextDim,
                BackColor = Theme.Card,
                Location = new Point(130, 169),
                AutoSize = true
            };
            var sensWrap = new RoundedCard
            {
                Location = new Point(176, 162),
                Size = new Size(86, 32),
                CornerRadius = 7,
                FillColor = Theme.InputBg,
                BorderColor = Theme.Border,
                BackColor = Theme.Card
            };
            sensBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.InputBg,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(8, 7),
                Size = new Size(70, 19)
            };
            sensBox.TextChanged += (s, e) => SaveSensFromInputs();
            sensWrap.Controls.Add(sensBox);

            scaleCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                DrawMode = DrawMode.OwnerDrawFixed,
                BackColor = Theme.InputBg,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Microsoft YaHei UI", 8.8f),
                ItemHeight = 24,
                Location = new Point(270, 163),
                Size = new Size(128, 30)
            };
            foreach (var sc in ScaleOptions) scaleCombo.Items.Add(sc);
            scaleCombo.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                Color bg = sel ? Color.FromArgb(24, 54, 72) : Theme.InputBg;
                Color fg = sel ? Theme.Cyan : Theme.TextPrimary;
                using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
                var textRect = new Rectangle(e.Bounds.X + 7, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, scaleCombo.Items[e.Index].ToString(), scaleCombo.Font, textRect, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            scaleCombo.SelectedIndexChanged += (s, e) => SaveSensFromInputs();

            autoSensBtn = new ModernButton
            {
                Text = "自动读取",
                Location = new Point(406, 162),
                Size = new Size(94, 32),
                BackColor = Theme.Card
            };
            autoSensBtn.Click += (s, e) => AutoReadSensitivity();

            autoStartToggle = new ModernToggle
            {
                Text = "登录 Windows 后自动在托盘启动后台监控",
                Location = new Point(16, 204),
                Size = new Size(480, 28),
                BackColor = Theme.Card
            };
            autoStartToggle.CheckedChanged += (s, e) => ChangeAutoStart();

            activityDetail = new Label
            {
                Text = "仅记录处于前台的练枪游戏 · 关闭此窗口后仍在右下角托盘静默运行",
                UseMnemonic = false,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Theme.TextDim,
                BackColor = Theme.Card,
                Location = new Point(16, 236),
                Size = new Size(484, 20)
            };

            saveStatus = new Label
            {
                Text = "",
                UseMnemonic = false,
                AutoEllipsis = true,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Theme.Cyan,
                BackColor = Theme.Card,
                Location = new Point(16, 258),
                Size = new Size(484, 20)
            };

            configCard.Controls.Add(folderLabel);
            configCard.Controls.Add(inputWrap);
            configCard.Controls.Add(selectFolderBtn);
            configCard.Controls.Add(gripLabel);
            configCard.Controls.Add(gripCombo);
            configCard.Controls.Add(sensLabel);
            configCard.Controls.Add(dpiTag);
            configCard.Controls.Add(dpiWrap);
            configCard.Controls.Add(sensTag);
            configCard.Controls.Add(sensWrap);
            configCard.Controls.Add(scaleCombo);
            configCard.Controls.Add(autoSensBtn);
            configCard.Controls.Add(autoStartToggle);
            configCard.Controls.Add(activityDetail);
            configCard.Controls.Add(saveStatus);
            Controls.Add(configCard);

            // --- Bottom Primary Action Bar (2x2 clean grid) ---
            liveReportBtn = new ModernButton
            {
                Text = "即时生成报告（待录制）",
                Location = new Point(22, 538),
                Size = new Size(252, 40)
            };
            liveReportBtn.ApplyAccentStyle();
            liveReportBtn.Click += (s, e) => GenerateLiveReport();

            openReportBtn = new ModernButton
            {
                Text = "打开最新复盘报告",
                Location = new Point(286, 538),
                Size = new Size(252, 40)
            };
            openReportBtn.ApplyPrimaryStyle();
            openReportBtn.Click += (s, e) => OpenPath(reportPath);

            importCsvBtn = new ModernButton
            {
                Text = "导入 CSV 重新分析",
                Location = new Point(22, 586),
                Size = new Size(252, 34)
            };
            importCsvBtn.Click += (s, e) => ImportCsv();

            openFolderBtn = new ModernButton
            {
                Text = "打开报告目录",
                Location = new Point(286, 586),
                Size = new Size(252, 34)
            };
            openFolderBtn.Click += (s, e) => OpenFolder();

            retryBtn = new ModernButton
            {
                Text = "重试保存",
                Location = new Point(448, 628),
                Size = new Size(90, 24),
                Visible = false
            };
            retryBtn.Click += (s, e) => PublishPending();

            var footerHint = new Label
            {
                Text = "AimTrace v2.7 · DPI 物理归一化 · 扫转/跟枪识别 · 同项目抗假疲劳",
                UseMnemonic = false,
                Font = new Font("Microsoft YaHei UI", 8.2f),
                ForeColor = Theme.TextDim,
                Location = new Point(24, 631),
                AutoSize = true
            };

            Controls.Add(liveReportBtn);
            Controls.Add(openReportBtn);
            Controls.Add(importCsvBtn);
            Controls.Add(openFolderBtn);
            Controls.Add(retryBtn);
            Controls.Add(footerHint);

            // --- System Tray ---
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("打开 AimTrace", null, (s, e) => ShowSettings());
            trayLiveReportItem = new ToolStripMenuItem("即时生成当前报告（不中断录制）", null, (s, e) => GenerateLiveReport());
            trayLiveReportItem.Enabled = false;
            trayMenu.Items.Add(trayLiveReportItem);
            trayMenu.Items.Add("打开最新复盘报告", null, (s, e) => OpenPath(reportPath));
            trayMenu.Items.Add("导入 CSV 生成报告", null, (s, e) => { ShowSettings(); ImportCsv(); });
            trayMenu.Items.Add("打开报告文件夹", null, (s, e) => OpenFolder());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("退出 AimTrace", null, (s, e) => { quitting = true; Close(); });

            tray = new NotifyIcon
            {
                Icon = appIcon,
                Text = "AimTrace · 练枪轨迹教练",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            tray.DoubleClick += (s, e) => ShowSettings();

            timer = new System.Windows.Forms.Timer { Interval = 500 };
            timer.Tick += (s, e) => Poll();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkTitleBar(Handle);
        }

        public void Start(bool inTray)
        {
            locationBox.Text = settings.ReportFolder ?? "尚未选择文件夹";
            SyncGripSelection();
            SyncSensitivityInputs();
            SyncAutoStart();
            LoadLatestSummaryFromDisk();

            if (!checkedPending)
            {
                checkedPending = true;
                try
                {
                    foreach (var file in Directory.GetFiles(settings.Spool, "*.capture").OrderBy(f => f))
                        queued.Enqueue(file);
                }
                catch { }
            }

            if (inTray && !string.IsNullOrEmpty(settings.ReportFolder))
            {
                // Create handle silently so WM_INPUT works in tray mode
                var h = Handle;
                Opacity = 0;
                ShowInTaskbar = false;
                Hide();
                Opacity = 1;
                ShowInTaskbar = true;
            }
            else
            {
                ShowSettings();
            }

            RefreshControls();
            timer.Start();
            if (queued.Count > 0 && !string.IsNullOrEmpty(settings.ReportFolder))
                PublishPending();
        }

        private void SyncGripSelection()
        {
            changingGrip = true;
            try
            {
                string target = settings.GripStyle ?? "relaxed_claw";
                int idx = 1;
                for (int i = 0; i < GripOptions.Length; i++)
                {
                    if (string.Equals(GripOptions[i].Key, target, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
                gripCombo.SelectedIndex = idx;
            }
            finally
            {
                changingGrip = false;
            }
        }

        private void SyncSensitivityInputs()
        {
            changingSens = true;
            try
            {
                var p = settings.Sensitivity ?? SensitivityDetector.AutoDetect(null);
                dpiBox.Text = (p.dpi > 0 ? p.dpi : 800).ToString();
                sensBox.Text = p.sens > 0 ? p.sens.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : "";
                string norm = SensitivityDetector.NormalizeScale(p.scale);
                int idx = 0;
                for (int i = 0; i < ScaleOptions.Length; i++)
                {
                    if (ScaleOptions[i].Key == norm) { idx = i; break; }
                }
                scaleCombo.SelectedIndex = idx;
            }
            finally
            {
                changingSens = false;
            }
        }

        private void SaveSensFromInputs()
        {
            if (changingSens) return;
            int dpi;
            if (!int.TryParse(dpiBox.Text.Trim(), out dpi) || dpi < 100 || dpi > 32000) return;
            double sens = 0;
            double.TryParse(sensBox.Text.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sens);
            var sc = scaleCombo.SelectedItem as ScaleOption;
            string scale = sc != null ? sc.Key : "valorant";

            var cur = settings.Sensitivity ?? new SensitivityProfile();
            cur.dpi = dpi;
            cur.sens = sens > 0 ? Math.Round(sens, 4) : 0;
            cur.scale = scale;
            cur.detectedFrom = "手动设置 (" + SensitivityDetector.ScaleDisplayName(scale) + ")";
            settings.SaveSensitivityProfile(cur);

            if (cur.sens > 0)
            {
                double cm = SensitivityDetector.ComputeCm360(cur.dpi, cur.sens, cur.scale);
                saveStatus.Text = "灵敏度已保存：DPI " + cur.dpi + " · 灵敏度 " + cur.sens.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "（约 " + cm.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " cm/360°）";
                saveStatus.ForeColor = Theme.Cyan;
            }
        }

        private void AutoReadSensitivity()
        {
            var detected = SensitivityDetector.AutoDetect(null);
            // Keep user's DPI if Aimlabs didn't report one
            int curDpi;
            if (detected.aimlabsDpi < 100 && int.TryParse(dpiBox.Text.Trim(), out curDpi) && curDpi >= 100 && curDpi <= 32000)
                detected.dpi = curDpi;

            settings.SaveSensitivityProfile(detected);
            SyncSensitivityInputs();

            if (detected.sens > 0)
            {
                double cm = SensitivityDetector.ComputeCm360(detected.dpi, detected.sens, detected.scale);
                saveStatus.Text = detected.detectedFrom + " · " + detected.sens.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "（DPI " + detected.dpi + " ≈ " + cm.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " cm/360°，请核对实际 DPI）";
                saveStatus.ForeColor = Theme.Emerald;
            }
            else
            {
                saveStatus.Text = "未在本地找到 KovaaK’s / Aimlabs 灵敏度配置，请直接在左侧手动填写 DPI 与灵敏度。";
                saveStatus.ForeColor = Theme.Amber;
            }
        }

        private void LoadLatestSummaryFromDisk()
        {
            latestSummary = settings.LoadLatestSummary();
            if (latestSummary != null && !string.IsNullOrEmpty(latestSummary.reportPath) && File.Exists(latestSummary.reportPath))
            {
                reportPath = latestSummary.reportPath;
            }
            else if (!string.IsNullOrEmpty(settings.ReportFolder) && Directory.Exists(settings.ReportFolder))
            {
                try
                {
                    var newestHtml = Directory.GetFiles(settings.ReportFolder, "*.html")
                        .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                        .FirstOrDefault();
                    if (!string.IsNullOrEmpty(newestHtml))
                        reportPath = newestHtml;
                }
                catch { }
            }
            UpdateSummaryCard();
        }

        private void UpdateSummaryCard()
        {
            if (latestSummary != null && (latestSummary.topPercentile > 0 || latestSummary.overallScore > 0))
            {
                int pct = latestSummary.topPercentile > 0
                    ? latestSummary.topPercentile
                    : TraceAnalysis.ComputeGlobalTopPercentile(latestSummary.overallScore);
                scoreRing.HasScore = true;
                scoreRing.TopPercentile = pct;
                scoreRing.Invalidate();

                summaryHeader.Text = !string.IsNullOrEmpty(latestSummary.bestProjectPraise)
                    ? latestSummary.bestProjectPraise
                    : ((latestSummary.source ?? "训练复盘") + "  ·  " + (latestSummary.recordedAt ?? ""));
                summaryStyle.Text = !string.IsNullOrEmpty(latestSummary.bestProjectDetail)
                    ? latestSummary.bestProjectDetail
                    : ((latestSummary.styleLabel ?? "综合轨迹") + "  |  " +
                        latestSummary.clicks + " 次点击  ·  " + latestSummary.durationSec.ToString("0.0") + " 秒");
                summaryStrength.Text = "◆ 亮点优势：" + (latestSummary.topStrength ?? "表现稳健");
                string tensionPart = latestSummary.tensionIndex > 0
                    ? ("  |  紧张度 " + latestSummary.tensionIndex + " (" + (latestSummary.tensionLabel ?? "").Split('·')[0].Trim() + ")")
                    : "";
                summaryFocus.Text = "▲ 核心短板：" + (latestSummary.topFocus ?? "持续打磨细节") + tensionPart;
                summaryDrill.Text = "▸ 建议练习：" + (latestSummary.topDrill ?? "见报告内推荐课表");
            }
            else if (!string.IsNullOrEmpty(reportPath) && File.Exists(reportPath))
            {
                scoreRing.HasScore = false;
                scoreRing.Invalidate();
                summaryHeader.Text = "已检测到历史报告（点击下方导入 CSV 可升级为新版）";
                summaryStyle.Text = Path.GetFileName(reportPath);
                summaryStrength.Text = "◆ 新版支持：六维项目评分 + 轨迹识别 + 鼓励与问题分析";
                summaryFocus.Text = "▲ 教练反馈：先鼓励优势、再分析问题、最后给出可落地建议";
                summaryDrill.Text = "▸ 练枪项目：自动匹配 KovaaK’s 与 Aimlabs 场景及 20 分钟课表";
            }
            else
            {
                scoreRing.HasScore = false;
                scoreRing.Invalidate();
            }
        }

        private void SaveSummaryFromReport(ReportData data, string htmlPath)
        {
            if (data == null) return;
            var best = data.scoreItems != null && data.scoreItems.Count > 0
                ? data.scoreItems.OrderByDescending(x => x.score).First()
                : null;
            var worst = data.scoreItems != null && data.scoreItems.Count > 0
                ? data.scoreItems.OrderBy(x => x.score).First()
                : null;
            var drill = data.recommendedDrills != null && data.recommendedDrills.Count > 0
                ? data.recommendedDrills[0]
                : null;

            latestSummary = new LatestSummary
            {
                source = data.source,
                recordedAt = data.recordedAt,
                reportPath = htmlPath,
                styleLabel = data.styleLabel,
                topPercentile = data.topPercentile,
                bestProjectName = data.bestProjectName,
                bestProjectPraise = data.bestProjectPraise,
                bestProjectDetail = data.bestProjectDetail,
                overallScore = data.overallScore,
                clicks = data.clicks,
                durationSec = data.durationMs / 1000.0,
                topStrength = best != null ? (best.name + " " + best.pbPct + "% PB (" + best.metricValue + ")") : "状态在线",
                topFocus = worst != null ? (worst.name + " " + worst.pbPct + "% PB (" + worst.metricValue + ")") : "均衡提升",
                topDrill = drill != null ? (drill.targetType + " · " + drill.kovaaksName.Split('/')[0].Trim()) : "见复盘报告",
                tensionIndex = data.tension != null ? data.tension.index : 0,
                tensionLabel = data.tension != null ? data.tension.label : ""
            };
            settings.SaveLatestSummary(latestSummary);
            UpdateSummaryCard();
        }

        private void ShowSettings()
        {
            ShowInTaskbar = true;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void Poll()
        {
            if (stopped) return;

            try
            {
                if (showRequest != null && showRequest.WaitOne(0))
                    ShowSettings();
            }
            catch { }

            if (string.IsNullOrEmpty(settings.ReportFolder))
            {
                statusPill.SetState("请先选择报告目录", Theme.Amber, Color.FromArgb(46, 33, 14), Color.FromArgb(120, 74, 18), Color.FromArgb(253, 230, 138));
                return;
            }

            processes = Native.RunningGames();
            var runningGames = new HashSet<Game>(processes.Values);

            // Start recordings for newly running games
            foreach (Game g in runningGames)
            {
                if (!active.ContainsKey(g) && !failed.Contains(g))
                {
                    try
                    {
                        active[g] = new GameRecording(g, settings.Spool);
                    }
                    catch (Exception ex)
                    {
                        FailedToRecord(g, ex);
                    }
                }
            }

            // Finish recordings for exited games
            foreach (Game g in active.Keys.ToList())
            {
                if (!runningGames.Contains(g))
                {
                    var rec = active[g];
                    active.Remove(g);
                    Finish(rec);
                }
                else
                {
                    try { active[g].Checkpoint(); }
                    catch (Exception ex) { FailRecording(active[g], ex); }
                }
            }

            foreach (Game g in failed.ToList())
            {
                if (!runningGames.Contains(g)) failed.Remove(g);
            }

            UpdateForeground();
            UpdateRawRegistration();

            if (active.Count > 0)
            {
                string activeNames = string.Join(" · ", active.Values.Select(rec => Games.Label(rec.Game) + " (" + rec.Samples.ToString("N0") + ")"));
                statusPill.SetState("正在录制 " + active.Keys.Select(Games.Label).First(), Theme.Emerald, Color.FromArgb(10, 46, 36), Color.FromArgb(16, 128, 92), Color.FromArgb(167, 243, 208));
                activityDetail.Text = "正在记录 " + activeNames + " · 可随时点击「即时生成报告」边打边看，录制不中断";
                tray.Text = "AimTrace · 正在录制";

                // Warn new users clearly if game has been running >= 15s with 0 samples (typical Admin/UIPI mismatch!)
                var zeroRec = active.Values.FirstOrDefault(r => r.Samples == 0 && (DateTime.Now - r.StartedAt).TotalSeconds >= 15.0);
                if (zeroRec != null && !saving && string.IsNullOrEmpty(saveStatus.Text))
                {
                    saveStatus.Text = "提示：已检测到 " + Games.Label(zeroRec.Game) + " 但尚未收到鼠标输入（若游戏以管理员运行，请右键以管理员运行 AimTrace）";
                    saveStatus.ForeColor = Theme.Amber;
                }
            }
            else if (failed.Count > 0)
            {
                statusPill.SetState("记录中断", Theme.Coral, Color.FromArgb(52, 18, 28), Color.FromArgb(136, 32, 54), Color.FromArgb(254, 205, 211));
                tray.Text = "AimTrace · 记录异常";
            }
            else
            {
                statusPill.SetState("监控中 · 等待游戏", Theme.Cyan, Color.FromArgb(12, 38, 52), Color.FromArgb(24, 92, 118), Color.FromArgb(165, 243, 252));
                activityDetail.Text = "开启 KovaaK’s 或 Aimlabs 自动开始 · 仅记录前台游戏 · 关闭窗口驻留托盘";
                tray.Text = "AimTrace · 等待游戏启动";
            }

            bool wantLive = active.Count > 0 && !saving && !string.IsNullOrEmpty(settings.ReportFolder);
            if (liveReportBtn.Enabled != wantLive)
                RefreshControls();
        }

        private void UpdateForeground()
        {
            foreground = Native.GetForegroundWindow();
            foregroundRecording = null;
            if (active.Count == 0 || foreground == IntPtr.Zero) return;
            int pid = Native.ProcessId(foreground);
            Game g;
            if (processes.TryGetValue(pid, out g))
            {
                GameRecording rec;
                if (active.TryGetValue(g, out rec))
                    foregroundRecording = rec;
            }
        }

        private void UpdateRawRegistration()
        {
            bool want = active.Count > 0;
            if (want == rawRegistered) return;
            if (Native.ListenForMouse(Handle, want))
            {
                rawRegistered = want;
            }
            else if (want)
            {
                saveStatus.Text = "Windows 未能更新鼠标记录状态，请检查权限或重试。";
                saveStatus.ForeColor = Theme.Coral;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_INPUT && active.Count > 0)
            {
                Record(m.LParam);
            }
            base.WndProc(ref m);
        }

        private void Record(IntPtr rawHandle)
        {
            UpdateForeground();
            if (foregroundRecording == null) return;
            int dx, dy;
            bool down, up;
            if (!Native.ReadMouse(rawHandle, ref inputBuffer, out dx, out dy, out down, out up))
                return;

            try
            {
                foregroundRecording.Record(dx, dy, down, up);
            }
            catch (Exception ex)
            {
                FailRecording(foregroundRecording, ex);
            }
        }

        private void FailRecording(GameRecording recording, Exception error)
        {
            active.Remove(recording.Game);
            if (foregroundRecording == recording) foregroundRecording = null;
            recording.Dispose();
            FailedToRecord(recording.Game, error);
        }

        private void FailedToRecord(Game game, Exception error)
        {
            failed.Add(game);
            saveStatus.Text = Games.Label(game) + " 记录失败 · " + error.Message;
            saveStatus.ForeColor = Theme.Coral;
        }

        private void Finish(GameRecording recording)
        {
            if (foregroundRecording == recording) foregroundRecording = null;
            recording.Dispose();
            queued.Enqueue(recording.Csv);
            PublishPending();
        }

        private async void PublishPending()
        {
            if (saving || queued.Count == 0 || string.IsNullOrEmpty(settings.ReportFolder))
                return;

            saving = true;
            RefreshControls();
            saveStatus.Text = "正在分析轨迹、计算六维评分并生成教练复盘报告...";
            saveStatus.ForeColor = Theme.Cyan;

            var retryFiles = new List<string>();
            string firstError = null;
            string folder = settings.ReportFolder;

            while (queued.Count > 0)
            {
                string next = queued.Dequeue();
                if (!File.Exists(next)) continue;

                try
                {
                    ReportData built = null;
                    string html = await Task.Run(() =>
                    {
                        ReportData d;
                        string path = Reports.Export(next, folder, settings, out d);
                        built = d;
                        return path;
                    });
                    reportPath = html;
                    SaveSummaryFromReport(built, html);
                    saveStatus.Text = "复盘报告已生成：" + Path.GetFileName(html) + "（全网约 " + built.percentileLabel + " 水平）";
                    saveStatus.ForeColor = Theme.Emerald;
                    try
                    {
                        tray.ShowBalloonTip(3500, "AimTrace 复盘报告已就绪",
                            built.styleLabel + " · 全网约 " + built.percentileLabel + " 水平，点击托盘打开查看复盘！",
                            ToolTipIcon.Info);
                    }
                    catch { }
                }
                catch (Exception ex)
                {
                    retryFiles.Add(next);
                    if (firstError == null) firstError = ex.Message;
                }
            }

            foreach (var f in retryFiles) queued.Enqueue(f);
            if (firstError != null)
            {
                saveStatus.Text = "保存报告失败 · " + firstError;
                saveStatus.ForeColor = Theme.Coral;
            }

            saving = false;
            RefreshControls();
        }

        private void ChooseFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择存放训练报告与 CSV 的文件夹";
                if (!string.IsNullOrEmpty(settings.ReportFolder) && Directory.Exists(settings.ReportFolder))
                    dlg.SelectedPath = settings.ReportFolder;

                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    settings.SelectFolder(dlg.SelectedPath);
                    locationBox.Text = settings.ReportFolder;
                    saveStatus.Text = "报告保存目录已更新。";
                    saveStatus.ForeColor = Theme.Emerald;
                    LoadLatestSummaryFromDisk();
                    RefreshControls();
                    PublishPending();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "AimTrace 设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void SyncAutoStart()
        {
            changingAutoStart = true;
            try
            {
                autoStartToggle.Checked = settings.StartsAtLogon(Application.ExecutablePath);
            }
            catch (Exception ex)
            {
                saveStatus.Text = "无法读取登录启动设置 · " + ex.Message;
                saveStatus.ForeColor = Theme.Amber;
            }
            finally
            {
                changingAutoStart = false;
            }
        }

        private void ChangeAutoStart()
        {
            if (changingAutoStart) return;
            try
            {
                settings.SetStartup(Application.ExecutablePath, autoStartToggle.Checked);
                saveStatus.Text = autoStartToggle.Checked ? "已开启开机自启动后台监控。" : "已关闭开机自启动。";
                saveStatus.ForeColor = Theme.Cyan;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "登录启动", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                SyncAutoStart();
            }
        }

        private async void ImportCsv()
        {
            if (string.IsNullOrEmpty(settings.ReportFolder))
            {
                ChooseFolder();
                if (string.IsNullOrEmpty(settings.ReportFolder)) return;
            }

            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择 AimTrace 轨迹 CSV 文件";
                dlg.Filter = "CSV 轨迹文件 (*.csv)|*.csv|所有文件 (*.*)|*.*";
                if (Directory.Exists(settings.ReportFolder)) dlg.InitialDirectory = settings.ReportFolder;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string path = dlg.FileName;
                string folder = settings.ReportFolder;

                saving = true;
                RefreshControls();
                saveStatus.Text = "正在解析 CSV 并生成六维教练复盘报告...";
                saveStatus.ForeColor = Theme.Cyan;

                try
                {
                    ReportData built = null;
                    string html = await Task.Run(() =>
                    {
                        ReportData d;
                        string outPath = Reports.Import(path, folder, settings, out d);
                        built = d;
                        return outPath;
                    });
                    reportPath = html;
                    SaveSummaryFromReport(built, html);
                    saveStatus.Text = "导入分析完成：" + Path.GetFileName(html) + "（全网约 " + built.percentileLabel + " 水平）";
                    saveStatus.ForeColor = Theme.Emerald;
                    OpenPath(html);
                }
                catch (Exception ex)
                {
                    saveStatus.Text = "导入失败 · " + ex.Message;
                    saveStatus.ForeColor = Theme.Coral;
                }
                finally
                {
                    saving = false;
                    RefreshControls();
                }
            }
        }

        private async void GenerateLiveReport()
        {
            if (saving) return;
            if (string.IsNullOrEmpty(settings.ReportFolder))
            {
                ChooseFolder();
                if (string.IsNullOrEmpty(settings.ReportFolder)) return;
            }
            if (active.Count == 0)
            {
                saveStatus.Text = "当前未检测到运行中的练枪游戏，打开 KovaaK’s 或 Aimlabs 后即可随时即时生成报告。";
                saveStatus.ForeColor = Theme.Amber;
                return;
            }

            var rec = active.Values.OrderByDescending(r => r.Samples).FirstOrDefault();
            if (rec == null) return;
            if (rec.Samples < 15)
            {
                saveStatus.Text = "当前仅采集到 " + rec.Samples + " 条样本，请先在 " + Games.Label(rec.Game) + " 里练习几秒后再点即时生成。";
                saveStatus.ForeColor = Theme.Amber;
                return;
            }

            string folder = settings.ReportFolder;
            string snapCsv;
            Game targetGame = rec.Game;
            DateTime sessionStart = rec.StartedAt;
            long sampleSnap = rec.Samples;
            try
            {
                // Fast <5ms flush & shared-read copy on UI thread; recording continues uninterrupted!
                snapCsv = rec.CreateSnapshotCsv();
            }
            catch (Exception ex)
            {
                saveStatus.Text = "读取实时快照失败 · " + ex.Message;
                saveStatus.ForeColor = Theme.Coral;
                return;
            }

            saving = true;
            RefreshControls();
            saveStatus.Text = "正在生成实时复盘报告（" + Games.Label(targetGame) + " · " + sampleSnap.ToString("N0") + " 条样本 · 后台继续录制）...";
            saveStatus.ForeColor = Theme.Cyan;

            try
            {
                ReportData built = null;
                string html = await Task.Run(() =>
                {
                    ReportData d;
                    string outPath = Reports.ExportSnapshot(snapCsv, targetGame, sessionStart, folder, settings, out d);
                    built = d;
                    return outPath;
                });
                reportPath = html;
                SaveSummaryFromReport(built, html);
                saveStatus.Text = "实时报告已生成（后台仍在继续录制 " + Games.Label(targetGame) + "）· " + built.percentileLabel;
                saveStatus.ForeColor = Theme.Emerald;
                OpenPath(html);
            }
            catch (Exception ex)
            {
                saveStatus.Text = "实时报告生成失败 · " + ex.Message;
                saveStatus.ForeColor = Theme.Coral;
            }
            finally
            {
                saving = false;
                RefreshControls();
                if (queued.Count > 0) PublishPending();
            }
        }

        private void RefreshControls()
        {
            bool hasFolder = !string.IsNullOrEmpty(settings.ReportFolder);
            bool hasReport = !string.IsNullOrEmpty(reportPath) && File.Exists(reportPath);
            bool isRecording = active.Count > 0;
            liveReportBtn.Enabled = isRecording && !saving && hasFolder;
            liveReportBtn.Text = isRecording ? "即时生成报告（继续录制）" : "即时生成报告（待录制）";
            if (trayLiveReportItem != null) trayLiveReportItem.Enabled = liveReportBtn.Enabled;
            openFolderBtn.Enabled = hasFolder;
            openReportBtn.Enabled = hasReport;
            importCsvBtn.Enabled = !saving;
            retryBtn.Visible = queued.Count > 0 && !saving && hasFolder;
        }

        private void OpenFolder()
        {
            if (!string.IsNullOrEmpty(settings.ReportFolder))
            {
                try { Directory.CreateDirectory(settings.ReportFolder); } catch { }
                OpenPath(settings.ReportFolder);
            }
        }

        private void OpenPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "打开文件", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs args)
        {
            if (!quitting && args.CloseReason == CloseReason.UserClosing)
            {
                args.Cancel = true;
                Hide();
                return;
            }
            stopped = true;
            timer.Stop();
            if (rawRegistered)
            {
                Native.ListenForMouse(Handle, false);
                rawRegistered = false;
            }
            foreach (var rec in active.Values) rec.Dispose();
            active.Clear();
            base.OnFormClosing(args);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { tray.Visible = false; tray.Dispose(); } catch { }
                try { trayMenu.Dispose(); } catch { }
                try { timer.Dispose(); } catch { }
                try { appIcon.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
