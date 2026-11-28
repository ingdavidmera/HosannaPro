/*
 *   HosannaPro
 *   The open source lyrics and image projection software for churches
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
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Presentador.Model.Bible;
using Presentador.Persistence;

namespace Presentador.Manager
{
    /// <summary>
    ///     Holds a list of all songs and provides
    ///     searching in the songlist
    /// </summary>
    public class BibleManager
    {
        private readonly IBibleFiles _files;
        private readonly Action<string, Exception> _reportError;

        /// <summary>
        ///     Status of bible passage search
        /// </summary>
        public enum BiblePassageSearchStatus
        {
            /// <summary>
            ///     Search ongoing
            /// </summary>
            Ongoing,

            /// <summary>
            ///     Result found
            /// </summary>
            Found,

            /// <summary>
            ///     No result found
            /// </summary>
            NotFound
        }

        /// <summary>
        ///     The constructor
        /// </summary>
        public BibleManager(string bibleDirectory, IBibleFiles files, Action<string, Exception> reportError = null)
        {
            _files = files;
            _reportError = reportError;
            BibleDirectory = bibleDirectory;
        }

        /// <summary>
        ///     Directory where bible files are stored
        /// </summary>
        public string BibleDirectory { get; set; }

        /// <summary>
        ///     List of all availabe songs
        /// </summary>
        public Dictionary<string, BibleItem> BibleList { get; protected set; } = new();

        /// <summary>
        ///     Gets or sets the current song object
        /// </summary>
        public BibleItem CurrentBible { get; set; }

        /// <summary>
        ///     Returns a list of bible files
        /// </summary>
        /// <returns></returns>
        public List<string> GetBibleFiles()
        {
            return _files.List(BibleDirectory);
        }

        /// <summary>
        ///     Loads information of all bibles
        /// </summary>
        public void LoadBibleInfo() => LoadBibleInfo(null);

        public void LoadBibleInfo(IProgress<(int Read, int Total)> progress)
        {
            var editions = new Dictionary<string, BibleItem>();
            var files = GetBibleFiles();
            progress?.Report((0, files.Count));
            for (var index = 0; index < files.Count; index++)
            {
                var file = files[index];
                try
                {
                    var bi = new BibleItem
                    {
                        Bible = _files.ReadMetadata(file),
                        Filename = file
                    };
                    if (!editions.TryAdd(bi.Bible.Identifier ?? bi.Filename, bi))
                        editions.Add(bi.Filename, bi);
                }
                catch (Exception e)
                {
                    _reportError?.Invoke($"No se pudo leer la edición bíblica {file}.", e);
                }
                progress?.Report((index + 1, files.Count));
            }
            BibleList = editions;
        }

        /// <summary>
        ///     Loads the content of a bible
        /// </summary>
        /// <param name="key">Bible key</param>
        public bool LoadBibleData(string key)
        {
            if (!BibleList.TryGetValue(key, out var edition))
                return false;
            try
            {
                _files.LoadContent(edition.Filename, edition.Bible);
                return true;
            }
            catch (Exception error)
            {
                _reportError?.Invoke($"No se pudieron abrir los versículos de {edition.Filename}.", error);
                return false;
            }
        }

        private static readonly Regex PassagePattern = new(
            @"^\s*(?<book>.*?\p{L}[\p{L}\s.]*?)(?:\s+(?<chapter>[0-9]+)(?:\s*[:.,]\s*(?<verse>[0-9]+)(?:\s*[-–]\s*(?<end>[0-9]+))?)?)?\s*$",
            RegexOptions.CultureInvariant);

        public BiblePassageSearchResult SearchPassage(Bible bible, string query)
        {
            var result = new BiblePassageSearchResult { Status = BiblePassageSearchStatus.Ongoing, Passage = new BiblePassage() };
            var match = PassagePattern.Match(query ?? string.Empty);
            if (!match.Success || bible?.Books == null)
                return result;

            var name = NormalizeBookName(match.Groups["book"].Value);
            var comparison = CultureInfo.GetCultureInfo("es").CompareInfo;
            const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            var candidates = bible.Books.Where(book => comparison.IsPrefix(NormalizeBookName(book.Name), name, options) ||
                comparison.IsPrefix(NormalizeBookName(book.ShortName), name, options)).ToArray();
            if (candidates.Length == 0)
                return Missing(result);

            var exact = candidates.Where(book => comparison.Compare(NormalizeBookName(book.Name), name, options) == 0 ||
                comparison.Compare(NormalizeBookName(book.ShortName), name, options) == 0).ToArray();
            if (exact.Length == 1)
                candidates = exact;
            if (candidates.Length != 1)
                return result;

            var passage = result.Passage;
            passage.Book = candidates[0];
            if (match.Groups["chapter"].Success)
            {
                if (!int.TryParse(match.Groups["chapter"].Value, out var chapterNumber))
                    return Missing(result);
                passage.Chapter = passage.Book.Chapters.FirstOrDefault(chapter => chapter.Number == chapterNumber);
                if (passage.Chapter == null)
                    return Missing(result);
            }
            if (match.Groups["verse"].Success)
            {
                if (!int.TryParse(match.Groups["verse"].Value, out var verseNumber))
                    return Missing(result);
                passage.Verse = passage.Chapter.Verses.FirstOrDefault(verse => verse.Number == verseNumber);
                if (passage.Verse == null)
                    return Missing(result);
            }
            if (match.Groups["end"].Success)
            {
                if (!int.TryParse(match.Groups["end"].Value, out var end) || end < passage.Verse.Number)
                    return Missing(result);
                passage.EndVerse = passage.Chapter.Verses.FirstOrDefault(verse => verse.Number == end);
                if (passage.EndVerse == null)
                    return Missing(result);
            }
            result.Status = BiblePassageSearchStatus.Found;
            return result;
        }

        private static BiblePassageSearchResult Missing(BiblePassageSearchResult result)
        {
            result.Status = BiblePassageSearchStatus.NotFound;
            return result;
        }

        private static string NormalizeBookName(string name)
        {
            var normalized = (name ?? string.Empty).Trim().Replace(".", string.Empty);
            return normalized.StartsWith("San ", StringComparison.OrdinalIgnoreCase) ? normalized[4..] : normalized;
        }

        /// <summary>
        /// Import bible file
        /// </summary>
        /// <param name="sourcePath">Source path</param>
        /// <exception cref="Exception">If the file is not a valid XML Bible</exception>
        public void ImportFile(string sourcePath)
        {
            _files.Import(sourcePath, BibleDirectory);
        }

        /// <summary>
        ///     Song item structure
        /// </summary>
        public struct BibleItem
        {
            /// <summary>
            ///     Bible
            /// </summary>
            public Bible Bible { get; set; }

            /// <summary>
            ///     File name
            /// </summary>
            public string Filename { get; set; }

            public override string ToString()
            {
                return Bible.Title;
            }
        }

        /// <summary>
        ///     Bible search result
        /// </summary>
        public struct BiblePassageSearchResult
        {
            /// <summary>
            ///     Bible passage
            /// </summary>
            public BiblePassage Passage { get; set; }

            /// <summary>
            ///     Search status
            /// </summary>
            public BiblePassageSearchStatus Status { get; set; }
        }

        /// <summary>
        ///     Bible passage
        /// </summary>
        public class BiblePassage
        {
            /// <summary>
            ///     Book
            /// </summary>
            public BibleBook Book { get; set; }

            /// <summary>
            ///     Chapter
            /// </summary>
            public BibleChapter Chapter { get; set; }

            /// <summary>
            ///     Verse
            /// </summary>
            public BibleVerse Verse { get; set; }

            public BibleVerse EndVerse { get; set; }
        }
    }
}
