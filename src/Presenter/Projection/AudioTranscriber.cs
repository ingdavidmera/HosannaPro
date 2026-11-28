using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Presentador.Properties;

namespace Presentador.Projection;

internal readonly record struct AudioAnalysisProgress(string Stage, int? Percent = null);

internal enum AudioSubtitleSource { Associated, Saved, Generated }

internal readonly record struct AudioSubtitleResult(TimedTextTrack Track, AudioSubtitleSource Source, string AssociatedPath = null);

internal readonly record struct AudioRecognitionOptions(bool PreferAccuracy, string Language)
{
    public string LanguageCode => Language == "es" ? "es" : "auto";
}

internal sealed class AudioTranscriber(string toolsDirectory, string cacheDirectory, Func<AudioRecognitionOptions> getOptions)
{
    private const string FastModelName = "ggml-base-q5_1.bin";
    private const string AccurateModelName = "ggml-small-q5_1.bin";
    private const string CacheVersion = "whisper-1.8.3-base-q5_1-v1";
    private readonly SemaphoreSlim _engine = new(1, 1);
    internal Func<string> SubtitleDirectory { get; init; }

    public AudioTranscriber(string toolsDirectory, string cacheDirectory) : this(toolsDirectory, cacheDirectory, null) { }

    public static AudioTranscriber CreateDefault() => new(
        Path.Combine(AppContext.BaseDirectory, "Transcripcion"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Presentador", "Subtitulos", CacheVersion),
        () => new AudioRecognitionOptions(Settings.Default.PreferAccurateAudio, Settings.Default.AudioRecognitionLanguage))
    {
        SubtitleDirectory = () => SettingsUtil.GetSubtitleDirPath(Settings.Default)
    };

    public async Task<AudioSubtitleResult> TranscribeAsync(string audioPath, IProgress<AudioAnalysisProgress> progress,
        CancellationToken cancellation, bool background = false)
    {
        audioPath = Path.GetFullPath(audioPath);
        if (FindAssociated() is { } associated)
            return associated;

        await using var input = new FileStream(audioPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var key = Convert.ToHexString(await SHA256.HashDataAsync(input, cancellation).ConfigureAwait(false));
        var options = getOptions?.Invoke() ?? new AudioRecognitionOptions(false, "auto");
        var accurateModel = Path.Combine(toolsDirectory, AccurateModelName);
        var model = options.PreferAccuracy && File.Exists(accurateModel) ? accurateModel : Path.Combine(toolsDirectory, FastModelName);
        var profile = options.PreferAccuracy ? "preciso" : "rapido";
        var modelName = Path.GetFileNameWithoutExtension(model);
        var cacheName = $"{key}.{modelName}.{profile}.{options.LanguageCode}.v2.srt";
        var cached = Path.Combine(cacheDirectory, cacheName);
        var title = Path.GetFileNameWithoutExtension(audioPath);
        var subtitleDirectory = SubtitleDirectory?.Invoke();
        var shortKey = key[..12];
        var output = subtitleDirectory == null ? cached : Path.Combine(subtitleDirectory,
            $"{title[..Math.Min(title.Length, 72)]} [{shortKey}-{options.LanguageCode}-{profile}-{modelName}].srt");

        AudioSubtitleResult? FindAssociated()
        {
            var track = TimedTextTrack.LoadAssociated(audioPath, out var path, cancellation);
            return track == null ? null : new(track, AudioSubtitleSource.Associated, path);
        }

        AudioSubtitleResult? FindSaved()
        {
            cancellation.ThrowIfCancellationRequested();
            if (LoadCached(output) is { } current)
                return new(current, AudioSubtitleSource.Saved);

            if (output != cached && LoadCached(cached) is { } cachedTrack)
            {
                cancellation.ThrowIfCancellationRequested();
                SaveCachedCopy(cachedTrack, output);
                return new(cachedTrack, AudioSubtitleSource.Saved);
            }

            var previous = FindPrevious(subtitleDirectory, $"* [{shortKey}-*].srt", output, cancellation)
                ?? FindPrevious(cacheDirectory, $"{key}.*.v2.srt", cached, cancellation);
            if (previous != null)
                return new(previous, AudioSubtitleSource.Saved);

            var legacyTrack = LoadCached(Path.Combine(cacheDirectory, key + ".srt"));
            if (legacyTrack == null)
                return null;
            cancellation.ThrowIfCancellationRequested();
            if (output != cached && !options.PreferAccuracy && options.LanguageCode == "auto")
                SaveCachedCopy(legacyTrack, output);
            return new(legacyTrack, AudioSubtitleSource.Saved);
        }

        if (FindSaved() is { } saved)
            return saved;

        if (!await _engine.WaitAsync(0, cancellation).ConfigureAwait(false))
        {
            progress.Report(new("En espera del motor…"));
            await _engine.WaitAsync(cancellation).ConfigureAwait(false);
        }
        try
        {
            if ((FindAssociated() ?? FindSaved()) is { } available)
                return available;
            var generated = await GenerateAsync(audioPath, output, model, options, progress, cancellation, background)
                .ConfigureAwait(false);
            return new(generated, AudioSubtitleSource.Generated);
        }
        finally
        {
            _engine.Release();
        }
    }

    private static TimedTextTrack FindPrevious(string directory, string pattern, string currentPath, CancellationToken cancellation)
    {
        if (!Directory.Exists(directory))
            return null;

        foreach (var path in Directory.EnumerateFiles(directory, pattern).OrderByDescending(File.GetLastWriteTimeUtc)
                     .ThenBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            cancellation.ThrowIfCancellationRequested();
            if (!string.Equals(path, currentPath, StringComparison.OrdinalIgnoreCase) && LoadCached(path) is { } track)
                return track;
        }
        return null;
    }

    private static void SaveCachedCopy(TimedTextTrack track, string path)
    {
        try
        {
            track.SaveAsSrt(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Warning(error, "No se pudo copiar el subtítulo guardado a {Archivo}", path);
        }
    }

    private static TimedTextTrack LoadCached(string path)
    {
        try
        {
            return TimedTextTrack.LoadGenerated(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException or InvalidDataException)
        {
            return null;
        }
    }

    private async Task<TimedTextTrack> GenerateAsync(string audioPath, string output, string model, AudioRecognitionOptions options,
        IProgress<AudioAnalysisProgress> progress, CancellationToken cancellation, bool background)
    {
        var ffmpeg = Path.Combine(toolsDirectory, "ffmpeg.exe");
        var whisper = Path.Combine(toolsDirectory, "whisper-cli.exe");
        var optimizedWhisper = Path.Combine(toolsDirectory, "OpenBLAS", "whisper-cli.exe");
        if (!File.Exists(ffmpeg) || !File.Exists(whisper) || !File.Exists(model))
            throw new InvalidOperationException("Falta el motor de subtítulos automáticos en la carpeta Transcripcion de HosannaPro.");

        cancellation.ThrowIfCancellationRequested();
        var work = Directory.CreateDirectory(Path.Combine(cacheDirectory, Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            progress.Report(new("Preparando el audio…"));
            var conversionThreads = background ? "1" : "0";
            await RunAsync(ffmpeg, work, cancellation, background, null,
                "-hide_banner", "-nostdin", "-loglevel", "error", "-protocol_whitelist", "file",
                "-threads", conversionThreads, "-i", audioPath, "-map", "0:a:0",
                "-vn", "-sn", "-dn", "-ar", "16000", "-ac", "1", "-threads", conversionThreads,
                "-c:a", "pcm_s16le", "audio.wav").ConfigureAwait(false);

            var recognition = options.PreferAccuracy ? "Transcribiendo · preciso" : "Transcribiendo · rápido";
            var candidates = options.PreferAccuracy ? "3" : "1";
            var processors = Environment.ProcessorCount;
            var threadLimit = background ? Math.Clamp(processors / 2, 2, 4) : 8;
            var threads = Math.Min(processors, threadLimit).ToString(CultureInfo.InvariantCulture);
            var generated = Path.Combine(work, "subtitulos.srt");

            Task RecognizeAsync(string executable)
            {
                progress.Report(new(recognition, 0));
                return RunAsync(executable, work, cancellation, background, percent => progress.Report(new(recognition, percent)),
                    "-m", model, "-f", "audio.wav", "-l", options.LanguageCode, "-osrt", "-of", "subtitulos",
                    "-np", "-pp", "-ng", "-sns", "-nf", "-sow", "-ml", "68",
                    "-bs", candidates, "-bo", candidates, "-t", threads);
            }

            if (File.Exists(optimizedWhisper))
            {
                try
                {
                    await RecognizeAsync(optimizedWhisper).ConfigureAwait(false);
                }
                catch (Exception error) when (error is IOException or Win32Exception)
                {
                    Serilog.Log.Warning(error, "Se reintenta la transcripción con el motor de CPU estándar");
                    File.Delete(generated);
                    await RecognizeAsync(whisper).ConfigureAwait(false);
                }
            }
            else
            {
                await RecognizeAsync(whisper).ConfigureAwait(false);
            }

            cancellation.ThrowIfCancellationRequested();
            if (!File.Exists(generated))
                throw new InvalidDataException("No se detectó voz suficiente para generar subtítulos.");

            var track = TimedTextTrack.LoadGenerated(generated);
            track.SaveAsSrt(output);
            return track;
        }
        finally
        {
            try
            {
                Directory.Delete(work, recursive: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Serilog.Log.Warning(error, "No se pudo limpiar la carpeta temporal de transcripción");
            }
        }
    }

    private static async Task RunAsync(string executable, string work, CancellationToken cancellation, bool background, Action<int> reportPercent,
        params string[] arguments)
    {
        cancellation.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = work,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var child = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar el motor de audio.");
        if (background)
        {
            try
            {
                child.PriorityClass = ProcessPriorityClass.BelowNormal;
            }
            catch (Exception error) when (error is InvalidOperationException or Win32Exception)
            {
                Serilog.Log.Debug(error, "No se pudo bajar la prioridad de {Motor}", Path.GetFileName(executable));
            }
        }
        var errors = ReadDiagnosticsAsync(child.StandardError, reportPercent);
        var output = child.StandardOutput.ReadToEndAsync();
        using var stopOnCancel = cancellation.Register(() => StopChild(child));
        await child.WaitForExitAsync().ConfigureAwait(false);
        await output.ConfigureAwait(false);
        var details = await errors.ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        if (child.ExitCode == 0)
            return;

        Serilog.Log.Warning("{Motor} terminó con código {Codigo}. {Detalle}", Path.GetFileName(executable), child.ExitCode, details);
        throw new IOException($"{Path.GetFileNameWithoutExtension(executable)} no pudo procesar el audio.");
    }

    private static void StopChild(Process child)
    {
        try
        {
            if (!child.HasExited)
                child.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) when (child.HasExited)
        {
            // El proceso terminó mientras se cancelaba.
        }
        catch (Win32Exception error)
        {
            Serilog.Log.Warning(error, "No se pudo detener el motor de subtítulos");
        }
    }

    private static async Task<string> ReadDiagnosticsAsync(StreamReader reader, Action<int> reportPercent)
    {
        var details = new StringBuilder();
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            if (reportPercent != null && TryReadPercent(line, out var percent))
            {
                reportPercent(percent);
                continue;
            }
            if (details.Length < 8192)
                details.AppendLine(line);
        }
        return details.ToString();
    }

    internal static bool TryReadPercent(string line, out int percent)
    {
        percent = 0;
        const string marker = "progress =";
        var start = line.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
            return false;

        var value = line.AsSpan(start + marker.Length).Trim();
        var end = value.IndexOf('%');
        return end > 0 && int.TryParse(value[..end].Trim(), out percent) && percent is >= 0 and <= 100;
    }
}
