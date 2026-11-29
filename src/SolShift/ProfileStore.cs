using System;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace SolShift
{
    internal sealed class Profile
    {
        public Location Location { get; }
        public ThemeOverride Override { get; }

        public Profile(Location location, ThemeOverride manualOverride = null)
        {
            Location = location;
            Override = manualOverride;
        }
    }

    internal sealed class ProfileStore
    {
        private readonly string path;

        public ProfileStore(string path) => this.path = path;

        public Profile Load()
        {
            XDocument document;
            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = 16 * 1024
                };
                using (var stream = File.OpenRead(path))
                using (var reader = XmlReader.Create(stream, settings))
                    document = XDocument.Load(reader);
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }

            var root = document.Element("SolShift") ?? throw new FormatException("Ungültige Einstellungen.");
            var location = Location.Parse((string)root.Attribute("latitude") ?? "",
                (string)root.Attribute("longitude") ?? "");
            var manual = root.Element("Override");
            ThemeOverride manualOverride = null;
            if (manual != null)
            {
                var name = (string)manual.Attribute("mode");
                if (name != nameof(Theme.Light) && name != nameof(Theme.Dark))
                    throw new FormatException("Ungültige manuelle Auswahl.");
                var expiry = DateTimeOffset.ParseExact((string)manual.Attribute("until") ?? "", "o",
                    CultureInfo.InvariantCulture);
                manualOverride = new ThemeOverride(name == nameof(Theme.Light) ? Theme.Light : Theme.Dark, expiry);
            }
            return new Profile(location, manualOverride);
        }

        public void Save(Profile profile)
        {
            var culture = CultureInfo.InvariantCulture;
            var root = new XElement("SolShift",
                new XAttribute("latitude", profile.Location.Latitude.ToString("R", culture)),
                new XAttribute("longitude", profile.Location.Longitude.ToString("R", culture)));
            if (profile.Override != null)
                root.Add(new XElement("Override",
                    new XAttribute("mode", profile.Override.Mode),
                    new XAttribute("until", profile.Override.Until.ToUniversalTime().ToString("o", culture))));

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporary = path + ".tmp";
            try
            {
                new XDocument(root).Save(temporary);
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }
    }
}
