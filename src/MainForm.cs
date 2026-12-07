using System;
using System.Drawing;
using System.Windows.Forms;

namespace AdlanysClean
{
    class MainForm : Form
    {
        Page[] pages; Segmented tabs; Panel body;
        static readonly string[] Ids = { "clean", "organize", "big", "startup" };
        public MainForm(string tab)
        {
            Text = "Adlany's Clean" + (Util.IsAdmin() ? "  (administrator)" : ""); Icon = Theme.MakeIcon(32);
            BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.UI;
            Size = new Size(1040, 740); MinimumSize = new Size(820, 560); StartPosition = FormStartPosition.CenterScreen;

            var head = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.Bg };
            head.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var p = Theme.Round(new RectangleF(18, 16, 32, 32), 9)) using (var b = new SolidBrush(Theme.Lime)) g.FillPath(b, p);
                using (var f = new Font("Segoe UI Black", 14f)) TextRenderer.DrawText(g, "A", f, new Rectangle(18, 16, 32, 32), Theme.Bg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                using (var f = new Font("Segoe UI Semibold", 13f)) TextRenderer.DrawText(g, "Adlany's Clean", f, new Point(58, 20), Theme.Text);
                using (var p = new Pen(Theme.Line)) g.DrawLine(p, 0, head.Height - 1, head.Width, head.Height - 1);
            };
            tabs = new Segmented("Clean", "Organize", "Big files", "Startup");
            head.Controls.Add(tabs);
            head.Resize += delegate { tabs.Location = new Point(head.Width - tabs.Width - 18, 17); };

            body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
            pages = new Page[] { new CleanPage(), new OrganizePage(), new BigPage(), new StartupPage() };
            foreach (var p in pages) { p.Visible = false; body.Controls.Add(p); }
            Controls.Add(body); Controls.Add(head);

            tabs.Changed += delegate { ShowTab(tabs.Selected); };
            int start = Array.IndexOf(Ids, (tab ?? "").ToLowerInvariant());
            tabs.Selected = start < 0 ? 0 : start;
            Shown += delegate { ShowTab(tabs.Selected); };
        }
        void ShowTab(int i)
        {
            for (int k = 0; k < pages.Length; k++) pages[k].Visible = k == i;
            pages[i].Opened();
        }
    }
}
