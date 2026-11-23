using System;
using System.IO;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Presentador.Properties;
using Presentador.Persistence;

namespace Presentador
{
    public static class SettingsUtil
    {
        private static Serilog.ILogger Log => Serilog.Log.ForContext(typeof(SettingsUtil));

        internal static IUserSettingsStore ConfigureSettingsStorage(Settings settings)
        {
            var localFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var store = new SqliteUserSettingsStore(Path.Combine(localFolder, "Presentador", "configuracion.sqlite3"));
            UseSettingsStore(settings, store, Path.Combine(localFolder, "PraiseBase.org"), currentPath: null);
            return store;
        }

        internal static void UseSettingsStore(Settings settings, IUserSettingsStore store, string legacyRoot, string currentPath)
        {
            var provider = new SqliteSettingsProvider(store);
            var userProperties = settings.Properties.Cast<SettingsProperty>()
                .Where(property => property.Attributes[typeof(UserScopedSettingAttribute)] != null).ToArray();

            if (store.ReadAll().Count == 0)
            {
                currentPath ??= ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
                if (!ImportLegacySettings(settings, legacyRoot, currentPath))
                    throw new ConfigurationErrorsException("No se pudieron leer los ajustes que se iban a migrar.");

                ApplyLegacyEntries(settings, ReadUserSettings(currentPath), new HashSet<string>(StringComparer.Ordinal));
                settings.LegacySettingsImported = true;
                settings.UpgradeRequired = false;

                var snapshot = new SettingsPropertyValueCollection();
                foreach (var property in userProperties)
                    snapshot.Add(new SettingsPropertyValue(property) { PropertyValue = settings[property.Name] });

                provider.SetPropertyValues(settings.Context, snapshot);
            }

            settings.Providers.Add(provider);
            foreach (var property in userProperties)
                property.Provider = provider;

            settings.Reload();
        }

        internal static void UpgradeUserSettings(Settings settings)
        {
            var upgraded = settings.UpgradeRequired;
            if (upgraded)
            {
                settings.Upgrade();
                settings.UpgradeRequired = false;
            }

            if (!settings.LegacySettingsImported)
            {
                var localFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var currentConfig = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal);
                var profileRoot = Path.Combine(localFolder, "PraiseBase.org");

                if (ImportLegacySettings(settings, profileRoot, currentConfig.FilePath))
                {
                    settings.LegacySettingsImported = true;
                    upgraded = true;
                }
            }

            if (upgraded)
            {
                settings.Save();
            }
        }

        internal static bool ImportLegacySettings(Settings settings, string profileRoot, string currentPath)
        {
            try
            {
                if (!Directory.Exists(profileRoot))
                {
                    return true;
                }

                var candidates = Directory.EnumerateDirectories(profileRoot, "Presentador.exe_*")
                    .SelectMany(profile => Directory.EnumerateDirectories(profile))
                    .Select(version => new FileInfo(Path.Combine(version, "user.config")))
                    .Where(config => config.Exists)
                    .OrderByDescending(config => config.LastWriteTimeUtc);

                var savedNames = ReadUserSettings(currentPath).Select(element => (string)element.Attribute("name"))
                    .ToHashSet(StringComparer.Ordinal);

                foreach (var legacy in candidates)
                {
                    var entries = ReadUserSettings(legacy.FullName);
                    if (entries.Length == 0)
                    {
                        continue;
                    }

                    ApplyLegacyEntries(settings, entries, savedNames);
                    break;
                }
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or XmlException)
            {
                Log.Warning(error, "No se pudieron importar todos los ajustes de la versión anterior.");
                return false;
            }
        }

        private static void ApplyLegacyEntries(Settings settings, IEnumerable<XElement> entries, HashSet<string> excluded)
        {
            foreach (var entry in entries)
            {
                var name = (string)entry.Attribute("name");
                var serialized = entry.Element("value");
                var format = (string)entry.Attribute("serializeAs");
                if (name == null || name == nameof(Settings.UpgradeRequired) ||
                    name == nameof(Settings.LegacySettingsImported) || excluded.Contains(name) || serialized == null ||
                    format is not ("String" or "Xml") ||
                    settings.Properties[name]?.Attributes[typeof(UserScopedSettingAttribute)] == null)
                    continue;

                var property = new SettingsProperty(settings.Properties[name])
                {
                    SerializeAs = format == "Xml" ? SettingsSerializeAs.Xml : SettingsSerializeAs.String
                };
                var value = new SettingsPropertyValue(property)
                {
                    SerializedValue = format == "Xml" ? string.Concat(serialized.Nodes()) : serialized.Value
                };
                var converted = value.PropertyValue;
                if (!value.UsingDefaultValue && converted != null)
                    settings[name] = converted;
            }
        }

        private static XElement[] ReadUserSettings(string path)
        {
            if (!File.Exists(path))
            {
                return Array.Empty<XElement>();
            }

            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            return XDocument.Load(reader).Root?.Element("userSettings")
                ?.Element(typeof(Settings).FullName)?.Elements("setting").ToArray() ?? Array.Empty<XElement>();
        }

        public static bool SetDefaultDataDirIfEmpty(Settings settings)
        {
            if (!string.IsNullOrWhiteSpace(settings.DataDirectory))
            {
                return false;
            }

            settings.DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal),
                settings.DataDirDefaultName);
            return true;
        }

        public static string GetSongDirPath(Settings settings)
        {
            String path = settings.DataDirectory + Path.DirectorySeparatorChar + settings.SongDir;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return path;
        }

        public static string GetImageDirPath(Settings settings)
        {
            String path = settings.DataDirectory + Path.DirectorySeparatorChar + settings.ImageDir;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return path;
        }

        public static string GetThumbDirPath(Settings settings)
        {
            String path = settings.DataDirectory + Path.DirectorySeparatorChar + settings.ThumbDir;
            if (!Directory.Exists(path))
            {
                var di = Directory.CreateDirectory(path);
                di.Attributes = FileAttributes.Directory | FileAttributes.Hidden;
            }
            return path;
        }

        public static string GetBibleDirPath(Settings settings)
        {
            String path = settings.DataDirectory + Path.DirectorySeparatorChar + "Bibles";
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return path;
        }
    }
}
