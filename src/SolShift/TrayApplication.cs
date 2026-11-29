using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Windows.Forms;
using System.Xml;

namespace SolShift
{
    internal sealed class TrayApplication : ApplicationContext
    {
        private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        private readonly ProfileStore store = new ProfileStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SolShift", "Einstellungen.xml"));
        private readonly Timer scheduleTimer = new Timer();
        private readonly Timer changeTimer = new Timer { Interval = 250 };
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly NotifyIcon tray;
        private readonly Icon icon;
        private readonly SystemChangeWindow systemChanges;
        private readonly ToolStripLabel modeStatus = new ToolStripLabel();
        private readonly ToolStripLabel nextStatus = new ToolStripLabel();
        private readonly ToolStripLabel solarStatus = new ToolStripLabel();
        private readonly ToolStripLabel overrideStatus = new ToolStripLabel();
        private readonly ToolStripMenuItem automatic;
        private readonly ToolStripMenuItem light;
        private readonly ToolStripMenuItem dark;
        private SettingsWindow settings;
        private Profile profile;

        public TrayApplication()
        {
            using (var stream = typeof(TrayApplication).Assembly.GetManifestResourceStream("SolShift.ico"))
                icon = new Icon(stream);
            automatic = new ToolStripMenuItem("Automatisch", null, (sender, args) => SetAutomatic());
            light = new ToolStripMenuItem("Jetzt hell", null, (sender, args) => SetManual(Theme.Light));
            dark = new ToolStripMenuItem("Jetzt dunkel", null, (sender, args) => SetManual(Theme.Dark));
            menu.Items.AddRange(new ToolStripItem[]
            {
                modeStatus, nextStatus, solarStatus, overrideStatus, new ToolStripSeparator(), automatic, light, dark,
                new ToolStripMenuItem("Einstellungen", null, (sender, args) => OpenSettings()), new ToolStripSeparator(),
                new ToolStripMenuItem("Beenden", null, (sender, args) => ExitThread())
            });
            tray = new NotifyIcon { Icon = icon, ContextMenuStrip = menu, Text = "SolShift", Visible = true };
            tray.DoubleClick += (sender, args) => OpenSettings();
            scheduleTimer.Tick += (sender, args) => Refresh();
            changeTimer.Tick += (sender, args) =>
            {
                changeTimer.Stop();
                Refresh();
            };
            systemChanges = new SystemChangeWindow(() =>
            {
                changeTimer.Stop();
                changeTimer.Start();
            });

            try { profile = store.Load(); }
            catch (Exception error) when (IsStorageError(error) || error is XmlException || error is FormatException)
            {
                Report("Die gespeicherten Einstellungen konnten nicht geladen werden. " + error.Message);
            }
            Refresh();
            if (profile == null)
                OpenSettings();
        }

        internal static bool IsStorageError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is SecurityException;

        private void OpenSettings()
        {
            if (settings != null)
            {
                settings.Activate();
                return;
            }
            try
            {
                settings = new SettingsWindow(profile?.Location, StartupEntry.Read() != null, SaveSettings)
                    { Icon = icon };
                settings.FormClosed += (sender, args) => settings = null;
                settings.Show();
            }
            catch (Exception error) when (IsStorageError(error))
            {
                Report(error.Message);
            }
        }

        private void SaveSettings(Location location, bool startup)
        {
            var previousCommand = StartupEntry.Read();
            var command = startup ? StartupEntry.CurrentCommand : null;
            var updated = new Profile(location, profile?.Override);
            if (command != previousCommand)
                StartupEntry.Write(command);
            try { store.Save(updated); }
            catch (Exception error) when (IsStorageError(error))
            {
                if (command != previousCommand)
                    StartupEntry.Write(previousCommand);
                throw;
            }
            profile = updated;
            Refresh();
        }

        private void SetAutomatic() => SaveOverride(null);

        private void SetManual(Theme mode)
        {
            var next = new SolarSchedule(profile.Location).NextAfter(DateTimeOffset.UtcNow);
            if (next != null)
                SaveOverride(new ThemeOverride(mode, next.At));
        }

        private void SaveOverride(ThemeOverride manual)
        {
            try
            {
                var updated = new Profile(profile.Location, manual);
                store.Save(updated);
                profile = updated;
                Refresh();
            }
            catch (Exception error) when (IsStorageError(error)) { Report(error.Message); }
        }

        private void Refresh()
        {
            scheduleTimer.Stop();
            automatic.Enabled = profile != null;
            if (profile == null)
            {
                light.Enabled = dark.Enabled = false;
                modeStatus.Text = "Standort fehlt";
                nextStatus.Text = "Bitte Koordinaten speichern";
                solarStatus.Visible = overrideStatus.Visible = false;
                return;
            }

            TimeZoneInfo.ClearCachedData();
            var zone = TimeZoneInfo.Local;
            var now = DateTimeOffset.UtcNow;
            var schedule = new SolarSchedule(profile.Location);
            var manual = profile.Override;
            if (manual != null && !manual.IsActive(now))
            {
                profile = new Profile(profile.Location);
                manual = null;
                try { store.Save(profile); }
                catch (Exception error) when (IsStorageError(error)) { Report(error.Message); }
            }

            var next = schedule.NextAfter(now);
            var mode = schedule.EffectiveModeAt(now, manual);
            var checkAt = NextLocalDay(now, zone);
            var applied = true;
            try { WindowsTheme.Apply(mode); }
            catch (Exception error) when (IsStorageError(error))
            {
                applied = false;
                Report("Das Design konnte nicht gesetzt werden. " + error.Message);
                checkAt = Earlier(checkAt, now.AddMinutes(1));
            }

            automatic.Checked = manual == null;
            light.Checked = manual?.Mode == Theme.Light;
            dark.Checked = manual?.Mode == Theme.Dark;
            light.Enabled = dark.Enabled = next != null;
            var modeName = mode == Theme.Light ? "Hell" : "Dunkel";
            modeStatus.Text = applied ? $"Design: {modeName}" : $"Designwechsel auf {modeName} fehlgeschlagen";
            tray.Text = applied ? $"SolShift · {modeName}" : "SolShift · Designwechsel fehlgeschlagen";
            nextStatus.Text = next == null ? "Kein Sonnenereignis im Planungszeitraum" :
                $"Nächster Sonnen{(next.Mode == Theme.Light ? "aufgang" : "untergang")}: {LocalTime(next.At, zone)}";
            overrideStatus.Visible = manual != null;
            if (manual != null)
            {
                overrideStatus.Text = $"Automatisch ab {LocalTime(manual.Until, zone)}";
                checkAt = Earlier(checkAt, manual.Until);
            }
            if (next != null)
                checkAt = Earlier(checkAt, next.At);

            var hasRise = false;
            var hasSet = false;
            foreach (var transition in schedule.EventsOnLocalDay(now, zone))
            {
                hasRise |= transition.Mode == Theme.Light;
                hasSet |= transition.Mode == Theme.Dark;
            }
            solarStatus.Visible = !hasRise || !hasSet;
            solarStatus.Text = !hasRise && !hasSet ? "Heute kein Sonnenauf- oder Sonnenuntergang" :
                !hasRise ? "Heute kein Sonnenaufgang" : "Heute kein Sonnenuntergang";

            var wait = (checkAt - DateTimeOffset.UtcNow).TotalMilliseconds;
            scheduleTimer.Interval = (int)Math.Max(1, Math.Min(86400000, Math.Ceiling(wait)));
            scheduleTimer.Start();
        }

        private static DateTimeOffset Earlier(DateTimeOffset first, DateTimeOffset second) =>
            first <= second ? first : second;

        private static DateTimeOffset NextLocalDay(DateTimeOffset now, TimeZoneInfo zone)
        {
            var midnight = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
            while (zone.IsInvalidTime(midnight))
                midnight = midnight.AddMinutes(1);
            return TimeZoneInfo.ConvertTimeToUtc(midnight, zone);
        }

        private static string LocalTime(DateTimeOffset at, TimeZoneInfo zone) =>
            TimeZoneInfo.ConvertTime(at, zone).ToString("ddd, dd.MM.yyyy HH:mm 'Uhr'", German);

        private void Report(string text) => tray.ShowBalloonTip(5000, "SolShift", text, ToolTipIcon.Warning);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                systemChanges.Dispose();
                scheduleTimer.Dispose();
                changeTimer.Dispose();
                settings?.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
