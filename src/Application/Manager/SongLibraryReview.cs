using System;
using System.Collections.Generic;
using System.Linq;

namespace Presentador.Manager;

public sealed record SongLoadFailure(string Path, string Error);

public enum SongLibraryIssueType { Unreadable, DuplicateTitle, MissingTitle, EmptyLyrics }

public sealed record SongLibraryIssue(SongLibraryIssueType Type, string Path, string Title, string Detail = null);

public sealed record SongLibraryReview(int Loaded, int Unreadable, IReadOnlyList<SongLibraryIssue> Issues)
{
    public static SongLibraryReview Create(IEnumerable<SongItem> songs, IReadOnlyList<SongLoadFailure> failures)
    {
        var loaded = songs.ToArray();
        var issues = failures.Select(failure =>
            new SongLibraryIssue(SongLibraryIssueType.Unreadable, failure.Path, null, failure.Error)).ToList();

        foreach (var item in loaded)
        {
            var song = item.Song;
            if (string.IsNullOrWhiteSpace(song.Title))
                issues.Add(new(SongLibraryIssueType.MissingTitle, item.Filename, song.Title));

            if (!song.Parts.SelectMany(part => part.Slides)
                .Any(slide => !string.IsNullOrWhiteSpace(slide.Text) || !string.IsNullOrWhiteSpace(slide.TranslationText)))
                issues.Add(new(SongLibraryIssueType.EmptyLyrics, item.Filename, song.Title));
        }

        var matchingTitles = loaded.Where(item => !string.IsNullOrWhiteSpace(item.Song.Title))
            .GroupBy(item => item.Song.Title.Trim(), StringComparer.OrdinalIgnoreCase).Where(group => group.Skip(1).Any());
        foreach (var group in matchingTitles)
        {
            foreach (var item in group)
                issues.Add(new(SongLibraryIssueType.DuplicateTitle, item.Filename, item.Song.Title));
        }

        return new(loaded.Length, failures.Count, issues.AsReadOnly());
    }
}
