using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AdlanysClean
{
    // Programs that start with Windows. Turning one off is the same as in Task Manager: nothing is uninstalled.
    class StartupPage : Page
    {
        const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        class Item { public string Name, Cmd, Where; public RegistryKey Hive; public string ApprovedKey; public bool Admin; }
        FlatBtn btnAdmin, btnRefresh, btnTask; bool admin;

        public StartupPage()
        {
            TopBar.Height = 44; admin = Util.IsAdmin();
            var note = new Label { Text = "Ticked = starts with Windows. Untick what you don't need right away when the PC starts: fewer = faster start. Nothing is uninstalled.", ForeColor = Theme.Muted, Font = Theme.UI, AutoSize = false, BackColor = Color.Transparent, Location = new Point(0, 8), Size = new Size(800, 34) };
            TopBar.Controls.Add(note); TopBar.Resize += delegate { note.Width = TopBar.Width; };
            btnAdmin = AddButton("Run as administrator", false); btnAdmin.Visible = !admin; btnAdmin.Click += delegate { Util.RestartAsAdmin("startup"); };
            btnTask = AddButton("Task Manager", false); btnTask.Click += delegate { Util.Open("taskmgr.exe"); };
            btnRefresh = AddButton("Refresh", true); btnRefresh.Click += delegate { Load(); };
        }
        bool loaded;
        public override void Opened() { if (!loaded) { loaded = true; Load(); } }

        List<Item> Read()
        {
            var list = new List<Item>();
            Action<RegistryKey, string, string, string, bool> run = (hive, path, appr, wh, adm) =>
            {
                try
                {
                    using (var k = hive.OpenSubKey(path))
                        if (k != null) foreach (var n in k.GetValueNames()) { if (n.Length == 0) continue; list.Add(new Item { Name = n, Cmd = Convert.ToString(k.GetValue(n)), Hive = hive, ApprovedKey = Approved + appr, Where = wh, Admin = adm }); }
                }
                catch { }
            };
            run(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "Run", "you", false);
            run(Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\Run", "Run", "all users", true);
            run(Registry.LocalMachine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32", "all users", true);
            Action<string, RegistryKey, string, bool> folder = (dir, hive, wh, adm) =>
            {
                try { foreach (var f in Directory.GetFiles(dir)) { string n = Path.GetFileName(f); if (n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue; list.Add(new Item { Name = n, Cmd = f, Hive = hive, ApprovedKey = Approved + "StartupFolder", Where = wh + " · Startup folder", Admin = adm }); } } catch { }
            };
            folder(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Registry.CurrentUser, "you", false);
            folder(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), Registry.LocalMachine, "all users", true);
            return list;
        }
        static bool IsOn(Item it)
        {
            try { using (var k = it.Hive.OpenSubKey(it.ApprovedKey)) { var b = k == null ? null : k.GetValue(it.Name) as byte[]; return b == null || b.Length == 0 || (b[0] & 1) == 0; } } catch { return true; }
        }
        static void SetOn(Item it, bool on)
        {
            var b = new byte[12]; b[0] = (byte)(on ? 2 : 3);
            if (!on) BitConverter.GetBytes(DateTime.Now.ToFileTime()).CopyTo(b, 4);
            using (var k = it.Hive.CreateSubKey(it.ApprovedKey)) k.SetValue(it.Name, b, RegistryValueKind.Binary);
        }
        static string Pretty(string n) { return n.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n; }

        void Load()
        {
            var items = Read().OrderBy(i => Pretty(i.Name)).ToList();
            var rows = new List<Row>();
            int on = 0;
            foreach (var it in items)
            {
                var item = it; bool isOn = IsOn(it); if (isOn) on++;
                var r = new Row { Title = Pretty(it.Name), Sub = it.Where + " · " + it.Cmd, Right = isOn ? "on" : "off", RightColor = isOn ? Theme.Lime : Theme.Muted };
                r.Checked = isOn;
                if (it.Admin && !admin) { r.Dim = true; r.Badge = "needs administrator"; }
                r.Toggled += delegate
                {
                    try
                    {
                        SetOn(item, r.Checked);
                        r.Right = r.Checked ? "on" : "off"; r.RightColor = r.Checked ? Theme.Lime : Theme.Muted; r.Invalidate();
                        Status.Text = Pretty(item.Name) + (r.Checked ? " will start with Windows." : " won't start with Windows anymore (from the next restart).");
                    }
                    catch (Exception ex) { Status.Text = "Could not change " + Pretty(item.Name) + ": " + ex.Message; }
                };
                rows.Add(r);
            }
            if (rows.Count == 0) rows.Add(new Row { Checkable = false, Dim = true, Title = "Nothing starts with Windows. Clean!" });
            Rows.Fill(rows);
            Status.Text = on + " of " + items.Count + " start with Windows." + (!admin && items.Any(i => i.Admin) ? " The dim ones need \"Run as administrator\"." : "");
        }
    }
}
