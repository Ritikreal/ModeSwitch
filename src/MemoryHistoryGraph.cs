using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ModeSwitch {
    internal sealed class MemoryHistoryGraph : Control {
        private readonly Queue<float> samples = new Queue<float>();
        public MemoryHistoryGraph() {
            DoubleBuffered = true;
            AccessibleName = "Recent memory usage history";
        }
        public void AddSample(double percent) {
            if (double.IsNaN(percent) || double.IsInfinity(percent)) return;
            if (samples.Count >= 60) samples.Dequeue();
            samples.Enqueue((float)Math.Max(0, Math.Min(100, percent)));
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            e.Graphics.Clear(Theme.SurfaceAlt);
            if (Width < 2 || Height < 2) return;
            float[] values = samples.ToArray();
            using (Pen grid = new Pen(Theme.Border))
                e.Graphics.DrawLine(grid, 0, Height / 2, Width - 1, Height / 2);
            using (Pen line = new Pen(Theme.Accent, 2)) {
                for (int i = 1; i < values.Length; i++) {
                    float x = (Width - 1) / 59f;
                    e.Graphics.DrawLine(line, (i - 1) * x, (Height - 1) * (1 - values[i - 1] / 100f), i * x, (Height - 1) * (1 - values[i] / 100f));
                }
            }
        }
    }
}
