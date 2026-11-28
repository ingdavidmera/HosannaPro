using System;
using System.IO;

namespace Presentador;

internal static class StarterHymns
{
    private const string CollectionName = "Himnos clásicos";
    private const string InstallMarker = ".presentador-himnos-v1";

    public static void Install(string songDirectory)
    {
        try
        {
            InstallFrom(Path.Combine(AppContext.BaseDirectory, "Himnos"), songDirectory);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Warning(error, "No se pudieron instalar los himnos clásicos en {Carpeta}", songDirectory);
        }
    }

    internal static void InstallFrom(string sourceDirectory, string songDirectory)
    {
        if (!Directory.Exists(sourceDirectory))
            return;

        var marker = Path.Combine(songDirectory, InstallMarker);
        if (File.Exists(marker))
            return;

        var destination = Directory.CreateDirectory(Path.Combine(songDirectory, CollectionName)).FullName;
        foreach (var source in Directory.EnumerateFiles(sourceDirectory))
        {
            if (Path.GetExtension(source) is not (".xml" or ".txt"))
                continue;

            var target = Path.Combine(destination, Path.GetFileName(source));
            if (File.Exists(target))
                continue;

            var temporary = Path.Combine(destination, Path.GetRandomFileName());
            try
            {
                File.Copy(source, temporary);
                File.Move(temporary, target, overwrite: false);
            }
            catch (IOException) when (File.Exists(target))
            {
                // Otro proceso terminó de copiar el mismo archivo.
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        using var installed = File.Open(marker, FileMode.OpenOrCreate, FileAccess.Write);
    }
}
