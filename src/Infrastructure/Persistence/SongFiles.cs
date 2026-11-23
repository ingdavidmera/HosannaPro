using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Presentador.Model.Song;

namespace Presentador.Persistence;

public sealed class SongFiles : ISongFiles
{
    public IReadOnlyList<string> List(string directory) => SongFilePluginFactory.SupportedExtensions
        .SelectMany(extension => Directory.EnumerateFiles(directory, "*" + extension, SearchOption.AllDirectories))
        .ToArray();

    public ISongFilePlugin Resolve(string path) => SongFilePluginFactory.Create(path);

    public void Save(Song song, string path, ISongFilePlugin format)
    {
        if (!format.IsWritingSupported())
            throw new NotSupportedException("Este formato solo permite abrir canciones.");

        path = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(path), format.GetFileExtension(), StringComparison.OrdinalIgnoreCase))
            throw new IOException($"Usa la extensión {format.GetFileExtension()} para este formato.");

        var temporary = Path.Combine(Path.GetDirectoryName(path), Path.GetRandomFileName());
        try
        {
            format.Save(song, temporary);
            if (File.Exists(path))
                File.Replace(temporary, path, path + ".bak");
            else
                File.Move(temporary, path);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public IReadOnlyList<ISongFilePlugin> Writers => SongFilePluginFactory.GetWriterPlugins();

    public IReadOnlyList<ISongFilePlugin> Importers => SongFilePluginFactory.GetImportPlugins();
}
