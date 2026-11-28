using System;
using System.IO;
using System.Linq;
using System.Xml;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Manager;
using Presentador.Model.Bible;
using Presentador.Persistence.ZefaniaXML;

namespace Presentador.Persistence;

[TestClass]
public class BibleFilesTests
{
    [TestMethod]
    public void ReinaValera1909IncluidaPermiteBuscarJuanTresDieciseis()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-biblia-");
        try
        {
            var files = new ZefaniaBibleFiles(Path.Combine(AppContext.BaseDirectory, "Biblias"));
            var manager = new BibleManager(directory.FullName, files);
            manager.LoadBibleInfo();
            var entry = manager.BibleList.Single(edition => edition.Value.Bible.Title == "Reina-Valera 1909");
            Assert.AreEqual("Reina-Valera 1909", entry.Value.Bible.Title);
            Assert.IsTrue(manager.LoadBibleData(entry.Key));
            Assert.AreEqual(66, entry.Value.Bible.Books.Count);
            var verses = entry.Value.Bible.Books.SelectMany(book => book.Chapters).Sum(chapter => chapter.Verses.Count);
            Assert.IsTrue(verses > 31_000, $"Versículos encontrados: {verses}");
            var result = manager.SearchPassage(entry.Value.Bible, "Juan 3:16");
            Assert.AreEqual(BibleManager.BiblePassageSearchStatus.Found, result.Status);
            StringAssert.Contains(result.Passage.Verse.Text, "Dios al mundo");
            StringAssert.Contains(result.Passage.Verse.Text, "unigénito");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void ReinaValeraGomezIncluidaContieneLosLibrosCompletosYConservaSuAtribucion()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-rvg-");
        try
        {
            var manager = new BibleManager(directory.FullName, new ZefaniaBibleFiles(Path.Combine(AppContext.BaseDirectory, "Biblias")));
            manager.LoadBibleInfo();
            var key = ZefaniaBibleFiles.DefaultEditionId;
            var bible = manager.BibleList[key].Bible;
            Assert.AreEqual("Reina-Valera Gómez 2023", bible.Title);
            StringAssert.Contains(bible.Publisher, "Humberto Gómez Caballero");
            Assert.IsTrue(manager.LoadBibleData(key));
            Assert.AreEqual(66, bible.Books.Count);
            Assert.IsGreaterThan(31_000, bible.Books.SelectMany(book => book.Chapters).Sum(chapter => chapter.Verses.Count));
            var result = manager.SearchPassage(bible, "Juan 3:16–18");
            Assert.AreEqual(BibleManager.BiblePassageSearchStatus.Found, result.Status);
            Assert.AreEqual(18, result.Passage.EndVerse.Number);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void ImportaOsisConNotasYConservaNumerosSinSuponerQueSonContiguos()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-osis-");
        try
        {
            var edition = Path.Combine(directory.FullName, "edicion.osis");
            File.WriteAllText(edition, """
                <osis xmlns="http://www.bibletechnologies.net/2003/OSIS/namespace">
                 <osisText><header><work><title>Edición de prueba</title><language>es</language></work></header>
                  <div type="book" osisID="John"><chapter osisID="John.3">
                   <p><verse osisID="John.3.16" sID="John.3.16"/>Texto de prueba <note>nota</note><hi>con formato</hi><verse eID="John.3.16"/></p>
                   <verse osisID="John.3.18">Otra línea.</verse>
                  </chapter></div>
                 </osisText>
                </osis>
                """);
            var files = new ZefaniaBibleFiles();
            var library = directory.CreateSubdirectory("Biblias").FullName;
            files.Import(edition, library);
            var manager = new BibleManager(library, files);
            manager.LoadBibleInfo();
            var entry = manager.BibleList.Single();
            Assert.IsTrue(manager.LoadBibleData(entry.Key));
            var result = manager.SearchPassage(entry.Value.Bible, "San Juan 3:16-18");
            Assert.AreEqual(BibleManager.BiblePassageSearchStatus.Found, result.Status);
            Assert.AreEqual("Texto de prueba con formato", result.Passage.Verse.Text);
            Assert.AreEqual(18, new BibleVerseSelection(result.Passage.Verse, result.Passage.EndVerse).EndVerse.Number);
            Assert.AreEqual(BibleManager.BiblePassageSearchStatus.NotFound, manager.SearchPassage(entry.Value.Bible, "Juan 3:17").Status);

            var bad = Path.Combine(directory.FullName, "incorrecta.xml");
            File.WriteAllText(bad, "<!DOCTYPE XMLBIBLE [<!ENTITY prueba 'texto'>]><XMLBIBLE/>");
            Assert.Throws<XmlException>(() => files.Import(bad, library));
            Assert.AreEqual(1, files.List(library).Count);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
