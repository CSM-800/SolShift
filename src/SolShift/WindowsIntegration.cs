using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SolShift
{
    internal static class WindowsTheme
    {
        private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        public const string ColorSetting = "ImmersiveColorSet";

        public static void Apply(Theme mode)
        {
            var value = mode == Theme.Light ? 1 : 0;
            bool changed;
            using (var key = Registry.CurrentUser.CreateSubKey(Personalize))
            {
                var system = SetIfDifferent(key, "SystemUsesLightTheme", value);
                var apps = SetIfDifferent(key, "AppsUseLightTheme", value);
                changed = system || apps;
            }
            if (changed)
                ThreadPool.QueueUserWorkItem(state =>
                    SendMessageTimeout(new IntPtr(0xffff), 0x001a, UIntPtr.Zero, ColorSetting,
                        0x0002, 200, out _));
        }

        private static bool SetIfDifferent(RegistryKey key, string name, int value)
        {
            if (key.GetValue(name) is int existing && existing == value &&
                key.GetValueKind(name) == RegistryValueKind.DWord)
                return false;
            key.SetValue(name, value, RegistryValueKind.DWord);
            return true;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, UIntPtr wParam,
            string setting, uint flags, uint timeout, out UIntPtr result);
    }

    internal static class StartupEntry
    {
        private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "SolShift";

        public static string Read()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(Run))
                return key?.GetValue(Name) as string;
        }

        public static void Write(string command)
        {
            if (command == null)
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Run, writable: true))
                    key?.DeleteValue(Name, throwOnMissingValue: false);
                return;
            }
            using (var key = Registry.CurrentUser.CreateSubKey(Run))
                key.SetValue(Name, command, RegistryValueKind.String);
        }

        public static string CurrentCommand => "\"" + Application.ExecutablePath + "\"";
    }

    internal sealed class SystemChangeWindow : NativeWindow, IDisposable
    {
        private readonly Action onChange;
        private readonly IntPtr powerSubscription;

        public SystemChangeWindow(Action onChange)
        {
            this.onChange = onChange;
            CreateHandle(new CreateParams { Caption = "SolShift" });
            powerSubscription = RegisterSuspendResumeNotification(Handle, 0);
        }

        protected override void WndProc(ref Message message)
        {
            const int timeChange = 0x001e;
            const int settingChange = 0x001a;
            const int powerBroadcast = 0x0218;
            const int resumeFromSuspend = 0x0007;
            const int resumeAutomatic = 0x0012;

            if (message.Msg == timeChange ||
                (message.Msg == settingChange && Marshal.PtrToStringUni(message.LParam) != WindowsTheme.ColorSetting) ||
                (message.Msg == powerBroadcast &&
                 (message.WParam.ToInt32() == resumeAutomatic || message.WParam.ToInt32() == resumeFromSuspend)))
                onChange();
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            if (powerSubscription != IntPtr.Zero)
                UnregisterSuspendResumeNotification(powerSubscription);
            DestroyHandle();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr RegisterSuspendResumeNotification(IntPtr recipient, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterSuspendResumeNotification(IntPtr registration);
    }
}
