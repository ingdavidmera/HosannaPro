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
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Presentador.Model.Bible;

namespace Presentador.Persistence.ZefaniaXML;

public class XmlBibleReader
{
    private enum Format { Zefania, Osis, Usfx }

    public Bible LoadMeta(string fileName)
    {
        using var reader = OpenReader(fileName);
        reader.MoveToContent();
        var format = ReadFormat(reader.LocalName);
        var titleFromFile = Path.GetFileNameWithoutExtension(fileName);
        if (fileName.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            titleFromFile = Path.GetFileNameWithoutExtension(titleFromFile);

        var bible = new Bible { Title = reader.GetAttribute("biblename") ?? titleFromFile };
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element)
                continue;

            if (reader.LocalName.Equals("INFORMATION", StringComparison.OrdinalIgnoreCase) || reader.LocalName == "header")
            {
                using var subtree = reader.ReadSubtree();
                var metadata = XElement.Load(subtree);
                if (format == Format.Osis)
                    metadata = metadata.Descendants().FirstOrDefault(element => Is(element, "work")) ?? metadata;

                bible.Title = Value(metadata, "title") ?? bible.Title;
                bible.Description = Value(metadata, "description");
                bible.Contributors = Value(metadata, "contributors") ?? Value(metadata, "creator");
                bible.Language = Value(metadata, "language");
                bible.Publisher = Value(metadata, "publisher") ?? Value(metadata, "rights");
                bible.Date = Value(metadata, "date");
                bible.Source = Value(metadata, "source");
                bible.Identifier = Value(metadata, "identifier");
                break;
            }

            if (reader.LocalName is "BIBLEBOOK" or "biblebook" or "book" or "div")
                break;
        }
        return bible;
    }

    public Bible LoadContent(string fileName, Bible bible)
    {
        using var reader = OpenReader(fileName);
        var root = XDocument.Load(reader).Root ?? throw new InvalidDataException("El archivo bíblico está vacío.");
        var format = ReadFormat(root.Name.LocalName);
        var books = format switch
        {
            Format.Zefania => ReadZefania(root, bible),
            Format.Osis => ReadMarkedBooks(root.Descendants().Where(element => Is(element, "div") &&
                (string)element.Attribute("type") == "book"), bible, usfx: false),
            _ => ReadMarkedBooks(root.Elements().Where(element => Is(element, "book")), bible, usfx: true)
        };
        if (books.Count == 0 || books.All(book => book.Chapters.All(chapter => chapter.Verses.Count == 0)))
            throw new InvalidDataException("El archivo no contiene versículos que se puedan presentar.");

        bible.Books = books;
        return bible;
    }

    private static List<BibleBook> ReadZefania(XElement root, Bible bible)
    {
        var books = new List<BibleBook>();
        foreach (var element in root.Elements().Where(element => Is(element, "BIBLEBOOK")))
        {
            var number = ReadNumber((string)element.Attribute("bnumber"));
            if (number == 0)
                throw new InvalidDataException("Hay un libro sin número válido en el archivo bíblico.");

            var fallback = bible.Language?.StartsWith("es", StringComparison.OrdinalIgnoreCase) == true ||
                string.Equals(bible.Language, "spa", StringComparison.OrdinalIgnoreCase)
                ? BibleBookNames.SpanishName(number, $"Libro {number}")
                : number <= Bible.BookMap.Length ? Bible.BookMap[number - 1] : $"Libro {number}";
            var name = (string)element.Attribute("bname") ?? fallback;
            var book = CreateBook(bible, number, name, (string)element.Attribute("bsname") ?? name);
            foreach (var chapterElement in element.Elements().Where(element => Is(element, "CHAPTER")))
            {
                var chapterNumber = ReadNumber((string)chapterElement.Attribute("cnumber"));
                if (chapterNumber == 0)
                    continue;

                var chapter = AddChapter(book, chapterNumber);
                foreach (var verse in chapterElement.Elements().Where(element => Is(element, "VERS")))
                {
                    var verseNumber = ReadNumber((string)verse.Attribute("vnumber"));
                    if (verseNumber > 0)
                        chapter.Verses.Add(new BibleVerse { Chapter = chapter, Number = verseNumber, Text = ReadText(verse) });
                }
            }
            books.Add(book);
        }

        return books;
    }

    private static List<BibleBook> ReadMarkedBooks(IEnumerable<XElement> elements, Bible bible, bool usfx)
    {
        var books = new List<BibleBook>();
        foreach (var element in elements)
        {
            var code = (string)element.Attribute(usfx ? "id" : "osisID");
            if (string.IsNullOrWhiteSpace(code))
                continue;
            var number = BibleBookNames.Number(code, usfx);
            var name = BibleBookNames.SpanishName(number, Value(element, "h") ?? code);
            var book = CreateBook(bible, number > 0 ? number : 100 + books.Count, name, name);
            var verses = new MarkedVerses(book, usfx);
            verses.Read(element);
            if (book.Chapters.Count > 0)
                books.Add(book);
        }
        return books;
    }

    private sealed class MarkedVerses(BibleBook book, bool usfx)
    {
        private readonly StringBuilder _text = new();
        private readonly Dictionary<int, BibleChapter> _chapters = new();
        private int _chapterNumber;
        private int _verseNumber;

        public void Read(XElement bookElement)
        {
            Visit(bookElement);
            CompleteVerse();
        }

        private void Visit(XElement element)
        {
            foreach (var node in element.Nodes())
            {
                if (node is XText text)
                {
                    if (_verseNumber > 0)
                        _text.Append(text.Value);
                    continue;
                }

                if (node is not XElement marker || IsAnnotation(marker))
                    continue;

                var name = marker.Name.LocalName;
                if (name is "ve" or "chapter" or "c" or "verse" or "v")
                    VisitMarker(marker);
                else
                    Visit(marker);
            }
        }

        private void VisitMarker(XElement marker)
        {
            CompleteVerse();
            var name = marker.Name.LocalName;
            if (name == "ve" || marker.Attribute("eID") != null)
                return;

            if (name is "chapter" or "c")
            {
                if (usfx)
                    _chapterNumber = ReadNumber((string)marker.Attribute("id"));
                Visit(marker);
                CompleteVerse();
                return;
            }

            if (usfx)
            {
                _verseNumber = ReadNumber((string)marker.Attribute("id"));
            }
            else
            {
                var id = (string)marker.Attribute("osisID") ?? (string)marker.Attribute("sID");
                var parts = id?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Split('.');
                if (parts?.Length >= 3)
                {
                    _chapterNumber = ReadNumber(parts[1]);
                    _verseNumber = ReadNumber(parts[2]);
                }
            }

            Visit(marker);
            if (!usfx && marker.Attribute("sID") == null && (marker.HasElements || !string.IsNullOrWhiteSpace(marker.Value)))
                CompleteVerse();
        }

        private void CompleteVerse()
        {
            if (_verseNumber > 0 && _chapterNumber > 0)
            {
                var text = Normalize(_text.ToString());
                if (text.Length > 0)
                {
                    if (!_chapters.TryGetValue(_chapterNumber, out var chapter))
                        _chapters.Add(_chapterNumber, chapter = AddChapter(book, _chapterNumber));
                    chapter.Verses.Add(new BibleVerse { Chapter = chapter, Number = _verseNumber, Text = text });
                }
            }
            _text.Clear();
            _verseNumber = 0;
        }
    }

    private static BibleBook CreateBook(Bible bible, int number, string name, string shortName) =>
        new() { Bible = bible, Number = number, Name = name, ShortName = shortName, Chapters = [] };

    private static BibleChapter AddChapter(BibleBook book, int number)
    {
        var chapter = new BibleChapter { Book = book, Number = number, Verses = [] };
        book.Chapters.Add(chapter);
        return chapter;
    }

    private static Format ReadFormat(string element) => element.ToLowerInvariant() switch
    {
        "xmlbible" => Format.Zefania,
        "osis" => Format.Osis,
        "usfx" => Format.Usfx,
        _ => throw new InvalidDataException("Formato bíblico no reconocido. Usa XML Zefania, OSIS o USFX.")
    };

    private static XmlReader OpenReader(string path)
    {
        var read = File.OpenRead(path);
        try
        {
            Stream content = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
                ? new GZipStream(read, CompressionMode.Decompress) : read;
            return XmlReader.Create(content, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = true,
                MaxCharactersInDocument = 40_000_000
            });
        }
        catch
        {
            read.Dispose();
            throw;
        }
    }

    private static int ReadNumber(string input) =>
        int.TryParse(new string((input ?? string.Empty).TakeWhile(char.IsAsciiDigit).ToArray()), out var value) ? value : 0;

    private static bool Is(XElement element, string name) => element.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase);

    private static string Value(XElement element, string name) =>
        element.Elements().FirstOrDefault(child => Is(child, name))?.Value.Trim() is { Length: > 0 } value ? value : null;

    private static bool IsAnnotation(XElement element) => element.Name.LocalName.ToLowerInvariant() is
        "note" or "f" or "x" or "fig" or "title" or "caption" or "remark" or "rem" or "id" or "toc" or "h" or "s" or "mt";

    private static string ReadText(XElement element) => Normalize(string.Concat(element.DescendantNodes().OfType<XText>()
        .Where(text => !text.Ancestors().TakeWhile(parent => parent != element).Any(IsAnnotation)).Select(text => text.Value)));

    private static string Normalize(string value) => Regex.Replace(value, @"s+", " ").Trim();
}
