using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ModeSwitch {
    public class ProfileCard : Control {
        public string ProfileKey { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string IconSymbol { get; set; }

        private bool _isActive;
        public bool IsActive {
            get { return _isActive; }
            set { if (_isActive != value) { _isActive = value; Invalidate(); } }
        }

        private bool _isHovered;
        private bool _isPressed;

        private static readonly Color Bg = Color.FromArgb(20, 22, 25);
        private static readonly Color BgHover = Color.FromArgb(27, 31, 34);
        private static readonly Color BgActive = Color.FromArgb(19, 34, 29);
        private static readonly Color Border = Color.FromArgb(42, 47, 52);
        private static readonly Color BorderActive = Color.FromArgb(35, 150, 111);
        private static readonly Color Accent = Color.FromArgb(52, 211, 153);
        private static readonly Color TextPrimary = Color.FromArgb(245, 247, 249);
        private static readonly Color TextSecondary = Color.FromArgb(157, 165, 174);

        public ProfileCard() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            MinimumSize = new Size(180, 220);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _isHovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _isHovered = false; _isPressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { _isPressed = true; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _isPressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF bounds = new RectangleF(1f, 1f, Math.Max(0, Width - 3f), Math.Max(0, Height - 3f));
            if (bounds.Width < 10 || bounds.Height < 10) return;

            Color background = _isActive ? BgActive : (_isHovered ? BgHover : Bg);
            Color outline = _isActive ? BorderActive : Border;
            if (_isPressed) background = Color.FromArgb(31, 39, 36);

            using (GraphicsPath path = Rounded(bounds, 14f))
            using (SolidBrush fill = new SolidBrush(background))
            using (Pen borderPen = new Pen(outline, _isActive ? 1.5f : 1f)) {
                g.FillPath(fill, path);
                g.DrawPath(borderPen, path);
            }

            if (_isActive) {
                using (SolidBrush accent = new SolidBrush(Accent))
                    g.FillRoundedRectangleCompat(accent, new RectangleF(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, 3), 2);
            }

            float pad = Math.Max(20f, Math.Min(28f, Width * 0.09f));
            float iconSize = Math.Min(58f, Math.Max(46f, Width * 0.22f));
            RectangleF iconRect = new RectangleF(pad, 28f, iconSize, iconSize);
            using (GraphicsPath iconPath = Rounded(iconRect, 12f))
            using (SolidBrush iconBg = new SolidBrush(Color.FromArgb(31, 38, 39)))
            using (Pen iconBorder = new Pen(Color.FromArgb(48, 60, 59), 1f)) {
                g.FillPath(iconBg, iconPath);
                g.DrawPath(iconBorder, iconPath);
            }

            using (Font iconFont = new Font("Segoe UI Symbol", 25f, FontStyle.Regular, GraphicsUnit.Point))
            using (StringFormat centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush iconBrush = new SolidBrush(_isActive ? Accent : Color.FromArgb(213, 220, 224))) {
                g.DrawString(IconSymbol ?? "•", iconFont, iconBrush, iconRect, centered);
            }

            if (_isActive) {
                RectangleF badge = new RectangleF(Width - pad - 66f, 34f, 66f, 25f);
                using (GraphicsPath badgePath = Rounded(badge, 12f))
                using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(14, 69, 52)))
                using (Pen badgeBorder = new Pen(Color.FromArgb(34, 116, 86), 1f))
                using (StringFormat badgeFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (Font badgeFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush badgeText = new SolidBrush(Color.FromArgb(110, 231, 183))) {
                    g.FillPath(badgeBg, badgePath);
                    g.DrawPath(badgeBorder, badgePath);
                    g.DrawString("ACTIVE", badgeFont, badgeText, badge, badgeFormat);
                }
            }

            float titleY = iconRect.Bottom + 28f;
            using (Font titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(TextPrimary)) {
                g.DrawString(Title ?? ProfileKey ?? "Profile", titleFont, titleBrush, new PointF(pad, titleY));
            }

            float descriptionY = titleY + 34f;
            RectangleF descriptionRect = new RectangleF(pad, descriptionY, Math.Max(40f, Width - pad * 2f), Math.Max(35f, Height - descriptionY - 62f));
            using (Font descriptionFont = new Font("Segoe UI", 9.5f, FontStyle.Regular))
            using (SolidBrush descriptionBrush = new SolidBrush(TextSecondary))
            using (StringFormat descriptionFormat = new StringFormat { Trimming = StringTrimming.EllipsisWord, FormatFlags = StringFormatFlags.LineLimit }) {
                g.DrawString(Subtitle ?? "", descriptionFont, descriptionBrush, descriptionRect, descriptionFormat);
            }

            using (Font footerFont = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (SolidBrush footerBrush = new SolidBrush(_isActive ? Accent : Color.FromArgb(104, 113, 122))) {
                string footer = _isActive ? "CURRENT WORKSPACE" : "CLICK TO ACTIVATE";
                g.DrawString(footer, footerFont, footerBrush, new PointF(pad, Height - 34f));
            }
        }

        private static GraphicsPath Rounded(RectangleF rect, float radius) {
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            float d = r * 2f;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal static class GraphicsExtensions {
        public static void FillRoundedRectangleCompat(this Graphics graphics, Brush brush, RectangleF rect, float radius) {
            using (GraphicsPath path = new GraphicsPath()) {
                float d = radius * 2f;
                path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                graphics.FillPath(brush, path);
            }
        }
    }
}
