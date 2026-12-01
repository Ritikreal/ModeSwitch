using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    public static class Theme {
        public static readonly Color Canvas = Color.FromArgb(15, 16, 18);         // #0F1012
        public static readonly Color Surface = Color.FromArgb(23, 25, 29);        // #17191D
        public static readonly Color SurfaceAlt = Color.FromArgb(30, 33, 38);     // #1E2126
        public static readonly Color SurfaceHover = Color.FromArgb(38, 42, 48);   // #262A30
        public static readonly Color Border = Color.FromArgb(46, 50, 58);         // #2E323A
        public static readonly Color Accent = Color.FromArgb(16, 185, 129);       // #10B981
        public static readonly Color AccentBright = Color.FromArgb(52, 211, 153); // #34D399
        public static readonly Color AccentBg = Color.FromArgb(18, 40, 32);       // #122820
        public static readonly Color AccentText = Color.FromArgb(8, 20, 15);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);      // #F59E0B
        public static readonly Color Danger = Color.FromArgb(239, 68, 68);        // #EF4444
        public static readonly Color TextPrimary = Color.FromArgb(244, 246, 248); // #F4F6F8
        public static readonly Color TextSecondary = Color.FromArgb(160, 167, 178);
        public static readonly Color TextMuted = Color.FromArgb(116, 123, 134);

        public static readonly Font FontEyebrow = new Font("Segoe UI", 8f, FontStyle.Bold);
        public static readonly Font FontTitle = new Font("Segoe UI", 16.5f, FontStyle.Bold);
        public static readonly Font FontSection = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font FontBody = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font FontBodyBold = new Font("Segoe UI", 9f, FontStyle.Bold);
        public static readonly Font FontSmall = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        public static readonly Font FontMetric = new Font("Segoe UI", 14f, FontStyle.Bold);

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
