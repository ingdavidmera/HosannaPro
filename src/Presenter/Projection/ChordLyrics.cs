using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Presentador.Projection;

internal static partial class ChordLyrics
{
    [GeneratedRegex(@"\[((?:[A-G]|Do|Re|Mi|Fa|Sol|La|Si)[#♯b♭]?(?:(?:maj|min|sus|dim|aug|add|m|M|º|°|ø|Δ|\+|-)|[0-9]|[()#♯b♭])*(?:/(?:[A-G]|Do|Re|Mi|Fa|Sol|La|Si)[#♯b♭]?)?)\]")]
    private static partial Regex ChordMarker();

    public static string WithoutChords(string lyrics) =>
        lyrics == null ? null : ChordMarker().Replace(lyrics, string.Empty);

    public static string[] WithoutChords(IEnumerable<string> lyrics) =>
        lyrics.Select(WithoutChords).ToArray();

    public static string ForMusicians(IEnumerable<string> lyrics)
    {
        var result = new List<string>();
        foreach (var line in lyrics)
        {
            var source = line ?? string.Empty;
            var text = new StringBuilder();
            var chords = new StringBuilder();
            var previous = 0;
            foreach (Match chord in ChordMarker().Matches(source))
            {
                text.Append(source.AsSpan(previous, chord.Index - previous));
                var spaces = Math.Max(chords.Length == 0 ? 0 : 1, text.Length - chords.Length);
                chords.Append(' ', spaces).Append(chord.Groups[1].Value);
                previous = chord.Index + chord.Length;
            }
            if (chords.Length > 0)
                result.Add(chords.ToString());
            text.Append(source.AsSpan(previous));
            if (text.Length > 0 || chords.Length == 0)
                result.Add(text.ToString());
        }
        return string.Join(Environment.NewLine, result);
    }
}
