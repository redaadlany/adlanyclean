using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace AdlanysClean
{
    static class Util
    {
        public static bool IsAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } catch { return false; }
        }
        public static void RestartAsAdmin(string tab)
        {
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--tab " + tab) { Verb = "runas", UseShellExecute = true }); Application.Exit(); } catch { }
        }
        public static string Env(string s) { return Environment.ExpandEnvironmentVariables(s); }
        public static string Desktop { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
        public static string PublicDesktop { get { return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory); } }
        public static string Documents { get { return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); } }
        public static string Downloads
        {
            get
            {
                // the real Downloads folder (it can be moved to another drive)
                try
                {
                    IntPtr p; Guid g = new Guid("374DE290-123F-4565-9164-39C4925E467B");
                    if (SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out p) == 0) { string s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); if (Directory.Exists(s)) return s; }
                }
                catch { }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
        }
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr ppszPath);

        // size of everything in a folder (skips what can't be read)
        public static long FolderSize(string dir, Func<FileInfo, bool> filter)
        {
            long total = 0;
            if (!Directory.Exists(dir)) return 0;
            var stack = new Stack<string>(); stack.Push(dir);
            while (stack.Count > 0)
            {
                string d = stack.Pop();
                try { foreach (var f in new DirectoryInfo(d).GetFiles()) { try { if (filter == null || filter(f)) total += f.Length; } catch { } } } catch { }
                try { foreach (var s in Directory.GetDirectories(d)) { try { if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) == 0) stack.Push(s); } catch { } } } catch { }
            }
            return total;
        }
        // delete what is inside a folder (not the folder itself); files in use are skipped
        public static long EmptyFolder(string dir, Func<FileInfo, bool> filter)
        {
            long freed = 0;
            if (!Directory.Exists(dir)) return 0;
            try
            {
                foreach (var f in new DirectoryInfo(dir).GetFiles())
                {
                    try { if (filter != null && !filter(f)) continue; long l = f.Length; f.Attributes = FileAttributes.Normal; f.Delete(); freed += l; } catch { }
                }
                foreach (var s in Directory.GetDirectories(dir))
                {
                    try
                    {
                        if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) != 0) continue;
                        freed += EmptyFolder(s, filter);
                        if (filter == null && Directory.GetFileSystemEntries(s).Length == 0) Directory.Delete(s);
                    }
                    catch { }
                }
            }
            catch { }
            return freed;
        }
        public static void ToRecycleBin(string path)
        {
            if (Directory.Exists(path)) Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            else Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }

        // Recycle Bin size and emptying
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);
        public static long RecycleBinSize() { var i = new SHQUERYRBINFO(); i.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)); return SHQueryRecycleBin(null, ref i) == 0 ? i.i64Size : 0; }
        public static void EmptyRecycleBin() { SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4); }

        public static string Unique(string path)
        {
            if (!File.Exists(path) && !Directory.Exists(path)) return path;
            string d = Path.GetDirectoryName(path), n = Path.GetFileNameWithoutExtension(path), e = Path.GetExtension(path); int i = 2;
            while (File.Exists(Path.Combine(d, n + " (" + i + ")" + e)) || Directory.Exists(Path.Combine(d, n + " (" + i + ")" + e))) i++;
            return Path.Combine(d, n + " (" + i + ")" + e);
        }
        public static void OpenFolderOf(string file) { try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch { } }
        public static void Open(string path) { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { } }
        public static string DataDir { get { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AdlanysClean"); Directory.CreateDirectory(d); return d; } }
    }

    // one line in a list: a check box, a title, a small line under it, and a value on the right
    class Row : Control
    {
        public bool Checkable = true; bool on, hover;
        public string Title = "", Sub = "", Right = "", Badge = ""; public Color RightColor = Theme.Text; public object Tag2; public bool Dim;
        public event EventHandler Toggled;
        public Row() { Height = 46; Dock = DockStyle.Top; Cursor = Cursors.Hand; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); BackColor = Theme.Panel; }
        public bool Checked { get { return on; } set { if (on == value) return; on = value; Invalidate(); if (Toggled != null) Toggled(this, EventArgs.Empty); } }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Checkable && !Dim) Checked = !Checked; base.OnMouseClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(hover && !Dim ? Theme.Panel2 : Theme.Panel);
            using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, 12, Height - 1, Width - 12, Height - 1);
            int x = 14;
            if (Checkable)
            {
                var r = new RectangleF(x, (Height - 18) / 2f, 18, 18);
                using (var p = Theme.Round(r, 5))
                {
                    using (var b = new SolidBrush(on ? Theme.Lime : Theme.Bg)) g.FillPath(b, p);
                    using (var pen = new Pen(on ? Theme.Lime : Theme.Line, 1.5f)) g.DrawPath(pen, p);
                }
                if (on) using (var pen = new Pen(Theme.Bg, 2.2f)) g.DrawLines(pen, new[] { new PointF(r.X + 4.5f, r.Y + 9.5f), new PointF(r.X + 7.8f, r.Y + 12.8f), new PointF(r.X + 13.5f, r.Y + 5.5f) });
                x += 30;
            }
            int rw = 0;
            if (Right.Length > 0) { rw = TextRenderer.MeasureText(Right, Theme.UIBold).Width + 16; TextRenderer.DrawText(g, Right, Theme.UIBold, new Rectangle(Width - rw - 8, 0, rw, Height), Dim ? Theme.Muted : RightColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Right); }
            int bw = 0;
            if (Badge.Length > 0) { bw = TextRenderer.MeasureText(Badge, Theme.Small).Width + 12; var br = new Rectangle(Width - rw - bw - 14, (Height - 20) / 2, bw, 20); using (var p = Theme.Round(br, 6)) using (var b = new SolidBrush(Theme.Bg)) g.FillPath(b, p); TextRenderer.DrawText(g, Badge, Theme.Small, br, Theme.Coral, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); bw += 8; }
            int tw = Width - x - rw - bw - 16;
            var tc = Dim ? Theme.Muted : (Checkable && !on ? Color.FromArgb(200, 198, 192) : Theme.Text);
            if (Sub.Length > 0)
            {
                TextRenderer.DrawText(g, Title, Theme.UI, new Rectangle(x, 5, tw, 20), tc, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.Left);
                TextRenderer.DrawText(g, Sub, Theme.Small, new Rectangle(x, 24, tw, 18), Theme.Muted, TextFormatFlags.PathEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.Left);
            }
            else TextRenderer.DrawText(g, Title, Theme.UI, new Rectangle(x, 0, tw, Height), tc, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    // a scrolling list of rows (the first added is on top)
    class RowList : Panel
    {
        public RowList() { AutoScroll = true; BackColor = Theme.Panel; Padding = new Padding(0, 4, 0, 4); }
        public void Fill(IList<Row> rows)
        {
            SuspendLayout();
            foreach (Control c in Controls) c.Dispose();
            Controls.Clear();
            for (int i = rows.Count - 1; i >= 0; i--) Controls.Add(rows[i]);
            ResumeLayout();
        }
    }

    // a page header: big number cards
    class Stat : Control
    {
        public string Label = "", Value = ""; public Color ValueColor = Theme.Text; public float Bar = -1;
        public Stat() { Height = 70; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 12)) { using (var b = new SolidBrush(Theme.Panel)) g.FillPath(b, p); using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, Label, Theme.Small, new Rectangle(14, 8, Width - 20, 18), Theme.Muted, TextFormatFlags.Left);
            using (var f = new Font("Segoe UI Semibold", 15f)) TextRenderer.DrawText(g, Value, f, new Rectangle(12, 24, Width - 20, 30), ValueColor, TextFormatFlags.Left);
            if (Bar >= 0)
            {
                var r = new RectangleF(14, Height - 14, Width - 28, 5);
                using (var p = Theme.Round(r, 2.5f)) using (var b = new SolidBrush(Theme.Line)) g.FillPath(b, p);
                var r2 = new RectangleF(r.X, r.Y, Math.Max(5, r.Width * Math.Min(1, Bar)), r.Height);
                using (var p = Theme.Round(r2, 2.5f)) using (var b = new SolidBrush(ValueColor)) g.FillPath(b, p);
            }
        }
    }
}
