using System;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace SolShift
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string sid;
            using (var identity = WindowsIdentity.GetCurrent())
                sid = identity.User.Value;
            using (var instance = new Mutex(false, @"Global\SolShift." + sid))
            {
                bool acquired;
                try { acquired = instance.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired)
                    return;
                try
                {
                    using (var tray = new TrayApplication())
                        Application.Run(tray);
                }
                finally
                {
                    instance.ReleaseMutex();
                }
            }
        }
    }
}
