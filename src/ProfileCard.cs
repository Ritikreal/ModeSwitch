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
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)) {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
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
            Color currentBg = _isActive ? Theme.AccentBg : (_isHovered ? Theme.SurfaceHover : Theme.Surface);
            if (_isPressed) currentBg = Theme.SurfaceHover;
            Color currentBorder = _isActive ? Theme.Accent : ((_isHovered || _isFocused) ? Theme.TextMuted : Theme.Border);

            using (GraphicsPath path = GetRoundedRectangle(rect, 9))
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, currentBg, _isActive ? Theme.Surface : Theme.SurfaceAlt, LinearGradientMode.ForwardDiagonal))
            using (Pen borderPen = new Pen(currentBorder, _isActive ? 1.5f : 1f)) {
                g.FillPath(bgBrush, path);
                g.DrawPath(borderPen, path);
                if (_isActive) {
                    for (int i = 1; i <= 3; i++) {
                        using (Pen glow = new Pen(Color.FromArgb(35 / i, Theme.Accent), i * 3f)) g.DrawPath(glow, path);
                    }
                }
            }

            if (_isActive) {
                using (SolidBrush barBrush = new SolidBrush(Theme.Accent)) {
                    g.FillRectangle(barBrush, 2, 12, 3, Math.Max(8, Height - 24));
                }
            }

            float scale = g.DpiX / 96f;
            int pad = (int)(12 * scale);
            int iconSize = (int)(28 * scale);
            Rectangle iconBox = new Rectangle(pad, pad, iconSize, iconSize);
            using (GraphicsPath iconPath = GetRoundedRectangle(iconBox, Math.Max(2, (int)(6 * scale))))
            using (SolidBrush iconBg = new SolidBrush(_isActive ? Theme.AccentBg : Theme.SurfaceAlt))
            using (Pen pen = new Pen(_isActive ? Theme.AccentBright : Theme.TextSecondary, Math.Max(1f, 1.5f * scale))) {
                g.FillPath(iconBg, iconPath);
                var state = g.Save();
                g.TranslateTransform(iconBox.X + iconSize / 2f, iconBox.Y + iconSize / 2f);
                g.ScaleTransform(scale, scale);
                pen.Width = 1.5f;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (ProfileKey == "Everyday") {
                    g.DrawRectangle(pen, -8, -6, 16, 11); g.DrawLine(pen, 0, 5, 0, 8); g.DrawLine(pen, -5, 8, 5, 8);
                } else if (ProfileKey == "Gaming") {
                    g.DrawEllipse(pen, -9, -5, 18, 11); g.DrawLine(pen, -6, 0, -2, 0); g.DrawLine(pen, -4, -2, -4, 2); g.DrawEllipse(pen, 3, -2, 1, 1); g.DrawEllipse(pen, 6, 1, 1, 1);
                } else if (ProfileKey == "Development") {
                    g.DrawLines(pen, new Point[] { new Point(-3,-5), new Point(-8,0), new Point(-3,5) }); g.DrawLines(pen, new Point[] { new Point(3,-5), new Point(8,0), new Point(3,5) });
                } else {
                    for (int y = -6; y <= 6; y += 6) { g.DrawLine(pen, -8,y,8,y); g.DrawEllipse(pen, y / 2 - 2,y - 2,4,4); }
                }
                g.Restore(state);
            }
            int x = pad + iconSize + (int)(10 * scale);
            int badgeWidth = (int)(58 * scale);
            int width = Math.Max(1, Width - x - pad - (_isActive ? badgeWidth + pad : 0));
            using (StringFormat single = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (SolidBrush title = new SolidBrush(Enabled ? Theme.TextPrimary : Theme.TextMuted))
            using (SolidBrush secondary = new SolidBrush(Theme.TextSecondary))
            using (SolidBrush detail = new SolidBrush(_isActive ? Theme.AccentBright : Theme.TextSecondary)) {
                g.DrawString(Title ?? "", FontTitle, title, new RectangleF(x, pad, width, 20 * scale), single);
                g.DrawString(Subtitle ?? "", FontSubtitle, secondary, new RectangleF(x, pad + 21 * scale, Math.Max(1, Width-x-pad), 18 * scale), single);
                g.DrawString(DetailText ?? "", FontDetail, detail, new RectangleF(x, pad + 42 * scale, Math.Max(1, Width-x-pad), Math.Max(1, Height-pad-42*scale)));
            }
            if (_isActive) {
                Rectangle badgeRect = new Rectangle(Width-badgeWidth-pad, pad, badgeWidth, (int)(20*scale));
                using (GraphicsPath badgePath = GetRoundedRectangle(badgeRect, Math.Max(2,(int)(8*scale))))
                using (SolidBrush badgeBg = new SolidBrush(Theme.AccentBg))
                using (SolidBrush badgeFg = new SolidBrush(Theme.AccentBright))
                using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
                    g.FillPath(badgeBg,badgePath); g.DrawString("ACTIVE",FontBadge,badgeFg,badgeRect,center);
                }
            }
            if (_isFocused) {
                Rectangle focus = Rectangle.Inflate(rect, -5, -5);
                if (focus.Width > 0 && focus.Height > 0) ControlPaint.DrawFocusRectangle(g, focus);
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
