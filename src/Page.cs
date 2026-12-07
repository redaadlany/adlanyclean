using System;
using System.Drawing;
using System.Windows.Forms;

namespace AdlanysClean
{
    // a tab of the window: options on top, a list in the middle, buttons at the bottom
    class Page : Panel
    {
        protected Panel TopBar, BottomBar; protected RowList Rows; protected Label Status;
        readonly System.Collections.Generic.List<Control> btns = new System.Collections.Generic.List<Control>();
        public Page()
        {
            Dock = DockStyle.Fill; BackColor = Theme.Bg; Padding = new Padding(18, 6, 18, 0);
            TopBar = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Theme.Bg };
            var listWrap = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(0, 6, 0, 10) };
            Rows = new RowList { Dock = DockStyle.Fill };
            listWrap.Controls.Add(Rows);
            BottomBar = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Theme.Bg };
            Status = new Label { AutoSize = false, ForeColor = Theme.Muted, Font = Theme.UI, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            BottomBar.Controls.Add(Status);
            Controls.Add(listWrap); Controls.Add(BottomBar); Controls.Add(TopBar);
            BottomBar.Resize += delegate { LayoutBottom(); };
            BottomBar.Paint += delegate (object s, PaintEventArgs e) { using (var p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, 0, BottomBar.Width, 0); };
        }
        // buttons are placed from the right
        protected void LayoutBottom()
        {
            int x = BottomBar.Width;
            for (int i = btns.Count - 1; i >= 0; i--)
            {
                var c = btns[i]; if (!c.Visible) continue;
                x -= c.Width; c.Location = new Point(x, (BottomBar.Height - c.Height) / 2 + 2); x -= 10;
            }
            Status.Bounds = new Rectangle(0, 8, Math.Max(50, x - 10), BottomBar.Height - 12);
        }
        protected FlatBtn AddButton(string text, bool primary)
        {
            var b = new FlatBtn(text, primary); BottomBar.Controls.Add(b); btns.Add(b); LayoutBottom(); return b;
        }
        // buttons only grow, so the others never slide under the mouse
        protected void SetText(FlatBtn b, string t)
        {
            b.Text = t; using (var g = b.CreateGraphics()) b.Width = Math.Max(b.Width, (int)g.MeasureString(t, b.Font).Width + 28); LayoutBottom();
        }
        public virtual void Opened() { }
        protected void UI(Action a) { try { if (IsHandleCreated) BeginInvoke(a); } catch { } }
        protected static Label Caption(string t) { return new Label { Text = t, AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Small, BackColor = Color.Transparent }; }
    }
}
