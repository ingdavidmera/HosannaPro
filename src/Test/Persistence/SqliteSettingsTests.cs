using System.Collections;
using System.Drawing;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Manager;
using Presentador.Model;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador.Persistence;

[TestClass]
public class SqliteSettingsTests
{
    [TestMethod]
    public void MigraElPerfilYConservaAjustesTipadosAlReabrir()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-sqlite-");
        try
        {
            var oldProfile = directory.CreateSubdirectory(@"Presentador.exe_Url_anterior\1.5.0.0");
            File.WriteAllText(Path.Combine(oldProfile.FullName, "user.config"), """
                <configuration><userSettings><Presentador.Properties.Settings>
                  <setting name="DataDirectory" serializeAs="String"><value>C:\Biblioteca</value></setting>
                  <setting name="PreferredSetlistExtension" serializeAs="String"><value>pbpl</value></setting>
                  <setting name="SongParts" serializeAs="Xml"><value><ArrayOfString><string>Coro</string></ArrayOfString></value></setting>
                </Presentador.Properties.Settings></userSettings></configuration>
                """);

            const string currentXml = """
                <configuration><userSettings><Presentador.Properties.Settings>
                  <setting name="PreferredSetlistExtension" serializeAs="String"><value>json</value></setting>
                  <setting name="ProjectionBackColor" serializeAs="String"><value>MidnightBlue</value></setting>
                </Presentador.Properties.Settings></userSettings></configuration>
                """;
            var current = Path.Combine(directory.FullName, "user.config");
            File.WriteAllText(current, currentXml);
            var path = Path.Combine(directory.FullName, "configuracion.sqlite3");
            var settings = new Settings();

            SettingsUtil.UseSettingsStore(settings, new SqliteUserSettingsStore(path), directory.FullName, current);
            Assert.AreEqual(@"C:\Biblioteca", settings.DataDirectory);
            Assert.AreEqual("json", settings.PreferredSetlistExtension);
            Assert.AreEqual(Color.MidnightBlue, settings.ProjectionBackColor);
            CollectionAssert.AreEqual(new[] { "Coro" }, settings.SongParts.Cast<string>().ToArray());
            Assert.AreEqual(CaptionAppearance.Default, CaptionStyle.FromSettings(settings).Appearance);

            settings.PreferredSetlistExtension = "pbpl";
            settings.PresenterSongViewMode = SongViewMode.Sequence;
            settings.MetaDataEditorColumnWidths = [135, 210];
            settings.ImageFavorites = new ArrayList { "Fondo con tilde á.jpg" };
            settings.SongFavorites = [@"C:\Biblioteca\Songs\Coro de júbilo.ppl"];
            settings.MainWindowSize = new Size(1180, 760);
            var captionStyle = new CaptionStyle(CaptionAlignment.Right, VerticalOrientation.Middle, 9, 13, CaptionLayout.RightColumn, 33)
            {
                Appearance = CaptionAppearance.Default with
                {
                    Body = new("Arial", FontTraits.Bold | FontTraits.Italic, Color.Gold.ToArgb()),
                    Title = new("Alabanzas", 8, new("Georgia", FontTraits.Bold, Color.SkyBlue.ToArgb())),
                    Subtitle = new("En vivo", 4, new("Tahoma", FontTraits.Italic, Color.WhiteSmoke.ToArgb())),
                    TitleHorizontal = CaptionAlignment.Left,
                    TitleVertical = VerticalOrientation.Middle,
                    UseAudioTitle = true,
                    LineSpacingPercent = 135,
                    OutlinePercent = 22,
                    OutlineColorArgb = Color.MidnightBlue.ToArgb(),
                    ShadowEnabled = true,
                    ShadowColorArgb = Color.Navy.ToArgb()
                }
            };
            captionStyle.Apply(settings);
            settings.Save();

            var reopened = new Settings();
            SettingsUtil.UseSettingsStore(reopened, new SqliteUserSettingsStore(path), directory.FullName, current);
            Assert.AreEqual("pbpl", reopened.PreferredSetlistExtension);
            Assert.AreEqual(SongViewMode.Sequence, reopened.PresenterSongViewMode);
            Assert.AreEqual(new Size(1180, 760), reopened.MainWindowSize);
            Assert.AreEqual(captionStyle, CaptionStyle.FromSettings(reopened));
            CollectionAssert.AreEqual(new[] { 135, 210 }, reopened.MetaDataEditorColumnWidths);
            CollectionAssert.AreEqual(new[] { "Fondo con tilde á.jpg" }, reopened.ImageFavorites);
            CollectionAssert.AreEqual(new[] { @"C:\Biblioteca\Songs\Coro de júbilo.ppl" }, reopened.SongFavorites);
            Assert.AreEqual(currentXml, File.ReadAllText(current));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void LaCopiaEsIndependienteDeLaBaseActiva()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-sqlite-copia-");
        try
        {
            var source = Path.Combine(directory.FullName, "configuracion.sqlite3");
            var copy = Path.Combine(directory.FullName, "copia.sqlite3");
            var store = new SqliteUserSettingsStore(source);
            store.Write(new System.Collections.Generic.Dictionary<string, string> { ["formato"] = "pbpl" });
            store.Backup(copy);
            store.Write(new System.Collections.Generic.Dictionary<string, string> { ["formato"] = "json" });

            Assert.AreEqual("json", store.ReadAll()["formato"]);
            Assert.AreEqual("pbpl", new SqliteUserSettingsStore(copy).ReadAll()["formato"]);
            Assert.ThrowsExactly<IOException>(() => store.Backup(source));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
