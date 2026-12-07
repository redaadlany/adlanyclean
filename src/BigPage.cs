using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdlanysClean
{
    // Finds the biggest files on your drives. You decide what goes (to the Recycle Bin).
    class BigPage : Page
    {
        List<FlatCheck> drives = new List<FlatCheck>(); Segmented min; FlatBtn btnScan, btnOpen, btnBin;
        List<Row> rows = new List<Row>(); bool busy; CancellationTokenSource cts;
        static readonly long[] Mins = { 100L << 20, 500L << 20, 1L << 30 };
        static readonly string[] SkipNames = { "windows", "program files", "program files (x86)", "programdata", "$recycle.bin", "system volume information", "recovery", "$windows.~bt", "$windows.~ws", "msocache", "appdata" };
        static readonly string[] SkipFiles = { "pagefile.sys", "hiberfil.sys", "swapfile.sys", "dumpstack.log.tmp" };

        public BigPage()
        {
            var c1 = Caption("Drives"); c1.Location = new Point(0, 4); TopBar.Controls.Add(c1);
            int x = 0;
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    var ch = new FlatCheck(d.Name.TrimEnd('\\') + "  " + Theme.Size(d.AvailableFreeSpace) + " free", true) { Tag = d.Name, Location = new Point(x, 22) };
                    TopBar.Controls.Add(ch); drives.Add(ch); x += ch.Width + 12;
                }
                catch { }
            }
            var c2 = Caption("Bigger than"); c2.Location = new Point(0, 58); TopBar.Controls.Add(c2);
            min = new Segmented("100 MB", "500 MB", "1 GB") { Location = new Point(76, 54) }; min.Selected = 0; TopBar.Controls.Add(min);
            min.Changed += delegate { if (rows.Count > 0) Scan(); };
            var note = new Label { Text = "Windows and installed programs are skipped. Tick files, then Send to Recycle Bin (you can still get them back from there).", ForeColor = Theme.Muted, Font = Theme.Small, AutoSize = false, BackColor = Color.Transparent, Location = new Point(min.Right + 20, 52), Size = new Size(460, 36) };
            TopBar.Controls.Add(note); TopBar.Resize += delegate { note.Width = Math.Max(100, TopBar.Width - note.Left); };

            btnScan = AddButton("Scan", false); btnScan.Click += delegate { if (busy) { if (cts != null) cts.Cancel(); } else Scan(); };
            btnOpen = AddButton("Show in folder", false); btnOpen.Click += delegate { var r = rows.FirstOrDefault(q => q.Checked); if (r != null) Util.OpenFolderOf((string)r.Tag2); else Status.Text = "Tick a file first."; };
            btnBin = AddButton("Send to Recycle Bin", true); btnBin.Click += delegate { Bin(); };
            Rows.Fill(new List<Row> { new Row { Checkable = false, Dim = true, Title = "Press Scan to find the biggest files." } });
            Status.Text = "";
        }

        void Scan()
        {
            if (busy) return;
            var roots = drives.Where(d => d.Checked).Select(d => (string)d.Tag).ToList();
            if (roots.Count == 0) { Status.Text = "Tick a drive."; return; }
            long limit = Mins[min.Selected];
            busy = true; SetText(btnScan, "Stop"); btnBin.Enabled = false; cts = new CancellationTokenSource(); var tok = cts.Token;
            Task.Factory.StartNew(delegate
            {
                var found = new List<FileInfo>(); int folders = 0;
                var stack = new Stack<string>(); foreach (var r in roots) stack.Push(r);
                // the user's AppData is skipped, except big app caches stay out on purpose (the Clean tab handles those)
                while (stack.Count > 0 && !tok.IsCancellationRequested)
                {
                    string d = stack.Pop(); folders++;
                    if (folders % 400 == 0) { string dd = d; int ff = found.Count; UI(delegate { Status.Text = "Scanning " + dd + "  (" + ff + " found)"; }); }
                    try { foreach (var f in new DirectoryInfo(d).GetFiles()) { try { if (f.Length >= limit && !SkipFiles.Contains(f.Name.ToLowerInvariant())) found.Add(f); } catch { } } } catch { }
                    try
                    {
                        foreach (var s in new DirectoryInfo(d).GetDirectories())
                        {
                            if ((s.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                            if (SkipNames.Contains(s.Name.ToLowerInvariant())) continue;
                            stack.Push(s.FullName);
                        }
                    }
                    catch { }
                }
                bool stopped = tok.IsCancellationRequested;
                var top = found.OrderByDescending(f => f.Length).Take(200).ToList();
                long total = found.Sum(f => f.Length);
                UI(delegate
                {
                    busy = false; SetText(btnScan, "Scan again"); btnBin.Enabled = true;
                    rows = top.Select(f => MakeRow(f)).ToList();
                    Rows.Fill(rows.Count > 0 ? rows : new List<Row> { new Row { Checkable = false, Dim = true, Title = "No file that big. Nice!" } });
                    Status.Text = (stopped ? "Stopped. " : "") + found.Count + " big file(s), " + Theme.Size(total) + (found.Count > 200 ? " (showing the 200 biggest)" : "") + ". Double-click a line to see it in its folder.";
                });
            });
        }
        Row MakeRow(FileInfo f)
        {
            string age = (DateTime.Now - f.LastWriteTime).TotalDays > 365 ? "  · not changed for " + (int)((DateTime.Now - f.LastWriteTime).TotalDays / 365) + " year(s)" : "";
            var r = new Row { Title = f.Name, Sub = f.DirectoryName + age, Right = Theme.Size(f.Length), Tag2 = f.FullName };
            r.Toggled += delegate { Sel(); };
            r.DoubleClick += delegate { Util.OpenFolderOf(f.FullName); };
            return r;
        }
        void Sel()
        {
            var s = rows.Where(r => r.Checked).ToList();
            long t = s.Sum(r => { try { return new FileInfo((string)r.Tag2).Length; } catch { return 0L; } });
            SetText(btnBin, s.Count > 0 ? "Send " + s.Count + " to Recycle Bin (" + Theme.Size(t) + ")" : "Send to Recycle Bin");
        }
        void Bin()
        {
            var s = rows.Where(r => r.Checked).ToList();
            if (s.Count == 0) { Status.Text = "Tick the files you don't need."; return; }
            if (MessageBox.Show(FindForm(), "Send these " + s.Count + " file(s) to the Recycle Bin?\n\n" + string.Join("\n", s.Take(15).Select(r => "• " + r.Title + "  (" + r.Right + ")").ToArray()) + (s.Count > 15 ? "\n…" : "") + "\n\nNote: the space comes back only when you empty the Recycle Bin.", "Adlany's Clean", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            int ok = 0; var fail = new List<string>();
            foreach (var r in s) { try { Util.ToRecycleBin((string)r.Tag2); ok++; rows.Remove(r); } catch (Exception ex) { fail.Add(r.Title + ": " + ex.Message); } }
            Rows.Fill(rows.Count > 0 ? rows.Select(r => MakeRow(new FileInfo((string)r.Tag2))).ToList() : new List<Row> { new Row { Checkable = false, Dim = true, Title = "Nothing left in the list." } });
            rows = Rows.Controls.OfType<Row>().Where(r => r.Tag2 != null).Reverse().ToList();
            Sel();
            Status.Text = ok + " sent to the Recycle Bin." + (fail.Count > 0 ? " " + fail.Count + " could not (open in an app?)." : "");
        }
    }
}
