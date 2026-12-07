using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AdlanysClean
{
    // Gathers the loose files (not the ones already in a folder) into one folder, by type,
    // and puts the Desktop app shortcuts you don't need into one "Apps" folder. Everything can be undone.
    class OrganizePage : Page
    {
        class Kind { public string Name, Folder; public string[] Ext; public FlatCheck Check; public List<FileInfo> Files = new List<FileInfo>(); }
        class Place { public string Name, Path; public FlatCheck Check; public int Count; }
        List<Kind> kinds = new List<Kind>(); List<Place> places = new List<Place>();
        List<FileInfo> shortcuts = new List<FileInfo>(); Dictionary<string, Row> appRows = new Dictionary<string, Row>(StringComparer.OrdinalIgnoreCase);
        FlatCheck byYear, tidyApps; Label destLabel; FlatBtn btnMove, btnUndo, btnChange, btnSee, btnOpen;
        string dest; bool busy;
        static readonly string[] KeepDefault = { "photoshop", "illustrator", "premiere", "chrome", "corbeille", "recycle", "ce pc", "this pc" };

        const string Key = @"Software\AdlanysClean";
        static string GetS(string n, string d) { try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var v = k == null ? null : k.GetValue(n) as string; return v ?? d; } } catch { return d; } }
        static void SetS(string n, string v) { try { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(n, v); } catch { } }

        public OrganizePage()
        {
            TopBar.Height = 150;
            kinds.Add(new Kind { Name = "Images", Folder = "Images", Ext = new[] { ".png", ".jpg", ".jpeg", ".jfif", ".gif", ".webp", ".bmp", ".heic", ".svg", ".tif", ".tiff", ".ico" } });
            kinds.Add(new Kind { Name = "Videos", Folder = "Videos", Ext = new[] { ".mp4", ".mov", ".avi", ".mkv", ".wmv", ".webm", ".m4v", ".flv", ".mts" } });
            kinds.Add(new Kind { Name = "PDF", Folder = "PDF", Ext = new[] { ".pdf" } });
            kinds.Add(new Kind { Name = "Word", Folder = "Word", Ext = new[] { ".doc", ".docx", ".rtf", ".odt" } });
            kinds.Add(new Kind { Name = "PowerPoint", Folder = "PowerPoint", Ext = new[] { ".ppt", ".pptx", ".pps", ".ppsx", ".odp" } });
            kinds.Add(new Kind { Name = "Excel", Folder = "Excel", Ext = new[] { ".xls", ".xlsx", ".csv", ".ods" } });
            kinds.Add(new Kind { Name = "Audio", Folder = "Audio", Ext = new[] { ".mp3", ".wav", ".m4a", ".aac", ".wma", ".ogg", ".flac" } });
            kinds.Add(new Kind { Name = "Design", Folder = "Design", Ext = new[] { ".psd", ".psb", ".ai", ".eps", ".indd", ".prproj", ".aep", ".xd", ".fig" } });
            kinds.Add(new Kind { Name = "Archives", Folder = "Archives", Ext = new[] { ".zip", ".rar", ".7z" } });

            places.Add(new Place { Name = "Desktop", Path = Util.Desktop });
            places.Add(new Place { Name = "Downloads", Path = Util.Downloads });
            places.Add(new Place { Name = "Documents", Path = Util.Documents });
            if (Directory.Exists(@"D:\")) places.Add(new Place { Name = @"D:\", Path = @"D:\" });

            var onPlaces = GetS("Places", "Desktop|Downloads").Split('|');
            var onKinds = GetS("Kinds", "Images|Videos|PDF|Word|PowerPoint|Excel|Audio").Split('|');
            dest = GetS("Dest", Directory.Exists(@"D:\") ? @"D:\Rangement" : Path.Combine(Util.Documents, "Rangement"));

            int y = 4;
            var c1 = Caption("1 · Where to look  (only loose files: what is already in a folder stays where it is)"); c1.Location = new Point(0, y); TopBar.Controls.Add(c1); y += 18;
            int x = 0;
            foreach (var p in places) { p.Check = new FlatCheck(p.Name, onPlaces.Contains(p.Name)); p.Check.Location = new Point(x, y); TopBar.Controls.Add(p.Check); x += p.Check.Width + 10; p.Check.CheckedChanged += delegate { Save(); Scan(); }; }
            y += 34;
            var c2 = Caption("2 · What to gather"); c2.Location = new Point(0, y); TopBar.Controls.Add(c2); y += 18;
            x = 0;
            foreach (var k in kinds) { k.Check = new FlatCheck(k.Name, onKinds.Contains(k.Name)); k.Check.Location = new Point(x, y); TopBar.Controls.Add(k.Check); x += k.Check.Width + 4; k.Check.CheckedChanged += delegate { Save(); Fill(); }; }
            y += 34;
            var c3 = Caption("3 · Into"); c3.Location = new Point(0, y + 7); TopBar.Controls.Add(c3);
            destLabel = new Label { AutoSize = true, ForeColor = Theme.Text, Font = Theme.UI, BackColor = Color.Transparent, Location = new Point(50, y + 4) };
            TopBar.Controls.Add(destLabel);
            btnChange = new FlatBtn("Change", false); TopBar.Controls.Add(btnChange);
            byYear = new FlatCheck("By year inside", GetS("ByYear", "0") == "1"); TopBar.Controls.Add(byYear);
            tidyApps = new FlatCheck("Tidy Desktop apps", GetS("TidyApps", "1") == "1"); TopBar.Controls.Add(tidyApps);
            Action place = delegate
            {
                destLabel.Text = dest + "\\ Images, Videos, PDF…";
                btnChange.Location = new Point(destLabel.Right + 10, y);
                byYear.Location = new Point(btnChange.Right + 18, y); tidyApps.Location = new Point(byYear.Right + 10, y);
            };
            place();
            btnChange.Click += delegate
            {
                using (var d = new FolderBrowserDialog { Description = "Where should the files go?", SelectedPath = Directory.Exists(dest) ? dest : (Directory.Exists(@"D:\") ? @"D:\" : Util.Documents) })
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) { dest = d.SelectedPath; SetS("Dest", dest); place(); SetText(btnOpen, "Open " + Path.GetFileName(dest.TrimEnd('\\'))); Fill(); }
            };
            byYear.CheckedChanged += delegate { SetS("ByYear", byYear.Checked ? "1" : "0"); };
            tidyApps.CheckedChanged += delegate { SetS("TidyApps", tidyApps.Checked ? "1" : "0"); Fill(); };

            btnUndo = AddButton("Undo last", false); btnUndo.Click += delegate { Undo(); };
            btnOpen = AddButton("Open " + Path.GetFileName(dest.TrimEnd('\\')), false); btnOpen.Click += delegate { Directory.CreateDirectory(dest); Util.Open(dest); };
            btnSee = AddButton("See the files", false); btnSee.Click += delegate { ShowFiles(); };
            btnMove = AddButton("Move", true); btnMove.Click += delegate { Move(); };
            btnMove.Width = 230; LayoutBottom();
            btnUndo.Enabled = LastLog() != null;
        }
        void Save()
        {
            SetS("Places", string.Join("|", places.Where(p => p.Check.Checked).Select(p => p.Name).ToArray()));
            SetS("Kinds", string.Join("|", kinds.Where(k => k.Check.Checked).Select(k => k.Name).ToArray()));
        }

        bool scanned;
        public override void Opened() { if (!scanned) { scanned = true; Scan(); } }

        static bool Skip(FileInfo f)
        {
            if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) return true;
            string n = f.Name.ToLowerInvariant(); if (n == "desktop.ini" || n.StartsWith("~$") || n == "thumbs.db") return true;
            return false;
        }
        static readonly string[] ShortcutExt = { ".lnk", ".url", ".appref-ms" };

        void Scan()
        {
            if (busy) return; busy = true; Status.Text = "Looking…";
            var ps = places.Where(p => p.Check.Checked).ToList();
            Task.Factory.StartNew(delegate
            {
                var files = new List<FileInfo>(); var counts = new Dictionary<Place, int>();
                foreach (var p in places)
                {
                    int n = 0;
                    try { foreach (var f in new DirectoryInfo(p.Path).GetFiles()) { if (Skip(f) || ShortcutExt.Contains(f.Extension.ToLowerInvariant())) continue; n++; if (ps.Contains(p)) files.Add(f); } } catch { }
                    counts[p] = n;
                }
                var sc = new List<FileInfo>();
                foreach (var d in new[] { Util.Desktop, Util.PublicDesktop })
                {
                    try { foreach (var f in new DirectoryInfo(d).GetFiles()) if (!Skip(f) && ShortcutExt.Contains(f.Extension.ToLowerInvariant())) sc.Add(f); } catch { }
                }
                UI(delegate
                {
                    int px = 0;
                    foreach (var p in places) { p.Count = counts.ContainsKey(p) ? counts[p] : 0; p.Check.Text = p.Name + " · " + p.Count; p.Check.Left = px; px += p.Check.Width + 10; }
                    foreach (var k in kinds) k.Files = files.Where(f => k.Ext.Contains(f.Extension.ToLowerInvariant())).ToList();
                    shortcuts = sc.OrderBy(f => f.Name).ToList();
                    busy = false; Fill();
                });
            });
        }

        void Fill()
        {
            var rows = new List<Row>();
            foreach (var k in kinds)
            {
                if (k.Files.Count == 0) continue;
                long size = k.Files.Sum(f => { try { return f.Length; } catch { return 0L; } });
                var by = k.Files.GroupBy(f => PlaceName(f)).Select(g => g.Key + " " + g.Count());
                rows.Add(new Row { Checkable = false, Title = k.Name + (k.Check.Checked ? "" : "  (not ticked above)"), Sub = Theme.Size(size) + " · " + string.Join(", ", by.ToArray()) + " → " + Path.Combine(dest, k.Folder), Right = k.Files.Count.ToString(), Dim = !k.Check.Checked });
            }
            appRows.Clear();
            if (tidyApps.Checked && shortcuts.Count > 0)
            {
                rows.Add(new Row { Checkable = false, Dim = true, Title = "Desktop apps: tick the ones to keep on the Desktop", Sub = "The others go into one \"Apps\" folder on the Desktop. Apps are not removed: they stay in the Start menu.", Height = 50 });
                foreach (var s in shortcuts)
                {
                    string n = Path.GetFileNameWithoutExtension(s.Name);
                    bool pub = s.DirectoryName.TrimEnd('\\').Equals(Util.PublicDesktop.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                    var r = new Row { Title = n, Sub = pub ? "for every user of this PC" : "", Right = "keep" };
                    r.Checked = KeepDefault.Any(kd => n.ToLowerInvariant().Contains(kd)) || GetS("Keep", "").Split('|').Contains(n);
                    r.Right = r.Checked ? "keep" : "→ Apps"; r.RightColor = r.Checked ? Theme.Lime : Theme.Muted;
                    r.Toggled += delegate { r.Right = r.Checked ? "keep" : "→ Apps"; r.RightColor = r.Checked ? Theme.Lime : Theme.Muted; r.Invalidate(); SaveKeep(); Count(); };
                    appRows[s.FullName] = r; rows.Add(r);
                }
            }
            if (rows.Count == 0) rows.Add(new Row { Checkable = false, Dim = true, Title = "Nothing loose to gather here. Tidy already!" });
            Rows.Fill(rows);
            Count();
        }
        string PlaceName(FileInfo f)
        {
            foreach (var p in places) if (string.Equals(p.Path.TrimEnd('\\'), f.DirectoryName.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return p.Name;
            return f.DirectoryName;
        }
        void SaveKeep() { SetS("Keep", string.Join("|", appRows.Where(kv => kv.Value.Checked).Select(kv => kv.Value.Title).ToArray())); }

        List<FileInfo> FilesToMove() { return kinds.Where(k => k.Check.Checked).SelectMany(k => k.Files).ToList(); }
        List<FileInfo> AppsToMove() { return tidyApps.Checked ? shortcuts.Where(s => appRows.ContainsKey(s.FullName) && !appRows[s.FullName].Checked).ToList() : new List<FileInfo>(); }
        void Count()
        {
            int f = FilesToMove().Count, a = AppsToMove().Count;
            SetText(btnMove, f + a > 0 ? "Move " + (f > 0 ? f + " file" + (f == 1 ? "" : "s") : "") + (f > 0 && a > 0 ? " + " : "") + (a > 0 ? a + " app" + (a == 1 ? "" : "s") : "") : "Move");
            Status.Text = f + a > 0 ? "Nothing is deleted: files are only moved, and Undo puts them back." : "Nothing to move.";
        }

        void ShowFiles()
        {
            var sb = new StringBuilder();
            foreach (var k in kinds.Where(q => q.Check.Checked && q.Files.Count > 0)) { sb.AppendLine(k.Name + " → " + Path.Combine(dest, k.Folder)); foreach (var f in k.Files) sb.AppendLine("    " + f.FullName); sb.AppendLine(); }
            var apps = AppsToMove(); if (apps.Count > 0) { sb.AppendLine("Apps → " + Path.Combine(Util.Desktop, "Apps")); foreach (var a in apps) sb.AppendLine("    " + a.Name); }
            var f2 = new Form { Text = "Files that will move", Size = new Size(820, 600), StartPosition = FormStartPosition.CenterParent, BackColor = Theme.Bg, Icon = Theme.MakeIcon(32) };
            f2.Controls.Add(new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Text = sb.Length > 0 ? sb.ToString() : "Nothing to move.", BackColor = Theme.Bg, ForeColor = Theme.Text, Font = Theme.Mono, BorderStyle = BorderStyle.None });
            f2.ShowDialog(FindForm());
        }

        // ---------------------------------------------------------------- moving and undo
        string LastLog() { try { return Directory.GetFiles(Util.DataDir, "moves-*.txt").Where(f => f.EndsWith(".txt")).OrderByDescending(f => f).FirstOrDefault(); } catch { return null; } }

        void Move()
        {
            if (busy) return;
            var files = FilesToMove(); var apps = AppsToMove();
            if (files.Count + apps.Count == 0) return;
            if (MessageBox.Show(FindForm(), (files.Count > 0 ? files.Count + " file(s) go to " + dest + "\n" : "") + (apps.Count > 0 ? apps.Count + " app shortcut(s) go to the \"Apps\" folder on the Desktop\n" : "") + "\nNothing is deleted. Undo puts everything back.", "Adlany's Clean", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            busy = true; btnMove.Enabled = false; Status.Text = "Moving…";
            bool year = byYear.Checked; string root = dest;
            var plan = new List<KeyValuePair<string, string>>();
            foreach (var k in kinds.Where(q => q.Check.Checked)) foreach (var f in k.Files) plan.Add(new KeyValuePair<string, string>(f.FullName, Path.Combine(root, k.Folder, year ? f.LastWriteTime.Year.ToString() : "", f.Name)));
            string appsDir = Path.Combine(Util.Desktop, "Apps");
            foreach (var a in apps) plan.Add(new KeyValuePair<string, string>(a.FullName, Path.Combine(appsDir, a.Name)));
            Task.Factory.StartNew(delegate
            {
                string log = Path.Combine(Util.DataDir, "moves-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                int ok = 0; var failed = new List<string>();
                using (var w = new StreamWriter(log, false, Encoding.UTF8))
                {
                    foreach (var m in plan)
                    {
                        try
                        {
                            string to = m.Value.Replace("\\\\", "\\"); Directory.CreateDirectory(Path.GetDirectoryName(to)); to = Util.Unique(to);
                            File.Move(m.Key, to); w.WriteLine(m.Key + "\t" + to); w.Flush(); ok++;
                        }
                        catch (Exception ex) { failed.Add(Path.GetFileName(m.Key) + ": " + (ex is UnauthorizedAccessException ? "needs administrator" : ex.Message)); }
                    }
                }
                if (ok == 0) { try { File.Delete(log); } catch { } }
                int o = ok;
                UI(delegate
                {
                    busy = false; btnMove.Enabled = true; btnUndo.Enabled = LastLog() != null;
                    Scan();
                    if (o > 0) { try { Directory.CreateDirectory(root); Util.Open(root); } catch { } }
                    Status.Text = o + " moved to " + root + "." + (failed.Count > 0 ? " " + failed.Count + " not moved (open in an app, or needs administrator)." : "");
                    if (failed.Count > 0) MessageBox.Show(FindForm(), "Not moved:\n\n" + string.Join("\n", failed.Take(25).ToArray()) + (failed.Count > 25 ? "\n…" : ""), "Adlany's Clean");
                });
            });
        }

        void Undo()
        {
            string log = LastLog(); if (log == null || busy) return;
            var lines = File.ReadAllLines(log, Encoding.UTF8).Where(l => l.Contains("\t")).Reverse().ToList();
            if (MessageBox.Show(FindForm(), "UNDO: put the " + lines.Count + " item(s) moved at " + File.GetLastWriteTime(log).ToString("HH:mm") + " back where they were (Desktop, Downloads...)?\n\nThey will leave " + dest + ".", "Adlany's Clean - Undo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            busy = true; Status.Text = "Putting back…";
            Task.Factory.StartNew(delegate
            {
                int ok = 0;
                foreach (var l in lines)
                {
                    var p = l.Split('\t'); try { if (File.Exists(p[1])) { Directory.CreateDirectory(Path.GetDirectoryName(p[0])); File.Move(p[1], Util.Unique(p[0])); ok++; } } catch { }
                }
                try { File.Move(log, log + ".undone"); } catch { }
                int o = ok;
                UI(delegate { busy = false; btnUndo.Enabled = LastLog() != null; Scan(); Status.Text = o + " item(s) put back."; });
            });
        }
    }
}
