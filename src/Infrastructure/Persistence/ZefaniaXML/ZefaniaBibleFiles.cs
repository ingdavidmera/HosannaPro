using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Presentador.Model.Bible;

namespace Presentador.Persistence.ZefaniaXML;

public sealed class ZefaniaBibleFiles(string bundledDirectory = null) : IBibleFiles
{
    public List<string> List(string directory)
    {
        var files = Directory.CreateDirectory(directory).EnumerateFiles()
            .Where(file => IsBibleExtension(file.Extension)).Select(file => file.FullName)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
        return Directory.Exists(bundledDirectory)
            ? files.Concat(Directory.EnumerateFiles(bundledDirectory, "*.xml.gz")).ToList()
            : files.ToList();
    }

    public Bible ReadMetadata(string path) => new XmlBibleReader().LoadMeta(path);

    public void LoadContent(string path, Bible bible) => new XmlBibleReader().LoadContent(path, bible);

    public void Import(string source, string directory)
    {
        if (!IsBibleExtension(Path.GetExtension(source)))
            throw new InvalidDataException("Selecciona una Biblia XML, OSIS o USFX.");

        var reader = new XmlBibleReader();
        reader.LoadContent(source, reader.LoadMeta(source));
        var target = Path.Combine(Directory.CreateDirectory(directory).FullName, Path.GetFileName(source));
        if (string.Equals(Path.GetFullPath(source), target, StringComparison.OrdinalIgnoreCase))
            return;

        var temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            File.Copy(source, temporary);
            File.Move(temporary, target);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static bool IsBibleExtension(string extension) => extension.ToLowerInvariant() is ".xml" or ".osis" or ".usfx";
}
