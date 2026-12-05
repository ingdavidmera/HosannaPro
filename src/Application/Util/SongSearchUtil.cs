using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Presentador.Model.Song;

namespace Presentador.Util
{
    public static class SongSearchUtil
    {
        /// <summary>
        ///     Gets the lyrics for searching.
        /// </summary>
        public static string GetSearchableSongText(Song song)
        {
            return PrepareSearchText(GetCompleteSongText(song));
        }

        /// <summary>
        ///     Folds case and treats punctuation, symbols and whitespace as word separators.
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static string PrepareSearchText(string text)
        {
            var words = new StringBuilder();
            var spacePending = false;
            foreach (var character in (text ?? string.Empty).EnumerateRunes())
            {
                var category = Rune.GetUnicodeCategory(character);
                if (!Rune.IsLetter(character) && !Rune.IsNumber(character) &&
                    category is not (UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark))
                {
                    spacePending = words.Length > 0;
                    continue;
                }

                if (spacePending)
                    words.Append(' ');
                words.Append(Rune.ToLowerInvariant(character));
                spacePending = false;
            }
            return words.ToString();
        }

        internal static bool ContainsSearchText(string text, string query) =>
            CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, query, CompareOptions.IgnoreNonSpace) >= 0;

        /// <summary>
        ///     Gets the complete song text as one string
        /// </summary>
        /// <param name="song"></param>
        /// <returns></returns>
        public static string GetCompleteSongText(Song song)
        {
            return
                (from prt in song.Parts from sld in prt.Slides from line in sld.Lines select line).Aggregate(
                    string.Empty, (current, line) => current + (line + " "));
        }
    }
}
