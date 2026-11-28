using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Manager;

namespace Presentador.Persistence;

[TestClass]
public class StarterHymnsTests
{
    [TestMethod]
    public void InstalaElHimnarioInicialSinReponerCancionesEliminadas()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-himnos-");
        try
        {
            var source = Path.Combine(AppContext.BaseDirectory, "Himnos");
            StarterHymns.InstallFrom(source, directory.FullName);
            var manager = new SongManager(directory.FullName, new SongFiles());
            manager.Reload();
            Assert.AreEqual(4, manager.SongList.Count);
            Assert.AreEqual(0, manager.LoadFailures.Count);
            var march = manager.SongList.Values.Single(entry => entry.Song.Title == "Firmes y adelante");
            Assert.IsGreaterThan(1, march.Song.Parts.Count);
            Assert.IsTrue(File.Exists(Path.Combine(directory.FullName, "Himnos clásicos", "Origen-himnos.txt")));
            File.Delete(march.Filename);
            StarterHymns.InstallFrom(source, directory.FullName);
            Assert.IsFalse(File.Exists(march.Filename));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
