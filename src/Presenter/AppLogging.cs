using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Serilog;
using Serilog.Core;

namespace Presentador;

internal static class AppLogging
{
    public static string DirectoryPath { get; private set; }

    public static void Initialize()
    {
        var primary = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Presentador", "Registros");
        var fallback = Path.Combine(Path.GetTempPath(), "Presentador", "Registros");
        foreach (var directory in new[] { primary, fallback })
        {
            try
            {
                Directory.CreateDirectory(directory);
                Log.Logger = CreateLogger(directory);
                DirectoryPath = directory;
                if (directory != primary)
                    Log.Warning("Se está usando la carpeta alternativa de registros {Carpeta}", directory);
                return;
            }
            catch (Exception error)
            {
                Trace.TraceError("No se pudo abrir el registro en {0}: {1}", directory, error);
            }
        }
    }

    internal static Logger CreateLogger(string directory) => new LoggerConfiguration()
        .MinimumLevel.Information()
        .Enrich.WithProperty("Proceso", Environment.ProcessId)
        .WriteTo.File(Path.Combine(directory, "presentador-.log"),
            rollingInterval: RollingInterval.Day, rollOnFileSizeLimit: true,
            fileSizeLimitBytes: 5 * 1024 * 1024, retainedFileCountLimit: 14, shared: true,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}")
        .CreateLogger();

    public static string LatestFile() => DirectoryPath == null ? null : new DirectoryInfo(DirectoryPath)
        .EnumerateFiles("presentador-*.log").OrderByDescending(file => file.LastWriteTimeUtc)
        .FirstOrDefault()?.FullName;
}
