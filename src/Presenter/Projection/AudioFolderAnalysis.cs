using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Presentador.Projection;

internal enum AudioFolderItemState { Pending, Analyzing, Ready, Failed, Canceled }

internal sealed class AudioFolderItem(string path)
{
    internal string Path { get; } = path;
    public string Name => System.IO.Path.GetFileName(Path);
    public AudioFolderItemState State { get; internal set; }
    public string Status => State switch
    {
        AudioFolderItemState.Analyzing => "Analizando",
        AudioFolderItemState.Ready => "Disponible",
        AudioFolderItemState.Failed => "Error",
        AudioFolderItemState.Canceled => "Cancelado",
        _ => "Pendiente"
    };
    public string Detail { get; internal set; } = "";
    public int? Percent { get; internal set; }
}

internal sealed class AudioFolderAnalysis(AudioTranscriber transcriber)
{
    private static readonly string[] Extensions = [".m4a", ".mp3", ".mp4"];
    private CancellationTokenSource _run;
    private int _finished;
    private int _ready;
    private int _reused;
    private int _failed;

    public event EventHandler Changed;
    public BindingList<AudioFolderItem> Items { get; } = [];
    public bool IsRunning => _run != null;
    public string Folder { get; private set; } = "";
    public string Status { get; private set; } = "";
    public int? Percent { get; private set; }

    // Entry point is called on the operator's UI context. Work is dispatched separately and all
    // changes to the bound rows are made on that context after each await.
    public async Task StartAsync(string folder)
    {
        if (IsRunning)
            return;

        using var run = new CancellationTokenSource();
        _run = run;
        Folder = folder;
        Items.Clear();
        _finished = _ready = _reused = _failed = 0;
        Publish("Buscando audios en la carpeta…", null);
        try
        {
            var paths = await Task.Run(() => FindAudioFiles(folder, run.Token), run.Token);
            run.Token.ThrowIfCancellationRequested();
            Items.RaiseListChangedEvents = false;
            try
            {
                foreach (var path in paths)
                    Items.Add(new AudioFolderItem(path));
            }
            finally
            {
                Items.RaiseListChangedEvents = true;
                Items.ResetBindings();
            }

            for (var index = 0; index < Items.Count; index++)
            {
                run.Token.ThrowIfCancellationRequested();
                await AnalyzeItemAsync(index, run.Token);
            }

            Status = Items.Count == 0
                ? "La carpeta no contiene archivos MP3, MP4 o M4A."
                : $"Carpeta revisada · {_ready} disponibles · {_reused} reutilizados · {_failed} con error";
            Percent = Items.Count == 0 ? null : 100;
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested)
        {
            for (var index = 0; index < Items.Count; index++)
            {
                var item = Items[index];
                if (item.State is AudioFolderItemState.Pending or AudioFolderItemState.Analyzing)
                    UpdateItem(index, item, AudioFolderItemState.Canceled, "", null);
            }
            Status = $"Análisis de carpeta cancelado · {_ready} disponibles · {_failed} con error";
            Percent = null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Serilog.Log.Warning(error, "No se pudo leer la carpeta de audios {Carpeta}", folder);
            Status = "No se pudo leer la carpeta de audios.";
            Percent = null;
        }
        finally
        {
            _run = null;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Cancel()
    {
        if (_run == null || _run.IsCancellationRequested)
            return;
        _run.Cancel();
        Publish("Cancelando análisis de carpeta…", Percent);
    }

    private static string[] FindAudioFiles(string folder, CancellationToken cancellation)
    {
        return Directory.EnumerateFiles(folder).Where(path =>
        {
            cancellation.ThrowIfCancellationRequested();
            return Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
        }).OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private async Task AnalyzeItemAsync(int index, CancellationToken cancellation)
    {
        var item = Items[index];
        var detail = "Verificando subtítulos guardados…";
        UpdateItem(index, item, AudioFolderItemState.Analyzing, detail, null);
        PublishItem(index, item, null);
        var progress = new Progress<AudioAnalysisProgress>(update =>
        {
            if (cancellation.IsCancellationRequested || item.State != AudioFolderItemState.Analyzing)
                return;
            UpdateItem(index, item, AudioFolderItemState.Analyzing, update.Stage, update.Percent);
            PublishItem(index, item, update.Percent);
        });

        try
        {
            var result = await Task.Run(() => transcriber.TranscribeAsync(item.Path, progress, cancellation, background: true),
                cancellation);
            _ready++;
            if (result.Source != AudioSubtitleSource.Generated)
                _reused++;
            var resultDetail = result.Source switch
            {
                AudioSubtitleSource.Associated => "Subtítulos del archivo",
                AudioSubtitleSource.Saved => "Análisis guardado",
                _ => "Análisis nuevo"
            };
            UpdateItem(index, item, AudioFolderItemState.Ready, resultDetail, 100);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            Serilog.Log.Warning(error, "No se pudo analizar {Archivo} en la cola de audio", item.Path);
            _failed++;
            UpdateItem(index, item, AudioFolderItemState.Failed, error.Message, null);
        }
        _finished++;
    }

    private void PublishItem(int index, AudioFolderItem item, int? percent) =>
        Publish($"Carpeta · {index + 1}/{Items.Count} · {item.Name}",
            (int)((_finished * 100L + percent.GetValueOrDefault()) / Items.Count));

    private void UpdateItem(int index, AudioFolderItem item, AudioFolderItemState state, string detail, int? percent)
    {
        item.State = state;
        item.Detail = detail;
        item.Percent = percent;
        Items.ResetItem(index);
    }

    private void Publish(string status, int? percent)
    {
        Status = status;
        Percent = percent;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
