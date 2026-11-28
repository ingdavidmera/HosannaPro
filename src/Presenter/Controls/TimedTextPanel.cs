using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Presentador.Forms;
using Presentador.Projection;
using Presentador.Properties;
using CancellationTokenSource = System.Threading.CancellationTokenSource;
using MediaPlayer = System.Windows.Media.MediaPlayer;

namespace Presentador.Controls;

internal sealed class TimedTextPanel : XtraUserControl
{
    private readonly Timer _clock = new() { Interval = 100 };
    private readonly Timer _analysisTimer = new() { Interval = 250 };
    private readonly LabelControl _mediaStatus = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
    private readonly LabelControl _trackStatus = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
    private readonly LabelControl _time = new() { Anchor = AnchorStyles.Right };
    private readonly GridControl _cues = new() { Dock = DockStyle.Fill, Name = "captionCueGrid", AccessibleName = "Líneas sincronizadas. Doble clic para ir a la línea." };
    private readonly GridView _cueView;
    private readonly TrackBarControl _position = new() { Dock = DockStyle.Fill, AccessibleName = "Posición del audio" };
    private readonly LabelControl _currentCaption = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, AccessibleName = "Texto actual" };
    private readonly PictureEdit _preview = new() { Dock = DockStyle.Fill, Name = "audioProjectionPreview", AccessibleName = "Vista previa del subtítulo proyectado" };
    private readonly XtraTabControl _views = new() { Dock = DockStyle.Fill, Name = "audioWorkspaceTabs" };
    private readonly XtraTabPage _previewPage = new() { Text = "Vista previa" };
    private readonly SimpleButton _correctCue;
    private readonly SimpleButton _addCue;
    private readonly AudioTranscriber _transcriber;
    private CaptionStyle _captionStyle = CaptionStyle.Default;
    private string _lastPreviewText;
    private CancellationTokenSource _analysis;
    private Stopwatch _analysisClock;
    private TimeSpan _recognitionStart;
    private AudioAnalysisProgress _analysisProgress;
    private string _audioPath;
    private MediaPlayer _player;
    private TimedTextTrack _track;
    private TimeSpan _duration;
    private bool _ready;
    private bool _playing;
    private bool _projecting;
    private bool _movingSlider;
    private bool _hasSelectedMedia;
    private bool _automaticTrack;
    private bool _projectOnNextPlay;
    private string _lastProjectionText;

    internal TimedTextPanel(AudioTranscriber transcriber)
    {
        _transcriber = transcriber;
        Dock = DockStyle.Fill;
        _correctCue = new SimpleButton { Name = "correctCaptionCue", Text = "Corregir línea…" };
        WorkspaceStyle.StyleCommandButton(_correctCue, WorkspaceIcon.Edit, "Corregir la línea seleccionada");
        _correctCue.Click += (_, _) => CorrectSelectedCue();
        _addCue = new SimpleButton { Name = "addCaptionCue", Text = "Añadir subtítulo…" };
        WorkspaceStyle.StyleCommandButton(_addCue, WorkspaceIcon.Add, "Añadir un subtítulo en un intervalo libre");
        _addCue.Click += (_, _) => InsertCue();

        _cueView = WorkspaceStyle.CreateReadOnlyGrid(_cues);
        var startColumn = _cueView.Columns.AddVisible(nameof(TimedTextCue.Start), "Inicio");
        var endColumn = _cueView.Columns.AddVisible(nameof(TimedTextCue.End), "Fin");
        foreach (var column in new[] { startColumn, endColumn })
        {
            column.Width = 93;
            column.OptionsColumn.FixedWidth = true;
        }
        _cueView.Columns.AddVisible(nameof(TimedTextCue.Text), "Texto sincronizado");
        _cueView.FocusedRowChanged += (_, _) => _correctCue.Enabled = _cueView.GetFocusedRow() is TimedTextCue;
        _cueView.CustomColumnDisplayText += (_, args) =>
        {
            if (args.Value is TimeSpan time)
                args.DisplayText = time == TimeSpan.MaxValue ? "Fin del audio" : TimedTextTrack.FormatTimestamp(time);
            else if (args.Value is string caption)
                args.DisplayText = caption.ReplaceLineEndings(" / ");
        };

        var cuePage = new XtraTabPage { Text = "Letra sincronizada" };
        var cueActions = WorkspaceStyle.CreateCommandBar("captionCueActions", DockStyle.Top);
        cueActions.Controls.AddRange([_addCue, _correctCue]);
        cuePage.Controls.Add(_cues);
        cuePage.Controls.Add(cueActions);
        _preview.Properties.SizeMode = PictureSizeMode.Zoom;
        _preview.Properties.ShowMenu = false;
        _preview.Properties.ReadOnly = true;
        _previewPage.Controls.Add(_preview);
        _views.TabPages.AddRange([cuePage, _previewPage]);
        WorkspaceStyle.StyleTabs(_views);
        WorkspaceStyle.StyleTabPage(cuePage, WorkspaceIcon.Subtitles);
        WorkspaceStyle.StyleTabPage(_previewPage, WorkspaceIcon.Monitor);
        _views.SelectedPageChanged += (_, _) => RefreshPosition();

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(8)
        };
        for (var row = 0; row < 3; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var timeline = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        timeline.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        timeline.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        timeline.Controls.Add(_position, 0, 0);
        timeline.Controls.Add(_time, 1, 0);

        _mediaStatus.Height = _trackStatus.Height = 21;
        _mediaStatus.Appearance.Font = WorkspaceStyle.HeadingFont;
        _mediaStatus.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        _trackStatus.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        _mediaStatus.TextChanged += (_, _) => _mediaStatus.ToolTip = _mediaStatus.Text;
        _trackStatus.TextChanged += (_, _) => _trackStatus.ToolTip = _trackStatus.Text;
        _position.Properties.Minimum = 0;
        _position.Properties.Maximum = 10000;
        _position.Properties.TickStyle = TickStyle.None;
        _currentCaption.Appearance.Font = WorkspaceStyle.HeadingFont;
        _currentCaption.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _currentCaption.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        layout.Controls.Add(_mediaStatus, 0, 0);
        layout.Controls.Add(_trackStatus, 0, 1);
        layout.Controls.Add(timeline, 0, 2);
        layout.Controls.Add(_currentCaption, 0, 3);
        layout.Controls.Add(_views, 0, 4);
        Controls.Add(layout);

        _clock.Tick += (_, _) => RefreshPosition();
        _analysisTimer.Tick += (_, _) => UpdateAnalysisProgress();
        _position.ValueChanged += (_, _) =>
        {
            if (_ready && !_movingSlider)
                Seek(_duration * ((double)_position.Value / _position.Properties.Maximum));
        };
        _cueView.DoubleClick += (_, _) =>
        {
            if (_cueView.CalcHitInfo(_cues.PointToClient(MousePosition)).InRow)
                JumpToSelectedCue();
        };
        _cues.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                JumpToSelectedCue();
                args.SuppressKeyPress = true;
            }
        };
        _mediaStatus.Text = "Sin audio cargado";
        _trackStatus.Text = "En Multimedia, abre un audio o carga subtítulos.";
        RefreshControls();
        RefreshPosition();
    }

    public bool CanPlay => _ready && _analysis == null;
    public bool IsPlaying => _playing;
    public bool IsAnalyzing => _analysis != null;
    public bool CanProject => _ready && _track != null;
    public bool CanSaveTrack => _track != null;
    public bool IsProjecting => _projecting;
    internal AudioAnalysisProgress? AnalysisStatus => IsAnalyzing ? new(_trackStatus.Text, _analysisProgress.Percent) : null;
    internal ImageLayer BackgroundLayer { get; private set; }
    internal string BackgroundPath { get; private set; }
    internal string AudioTitle => Path.GetFileNameWithoutExtension(_audioPath);
    internal string CurrentCaption => _currentCaption.Text;
    public event EventHandler PlaybackStateChanged;
    internal event Action AnalysisProgressChanged;
    public event Action<string> ProjectText;
    public event Action ReleaseText;

    public void OpenMediaDialog()
    {
        using var dialog = new XtraOpenFileDialog
        {
            Filter = "Archivos MP3, MP4 y M4A|*.mp3;*.mp4;*.m4a",
            Title = "Abrir audio",
            InitialDirectory = SettingsUtil.GetSermonDirPath(Settings.Default)
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            OpenMedia(dialog.FileName);
    }

    public void OpenTrackDialog()
    {
        using var dialog = new XtraOpenFileDialog
        {
            Filter = "Texto sincronizado|*.srt;*.vtt;*.lrc",
            Title = "Abrir subtítulos o letra sincronizada",
            InitialDirectory = SettingsUtil.GetSubtitleDirPath(Settings.Default)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var track = TimedTextTrack.Load(dialog.FileName);
            CancelAnalysis();
            AssignTrack(track, Path.GetFileName(dialog.FileName));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            XtraMessageBox.Show(this, error.Message, "No se pudieron cargar los subtítulos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal void OpenMedia(string fileName)
    {
        ClosePlayback();
        if (_hasSelectedMedia)
            AssignTrack(null, null);
        else
            RefreshControls();
        _hasSelectedMedia = true;
        _audioPath = fileName;
        _lastPreviewText = null;
        var displayName = Path.GetFileName(fileName);
        _mediaStatus.Text = $"Abriendo {displayName}…";

        var player = new MediaPlayer();
        _player = player;
        player.MediaOpened += (_, _) =>
        {
            if (_player != player)
                return;

            _duration = player.NaturalDuration.HasTimeSpan ? player.NaturalDuration.TimeSpan : TimeSpan.Zero;
            _ready = true;
            _mediaStatus.Text = displayName;
            if (_track == null)
                _ = PrepareSubtitlesAsync(fileName);
            else
                RefreshControls();
            RefreshPosition();
        };
        player.MediaEnded += (_, _) =>
        {
            if (_player == player)
                StopPlayback();
        };
        player.MediaFailed += (_, args) =>
        {
            if (_player == player)
                ReportPlaybackFailure(displayName, args.ErrorException);
        };
        try
        {
            player.Open(new Uri(Path.GetFullPath(fileName)));
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException)
        {
            ReportPlaybackFailure(displayName, error);
        }
    }

    private async Task PrepareSubtitlesAsync(string path)
    {
        using var analysis = new CancellationTokenSource();
        _analysis = analysis;
        _analysisClock = Stopwatch.StartNew();
        _recognitionStart = TimeSpan.Zero;
        _analysisProgress = new("Buscando subtítulos…");
        _analysisTimer.Start();
        RefreshControls();
        UpdateAnalysisProgress();
        var progress = new Progress<AudioAnalysisProgress>(update =>
        {
            if (_analysis != analysis)
                return;
            if (update.Percent.HasValue && !_analysisProgress.Percent.HasValue)
                _recognitionStart = _analysisClock.Elapsed;
            _analysisProgress = update;
            UpdateAnalysisProgress();
        });

        try
        {
            var result = await Task.Run(() => _transcriber.TranscribeAsync(path, progress, analysis.Token), analysis.Token);
            if (_analysis == analysis)
            {
                var description = result.Source switch
                {
                    AudioSubtitleSource.Associated => Path.GetFileName(result.AssociatedPath),
                    AudioSubtitleSource.Saved => "Subtítulos guardados",
                    _ => "Subtítulos detectados"
                };
                AssignTrack(result.Track, description, automatic: true,
                    analysisTime: result.Source == AudioSubtitleSource.Generated ? _analysisClock.Elapsed : null);
            }
        }
        catch (OperationCanceledException) when (analysis.IsCancellationRequested) { }
        catch (Exception error)
        {
            Serilog.Log.Warning(error, "No se pudieron generar los subtítulos de {Archivo}", Path.GetFileName(path));
            if (_analysis == analysis)
                _trackStatus.Text = error is InvalidDataException or InvalidOperationException
                    ? error.Message : "No se pudo detectar texto. Puedes reproducir el audio o abrir un subtítulo manual.";
        }
        finally
        {
            if (_analysis == analysis)
            {
                _analysis = null;
                _analysisTimer.Stop();
                RefreshControls();
            }
        }
    }

    public void CancelAnalysis()
    {
        if (_analysis == null)
            return;

        var analysis = _analysis;
        _analysis = null;
        analysis.Cancel();
        _analysisTimer.Stop();
        _trackStatus.Text = "Análisis cancelado. Puedes reproducir el audio sin subtítulos.";
        RefreshControls();
    }

    private void AssignTrack(TimedTextTrack track, string name, bool automatic = false, TimeSpan? analysisTime = null)
    {
        _track = track;
        _automaticTrack = automatic;
        _projectOnNextPlay = automatic;
        _cues.DataSource = track?.Cues;
        _trackStatus.Text = track == null ? "Buscando texto asociado…" : $"{name} · {track.Cues.Count} líneas";
        if (analysisTime is { } elapsed)
            _trackStatus.Text += $" · {FormatClock(elapsed)}";
        RefreshControls();
        RefreshPosition();
    }

    public void TogglePlayback()
    {
        if (!CanPlay)
            return;

        _playing = !_playing;
        if (_playing)
        {
            _player.Play();
            if (_projectOnNextPlay)
            {
                _projectOnNextPlay = false;
                SetProjection(true);
            }
        }
        else
            _player.Pause();

        _clock.Enabled = _playing;
        RefreshControls();
        RefreshPosition();
    }

    public void StopPlayback()
    {
        CancelAnalysis();
        if (!_ready)
            return;

        _player.Stop();
        _playing = false;
        _clock.Stop();
        _projectOnNextPlay = _automaticTrack && (_projectOnNextPlay || IsProjecting);
        DetachProjection();
        RefreshControls();
        RefreshPosition();
    }

    public void DetachProjection() => SetProjection(false);

    public void SetProjection(bool enabled)
    {
        var projecting = enabled && CanProject;
        if (_projecting == projecting)
            return;

        _projecting = projecting;
        _lastProjectionText = null;
        if (_projecting)
            RefreshPosition();
        else
            ReleaseText?.Invoke();
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SaveTrackDialog()
    {
        if (_track == null)
            return;

        using var dialog = new XtraSaveFileDialog
        {
            Filter = "Subtítulos SRT|*.srt",
            DefaultExt = "srt",
            AddExtension = true,
            Title = "Guardar subtítulos sincronizados",
            FileName = _audioPath == null ? "Subtítulos.srt" : Path.ChangeExtension(Path.GetFileName(_audioPath), ".srt"),
            InitialDirectory = SettingsUtil.GetSubtitleDirPath(Settings.Default)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _track.SaveAsSrt(dialog.FileName);
            _trackStatus.Text = $"Guardado: {Path.GetFileName(dialog.FileName)} · {_track.Cues.Count} líneas";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show(this, error.Message, "No se pudieron guardar los subtítulos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal void SetCaptionPresentation(CaptionStyle style, ImageLayer background, string path)
    {
        var previous = BackgroundLayer?.Image;
        _captionStyle = style;
        BackgroundLayer = background;
        BackgroundPath = path;
        RefreshCaptionAppearance();
        if (!ReferenceEquals(previous, background?.Image))
            previous?.Dispose();
    }

    private void RefreshCaptionAppearance()
    {
        _lastProjectionText = null;
        _lastPreviewText = null;
        RefreshPosition();
    }

    private void UpdateAnalysisProgress()
    {
        if (_analysis == null)
            return;

        var percent = _analysisProgress.Percent;
        var elapsed = _analysisClock.Elapsed;
        var estimate = string.Empty;
        if (percent is >= 5 and < 100)
        {
            var seconds = (elapsed - _recognitionStart).TotalSeconds * (100 - percent.Value) / percent.Value;
            estimate = $" · resta aprox. {FormatClock(TimeSpan.FromSeconds(seconds))}";
        }
        _trackStatus.Text = $"{_analysisProgress.Stage} {FormatClock(elapsed)}{estimate}";
        AnalysisProgressChanged?.Invoke();
    }

    private static string FormatClock(TimeSpan time) => time.TotalHours < 1 ? time.ToString(@"mm\:ss") : time.ToString(@"hh\:mm\:ss");

    private void Seek(TimeSpan position)
    {
        if (!_ready || _duration <= TimeSpan.Zero)
            return;

        _player.Position = position > _duration ? _duration : position;
        RefreshPosition();
    }

    private void JumpToSelectedCue()
    {
        if (_cueView.GetFocusedRow() is TimedTextCue cue)
            Seek(cue.Start);
    }

    private void InsertCue()
    {
        if (!_addCue.Enabled)
            return;

        var track = _track ?? TimedTextTrack.Empty;
        TimeSpan? duration = _ready && _duration > TimeSpan.Zero ? _duration : null;
        var position = _ready ? _player.Position
            : (_cueView.GetFocusedRow() as TimedTextCue)?.End ?? TimeSpan.Zero;
        if (track.SuggestInsertion(position, duration) is not { } suggestion)
        {
            XtraMessageBox.Show(this, "Todos los intervalos disponibles ya tienen texto.",
                "Añadir subtítulo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_playing)
            TogglePlayback();
        using var dialog = new InsertSubtitleDialog(track, suggestion, duration);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _track = dialog.Track;
        _cues.DataSource = _track.Cues;
        var row = _cueView.LocateByValue(nameof(TimedTextCue.Start), dialog.InsertedStart);
        if (_cueView.IsDataRow(row))
        {
            _cueView.FocusedRowHandle = row;
            _cueView.MakeRowVisible(row);
        }
        _trackStatus.Text = "Subtítulo añadido · guarda el SRT para conservarlo";
        RefreshControls();
        RefreshCaptionAppearance();
    }

    private void CorrectSelectedCue()
    {
        if (_cueView.GetFocusedRow() is not TimedTextCue cue || _track == null)
            return;

        using var input = new MemoEdit { Height = 110 };
        var options = new XtraInputBoxArgs
        {
            Caption = "Corregir línea",
            Prompt = "Texto del subtítulo",
            Editor = input,
            DefaultResponse = cue.Text
        };
        if (XtraInputBox.Show(options) is not string corrected || string.IsNullOrWhiteSpace(corrected))
            return;

        var row = _cueView.FocusedRowHandle;
        _track = _track.WithCorrection(cue, corrected.Trim());
        _cues.DataSource = _track.Cues;
        _cueView.FocusedRowHandle = row;
        _trackStatus.Text = "Línea corregida · guarda el SRT para reutilizarla";
        RefreshCaptionAppearance();
    }

    private void RefreshPosition()
    {
        var position = _ready ? _player.Position : TimeSpan.Zero;
        if (_duration > TimeSpan.Zero)
        {
            _movingSlider = true;
            _position.Value = Math.Clamp((int)(position / _duration * _position.Properties.Maximum), 0, _position.Properties.Maximum);
            _movingSlider = false;
        }
        else
        {
            _position.Value = 0;
        }

        const string timeFormat = @"hh\:mm\:ss";
        _time.Text = $"{position.ToString(timeFormat)} / {_duration.ToString(timeFormat)}";
        var text = _track?.GetTextAt(position) ?? string.Empty;
        if (_currentCaption.Text != text)
            _currentCaption.Text = text;
        if (_views.SelectedTabPage == _previewPage && text != _lastPreviewText)
        {
            _lastPreviewText = text;
            var previous = _preview.Image;
            _preview.Image = new CaptionTextLayer(text, _captionStyle, AudioTitle)
                .CreatePreview(BackgroundLayer, Settings.Default.ProjectionBackColor);
            previous?.Dispose();
        }
        if (_projecting && text != _lastProjectionText)
        {
            _lastProjectionText = text;
            ProjectText?.Invoke(text);
        }
    }

    private void RefreshControls()
    {
        _addCue.Enabled = !IsAnalyzing && (_ready || _track != null);
        _correctCue.Enabled = _cueView.GetFocusedRow() is TimedTextCue;
        _position.Enabled = _ready && _duration > TimeSpan.Zero;
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClosePlayback()
    {
        _clock.Stop();
        CancelAnalysis();
        DetachProjection();
        var previous = _player;
        _player = null;
        previous?.Close();
        _ready = _playing = false;
        _duration = TimeSpan.Zero;
    }

    private void ReportPlaybackFailure(string name, Exception error)
    {
        Serilog.Log.Warning(error, "No se pudo reproducir {Archivo}", name);
        ClosePlayback();
        _mediaStatus.Text = $"Windows no pudo reproducir {name}. Revisa el formato o códec del audio.";
        RefreshControls();
        RefreshPosition();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            ClosePlayback();
            _clock.Dispose();
            _analysisTimer.Dispose();
            BackgroundLayer?.Image.Dispose();
            _preview.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
