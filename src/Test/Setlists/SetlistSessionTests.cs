using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Model;
using Presentador.Persistence;

namespace Presentador.Setlists;

[TestClass]
public class SetlistSessionTests
{
    [TestMethod]
    public void DetectaCambiosDeOrdenYCuandoSeEliminaLaUltimaCancion()
    {
        var store = new InMemorySetlistStore();
        var session = new SetlistSession(store);
        var titles = new[] { "Gloria", "Paz", "Gloria" };

        Assert.IsFalse(session.HasChanges([]));
        session.Save("Celebración.json", titles);
        Assert.IsFalse(session.HasChanges(titles));
        Assert.IsTrue(session.HasChanges(["Paz", "Gloria", "Gloria"]));
        Assert.IsTrue(session.HasChanges([]));

        session.Save("Celebración.json", []);
        Assert.IsFalse(session.HasChanges([]));
        Assert.AreEqual(0, store.Value.Items.Count);
    }

    [TestMethod]
    public void FallosAlLeerOEscribirConservanLaUltimaListaGuardada()
    {
        var store = new InMemorySetlistStore
        {
            Value = new Setlist { Items = { "Gloria", "Canción que falta", "Gloria" } }
        };
        var session = new SetlistSession(store);
        var saved = session.Open("Celebración.PBPL").ToArray();
        CollectionAssert.AreEqual(new[] { "Gloria", "Canción que falta", "Gloria" }, saved);

        store.Fail = true;
        Assert.ThrowsExactly<IOException>(() => session.Open("Otra.json"));
        Assert.ThrowsExactly<IOException>(() => session.Save("Otra.json", ["Paz"]));
        Assert.AreEqual("Celebración.PBPL", session.FilePath);
        Assert.IsFalse(session.HasChanges(saved));
        Assert.IsTrue(session.HasChanges(["Paz"]));

        session.Reset();
        Assert.IsNull(session.FilePath);
        Assert.IsFalse(session.HasChanges([]));
    }

    private sealed class InMemorySetlistStore : ISetlistStore
    {
        public Setlist Value { get; set; }
        public bool Fail { get; set; }

        public Setlist Read(string path) => Fail ? throw new IOException() : Value;

        public void Write(string path, Setlist setlist)
        {
            if (Fail)
                throw new IOException();

            Value = setlist;
        }
    }
}
