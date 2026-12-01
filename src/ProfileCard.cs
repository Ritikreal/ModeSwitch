using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ModeSwitch {
    public class ProfileCard : Control {
        public string ProfileKey { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string DetailText { get; set; }
        public string IconSymbol { get; set; }

        private bool _isActive;
        public bool IsActive {
            get { return _isActive; }
            set {
                if (_isActive != value) {
                    _isActive = value;
                    Invalidate();
                }
            }
        }

        private bool _isHovered;
        private bool _isPressed;
        private bool _isFocused;

        private static readonly Color ColorBgNormal = Color.FromArgb(23, 25, 29);
        private static readonly Color ColorBgHover = Color.FromArgb(31, 34, 40);
        private static readonly Color ColorBgActive = Color.FromArgb(18, 36, 29);
        private static readonly Color ColorBorderNormal = Color.FromArgb(44, 48, 56);
        private static readonly Color ColorBorderHover = Color.FromArgb(68, 74, 86);
        private static readonly Color ColorBorderActive = Color.FromArgb(16, 185, 129);
        private static readonly Color ColorBadgeBg = Color.FromArgb(6, 78, 59);

        private static readonly Font FontIcon = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private static readonly Font FontTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private static readonly Font FontSubtitle = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        private static readonly Font FontDetail = new Font("Segoe UI", 8f, FontStyle.Regular);
        private static readonly Font FontBadge = new Font("Segoe UI", 8f, FontStyle.Bold);

        public ProfileCard() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Canvas;
            Cursor = Cursors.Hand;
            Height = 76;
            TabStop = true;
        }

        public void SetDetail(string detail) {
            if (DetailText != detail) {
                DetailText = detail;
                Invalidate();
            }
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
                Focus();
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

        protected override void OnGotFocus(EventArgs e) {
            base.OnGotFocus(e);
            _isFocused = true;
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e) {
            base.OnLostFocus(e);
            _isFocused = false;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData) {
            if (keyData == Keys.Enter || keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e) {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush surfaceBrush = new SolidBrush(BackColor)) {
                g.FillRectangle(surfaceBrush, ClientRectangle);
            }

            Rectangle rect = new Rectangle(1, 1, Math.Max(10, Width - 3), Math.Max(10, Height - 3));
            Color currentBg = _isActive ? ColorBgActive : (_isHovered ? ColorBgHover : ColorBgNormal);
            if (_isPressed) currentBg = Color.FromArgb(24, 44, 36);
            Color currentBorder = _isActive ? ColorBorderActive : ((_isHovered || _isFocused) ? ColorBorderHover : ColorBorderNormal);

            using (GraphicsPath path = GetRoundedRectangle(rect, 9))
            using (SolidBrush bgBrush = new SolidBrush(currentBg))
            using (Pen borderPen = new Pen(currentBorder, _isActive ? 1.5f : 1f)) {
                g.FillPath(bgBrush, path);
                g.DrawPath(borderPen, path);
            }

            if (_isActive) {
                using (SolidBrush barBrush = new SolidBrush(Theme.Accent)) {
                    g.FillRectangle(barBrush, 2, 12, 3, Math.Max(8, Height - 24));
                }
            }

            int contentTop = Math.Max(10, (Height - 44) / 2);
            Rectangle iconBox = new Rectangle(16, contentTop + 2, 38, 38);
            using (GraphicsPath iconPath = GetRoundedRectangle(iconBox, 7))
            using (SolidBrush iconBgBrush = new SolidBrush(_isActive ? Color.FromArgb(14, 62, 46) : Color.FromArgb(32, 35, 42)))
            using (Pen iconBorderPen = new Pen(_isActive ? Theme.Accent : Color.FromArgb(52, 56, 66), 1f)) {
                g.FillPath(iconBgBrush, iconPath);
                g.DrawPath(iconBorderPen, iconPath);
            }

            using (StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush iconBrush = new SolidBrush(_isActive ? Theme.AccentBright : Theme.TextPrimary)) {
                g.DrawString(IconSymbol ?? "", FontIcon, iconBrush, iconBox, sfCenter);
            }

            int badgeReserve = _isActive ? 90 : 18;
            int textX = 66;
            int textW = Math.Max(80, Width - textX - badgeReserve);

            using (SolidBrush titleBrush = new SolidBrush(Theme.TextPrimary)) {
                g.DrawString(Title ?? "", FontTitle, titleBrush, new RectangleF(textX, contentTop - 2, textW, 20));
            }
            using (SolidBrush subBrush = new SolidBrush(Theme.TextSecondary)) {
                g.DrawString(Subtitle ?? "", FontSubtitle, subBrush, new RectangleF(textX, contentTop + 17, textW, 18));
            }
            if (!string.IsNullOrEmpty(DetailText)) {
                using (SolidBrush detBrush = new SolidBrush(_isActive ? Theme.AccentBright : Theme.TextMuted)) {
                    g.DrawString(DetailText, FontDetail, detBrush, new RectangleF(textX, contentTop + 34, textW, 16));
                }
            }

            if (_isActive) {
                int badgeWidth = 64;
                int badgeHeight = 22;
                Rectangle badgeRect = new Rectangle(Width - badgeWidth - 16, (Height - badgeHeight) / 2, badgeWidth, badgeHeight);
                using (GraphicsPath badgePath = GetRoundedRectangle(badgeRect, 11))
                using (SolidBrush badgeBg = new SolidBrush(ColorBadgeBg))
                using (Pen badgePen = new Pen(Theme.Accent, 1f))
                using (StringFormat sfBadge = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (SolidBrush badgeTextBrush = new SolidBrush(Theme.AccentBright)) {
                    g.FillPath(badgeBg, badgePath);
                    g.DrawPath(badgePen, badgePath);
                    g.DrawString("Active", FontBadge, badgeTextBrush, badgeRect, sfBadge);
                }
            }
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
