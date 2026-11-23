/*
 *   PraiseBase Presenter
 *   The open source lyrics and image projection software for churches
 *
 *   http://praisebase.org
 *
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Xml;
using Presentador.Model;
using Presentador.Setlists;

namespace Presentador.Persistence.Setlists
{
    public class SetlistReader
    {
        public Setlist read(string filename)
        {
            if (SetlistFormats.IsJson(filename))
            {
                return ReadJson(filename);
            }

            var document = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(filename, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            {
                document.Load(reader);
            }

            var root = document.DocumentElement;
            if (root?.Name != "setlist")
            {
                throw new InvalidDataException("El archivo no contiene una lista de canciones válida.");
            }

            var list = new Setlist();
            foreach (XmlElement item in root.SelectNodes("items/item"))
            {
                list.Items.Add(item.InnerText);
            }
            return list;
        }

        private static Setlist ReadJson(string filename)
        {
            try
            {
                var serializer = new DataContractJsonSerializer(typeof(JsonSetlist));
                using (var stream = File.OpenRead(filename))
                {
                    var document = (JsonSetlist)serializer.ReadObject(stream);
                    if (document?.Version != JsonSetlist.CurrentVersion || document.Items == null ||
                        document.Items.Any(item => item == null))
                    {
                        throw new InvalidDataException("La lista de canciones JSON está incompleta o usa una versión incompatible.");
                    }

                    return new Setlist { Items = document.Items };
                }
            }
            catch (SerializationException exception)
            {
                throw new InvalidDataException("El archivo no contiene una lista de canciones JSON válida.", exception);
            }
        }
    }
}
