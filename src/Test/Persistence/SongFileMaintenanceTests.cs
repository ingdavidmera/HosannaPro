using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Manager;
using Presentador.Model.Song;
using Presentador.Util;

namespace Presentador.Persistence;

[TestClass]
public class SongFileMaintenanceTests
{
    [TestMethod]
    public void GuardarConservaLaVersionAnteriorYUnFalloNoCambiaElArchivo()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-guardar-");
        try
        {
            var sources = Path.Combine(AppContext.BaseDirectory, "Resources", "powerpraise");
            var path = Path.Combine(directory.FullName, "Canción.PPL");
            File.Copy(Directory.EnumerateFiles(sources, "*.ppl").First(), path);
            var original = File.ReadAllBytes(path);
            var files = new SongFiles();
            var format = files.Resolve(path);
            var song = format.Load(path);
            song.Title = "Título actualizado";

            files.Save(song, path, format);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(path + ".bak"));
            Assert.AreEqual("Título actualizado", files.Resolve(path).Load(path).Title);
            CollectionAssert.AreEqual(new[] { path }, files.List(directory.FullName).ToArray());

            var latest = File.ReadAllBytes(path);
            song.Title = "Un intento fallido";
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => files.Save(song, path, format));

            CollectionAssert.AreEqual(latest, File.ReadAllBytes(path));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(path + ".bak"));
            Assert.AreEqual(2, directory.EnumerateFiles().Count());
            Assert.AreEqual("_CON", FileUtils.SongFileName("CON"));
            Assert.AreEqual("Nombre _ letra", FileUtils.SongFileName("Nombre / letra."));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void RevisaDuplicadosLetrasVaciasYArchivosQueNoCargaron()
    {
        var first = new Song { Title = "Alabanza" };
        var part = new SongPart();
        part.Slides.Add(new SongSlide { Text = "Una estrofa" });
        first.Parts.Add(part);

        var report = SongLibraryReview.Create(
            [new SongItem { Filename = "primera.ppl", Song = first },
             new SongItem { Filename = "segunda.ppl", Song = new Song { Title = " ALABANZA " } }],
            [new SongLoadFailure("ilegible.ppl", "Formato incompleto")]);

        Assert.AreEqual(2, report.Loaded);
        Assert.AreEqual(1, report.Unreadable);
        Assert.AreEqual(2, report.Issues.Count(issue => issue.Type == SongLibraryIssueType.DuplicateTitle));
        Assert.AreEqual("segunda.ppl", report.Issues.Single(issue => issue.Type == SongLibraryIssueType.EmptyLyrics).Path);
        Assert.AreEqual("ilegible.ppl", report.Issues.Single(issue => issue.Type == SongLibraryIssueType.Unreadable).Path);
    }
}
