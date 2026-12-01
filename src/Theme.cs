using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    public class InvisibleScrollPanel : Panel {
        private const int ScrollMask = 0x00300000;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowScrollBar(IntPtr hwnd, int bar, bool show);
        protected override void OnLayout(LayoutEventArgs e) {
            base.OnLayout(e);
            if (IsHandleCreated) ShowScrollBar(Handle, 3, false);
        }
        public InvisibleScrollPanel() {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
        protected override CreateParams CreateParams {
            get { CreateParams cp = base.CreateParams; cp.Style &= ~ScrollMask; return cp; }
        }
        protected override void WndProc(ref Message m) {
            // Strip native scrollbar styles before Windows can paint them.
            if (m.Msg == 0x007C && m.WParam.ToInt64() == -16 && m.LParam != IntPtr.Zero) {
                int next = System.Runtime.InteropServices.Marshal.ReadInt32(m.LParam, 4);
                System.Runtime.InteropServices.Marshal.WriteInt32(m.LParam, 4, next & ~ScrollMask);
            }
            // Never let native non-client scrollbar painting expose a light track.
            if (m.Msg == 0x0085 && IsHandleCreated) ShowScrollBar(Handle, 3, false);
            base.WndProc(ref m);
            if (IsHandleCreated && (m.Msg == 0x0005 || m.Msg == 0x0047 || m.Msg == 0x0115 || m.Msg == 0x0114 || m.Msg == 0x020A))
                ShowScrollBar(Handle, 3, false);
        }
        internal void ScrollPage(int delta) { OnMouseWheel(new HandledMouseEventArgs(MouseButtons.None, 0, 0, 0, delta)); }
        protected override void OnMouseWheel(MouseEventArgs e) {
            if (!AutoScroll) { base.OnMouseWheel(e); return; }
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines == 0) return;
            int step = lines < 0 ? ClientSize.Height : lines * Math.Max(12, Font.Height);
            int current = -AutoScrollPosition.Y;
            int max = Math.Max(0, DisplayRectangle.Height - ClientSize.Height);
            int next = Math.Max(0, Math.Min(max, current - (int)(e.Delta / 120.0 * step)));
            AutoScrollPosition = new Point(-AutoScrollPosition.X, next);
            HandledMouseEventArgs handled = e as HandledMouseEventArgs;
            if (handled != null) handled.Handled = true;
        }
    }
    public sealed class PageWheelFilter : IMessageFilter {
        public bool PreFilterMessage(ref Message m) {
            if (m.Msg != 0x020A) return false;
            Control c = Control.FromChildHandle(m.HWnd);
            if (c == null) return false;
            Form form = c.FindForm();
            if (!(form is MainForm)) return false;
            Point p = Control.MousePosition;
            Control hovered = form;
            while (true) {
                Control child = hovered.GetChildAtPoint(hovered.PointToClient(p), GetChildAtPointSkip.Invisible);
                if (child == null) break;
                hovered = child;
            }
            for (Control x = c; x != null; x = x.Parent) {
                ComboBox combo = x as ComboBox;
                if (combo != null && combo.DroppedDown) return false;
            }
            for (Control x = hovered; x != null; x = x.Parent) {
                ComboBox combo = x as ComboBox;
                if (combo != null && combo.DroppedDown) return false;
                InvisibleScrollPanel panel = x as InvisibleScrollPanel;
                if (panel != null && panel.AutoScroll) {
                    int delta = unchecked((short)((m.WParam.ToInt64() >> 16) & 0xffff));
                    panel.ScrollPage(delta);
                    return true;
                }
            }
            // Do not change a focused selector when the pointer is elsewhere.
            for (Control x = c; x != null; x = x.Parent) {
                if (x is ComboBox || x is NumericUpDown) return true;
            }
            return false;
        }
    }
    public class ThemedComboBox : ComboBox {
        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string app, string id);
        public ThemedComboBox() { DrawMode = DrawMode.OwnerDrawFixed; }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            try { SetWindowTheme(Handle, Theme.IsLight ? "Explorer" : "DarkMode_CFD", null); } catch { }
        }
        protected override void OnDrawItem(DrawItemEventArgs e) {
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(selected ? Theme.AccentBg : Theme.SurfaceAlt)) e.Graphics.FillRectangle(brush, e.Bounds);
            string value = e.Index >= 0 && e.Index < Items.Count ? GetItemText(Items[e.Index]) : Text;
            TextRenderer.DrawText(e.Graphics, value, Font, e.Bounds, Theme.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }
        protected override void WndProc(ref Message m) {
            base.WndProc(ref m);
            if (m.Msg == 0x000F && IsHandleCreated && !Theme.IsLight) {
                using (Graphics g = Graphics.FromHwnd(Handle)) {
                    int w = SystemInformation.VerticalScrollBarWidth;
                    Rectangle rect = new Rectangle(Math.Max(1, Width-w-1),1,w-1,Math.Max(1,Height-2));
                    using (var b = new SolidBrush(Theme.SurfaceAlt)) g.FillRectangle(b,rect);
                    int x = rect.Left+rect.Width/2, y=rect.Top+rect.Height/2;
                    using (var p = new Pen(Theme.TextSecondary,1.5f)) g.DrawLines(p,new Point[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
                    using (var p = new Pen(Theme.Border)) g.DrawRectangle(p,0,0,Width-1,Height-1);
                }
            }
        }
    }
    public static class Theme {
        public static Color Canvas = Color.Black;         // #0F1012
        public static Color Surface = Color.FromArgb(12, 12, 12);        // #17191D
        public static Color SurfaceAlt = Color.FromArgb(18, 18, 18);     // #1E2126
        public static Color SurfaceHover = Color.FromArgb(26, 26, 26);   // #262A30
        public static Color Border = Color.FromArgb(36, 36, 36);         // #2E323A
        public static Color Accent = Color.FromArgb(16, 185, 129);       // #10B981
        public static Color AccentBright = Color.FromArgb(52, 211, 153); // #34D399
        public static Color AccentBg = Color.FromArgb(18, 40, 32);       // #122820
        public static Color AccentText = Color.FromArgb(8, 20, 15);
        public static Color Warning = Color.FromArgb(245, 158, 11);      // #F59E0B
        public static Color Danger = Color.FromArgb(239, 68, 68);        // #EF4444
        public static Color TextPrimary = Color.FromArgb(244, 246, 248); // #F4F6F8
        public static Color TextSecondary = Color.FromArgb(160, 167, 178);
        public static Color TextMuted = Color.FromArgb(116, 123, 134);

        public static readonly Font FontEyebrow = new Font("Segoe UI", 8f, FontStyle.Bold);
        public static readonly Font FontTitle = new Font("Segoe UI", 16.5f, FontStyle.Bold);
        public static readonly Font FontSection = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font FontBody = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font FontBodyBold = new Font("Segoe UI", 9f, FontStyle.Bold);
        public static readonly Font FontSmall = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        public static readonly Font FontMetric = new Font("Segoe UI", 14f, FontStyle.Bold);

        public static bool IsLight;
        public static void ApplyAppearance(string mode) {
            IsLight = mode == "Light";
            if (mode == "Follow Windows") {
                try { IsLight = Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0)) != 0; } catch { }
            }
            Canvas = Color.FromArgb(IsLight ? 0xEEF2F5 : 0x000000);
            Canvas = Color.FromArgb(255, Canvas);
            Surface = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xFFFFFF : 0x0C0C0C));
            SurfaceAlt = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xE4E9EE : 0x121212));
            SurfaceHover = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xD5DFE5 : 0x1A1A1A));
            Border = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xC2CCD4 : 0x242424));
            TextPrimary = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x18232C : 0xF4F6F8));
            TextSecondary = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x455563 : 0xA0A7B2));
            TextMuted = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x62717C : 0x747B86));
            Accent = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x087F5B : 0x10B981));
            AccentBright = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x006B4B : 0x34D399));
            AccentBg = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xD7F5E7 : 0x071A12));
            AccentText = IsLight ? Color.White : Color.FromArgb(8,20,15);
        }

        public static Button CreateButton(string text, bool primary) {
            Button btn = new Button {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Font = primary ? FontBodyBold : FontBody,
                Cursor = Cursors.Hand,
                BackColor = primary ? Accent : SurfaceAlt,
                ForeColor = primary ? AccentText : TextPrimary,
                Height = 32,
                Padding = new Padding(8, 0, 8, 0)
            };
            btn.FlatAppearance.BorderSize = primary ? 0 : 1;
            btn.FlatAppearance.BorderColor = Border;
            btn.FlatAppearance.MouseOverBackColor = primary ? AccentBright : SurfaceHover;
            return btn;
        }

        public static ComboBox CreateComboBox() {
            ComboBox cb = new ThemedComboBox {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = SurfaceAlt,
                ForeColor = TextPrimary,
                Font = FontBody
            };
            return cb;
        }

        public static TextBox CreateTextBox() {
            return new TextBox {
                BackColor = SurfaceAlt,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = FontBody
            };
        }

        public static Panel CreateCardPanel() {
            Panel p = new Panel {
                BackColor = Surface,
                Padding = new Padding(14)
            };
            p.Paint += (s, e) => {
                using (Pen pen = new Pen(Border, 1f)) {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        public static Label CreateSectionTitle(string text) {
            return new Label {
                Text = text,
                Font = FontSection,
                ForeColor = TextPrimary,
                AutoSize = true
            };
        }

        public static Label CreateMutedLabel(string text) {
            return new Label {
                Text = text,
                Font = FontSmall,
                ForeColor = TextSecondary,
                AutoSize = true
            };
        }
    }
}
