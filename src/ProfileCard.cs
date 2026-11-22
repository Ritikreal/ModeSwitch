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

        private bool _isActive = false;
        public bool IsActive {
            get { return _isActive; }
            set {
                if (_isActive != value) {
                    _isActive = value;
                    Invalidate();
                }
            }
        }

        private bool _isHovered = false;
        private bool _isPressed = false;

        private static readonly Color ColorBgNormal = Color.FromArgb(24, 24, 27);      // #18181B
        private static readonly Color ColorBgHover = Color.FromArgb(32, 32, 36);       // #202024
        private static readonly Color ColorBgActive = Color.FromArgb(21, 33, 27);      // #15211B
        private static readonly Color ColorBorderNormal = Color.FromArgb(39, 39, 42);  // #27272A
        private static readonly Color ColorBorderHover = Color.FromArgb(63, 63, 70);   // #3F3F46
        private static readonly Color ColorBorderActive = Color.FromArgb(5, 150, 105); // #059669
        private static readonly Color ColorAccentGreen = Color.FromArgb(16, 185, 129); // #10B981
        private static readonly Color ColorBadgeBg = Color.FromArgb(6, 78, 59);        // #064E3B
        private static readonly Color ColorTextPrimary = Color.FromArgb(250, 250, 250);// #FAFAFA
        private static readonly Color ColorTextSecondary = Color.FromArgb(161, 161, 170);// #A1A1AA

        private static readonly Font FontIcon = new Font("Segoe UI Emoji", 14f, FontStyle.Regular);
        private static readonly Font FontTitle = new Font("Segoe UI", 11f, FontStyle.Bold);
        private static readonly Font FontSubtitle = new Font("Segoe UI", 9f, FontStyle.Regular);
        private static readonly Font FontBadge = new Font("Segoe UI", 8f, FontStyle.Bold);

        public ProfileCard() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Height = 96;
        }

        protected override void OnMouseEnter(EventArgs e) {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) {
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            if (_isPressed) {
                _isPressed = false;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            GraphicsPath path = GetRoundedRectangle(rect, 8);

            Color currentBg = _isActive ? ColorBgActive : (_isHovered ? ColorBgHover : ColorBgNormal);
            Color currentBorder = _isActive ? ColorBorderActive : (_isHovered ? ColorBorderHover : ColorBorderNormal);

            using (SolidBrush bgBrush = new SolidBrush(currentBg)) {
                g.FillPath(bgBrush, path);
            }

            using (Pen borderPen = new Pen(currentBorder, 1.2f)) {
                g.DrawPath(borderPen, path);
            }

            // Draw Icon container
            Rectangle iconBox = new Rectangle(14, 16, 40, 40);
            GraphicsPath iconPath = GetRoundedRectangle(iconBox, 6);
            using (SolidBrush iconBgBrush = new SolidBrush(Color.FromArgb(28, 28, 32))) {
                g.FillPath(iconBgBrush, iconPath);
            }
            using (Pen iconBorderPen = new Pen(Color.FromArgb(42, 42, 48), 1f)) {
                g.DrawPath(iconBorderPen, iconPath);
            }

            // Draw Icon symbol
            using (StringFormat sfIcon = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
                RectangleF iconTextRect = new RectangleF(iconBox.X, iconBox.Y, iconBox.Width, iconBox.Height);
                using (SolidBrush textBrush = new SolidBrush(ColorTextPrimary)) {
                    g.DrawString(IconSymbol ?? "", FontIcon, textBrush, iconTextRect, sfIcon);
                }
            }

            // Draw Title & Subtitle
            int textX = 66;
            using (SolidBrush titleBrush = new SolidBrush(ColorTextPrimary)) {
                g.DrawString(Title ?? "", FontTitle, titleBrush, textX, 17);
            }

            using (SolidBrush subBrush = new SolidBrush(ColorTextSecondary)) {
                g.DrawString(Subtitle ?? "", FontSubtitle, subBrush, textX, 39);
            }

            // Draw Active Badge
            if (_isActive) {
                int badgeWidth = 60;
                int badgeHeight = 22;
                Rectangle badgeRect = new Rectangle(Width - badgeWidth - 18, (Height - badgeHeight) / 2, badgeWidth, badgeHeight);
                GraphicsPath badgePath = GetRoundedRectangle(badgeRect, 11);

                using (SolidBrush badgeBg = new SolidBrush(ColorBadgeBg)) {
                    g.FillPath(badgeBg, badgePath);
                }
                using (Pen badgePen = new Pen(ColorBorderActive, 1f)) {
                    g.DrawPath(badgePen, badgePath);
                }
                using (StringFormat sfBadge = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
                    using (SolidBrush badgeTextBrush = new SolidBrush(ColorAccentGreen)) {
                        g.DrawString("Active", FontBadge, badgeTextBrush, badgeRect, sfBadge);
                    }
                }
                badgePath.Dispose();
            }

            path.Dispose();
            iconPath.Dispose();
        }

        private static GraphicsPath GetRoundedRectangle(Rectangle rect, int radius) {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
