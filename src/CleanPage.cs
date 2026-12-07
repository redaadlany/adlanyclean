using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdlanysClean
{
    // Caches and leftovers that are safe to delete. Never your own files.
    class CleanPage : Page
    {
        class Cat
        {
            public string Name, Sub; public bool On, Admin, Recycle; public long Size = -1;
            public Func<long> Measure; public Func<long> Clean; public Row Row;
        }
        List<Cat> cats = new List<Cat>(); Stat cFree, freeable; FlatBtn btnClean, btnScan, btnAdmin; bool busy; string doneMsg;

        static readonly string[] AdobeDirs = {
            @"%APPDATA%\Adobe\Common\Media Cache Files", @"%APPDATA%\Adobe\Common\Media Cache", @"%APPDATA%\Adobe\Common\Peak Files",
            @"%APPDATA%\Adobe\CameraRaw\Cache", @"%LOCALAPPDATA%\Adobe\CameraRaw\Cache", @"%APPDATA%\Adobe\Common\AME\Cache", @"%LOCALAPPDATA%\Adobe\OOBE\Cache" };
        static IEnumerable<string> BrowserCaches()
        {
            foreach (var root in new[] { @"%LOCALAPPDATA%\Google\Chrome\User Data", @"%LOCALAPPDATA%\Microsoft\Edge\User Data", @"%LOCALAPPDATA%\BraveSoftware\Brave-Browser\User Data" })
            {
                string r = Util.Env(root); if (!Directory.Exists(r)) continue;
                string[] profiles; try { profiles = Directory.GetDirectories(r); } catch { continue; }
                foreach (var p in profiles)
                {
                    string n = Path.GetFileName(p); if (n != "Default" && !n.StartsWith("Profile ")) continue;
                    foreach (var c in new[] { @"Cache", @"Code Cache", @"GPUCache", @"Service Worker\CacheStorage", @"Service Worker\ScriptCache" }) yield return Path.Combine(p, c);
                }
                yield return Path.Combine(r, "ShaderCache"); yield return Path.Combine(r, "GrShaderCache");
            }
        }
        static bool OlderThanADay(FileInfo f) { return (DateTime.Now - f.LastWriteTime).TotalHours > 24; }
        static readonly HashSet<string> InstallerExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".exe", ".msi", ".msix", ".iso" };
        static IEnumerable<FileInfo> OldInstallers()
        {
            FileInfo[] fs; try { fs = new DirectoryInfo(Util.Downloads).GetFiles(); } catch { yield break; }
            foreach (var f in fs) if (InstallerExt.Contains(f.Extension) && (DateTime.Now - f.LastWriteTime).TotalDays > 30) yield return f;
        }

        public CleanPage()
        {
            bool admin = Util.IsAdmin();
            Func<string[], Func<FileInfo, bool>, long> sizeOf = (dirs, flt) => dirs.Sum(d => Util.FolderSize(Util.Env(d), flt));
            Func<string[], Func<FileInfo, bool>, long> clean = (dirs, flt) => dirs.Sum(d => Util.EmptyFolder(Util.Env(d), flt));

            cats.Add(new Cat { Name = "Adobe cache", Sub = "Premiere media cache, audio peak files, Camera Raw cache. Adobe rebuilds them when needed.", On = true,
                Measure = () => sizeOf(AdobeDirs, null), Clean = () => clean(AdobeDirs, null) });
            cats.Add(new Cat { Name = "Temporary files", Sub = "Windows and programs' temp folders (files older than a day)", On = true,
                Measure = () => sizeOf(new[] { "%TEMP%", @"%WINDIR%\Temp" }, OlderThanADay), Clean = () => clean(new[] { "%TEMP%", @"%WINDIR%\Temp" }, OlderThanADay) });
            cats.Add(new Cat { Name = "Browser cache", Sub = "Chrome, Edge and Brave. Close them first to clean more. Passwords and history stay.", On = true,
                Measure = () => BrowserCaches().Sum(d => Util.FolderSize(d, null)), Clean = () => BrowserCaches().Sum(d => Util.EmptyFolder(d, null)) });
            cats.Add(new Cat { Name = "Windows Update leftovers", Sub = "Update files already installed", On = admin, Admin = true,
                Measure = () => Util.FolderSize(Util.Env(@"%WINDIR%\SoftwareDistribution\Download"), null), Clean = () => Util.EmptyFolder(Util.Env(@"%WINDIR%\SoftwareDistribution\Download"), null) });
            var wer = new[] { @"%LOCALAPPDATA%\CrashDumps", @"%LOCALAPPDATA%\Microsoft\Windows\WER", @"%PROGRAMDATA%\Microsoft\Windows\WER\ReportArchive", @"%PROGRAMDATA%\Microsoft\Windows\WER\ReportQueue" };
            cats.Add(new Cat { Name = "Crash reports", Sub = "Error reports and crash dumps", On = true, Measure = () => sizeOf(wer, null), Clean = () => clean(wer, null) });
            Func<FileInfo, bool> thumbs = f => f.Name.StartsWith("thumbcache_", StringComparison.OrdinalIgnoreCase) || f.Name.StartsWith("iconcache_", StringComparison.OrdinalIgnoreCase);
            cats.Add(new Cat { Name = "Thumbnail cache", Sub = "Explorer's small pictures of your files. Rebuilt by itself (some are in use and stay).", On = false,
                Measure = () => Util.FolderSize(Util.Env(@"%LOCALAPPDATA%\Microsoft\Windows\Explorer"), thumbs), Clean = () => Util.EmptyFolder(Util.Env(@"%LOCALAPPDATA%\Microsoft\Windows\Explorer"), thumbs) });
            cats.Add(new Cat { Name = "Recycle Bin", Sub = "Empties it for good", On = false, Measure = Util.RecycleBinSize, Clean = () => { long s = Util.RecycleBinSize(); Util.EmptyRecycleBin(); return s; } });
            cats.Add(new Cat { Name = "Old installers in Downloads", Sub = ".exe, .msi and .iso older than a month. They go to the Recycle Bin.", On = false, Recycle = true,
                Measure = () => OldInstallers().Sum(f => f.Length), Clean = () => { long t = 0; foreach (var f in OldInstallers().ToList()) { try { long l = f.Length; Util.ToRecycleBin(f.FullName); t += l; } catch { } } return t; } });

            // top: free space and what can be freed
            cFree = new Stat { Label = "C: free", Value = "…", Location = new Point(0, 8), Width = 220 };
            freeable = new Stat { Label = "Can be freed (ticked)", Value = "…", ValueColor = Theme.Lime, Location = new Point(232, 8), Width = 220 };
            TopBar.Controls.Add(cFree); TopBar.Controls.Add(freeable);
            var note = new Label { Text = "Only caches and leftovers. Your designs, photos and documents are never in this list.", ForeColor = Theme.Muted, Font = Theme.Small, AutoSize = false, Location = new Point(468, 16), Size = new Size(380, 48), BackColor = Color.Transparent };
            TopBar.Controls.Add(note);
            TopBar.Resize += delegate { note.Width = Math.Max(120, TopBar.Width - 470); };

            btnAdmin = AddButton("Run as administrator", false); btnAdmin.Visible = !admin;
            btnAdmin.Click += delegate { Util.RestartAsAdmin("clean"); };
            btnScan = AddButton("Scan again", false); btnScan.Click += delegate { Scan(); };
            btnClean = AddButton("Clean", true); btnClean.Click += delegate { DoClean(); };

            var rows = new List<Row>();
            foreach (var c in cats)
            {
                var cc = c;
                var r = new Row { Title = c.Name, Sub = c.Sub, Right = "…" };
                r.Checked = c.On;
                if (c.Admin && !admin) { r.Dim = true; r.Checked = false; r.Badge = "needs administrator"; }
                r.Toggled += delegate { cc.On = r.Checked; UpdateTotals(); };
                c.Row = r; rows.Add(r);
            }
            Rows.Fill(rows);
        }

        bool scanned;
        public override void Opened() { if (!scanned) { scanned = true; Scan(); } }

        void Scan()
        {
            if (busy) return; busy = true; Status.Text = "Measuring…"; btnClean.Enabled = false;
            UpdateDrive();
            foreach (var c in cats) { c.Size = -1; c.Row.Right = "…"; c.Row.Invalidate(); }
            Task.Factory.StartNew(delegate
            {
                foreach (var c in cats)
                {
                    long s = 0; try { s = c.Measure(); } catch { }
                    var cc = c; long ss = s;
                    UI(delegate { cc.Size = ss; cc.Row.Right = Theme.Size(ss); cc.Row.Invalidate(); UpdateTotals(); });
                }
                UI(delegate { busy = false; btnClean.Enabled = true; Status.Text = doneMsg ?? "Tick what to clean, then press Clean."; doneMsg = null; UpdateTotals(); });
            });
        }
        void UpdateDrive()
        {
            try
            {
                var d = new DriveInfo("C");
                cFree.Value = Theme.Size(d.AvailableFreeSpace) + " of " + Theme.Size(d.TotalSize);
                cFree.Bar = 1f - (float)d.AvailableFreeSpace / d.TotalSize;
                cFree.ValueColor = d.AvailableFreeSpace < d.TotalSize * 0.1 ? Theme.Coral : Theme.Text;
                cFree.Invalidate();
            }
            catch { }
        }
        long Ticked() { return cats.Where(c => c.On && c.Size > 0).Sum(c => c.Size); }
        void UpdateTotals()
        {
            long t = Ticked(); freeable.Value = Theme.Size(t); freeable.Invalidate();
            SetText(btnClean, t > 0 ? "Clean " + Theme.Size(t) : "Clean");
        }

        void DoClean()
        {
            if (busy) return;
            var todo = cats.Where(c => c.On).ToList();
            if (todo.Count == 0) { Status.Text = "Tick at least one line."; return; }
            string list = string.Join("\n", todo.Select(c => "• " + c.Name + (c.Size > 0 ? "  (" + Theme.Size(c.Size) + ")" : "")).ToArray());
            bool bin = todo.Any(c => c.Name == "Recycle Bin");
            if (MessageBox.Show(FindForm(), "Clean these?\n\n" + list + (bin ? "\n\nThe Recycle Bin is emptied for good: those files can't come back." : ""), "Adlany's Clean", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            busy = true; btnClean.Enabled = false; Status.Text = "Cleaning…";
            Task.Factory.StartNew(delegate
            {
                long freed = 0;
                foreach (var c in todo)
                {
                    var cc = c; UI(delegate { Status.Text = "Cleaning " + cc.Name + "…"; });
                    try { freed += c.Clean(); } catch { }
                }
                long f = freed;
                UI(delegate { busy = false; btnClean.Enabled = true; doneMsg = "Done: " + Theme.Size(f) + " freed. Files that were in use stayed (close the apps and clean again to free more)."; Scan(); });
            });
        }
    }
}
