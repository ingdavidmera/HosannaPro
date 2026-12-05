using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Presentador.Manager;
using Presentador.Model.Song;
using Presentador.Projection;

namespace Presentador.Controls;

[DefaultEvent(nameof(SlideClicked))]
public partial class SongDetail : XtraUserControl
{
    public delegate void SlideClick(object sender, SlideClickEventArgs e);
    public event SlideClick SlideClicked;
    public delegate void ImageClick(object sender, SlideImageClickEventArgs e);
    public event ImageClick ImageClicked;
    public delegate void PreviousSongClick(object sender, SongSwitchEventArgs e);
    public event PreviousSongClick PreviousSongClicked;
    public delegate void NextSongClick(object sender, SongSwitchEventArgs e);
    public event NextSongClick NextSongClicked;

    [DefaultValue(null)]
    public Image PreviousSongIcon { get; set; }
    [DefaultValue(null)]
    public Image NextSongIcon { get; set; }
    [DefaultValue(typeof(Size), "80, 60")]
    public Size ThumbnailSize { get; set; } = new(80, 60);
    [DefaultValue(false)]
    public bool ShowFirstAndLastBackground { get; set; }
    [DefaultValue(SongViewMode.Structure)]
    public SongViewMode SongViewMode { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ImageManager ImageManager { get; set; }

    private readonly GridControl _grid = new() { Name = "songPartsGrid", Dock = DockStyle.Fill, AccessibleName = "Partes y diapositivas de la canción" };
    private readonly GridView _view;
    private readonly GridColumn _backgroundColumn;
    private readonly SimpleButton _previous = new() { Dock = DockStyle.Top, Visible = false, Height = 30 };
    private readonly SimpleButton _next = new() { Dock = DockStyle.Bottom, Visible = false, Height = 30 };
    private List<SlideRow> _rows = [];
    private Song _song;
    private Song _previousSong;
    private Song _nextSong;
    private int _activeSlide = -1;
    private int _selectDirection;

    public SongDetail()
    {
        InitializeComponent();
        _view = new GridView(_grid);
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsBehavior.AutoPopulateColumns = false;
        _view.OptionsCustomization.AllowSort = false;
        _view.OptionsCustomization.AllowFilter = false;
        _view.OptionsCustomization.AllowGroup = false;
        _view.OptionsCustomization.AllowColumnMoving = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.ShowIndicator = false;
        _view.OptionsView.RowAutoHeight = true;
        _view.OptionsView.EnableAppearanceEvenRow = true;
        _view.OptionsSelection.EnableAppearanceFocusedCell = false;
        var part = AddColumn(nameof(SlideRow.Part), "Parte", 108);
        part.AppearanceCell.Font = WorkspaceStyle.HeadingFont;
        var number = AddColumn(nameof(SlideRow.Number), "N.º", 40);
        number.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        _backgroundColumn = AddColumn(nameof(SlideRow.Thumbnail), "Fondo", 80);
        var picture = new RepositoryItemPictureEdit { SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom };
        var lyrics = new RepositoryItemMemoEdit { WordWrap = true };
        _grid.RepositoryItems.AddRange([picture, lyrics]);
        _backgroundColumn.ColumnEdit = picture;
        _view.Columns.AddVisible(nameof(SlideRow.Text), "Letra").ColumnEdit = lyrics;
        _view.RowCellClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && _view.IsDataRow(e.RowHandle))
                Activate(e.RowHandle, e.Column == _backgroundColumn);
        };
        _view.KeyDown += (_, e) => Navigate(e);
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && e.RowHandle == _activeSlide)
            {
                e.Appearance.BackColor = WorkspaceStyle.Accent;
                e.Appearance.ForeColor = WorkspaceStyle.AccentText;
                e.HighPriority = true;
            }
        };
        _previous.Click += (_, _) => SwitchSong(-1);
        _next.Click += (_, _) => SwitchSong(1);
        Controls.Add(_grid);
        Controls.Add(_previous);
        Controls.Add(_next);
    }

    private GridColumn AddColumn(string field, string caption, int width)
    {
        var column = _view.Columns.AddVisible(field, caption);
        column.Width = width;
        column.OptionsColumn.FixedWidth = true;
        return column;
    }

    public void SetSong(Song song) => SetSong(song, null, null);

    public void SetSong(Song song, Song previousSong, Song nextSong)
    {
        _song = song;
        _previousSong = previousSong;
        _nextSong = nextSong;
        SetSwitchButton(_previous, previousSong, "Canción anterior", PreviousSongIcon);
        SetSwitchButton(_next, nextSong, "Canción siguiente", NextSongIcon);

        var parts = song == null ? [] : SongViewMode == SongViewMode.Sequence ? song.PartSequence : song.Parts;
        var rows = new List<SlideRow>();
        var showBackgrounds = parts.Count > 0 && parts[0].Slides.Count > 0 && parts[^1].Slides.Count > 0
            && (ShowFirstAndLastBackground || previousSong != null || nextSong != null);
        if (showBackgrounds)
            rows.Add(CreateRow("Entrada", -1, -1, parts[0].Slides[0]));

        for (var index = 0; index < parts.Count; index++)
        {
            var part = parts[index];
            var partIndex = SongViewMode == SongViewMode.Structure ? index : song.Parts.FindIndex(item => ReferenceEquals(item, part));
            if (partIndex < 0)
                partIndex = song.Parts.IndexOf(part);
            if (partIndex < 0)
                continue;

            for (var slideIndex = 0; slideIndex < part.Slides.Count; slideIndex++)
                rows.Add(CreateRow(part.Caption, partIndex, slideIndex, part.Slides[slideIndex]));
        }

        if (showBackgrounds)
            rows.Add(CreateRow("Salida", -1, -1, parts[^1].Slides[^1]));

        _activeSlide = -1;
        var previousRows = _rows;
        _rows = rows;
        _view.RowHeight = LogicalToDeviceUnits(Math.Max(38, Math.Min(ThumbnailSize.Height, 62)));
        _grid.DataSource = _rows;
        _view.FocusedRowHandle = GridControl.InvalidRowHandle;
        DisposeThumbnails(previousRows);

        var direction = _selectDirection;
        _selectDirection = 0;
        if (direction != 0 && _rows.Count != 0)
            Activate(direction < 0 ? _rows.Count - 1 : 0);
    }

    private SlideRow CreateRow(string part, int partIndex, int slideIndex, SongSlide slide) =>
        new(part, slideIndex >= 0 ? (slideIndex + 1).ToString() : string.Empty,
            slideIndex >= 0 ? (ChordLyrics.WithoutChords(slide.Text) ?? string.Empty) : "Solo fondo", partIndex, slideIndex,
            slide.Background, ImageManager?.GetThumb(slide.Background));

    private static void SetSwitchButton(SimpleButton button, Song song, string action, Image icon)
    {
        button.Text = song == null ? string.Empty : $"{action}: {song.Title}";
        button.ImageOptions.Image = icon;
        button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        button.AccessibleName = button.ToolTip = button.Text;
        button.Visible = song != null;
    }

    internal void FocusFirstSlide()
    {
        var index = _rows.FindIndex(row => row.PartIndex >= 0);
        if (index < 0)
            return;

        _view.FocusedRowHandle = index;
        _view.MakeRowVisible(index);
        _grid.Focus();
    }

    internal void Activate(int index, bool backgroundOnly = false)
    {
        if (index < 0 || index >= _rows.Count)
            return;

        var row = _rows[index];
        var previous = _activeSlide;
        _activeSlide = index;
        _view.FocusedRowHandle = index;
        _view.MakeRowVisible(index);
        _grid.Focus();
        if (previous >= 0)
            _view.RefreshRow(previous);
        _view.RefreshRow(index);

        if (backgroundOnly || row.PartIndex < 0)
        {
            ImageClicked?.Invoke(this, new SlideImageClickEventArgs(row.Background));
            return;
        }

        SlideClicked?.Invoke(this, new SlideClickEventArgs(_song, row.PartIndex, row.SlideIndex)
        {
            isFirst = index == _rows.FindIndex(item => item.PartIndex >= 0),
            isLast = index == _rows.FindLastIndex(item => item.PartIndex >= 0)
        });
    }

    private void Navigate(KeyEventArgs e)
    {
        if (_rows.Count == 0 || (e.Modifiers != Keys.None && e.KeyCode is not (Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown)))
            return;

        var target = e.KeyCode switch
        {
            Keys.Enter or Keys.Space => _view.FocusedRowHandle >= 0 ? _view.FocusedRowHandle : 0,
            Keys.Down when _activeSlide < _rows.Count - 1 => _activeSlide + 1,
            Keys.Up when _activeSlide > 0 => _activeSlide - 1,
            Keys.PageUp or Keys.Home => 0,
            Keys.PageDown or Keys.End => _rows.Count - 1,
            Keys.R or Keys.C => Part("Refrain", "Chorus", "Coro", "Estribillo"),
            Keys.P => Part("Pre-Chorus", "Prechorus", "Precoro"),
            Keys.B => Part("Bridge", "Puente"),
            Keys.D1 or Keys.D2 or Keys.D3 or Keys.D4 => Verse((int)e.KeyCode - (int)Keys.D0),
            _ => -1
        };

        if (target >= 0)
            Activate(target);
        else if (e.KeyCode is Keys.Up or Keys.Down)
            SwitchSong(e.KeyCode == Keys.Up ? -1 : 1);
        else
            return;

        e.Handled = e.SuppressKeyPress = true;
    }

    private int Part(params string[] captions) => _rows.FindIndex(row => row.PartIndex >= 0 && captions.Contains(row.Part, StringComparer.CurrentCultureIgnoreCase));
    private int Verse(int number) => Part($"Strophe {number}", $"Teil {number}", $"Verse {number}", $"Estrofa {number}", $"Parte {number}");

    private void SwitchSong(int direction)
    {
        if (direction < 0 && _previousSong != null && PreviousSongClicked != null)
        {
            _selectDirection = direction;
            PreviousSongClicked(this, new SongSwitchEventArgs(_previousSong));
        }
        else if (direction > 0 && _nextSong != null && NextSongClicked != null)
        {
            _selectDirection = direction;
            NextSongClicked(this, new SongSwitchEventArgs(_nextSong));
        }
    }

    private static void DisposeThumbnails(IEnumerable<SlideRow> rows)
    {
        foreach (var row in rows)
            row.Thumbnail?.Dispose();
    }

    private sealed record SlideRow(string Part, string Number, string Text, int PartIndex, int SlideIndex, IBackground Background, Image Thumbnail);
}

public class SlideClickEventArgs(Song song, int partNum, int slideNum) : EventArgs
{
    public Song Song { get; set; } = song;
    public int SlideNumber { get; set; } = slideNum;
    public int PartNumber { get; set; } = partNum;
    public bool isFirst { get; set; }
    public bool isLast { get; set; }
}

public class SlideImageClickEventArgs(IBackground background) : EventArgs
{
    public IBackground Background { get; set; } = background;
}

public class SongSwitchEventArgs(Song song) : EventArgs
{
    public Song Song { get; set; } = song;
}
