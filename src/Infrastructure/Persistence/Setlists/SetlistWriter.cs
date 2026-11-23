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

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Presentador.Model;
using Presentador.Setlists;

namespace Presentador.Persistence.Setlists
{
    public class SetlistWriter
    {
        public const string FileExtension = SetlistFormats.XmlExtension;
        public const string JsonFileExtension = SetlistFormats.JsonExtension;

        public static bool IsSetlistFile(string filename) => SetlistFormats.Supports(filename);

        public void Write(string filename, Setlist list)
        {
            var path = Path.GetFullPath(filename);
            var temporaryPath = Path.Combine(Path.GetDirectoryName(path), Path.GetRandomFileName());
            try
            {
                if (SetlistFormats.IsJson(path))
                {
                    WriteJson(temporaryPath, list);
                }
                else
                {
                    WriteXml(temporaryPath, list);
                }

                if (File.Exists(path))
                {
                    File.Replace(temporaryPath, path, null);
                }
                else
                {
                    File.Move(temporaryPath, path);
                }
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        private static void WriteXml(string filename, Setlist list)
        {
            var xml = new XmlWriterHelper("setlist", "1.0");
            var items = xml.Root.AppendChild(xml.Doc.CreateElement("items"));
            foreach (string title in list.Items)
            {
                var item = xml.Doc.CreateElement("item");
                item.InnerText = title;
                items.AppendChild(item);
            }

            xml.Write(filename);
        }

        private static void WriteJson(string filename, Setlist list)
        {
            var serializer = new DataContractJsonSerializer(typeof(JsonSetlist));
            using (var stream = new FileStream(filename, FileMode.CreateNew, FileAccess.Write))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), true, true, "  "))
            {
                serializer.WriteObject(writer, new JsonSetlist { Version = JsonSetlist.CurrentVersion, Items = list.Items });
            }
        }
    }

    [DataContract]
    internal sealed class JsonSetlist
    {
        public const int CurrentVersion = 1;

        [DataMember(Name = "version", IsRequired = true, Order = 0)]
        public int Version { get; set; }

        [DataMember(Name = "canciones", IsRequired = true, Order = 1)]
        public List<string> Items { get; set; }
    }
}
