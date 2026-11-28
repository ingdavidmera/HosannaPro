using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Presentador.Model.Bible;

namespace Presentador.Persistence.ZefaniaXML;

public sealed class ZefaniaBibleFiles(string bundledDirectory = null) : IBibleFiles
{
    public const string DefaultEditionId = "sparvg";
    private const string DefaultEditionFileName = "Reina-Valera Gómez 2023.xml.gz";
    public List<string> List(string directory)
    {
        var files = Directory.CreateDirectory(directory).EnumerateFiles()
            .Where(file => IsBibleExtension(file.Extension)).Select(file => file.FullName)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
        var installedOnline = OnlineBibleCatalog.Editions.Where(edition => File.Exists(Path.Combine(directory, edition.FileName)))
            .Select(edition => edition.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Directory.Exists(bundledDirectory)
            ? files.Concat(Directory.EnumerateFiles(bundledDirectory, "*.xml.gz").Where(path =>
                !installedOnline.Contains(Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(path))))).ToList()
            : files;
    }

    public Bible ReadMetadata(string path)
    {
        var bible = new XmlBibleReader().LoadMeta(path);
        if (OnlineBibleCatalog.Editions.FirstOrDefault(edition =>
            string.Equals(edition.FileName, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase)) is { } online)
        {
            bible.Title = online.Name;
            bible.Identifier = online.Id;
            bible.Language = "spa";
            bible.Source = online.Source.ToString();
            bible.Publisher = online.Rights;
        }
        if (bundledDirectory != null && string.Equals(Path.GetFullPath(path),
            Path.GetFullPath(Path.Combine(bundledDirectory, DefaultEditionFileName)), StringComparison.OrdinalIgnoreCase))
        {
            bible.Identifier = DefaultEditionId;
            bible.Language = "spa";
            bible.Source = "https://www.ebible.org/find/details.php?id=sparvg";
            bible.Publisher = "© Dr. Humberto Gómez Caballero";
        }

        return bible;
    }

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
