using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    public static class Theme {
        public static Color Canvas = Color.FromArgb(15, 16, 18);         // #0F1012
        public static Color Surface = Color.FromArgb(23, 25, 29);        // #17191D
        public static Color SurfaceAlt = Color.FromArgb(30, 33, 38);     // #1E2126
        public static Color SurfaceHover = Color.FromArgb(38, 42, 48);   // #262A30
        public static Color Border = Color.FromArgb(46, 50, 58);         // #2E323A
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
            Canvas = Color.FromArgb(IsLight ? 0xEEF2F5 : 0x0F1012);
            Canvas = Color.FromArgb(255, Canvas);
            Surface = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xFFFFFF : 0x17191D));
            SurfaceAlt = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xE4E9EE : 0x1E2126));
            SurfaceHover = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xD5DFE5 : 0x262A30));
            Border = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xC2CCD4 : 0x2E323A));
            TextPrimary = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x18232C : 0xF4F6F8));
            TextSecondary = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x455563 : 0xA0A7B2));
            TextMuted = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x62717C : 0x747B86));
            Accent = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x087F5B : 0x10B981));
            AccentBright = Color.FromArgb(255, Color.FromArgb(IsLight ? 0x006B4B : 0x34D399));
            AccentBg = Color.FromArgb(255, Color.FromArgb(IsLight ? 0xD7F5E7 : 0x122820));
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
            ComboBox cb = new ComboBox {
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
