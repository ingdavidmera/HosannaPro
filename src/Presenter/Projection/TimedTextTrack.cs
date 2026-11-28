using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Presentador.Projection;

internal sealed record TimedTextCue(TimeSpan Start, TimeSpan End, string Text)
{
    public string Display => $"{Start:hh\\:mm\\:ss}   {Text.ReplaceLineEndings(" / ")}";
}

internal sealed partial class TimedTextTrack
{
    public static IReadOnlyList<string> Extensions { get; } = Array.AsReadOnly(new[] { ".srt", ".vtt", ".lrc" });

    private TimedTextTrack(IEnumerable<TimedTextCue> cues)
    {
        Cues = cues.OrderBy(cue => cue.Start).ToArray();
    }

    public IReadOnlyList<TimedTextCue> Cues { get; }
    internal static TimedTextTrack Empty { get; } = new([]);

    internal TimedTextTrack WithCorrection(TimedTextCue cue, string text) =>
        new(Cues.Select(entry => ReferenceEquals(entry, cue) ? entry with { Text = text } : entry));

    internal bool TryInsert(TimeSpan start, TimeSpan end, string text, TimeSpan? audioDuration,
        out TimedTextTrack updated, out string error)
    {
        updated = this;
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Escribe el texto del subtítulo.";
            return false;
        }
        if (start < TimeSpan.Zero || end <= start)
        {
            error = "El fin debe ser posterior al inicio.";
            return false;
        }
        if (start.Ticks % TimeSpan.TicksPerMillisecond != 0 || end.Ticks % TimeSpan.TicksPerMillisecond != 0)
        {
            error = "Ajusta el inicio y el fin con una precisión de milisegundos.";
            return false;
        }
        if (audioDuration is { } duration && end > duration)
        {
            error = $"El subtítulo debe terminar antes o al final del audio ({FormatTimestamp(duration)}).";
            return false;
        }
        if (Cues.FirstOrDefault(cue => start < cue.End && cue.Start < end) is { } conflict)
        {
            var conflictEnd = conflict.End == TimeSpan.MaxValue ? "fin del audio" : FormatTimestamp(conflict.End);
            error = $"El intervalo coincide con una línea existente ({FormatTimestamp(conflict.Start)} a {conflictEnd}).";
            return false;
        }

        // Las líneas vacías separan bloques SRT.
        var lines = text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        updated = new TimedTextTrack(Cues.Append(new TimedTextCue(start, end, string.Join(Environment.NewLine, lines))));
        error = null;
        return true;
    }

    internal (TimeSpan Start, TimeSpan End)? SuggestInsertion(TimeSpan position, TimeSpan? audioDuration)
    {
        static TimeSpan RoundDown(TimeSpan time) => TimeSpan.FromTicks(time.Ticks - time.Ticks % TimeSpan.TicksPerMillisecond);
        var listenFrom = RoundDown(position);
        var limit = audioDuration is { } duration ? RoundDown(duration) : TimeSpan.MaxValue;

        (TimeSpan Start, TimeSpan End)? PickGap(TimeSpan start, TimeSpan end)
        {
            end = end < limit ? end : limit;
            if (end - start < TimeSpan.FromMilliseconds(1))
                return null;
            var preferred = TimeSpan.FromSeconds(2);
            return (start, end - start > preferred ? start + preferred : end);
        }

        (TimeSpan Start, TimeSpan End)? FindGap(TimeSpan start)
        {
            foreach (var cue in Cues)
            {
                if (cue.End <= start)
                    continue;
                if (cue.Start > start)
                    return PickGap(start, cue.Start);
                start = cue.End;
                if (start >= limit)
                    return null;
            }
            return PickGap(start, limit);
        }

        return FindGap(listenFrom) ?? (listenFrom > TimeSpan.Zero ? FindGap(TimeSpan.Zero) : null);
    }

    public static TimedTextTrack Load(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (!Extensions.Contains(extension))
            throw new InvalidDataException("Elige un archivo de texto sincronizado SRT, VTT o LRC.");

        var content = File.ReadAllText(path).TrimStart('\uFEFF');
        var track = new TimedTextTrack(extension == ".lrc" ? ReadLyrics(content) : ReadSubtitles(content));
        if (track.Cues.Count == 0)
            throw new InvalidDataException("El archivo no contiene líneas de texto con tiempos válidos.");

        return track;
    }

    internal static TimedTextTrack LoadAssociated(string audioPath, out string associatedPath, CancellationToken cancellation = default)
    {
        foreach (var extension in Extensions)
        {
            cancellation.ThrowIfCancellationRequested();
            var path = Path.ChangeExtension(audioPath, extension);
            if (!File.Exists(path))
                continue;
            try
            {
                var track = Load(path);
                associatedPath = path;
                return track;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                Serilog.Log.Warning(error, "No se pudo cargar el texto asociado a {Archivo}", audioPath);
            }
        }
        associatedPath = null;
        return null;
    }

    internal static TimedTextTrack LoadGenerated(string path)
    {
        var content = File.ReadAllText(path).TrimStart('\uFEFF');
        var track = new TimedTextTrack(ReadSubtitles(content).Where(cue =>
            cue.Text.Any(char.IsLetterOrDigit) && !GeneratedSoundLabel().IsMatch(cue.Text)));
        if (track.Cues.Count == 0)
            throw new InvalidDataException("No se detectó voz suficiente para generar subtítulos.");

        return track;
    }

    internal void SaveAsSrt(string path)
    {
        path = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var writer = new StreamWriter(temporary, append: false, Encoding.UTF8))
            {
                for (var index = 0; index < Cues.Count; index++)
                {
                    var cue = Cues[index];
                    var end = cue.End == TimeSpan.MaxValue ? cue.Start + TimeSpan.FromSeconds(5) : cue.End;
                    writer.WriteLine(index + 1);
                    writer.WriteLine($"{FormatTimestamp(cue.Start)} --> {FormatTimestamp(end)}");
                    writer.WriteLine(cue.Text);
                    writer.WriteLine();
                }
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    internal static string FormatTimestamp(TimeSpan time) => $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00},{time.Milliseconds:000}";

    public string GetTextAt(TimeSpan position) => string.Join(Environment.NewLine, Cues
        .TakeWhile(cue => cue.Start <= position)
        .Where(cue => position < cue.End)
        .Select(cue => cue.Text));

    private static IEnumerable<TimedTextCue> ReadSubtitles(string content)
    {
        foreach (var block in BlockSeparator().Split(content.ReplaceLineEndings("\n")))
        {
            var lines = block.Trim().Split('\n');
            if (lines[0] == "NOTE" || lines[0].StartsWith("NOTE ", StringComparison.Ordinal)
                || lines[0] is "STYLE" or "REGION" || lines[0].StartsWith("WEBVTT", StringComparison.Ordinal))
                continue;

            var timingRow = Array.FindIndex(lines, line => TimingLine().IsMatch(line));
            if (timingRow < 0)
                continue;

            var timing = TimingLine().Match(lines[timingRow]);
            if (!TryTimestamp(timing.Groups["start"].Value, out var start)
                || !TryTimestamp(timing.Groups["end"].Value, out var end) || start >= end)
                continue;

            var text = WebUtility.HtmlDecode(CueMarkup().Replace(string.Join(Environment.NewLine, lines.Skip(timingRow + 1)), "")).Trim();
            if (text.Length > 0)
                yield return new TimedTextCue(start, end, text);
        }
    }

    private static IEnumerable<TimedTextCue> ReadLyrics(string content)
    {
        var lyrics = new List<(TimeSpan Start, string Text)>();
        var offsetMatch = LyricsOffset().Match(content);
        int.TryParse(offsetMatch.Groups[1].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var offset);
        using var reader = new StringReader(content);
        while (reader.ReadLine() is { } line)
        {
            var timing = LyricsLine().Match(line.TrimStart());
            if (!timing.Success)
                continue;

            var text = timing.Groups["text"].Value.Trim();
            foreach (Capture capture in timing.Groups["time"].Captures)
            {
                if (TryTimestamp(capture.Value, out var time))
                {
                    var shifted = time + TimeSpan.FromMilliseconds(offset);
                    lyrics.Add((shifted < TimeSpan.Zero ? TimeSpan.Zero : shifted, text));
                }
            }
        }

        var groups = lyrics.GroupBy(line => line.Start).OrderBy(group => group.Key).ToArray();
        for (var index = 0; index < groups.Length; index++)
        {
            var start = groups[index].Key;
            var end = index + 1 < groups.Length ? groups[index + 1].Key : TimeSpan.MaxValue;
            foreach (var line in groups[index].Where(line => line.Text.Length > 0))
                yield return new TimedTextCue(start, end, line.Text);
        }
    }

    internal static bool TryTimestamp(string value, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        var match = Timestamp().Match(value);
        if (!match.Success)
            return false;

        int.TryParse(match.Groups["hours"].Value, CultureInfo.InvariantCulture, out var hours);
        var minutes = int.Parse(match.Groups["minutes"].Value, CultureInfo.InvariantCulture);
        var seconds = int.Parse(match.Groups["seconds"].Value, CultureInfo.InvariantCulture);
        var milliseconds = int.Parse(match.Groups["fraction"].Value.PadRight(3, '0'), CultureInfo.InvariantCulture);
        if (seconds >= 60 || (match.Groups["hours"].Success && minutes >= 60))
            return false;

        time = TimeSpan.FromMilliseconds((((hours * 60L + minutes) * 60) + seconds) * 1000 + milliseconds);
        return true;
    }

    [GeneratedRegex(@"\n[ \t]*\n+")]
    private static partial Regex BlockSeparator();

    [GeneratedRegex(@"^\s*(?<start>[\d:,.]+)\s+-->\s+(?<end>[\d:,.]+)(?:\s+.*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex TimingLine();

    [GeneratedRegex(@"^(?:(?<hours>[0-9]{1,6}):)?(?<minutes>[0-9]{1,5}):(?<seconds>[0-9]{2})(?:[,.](?<fraction>[0-9]{1,3}))?$", RegexOptions.CultureInvariant)]
    private static partial Regex Timestamp();

    [GeneratedRegex(@"^(?:\[(?<time>[0-9]{1,5}:[0-9]{2}(?:[.,][0-9]{1,3})?)\])+(?<text>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex LyricsLine();

    [GeneratedRegex(@"^\s*\[offset:([+-]?[0-9]+)\]", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LyricsOffset();

    [GeneratedRegex(@"</?(?:[biucv]|font|ruby|rt|lang)(?:[. ][^>]*|)>|<[0-9][0-9:.,]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CueMarkup();

    [GeneratedRegex(@"^(?:\s*\[[^\]]+\]\s*)+$", RegexOptions.CultureInvariant)]
    private static partial Regex GeneratedSoundLabel();
}
