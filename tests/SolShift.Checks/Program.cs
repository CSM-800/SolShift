using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using SolShift;

internal static class Program
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private static void Main()
    {
        var location = Location.Parse("52,52", "13.405");
        var schedule = new SolarSchedule(location);
        Location.Parse("-90", "180");
        Location.Parse("90", "-180");
        Reject("90,01", "0");
        Reject("0", "180.1");
        Reject("NaN", "0");
        Reject("0", "1.2,3");
        Reject("", "0");

        CheckBerlin(schedule, 6, 4 * 60 + 43, 21 * 60 + 33, 2);
        CheckBerlin(schedule, 12, 8 * 60 + 14, 15 * 60 + 54, 1);
        var spring = schedule.EventsOnLocalDay(Utc(3, 29, 12), Berlin).ToArray();
        Require(spring.Length == 2 && spring.All(e => Berlin.GetUtcOffset(e.At) == TimeSpan.FromHours(2)),
            "Sommerzeit am Tag der Umstellung");
        var autumn = schedule.EventsOnLocalDay(Utc(10, 25, 12), Berlin).ToArray();
        Require(autumn.Length == 2 && autumn.All(e => Berlin.GetUtcOffset(e.At) == TimeSpan.FromHours(1)),
            "Winterzeit am Tag der Umstellung");

        var sunset = schedule.NextAfter(Utc(12, 21, 12));
        var then = sunset.At.AddHours(1);
        var sunrise = schedule.NextAfter(then);
        Require(sunset.Mode == Theme.Dark && schedule.ModeAt(sunset.At.AddMinutes(-1)) == Theme.Light &&
            schedule.ModeAt(then) == Theme.Dark && sunrise.Mode == Theme.Light &&
            TimeZoneInfo.ConvertTime(sunrise.At, Berlin).Day == 22, "Verpasster Sonnenuntergang und Tageswechsel");
        Require(schedule.ModeAt(sunset.At) == Theme.Dark && schedule.ModeAt(sunrise.At) == Theme.Light &&
            schedule.NextAfter(sunrise.At).Mode == Theme.Dark, "Umschaltgrenze ohne Wiederholung");

        var dateLine = new SolarSchedule(Location.Parse("0", "179"));
        var fixedZone = TimeZoneInfo.CreateCustomTimeZone("UTC+14", TimeSpan.FromHours(14), "UTC+14", "UTC+14");
        var localDay = dateLine.EventsOnLocalDay(Utc(6, 21, 1), fixedZone).ToArray();
        Require(localDay.Length == 2 && localDay[0].Mode == Theme.Light &&
            localDay[0].At.UtcDateTime.Day == 20 && localDay[1].At.UtcDateTime.Day == 21,
            "Lokales Datum jenseits von UTC");

        foreach (var latitude in new[] { "69.65", "90" })
        {
            var polar = new SolarSchedule(Location.Parse(latitude, "18.96"));
            var summer = Utc(6, 21, 12);
            var winter = Utc(12, 21, 12);
            Require(!polar.EventsOnLocalDay(summer, Berlin).Any() && polar.ModeAt(summer) == Theme.Light &&
                polar.NextAfter(summer).Mode == Theme.Dark, "Polartag");
            Require(!polar.EventsOnLocalDay(winter, Berlin).Any() && polar.ModeAt(winter) == Theme.Dark &&
                polar.NextAfter(winter).Mode == Theme.Light, "Polarnacht");
        }

        var directory = Path.Combine(Path.GetTempPath(), "SolShift-check-" + Guid.NewGuid());
        var path = Path.Combine(directory, "Einstellungen.xml");
        var store = new ProfileStore(path);
        try
        {
            Require(store.Load() == null, "Erststart ohne Profil");
            var legacyProfile = new XElement("SolShift",
                new XAttribute("latitude", "52.52"),
                new XAttribute("longitude", "13.405"),
                new XElement("Override",
                    new XAttribute("mode", "Light"),
                    new XAttribute("until", sunrise.At.ToString("o", CultureInfo.InvariantCulture))));
            Directory.CreateDirectory(directory);
            legacyProfile.Save(path);
            var migrated = store.Load();
            Require(migrated.Location.Latitude == location.Latitude && migrated.Location.Longitude == location.Longitude &&
                migrated.Override.Mode == Theme.Light && migrated.Override.Until == sunrise.At,
                "Altes Profil behält Koordinaten und manuelle Designwahl");
            RequireEncryptedCoordinates(path);
            Require(store.Load().Location.Longitude == location.Longitude, "Migriertes Profil ist erneut lesbar");

            store.Save(new Profile(location, new ThemeOverride(Theme.Light, sunrise.At)));
            RequireEncryptedCoordinates(path);
            var restored = store.Load();
            Require(restored.Location.Latitude == location.Latitude && restored.Location.Longitude == location.Longitude,
                "Gespeicherte Koordinaten");
            Require(restored.Override.Until == sunrise.At && schedule.EffectiveModeAt(then, restored.Override) == Theme.Light &&
                !restored.Override.IsActive(sunrise.At) &&
                schedule.EffectiveModeAt(sunrise.At.AddHours(24), restored.Override) ==
                    schedule.ModeAt(sunrise.At.AddHours(24)), "Gespeicherte Designwahl und Rückkehr zur Automatik");
            store.Save(new Profile(Location.Parse("0,0000000000001", "13.405")));
            var automatic = store.Load();
            Require(automatic.Override == null && automatic.Location.Latitude == 0.0000000000001 &&
                schedule.EffectiveModeAt(then, automatic.Override) == Theme.Dark, "Sofort wieder automatisch");

            RejectProtectedLocation(store, path, "AQIDBA==");
            RejectProtectedLocation(store, path, "!");
            RejectXml(store, path, "<!DOCTYPE SolShift><SolShift latitude=\"0\" longitude=\"0\" />",
                "DTD wurde angenommen.");
            RejectXml(store, path, "<SolShift latitude=\"0\" longitude=\"0\" /><!--" + new string(' ', 16 * 1024) + "-->",
                "Überlange XML-Datei wurde angenommen.");
            RejectXml(store, path, "<SolShift latitude=\"0\" longitude=\"0\">", "Unvollständige XML-Datei wurde angenommen.");
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
        Console.WriteLine("Sonnenzeiten, Zeitzonen, manuelle Designwahl, XML-Schutz, DPAPI und Profilmigration geprüft.");
    }

    private static DateTimeOffset Utc(int month, int day, int hour) =>
        new DateTimeOffset(2026, month, day, hour, 0, 0, TimeSpan.Zero);

    private static void CheckBerlin(SolarSchedule schedule, int month, int rise, int set, int hoursOffset)
    {
        var events = schedule.EventsOnLocalDay(Utc(month, 21, 12), Berlin).ToArray();
        Require(events.Length == 2 && events[0].Mode == Theme.Light && events[1].Mode == Theme.Dark,
            "Zwei Sonnenereignisse in Berlin");
        var localRise = TimeZoneInfo.ConvertTime(events[0].At, Berlin);
        var localSet = TimeZoneInfo.ConvertTime(events[1].At, Berlin);
        Console.WriteLine($"{localRise:yyyy-MM-dd} Berlin  {localRise:HH:mm:ss zzz} / {localSet:HH:mm:ss zzz}");
        Require(localRise.Offset == TimeSpan.FromHours(hoursOffset) && localSet.Offset == localRise.Offset,
            "Lokaler UTC-Abstand");
        Require(Math.Abs(localRise.TimeOfDay.TotalMinutes - rise) <= 5 &&
            Math.Abs(localSet.TimeOfDay.TotalMinutes - set) <= 5, "Berliner Referenzwerte mit fünf Minuten Toleranz");
    }

    private static void Reject(string latitude, string longitude)
    {
        try { Location.Parse(latitude, longitude); }
        catch (FormatException) { return; }
        throw new InvalidOperationException("Ungültige Koordinaten wurden angenommen.");
    }

    private static void Require(bool condition, string check)
    {
        if (!condition)
            throw new InvalidOperationException(check);
    }

    private static void RejectXml(ProfileStore store, string path, string xml, string check)
    {
        File.WriteAllText(path, xml);
        try { store.Load(); }
        catch (XmlException) { return; }
        throw new InvalidOperationException(check);
    }

    private static void RequireEncryptedCoordinates(string path)
    {
        var profile = XElement.Load(path);
        Require(profile.Attribute("latitude") == null && profile.Attribute("longitude") == null &&
            !string.IsNullOrWhiteSpace((string)profile.Element("ProtectedLocation")),
            "Profil speichert die Koordinaten verschlüsselt");
    }

    private static void RejectProtectedLocation(ProfileStore store, string path, string value)
    {
        var xml = $"<SolShift><ProtectedLocation>{value}</ProtectedLocation></SolShift>";
        File.WriteAllText(path, xml);
        try { store.Load(); }
        catch (FormatException)
        {
            Require(File.ReadAllText(path) == xml, "Unlesbares Profil bleibt bis zu einer neuen Eingabe erhalten");
            return;
        }
        throw new InvalidOperationException("Beschädigte verschlüsselte Koordinaten wurden angenommen.");
    }
}
