using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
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
        private const string ProtectedLocation = "ProtectedLocation";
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
            var protectedLocation = root.Element(ProtectedLocation);
            var location = protectedLocation == null
                ? Location.Parse((string)root.Attribute("latitude") ?? "", (string)root.Attribute("longitude") ?? "")
                : ReadProtectedLocation(protectedLocation.Value);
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
            var profile = new Profile(location, manualOverride);
            if (protectedLocation == null)
                Save(profile);
            return profile;
        }

        public void Save(Profile profile)
        {
            var root = new XElement("SolShift",
                new XElement(ProtectedLocation, ProtectLocation(profile.Location)));
            if (profile.Override != null)
                root.Add(new XElement("Override",
                    new XAttribute("mode", profile.Override.Mode),
                    new XAttribute("until", profile.Override.Until.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture))));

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

        private static string ProtectLocation(Location location)
        {
            var culture = CultureInfo.InvariantCulture;
            var coordinates = location.Latitude.ToString("R", culture) + "\n" + location.Longitude.ToString("R", culture);
            try
            {
                var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(coordinates), null, DataProtectionScope.CurrentUser);
                return Convert.ToBase64String(encrypted);
            }
            catch (CryptographicException error)
            {
                throw new IOException("Windows konnte die Koordinaten für dieses Benutzerkonto nicht verschlüsseln.", error);
            }
        }

        private static Location ReadProtectedLocation(string value)
        {
            try
            {
                var encrypted = Convert.FromBase64String(value);
                if (encrypted.Length == 0)
                    throw new FormatException("Leere Koordinatendaten.");
                var decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                var coordinates = Encoding.UTF8.GetString(decrypted).Split('\n');
                if (coordinates.Length != 2)
                    throw new FormatException("Ungültige Koordinatendaten.");
                return Location.Parse(coordinates[0], coordinates[1]);
            }
            catch (Exception error) when (error is CryptographicException || error is FormatException)
            {
                throw new FormatException("Die gespeicherten Koordinaten sind beschädigt oder für dieses Windows-Konto nicht lesbar. Bitte erneut eingeben.", error);
            }
        }
    }
}
