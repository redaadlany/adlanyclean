using System;
using System.Windows.Forms;

namespace AdlanysClean
{
    static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string tab = null;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--tab") tab = args[i + 1];
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e) { MessageBox.Show("Something went wrong:\n\n" + e.Exception.Message, "Adlany's Clean"); };
            Application.Run(new MainForm(tab));
        }
    }
}
