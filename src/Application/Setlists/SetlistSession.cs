using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Presentador.Model;
using Presentador.Persistence;

namespace Presentador.Setlists;

public sealed class SetlistSession(ISetlistStore store)
{
    private string[] _savedTitles = [];

    public string FilePath { get; private set; }

    public IReadOnlyList<string> Open(string path)
    {
        EnsureSupported(path);
        var titles = store.Read(path).Items.ToArray();
        _savedTitles = titles;
        FilePath = path;
        return Array.AsReadOnly(titles);
    }

    public void Save(string path, IEnumerable<string> titles)
    {
        EnsureSupported(path);
        var snapshot = titles.ToArray();
        store.Write(path, new Setlist { Items = snapshot.ToList() });
        _savedTitles = snapshot;
        FilePath = path;
    }

    public bool HasChanges(IEnumerable<string> titles) => !_savedTitles.SequenceEqual(titles, StringComparer.Ordinal);

    public void Reset()
    {
        _savedTitles = [];
        FilePath = null;
    }

    private static void EnsureSupported(string path)
    {
        if (!SetlistFormats.Supports(path))
            throw new InvalidDataException("Usa una lista con extensión .json o .pbpl.");
    }
}
