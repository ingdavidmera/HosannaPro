using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Model;

namespace Presentador.Persistence.Setlists
{
    [TestClass]
    public class SetlistFileTests
    {
        [TestMethod]
        public void JsonConservaTitulosAcentosOrdenYRepeticiones()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".JSON");
            try
            {
                var list = new Setlist();
                list.Items.AddRange(new[] { "Canción de júbilo", "Gloria \"y\" paz", "Canción de júbilo" });
                var writer = new SetlistWriter();
                writer.Write(path, list);
                var text = File.ReadAllText(path);
                StringAssert.Contains(text, "\"version\": 1");
                StringAssert.Contains(text, "\"canciones\"");
                CollectionAssert.AreEqual(list.Items, new SetlistReader().read(path).Items);

                list.Items.Clear();
                writer.Write(path, list);
                Assert.AreEqual(0, new SetlistReader().read(path).Items.Count);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void SigueAbriendoYGuardandoListasXmlAnteriores()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pbpl");
            try
            {
                File.WriteAllText(path, "<setlist version=\"1.0\"><items><item>Luz &amp; paz</item><item>Gracia</item></items></setlist>");
                var reader = new SetlistReader();
                var list = reader.read(path);
                CollectionAssert.AreEqual(new[] { "Luz & paz", "Gracia" }, list.Items);

                list.Items.Reverse();
                new SetlistWriter().Write(path, list);
                CollectionAssert.AreEqual(new[] { "Gracia", "Luz & paz" }, reader.read(path).Items);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void RechazaVersionJsonIncompatible()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            try
            {
                File.WriteAllText(path, "{\"version\":2,\"canciones\":[\"Gloria\"]}");
                Assert.ThrowsExactly<InvalidDataException>(() => new SetlistReader().read(path));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
