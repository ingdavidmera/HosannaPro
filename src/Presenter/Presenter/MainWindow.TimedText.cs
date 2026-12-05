using System;
using System.Diagnostics;
using System.Windows.Forms;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using Presentador.Controls;
using Presentador.Forms;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador;

public partial class MainWindow
{
    private TimedTextPanel _timedTextPanel;
    private CaptionStyle _captionStyle;
    private AudioFolderAnalysis _folderAnalysis;
    private AudioFolderDialog _audioFolderDialog;
    private ProjectionManager _timedTextProjection;
    private readonly object _countdownOwner = new();
    private Stopwatch _countdownClock;
    private TimeSpan _countdownLength;
    private Timer _countdownTimer;
    private BarButtonItem _stopCountdown;
    private int _lastCountdownSecond;

    private void InitializeTimedText()
    {
        var page = new XtraTabPage { Name = "timedTextPage", Text = "Audio y subtítulos" };
        var transcriber = AudioTranscriber.CreateDefault();
        _folderAnalysis = new AudioFolderAnalysis(transcriber);
        _folderAnalysis.Changed += (_, _) => RefreshSystemStatus();
        _captionStyle = CaptionStyle.FromSettings(Settings.Default);
        _timedTextPanel = new TimedTextPanel(transcriber) { Name = "timedTextPanel" };
        _timedTextPanel.SetCaptionPresentation(_captionStyle, null, null);
        page.Controls.Add(_timedTextPanel);
        tabControlTextLayer.TabPages.Add(page);
        WorkspaceStyle.StyleTabPage(page, WorkspaceIcon.Subtitles);
        _timedTextPanel.ProjectText += text => ProjectTimedText(_timedTextPanel, text);
        _timedTextPanel.ReleaseText += () => _timedTextProjection?.ReleaseTimedText(_timedTextPanel);
        Disposed += (_, _) =>
        {
            _folderAnalysis.Cancel();
            ReleaseTimedText();
        };

        void SelectAudioWorkspace()
        {
            SetWorkspacePanels(showForeground: true, showBackground: !splitContainerLayerContent.Panel2Collapsed);
            tabControlTextLayer.SelectedTabPage = page;
        }

        var audio = new RibbonPageGroup("Audio");
        AddRibbonButton(audio, "openTimedAudio", "Abrir audio…", WorkspaceIcon.Audio, () =>
        {
            SelectAudioWorkspace();
            _timedTextPanel.OpenMediaDialog();
        }, RibbonItemStyles.Large);
        var play = AddRibbonButton(audio, "playTimedAudio", "Reproducir", WorkspaceIcon.Play,
            _timedTextPanel.TogglePlayback, RibbonItemStyles.Large);
        var stop = AddRibbonButton(audio, "stopTimedAudio", "Detener", WorkspaceIcon.Stop,
            _timedTextPanel.StopPlayback, RibbonItemStyles.Large);

        var subtitles = new RibbonPageGroup("Subtítulos");
        var project = new BarCheckItem
        {
            Name = "projectTimedCaptions",
            Caption = "Proyectar subtítulos",
            RibbonStyle = RibbonItemStyles.Large
        };
        SetRibbonIcon(project, WorkspaceIcon.Subtitles);
        project.ItemClick += (_, _) => _timedTextPanel.SetProjection(project.Checked);
        AddRibbonItem(subtitles, project);
        AddRibbonButton(subtitles, "openTimedCaptions", "Cargar subtítulos…", WorkspaceIcon.Import, () =>
        {
            SelectAudioWorkspace();
            _timedTextPanel.OpenTrackDialog();
        }, RibbonItemStyles.SmallWithText);
        var saveTrack = AddRibbonButton(subtitles, "saveTimedCaptions", "Guardar SRT…", WorkspaceIcon.Save,
            _timedTextPanel.SaveTrackDialog, RibbonItemStyles.SmallWithText);
        AddRibbonButton(subtitles, "subtitleStyle", "Estilo y fondo…", WorkspaceIcon.Settings,
            ConfigureSubtitleStyle, RibbonItemStyles.SmallWithText);

        var analysis = new RibbonPageGroup("Análisis de audio");
        AddRibbonButton(analysis, "analyzeAudioFolder", "Analizar carpeta…", WorkspaceIcon.Folder,
            ShowAudioFolder, RibbonItemStyles.Large);
        var cancelAnalysis = AddRibbonButton(analysis, "cancelTimedAnalysis", "Cancelar análisis", WorkspaceIcon.Close,
            _timedTextPanel.CancelAnalysis, RibbonItemStyles.SmallWithText);
        AddRibbonButton(analysis, "subtitleAnalysis", "Ajustes de análisis…", WorkspaceIcon.Settings,
            ConfigureAudioRecognition, RibbonItemStyles.SmallWithText);

        void UpdateMediaCommands()
        {
            play.Enabled = stop.Enabled = _timedTextPanel.CanPlay;
            var playing = _timedTextPanel.IsPlaying;
            play.Caption = playing ? "Pausar" : "Reproducir";
            SetRibbonIcon(play, playing ? WorkspaceIcon.Pause : WorkspaceIcon.Play);
            cancelAnalysis.Enabled = _timedTextPanel.IsAnalyzing;
            saveTrack.Enabled = _timedTextPanel.CanSaveTrack;
            project.Enabled = _timedTextPanel.CanProject;
            project.Checked = _timedTextPanel.IsProjecting;
        }
        _timedTextPanel.PlaybackStateChanged += (_, _) =>
        {
            UpdateMediaCommands();
            RefreshSystemStatus();
        };
        _timedTextPanel.AnalysisProgressChanged += RefreshSystemStatus;
        UpdateMediaCommands();

        var countdown = new RibbonPageGroup("Cuenta regresiva");
        _countdownTimer = new Timer(components) { Interval = 100 };
        _countdownTimer.Tick += (_, _) => UpdateCountdown();
        AddRibbonButton(countdown, "startCountdown", "Iniciar…", WorkspaceIcon.Clock, StartCountdown, RibbonItemStyles.Large);
        _stopCountdown = AddRibbonButton(countdown, "stopCountdown", "Detener", WorkspaceIcon.Stop,
            StopCountdown, RibbonItemStyles.SmallWithText);
        _stopCountdown.Enabled = false;

        multimediaRibbonPage.Groups.AddRange([audio, subtitles, analysis, countdown]);
        tabControlTextLayer.SelectedPageChanged += (_, args) =>
        {
            if (args.Page == page)
                Ribbon.SelectedPage = multimediaRibbonPage;
        };
    }

    private void ChooseProjectionScreens()
    {
        var settings = Settings.Default;
        using var dialog = new ProjectionScreensDialog(settings.ProjectionScreenMode, settings.ProjectionScreenDevices);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var previous = (settings.ProjectionScreenMode, settings.ProjectionScreenDevices);
        try
        {
            settings.ProjectionScreenMode = dialog.Mode;
            settings.ProjectionScreenDevices = dialog.Devices;
            settings.Save();
            ProjectionManager.Instance.InitializeWindows();
        }
        catch (Exception error)
        {
            (settings.ProjectionScreenMode, settings.ProjectionScreenDevices) = previous;
            log.Warning(error, "No se pudieron actualizar las pantallas de proyección");
            XtraMessageBox.Show(this, "No se pudo guardar la selección de pantallas.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowAudioFolder()
    {
        if (_audioFolderDialog is { IsDisposed: false })
        {
            _audioFolderDialog.Activate();
            return;
        }
        _audioFolderDialog = new AudioFolderDialog(_folderAnalysis, SettingsUtil.GetSermonDirPath(Settings.Default));
        _audioFolderDialog.Show(this);
    }

    private void ConfigureAudioRecognition()
    {
        var settings = Settings.Default;
        var previous = new AudioRecognitionOptions(settings.PreferAccurateAudio, settings.AudioRecognitionLanguage);
        using var dialog = new AudioRecognitionDialog(previous);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            settings.PreferAccurateAudio = dialog.Options.PreferAccuracy;
            settings.AudioRecognitionLanguage = dialog.Options.LanguageCode;
            settings.Save();
        }
        catch (Exception error)
        {
            settings.PreferAccurateAudio = previous.PreferAccuracy;
            settings.AudioRecognitionLanguage = previous.Language;
            log.Warning(error, "No se pudo guardar el modo de transcripción");
            XtraMessageBox.Show(this, "No se pudo guardar el modo de análisis de audio.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ConfigureSubtitleStyle()
    {
        var settings = Settings.Default;
        using var dialog = new SubtitleStyleDialog(_captionStyle, _timedTextPanel.BackgroundLayer, _timedTextPanel.AudioTitle,
            _timedTextPanel.CurrentCaption, _timedTextPanel.BackgroundPath);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var style = dialog.Style;
        try
        {
            style.Apply(settings);
            settings.Save();
        }
        catch (Exception error)
        {
            _captionStyle.Apply(settings);
            log.Warning(error, "No se pudo guardar el estilo de subtítulos");
            XtraMessageBox.Show(this, "No se pudo guardar el estilo de subtítulos.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _captionStyle = style;
        _timedTextPanel.SetCaptionPresentation(style, dialog.TakeBackground(), dialog.BackgroundPath);
    }

    private void ProjectTimedText(object owner, string text)
    {
        if (_timedTextProjection == null)
        {
            _timedTextProjection = ProjectionManager.Instance;
            _timedTextProjection.ForegroundOwnerChanged += OnForegroundOwnerChanged;
        }

        var media = ReferenceEquals(owner, _timedTextPanel);
        BaseLayer layer = null;
        if (media)
        {
            var captions = new CaptionTextLayer(text, _captionStyle, _timedTextPanel.AudioTitle);
            if (captions.HasText)
                layer = captions;
        }
        else if (!string.IsNullOrEmpty(text))
        {
            layer = CreateLiveTextLayer(text);
        }
        _timedTextProjection.DisplayTimedText(owner, layer, media ? _timedTextPanel.BackgroundLayer : null);
    }

    private void OnForegroundOwnerChanged(object sender, EventArgs e)
    {
        if (!_timedTextProjection.OwnsTimedText(_timedTextPanel))
            _timedTextPanel.DetachProjection();
        if (!_timedTextProjection.OwnsTimedText(_countdownOwner))
            StopCountdown();
    }

    private void StartCountdown()
    {
        using var minutes = new SpinEdit();
        minutes.Properties.IsFloatValue = false;
        minutes.Properties.MinValue = 1;
        minutes.Properties.MaxValue = 120;
        var args = new XtraInputBoxArgs
        {
            Caption = "Cuenta regresiva",
            Prompt = "Duración en minutos",
            Editor = minutes,
            DefaultResponse = 5m
        };
        if (XtraInputBox.Show(args) is not decimal duration)
            return;

        _countdownLength = TimeSpan.FromMinutes((double)duration);
        _lastCountdownSecond = -1;
        _countdownClock = Stopwatch.StartNew();
        _stopCountdown.Enabled = true;
        _countdownTimer.Start();
        UpdateCountdown();
    }

    private void UpdateCountdown()
    {
        var remaining = _countdownLength - _countdownClock.Elapsed;
        if (remaining.TotalSeconds < -1)
        {
            StopCountdown();
            return;
        }

        var second = Math.Max(0, (int)Math.Ceiling(remaining.TotalSeconds));
        if (second != _lastCountdownSecond)
        {
            _lastCountdownSecond = second;
            ProjectTimedText(_countdownOwner, $"{second / 60:00}:{second % 60:00}");
        }
    }

    private void StopCountdown()
    {
        if (_countdownClock == null)
            return;

        _countdownTimer.Stop();
        _countdownClock = null;
        _stopCountdown.Enabled = false;
        _timedTextProjection?.ReleaseTimedText(_countdownOwner);
    }

    private void ReleaseTimedText()
    {
        if (_timedTextProjection == null)
            return;

        var projection = _timedTextProjection;
        _timedTextProjection = null;
        projection.ForegroundOwnerChanged -= OnForegroundOwnerChanged;
        projection.ReleaseTimedText(_timedTextPanel);
        projection.ReleaseTimedText(_countdownOwner);
    }
}
