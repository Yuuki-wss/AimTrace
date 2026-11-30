using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AimTrace
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 17, 26);          // #0B111A
        public static readonly Color Card = Color.FromArgb(19, 28, 43);        // #131C2B
        public static readonly Color CardAlt = Color.FromArgb(24, 35, 53);     // #182335
        public static readonly Color Border = Color.FromArgb(37, 52, 74);      // #25344A
        public static readonly Color TextPrimary = Color.FromArgb(241, 245, 249); // #F1F5F9
        public static readonly Color TextMuted = Color.FromArgb(148, 163, 184);   // #94A3B8
        public static readonly Color TextDim = Color.FromArgb(100, 116, 139);     // #64748B
        public static readonly Color Emerald = Color.FromArgb(16, 185, 129);      // #10B981
        public static readonly Color EmeraldHover = Color.FromArgb(5, 150, 105);  // #059669
        public static readonly Color Cyan = Color.FromArgb(34, 211, 238);         // #22D3EE
        public static readonly Color Amber = Color.FromArgb(245, 158, 11);        // #F59E0B
        public static readonly Color Coral = Color.FromArgb(244, 63, 94);         // #F43F5E
        public static readonly Color InputBg = Color.FromArgb(13, 20, 31);        // #0D141F

        public static GraphicsPath RoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color GradeColor(int score)
        {
            if (score >= 86) return Emerald;
            if (score >= 76) return Cyan;
            if (score >= 65) return Amber;
            return Coral;
        }
    }

    public static class AppIconFactory
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Bitmap RenderLogoBitmap(int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                int pad = Math.Max(1, size / 16);
                var bgRect = new Rectangle(pad, pad, size - pad * 2, size - pad * 2);
                using (var path = Theme.RoundedRect(bgRect, Math.Max(4, size / 4)))
                using (var br = new LinearGradientBrush(bgRect, Color.FromArgb(15, 32, 48), Color.FromArgb(10, 18, 30), 45f))
                using (var border = new Pen(Color.FromArgb(34, 211, 238), Math.Max(1f, size / 24f)))
                {
                    g.FillPath(br, path);
                    g.DrawPath(border, path);
                }

                float cx = size * 0.5f;
                float cy = size * 0.5f;
                float r = size * 0.27f;

                // Glowing trace curve sweeping into crosshair center
                using (var tracePen = new Pen(Theme.Emerald, Math.Max(1.6f, size / 13f)))
                {
                    tracePen.StartCap = LineCap.Round;
                    tracePen.EndCap = LineCap.Round;
                    g.DrawBezier(tracePen,
                        size * 0.18f, size * 0.78f,
                        size * 0.30f, size * 0.62f,
                        size * 0.42f, size * 0.56f,
                        cx, cy);
                }

                // Crosshair ring + ticks
                using (var ringPen = new Pen(Theme.Cyan, Math.Max(1.2f, size / 18f)))
                {
                    g.DrawEllipse(ringPen, cx - r, cy - r, r * 2, r * 2);
                    float tIn = r * 0.65f;
                    float tOut = r * 1.32f;
                    g.DrawLine(ringPen, cx, cy - tOut, cx, cy - tIn);
                    g.DrawLine(ringPen, cx, cy + tIn, cx, cy + tOut);
                    g.DrawLine(ringPen, cx - tOut, cy, cx - tIn, cy);
                    g.DrawLine(ringPen, cx + tIn, cy, cx + tOut, cy);
                }

                // Target center dot
                float dot = Math.Max(2f, size * 0.08f);
                using (var dotBrush = new SolidBrush(Color.FromArgb(245, 158, 11)))
                {
                    g.FillEllipse(dotBrush, cx - dot, cy - dot, dot * 2, dot * 2);
                }
            }
            return bmp;
        }

        public static Icon CreateAppIcon(int size)
        {
            using (var bmp = RenderLogoBitmap(size))
            {
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (var temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
    }

    public sealed class RoundedCard : Panel
    {
        public int CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }

        public RoundedCard()
        {
            CornerRadius = 12;
            FillColor = Theme.Card;
            BorderColor = Theme.Border;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.RoundedRect(rect, CornerRadius))
            using (var fill = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public sealed class ModernButton : Control
    {
        private bool hovered;
        private bool pressed;

        public Color BaseColor { get; set; }
        public Color HoverColor { get; set; }
        public Color BorderColor { get; set; }
        public int CornerRadius { get; set; }
        public bool IsPrimary { get; set; }

        public ModernButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            CornerRadius = 8;
            BaseColor = Theme.CardAlt;
            HoverColor = Color.FromArgb(34, 48, 72);
            BorderColor = Theme.Border;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            Height = 36;
        }

        public void ApplyPrimaryStyle()
        {
            IsPrimary = true;
            BaseColor = Theme.Emerald;
            HoverColor = Theme.EmeraldHover;
            BorderColor = Color.FromArgb(52, 211, 153);
            ForeColor = Color.FromArgb(6, 20, 16);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            Invalidate();
        }

        public void ApplyAccentStyle()
        {
            IsPrimary = true;
            BaseColor = Color.FromArgb(14, 165, 233);
            HoverColor = Color.FromArgb(56, 189, 248);
            BorderColor = Color.FromArgb(125, 211, 252);
            ForeColor = Color.FromArgb(6, 18, 28);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill;
            Color textCol;
            Color border;

            if (!Enabled)
            {
                fill = Color.FromArgb(22, 30, 44);
                textCol = Theme.TextDim;
                border = Color.FromArgb(30, 41, 59);
            }
            else if (pressed)
            {
                fill = IsPrimary ? Color.FromArgb(4, 120, 87) : Color.FromArgb(20, 31, 48);
                textCol = ForeColor;
                border = BorderColor;
            }
            else if (hovered)
            {
                fill = HoverColor;
                textCol = ForeColor;
                border = IsPrimary ? Color.FromArgb(110, 231, 183) : Theme.Cyan;
            }
            else
            {
                fill = BaseColor;
                textCol = ForeColor;
                border = BorderColor;
            }

            using (var path = Theme.RoundedRect(rect, CornerRadius))
            using (var br = new SolidBrush(fill))
            using (var pen = new Pen(border, 1f))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                rect,
                textCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public sealed class ModernToggle : Control
    {
        private bool isChecked;
        private bool hovered;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                var h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public ModernToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Regular);
            ForeColor = Theme.TextPrimary;
            Height = 28;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(BackColor);

            int trackW = 40;
            int trackH = 22;
            int trackY = (Height - trackH) / 2;
            var trackRect = new Rectangle(0, trackY, trackW, trackH);

            Color trackCol = isChecked ? Theme.Emerald : (hovered ? Color.FromArgb(51, 65, 85) : Color.FromArgb(37, 52, 74));
            using (var path = Theme.RoundedRect(trackRect, trackH / 2))
            using (var br = new SolidBrush(trackCol))
            {
                e.Graphics.FillPath(br, path);
            }

            int knobSize = 16;
            int knobX = isChecked ? (trackW - knobSize - 3) : 3;
            int knobY = trackY + 3;
            using (var knobBr = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(knobBr, knobX, knobY, knobSize, knobSize);
            }

            var textRect = new Rectangle(trackW + 10, 0, Width - trackW - 10, Height);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                textRect,
                Enabled ? ForeColor : Theme.TextDim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public sealed class StatusPill : Control
    {
        public Color DotColor { get; set; }
        public Color PillBg { get; set; }
        public Color PillBorder { get; set; }

        public StatusPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            DotColor = Theme.Emerald;
            PillBg = Color.FromArgb(14, 42, 42);
            PillBorder = Color.FromArgb(20, 83, 74);
            ForeColor = Color.FromArgb(167, 243, 208);
            Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Bold);
            Height = 28;
        }

        public void SetState(string text, Color dot, Color bg, Color border, Color fg)
        {
            Text = text;
            DotColor = dot;
            PillBg = bg;
            PillBorder = border;
            ForeColor = fg;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.RoundedRect(rect, Height / 2))
            using (var br = new SolidBrush(PillBg))
            using (var pen = new Pen(PillBorder, 1f))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }

            int dotSize = 8;
            int dotX = 11;
            int dotY = (Height - dotSize) / 2;
            using (var glow = new SolidBrush(Color.FromArgb(70, DotColor)))
                e.Graphics.FillEllipse(glow, dotX - 3, dotY - 3, dotSize + 6, dotSize + 6);
            using (var dotBr = new SolidBrush(DotColor))
                e.Graphics.FillEllipse(dotBr, dotX, dotY, dotSize, dotSize);

            var textRect = new Rectangle(dotX + dotSize + 7, 0, Width - (dotX + dotSize + 15), Height);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                textRect,
                ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public sealed class ScoreRingControl : Control
    {
        public int TopPercentile { get; set; } // e.g. 26 => "前 26%"
        public bool HasScore { get; set; }

        public ScoreRingControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Size = new Size(88, 88);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(BackColor);

            int pad = 7;
            var rect = new Rectangle(pad, pad, Width - pad * 2, Height - pad * 2);

            using (var trackPen = new Pen(Color.FromArgb(30, 44, 64), 6.5f))
            {
                e.Graphics.DrawEllipse(trackPen, rect);
            }

            if (HasScore && TopPercentile > 0)
            {
                int beat = Math.Max(5, Math.Min(99, 100 - TopPercentile));
                Color accent = TopPercentile <= 20 ? Theme.Emerald : (TopPercentile <= 45 ? Theme.Cyan : Theme.Amber);
                float sweep = Math.Max(18f, Math.Min(355f, beat / 100f * 360f));
                using (var arcPen = new Pen(accent, 6.5f))
                {
                    arcPen.StartCap = LineCap.Round;
                    arcPen.EndCap = LineCap.Round;
                    e.Graphics.DrawArc(arcPen, rect, -90f, sweep);
                }

                using (var numFont = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(e.Graphics, "前" + TopPercentile + "%", numFont,
                        new Rectangle(0, 0, Width, Height), accent,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            else
            {
                using (var f = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(e.Graphics, "待分析", f,
                        new Rectangle(0, 0, Width, Height), Theme.TextDim,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }
}
