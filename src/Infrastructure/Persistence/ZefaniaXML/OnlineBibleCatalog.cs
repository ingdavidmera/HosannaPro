using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Presentador.Persistence.ZefaniaXML;

public sealed record OnlineBibleEdition(string Id, string Name, string Rights)
{
    public string FileName => Name + ".usfx";
    public Uri Source => new($"https://ebible.org/find/details.php?id={Id}");
    public override string ToString() => Name;
}

public static class OnlineBibleCatalog
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromMinutes(2),
        MaxResponseContentBufferSize = 24 * 1024 * 1024
    };

    public static IReadOnlyList<OnlineBibleEdition> Editions { get; } = Array.AsReadOnly<OnlineBibleEdition>(
    [
        new("spaRV1909", "Reina-Valera 1909", "Dominio público"),
        new("spav1602p", "Valera 1602 Purificada", "© Iglesia Bautista Bíblica de la Gracia. Uso sin fines de lucro, con el texto íntegro.")
    ]);

    public static async Task InstallAsync(OnlineBibleEdition edition, string directory, CancellationToken cancellation)
    {
        if (!System.Linq.Enumerable.Contains(Editions, edition))
            throw new ArgumentException("Selecciona una edición del catálogo.", nameof(edition));

        var target = Path.Combine(Directory.CreateDirectory(directory).FullName, edition.FileName);
        if (File.Exists(target))
            return;

        var bytes = await Client.GetByteArrayAsync(
            new Uri($"https://ebible.org/Scriptures/{edition.Id}_usfx.zip"), cancellation).ConfigureAwait(false);
        using var stream = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var entry = archive.GetEntry(edition.Id + "_usfx.xml");
        if (entry == null || entry.Length is <= 0 or > 32 * 1024 * 1024)
            throw new InvalidDataException("El archivo descargado no contiene la edición esperada.");

        var temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            await using (var input = entry.Open())
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
                await input.CopyToAsync(output, cancellation).ConfigureAwait(false);

            await Task.Run(() =>
            {
                var reader = new XmlBibleReader();
                var bible = reader.LoadContent(temporary, reader.LoadMeta(temporary));
                if (bible.Books.Count != 66)
                    throw new InvalidDataException("La edición descargada está incompleta.");
                cancellation.ThrowIfCancellationRequested();
            }, cancellation).ConfigureAwait(false);

            try
            {
                File.Move(temporary, target);
            }
            catch (IOException) when (File.Exists(target))
            {
                // Otra ventana instaló la misma edición.
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
