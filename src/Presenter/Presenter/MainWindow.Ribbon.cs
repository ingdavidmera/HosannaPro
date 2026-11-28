using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using Presentador.Controls;
using Presentador.Properties;

namespace Presentador;

public partial class MainWindow
{
    private readonly Dictionary<BarItem, WorkspaceIcon> _ribbonGlyphs = new();

    private void InitializeRibbon()
    {
        presenterRibbon.SendToBack();

        var projection = new RibbonPageGroup("Proyección");
        AddRibbonCommand(projection, toolStripButtonProjectionOn, "Proyectar", Keys.F8);
        AddRibbonCommand(projection, toolStripButtonProjectionOff, "Ocultar", Keys.F6);
        AddRibbonCommand(projection, toolStripButtonBlackout, "Pantalla negra", Keys.F7);

        var setlists = new RibbonPageGroup("Lista de canciones");
        AddRibbonCommands(setlists, ((ToolStripMenuItem)_newSetlistMenuItem.OwnerItem).DropDownItems);

        var songs = new RibbonPageGroup("Canciones");
        AddRibbonCommand(songs, liedSuchenToolStripMenuItem, icon: WorkspaceIcon.Search);
        AddRibbonCommand(songs, toolStripButton5, "Editor", Keys.F3);
        AddRibbonCommand(songs, toolStripButton1, shortcut: Keys.F4);
        AddRibbonCommand(songs, toolStripButtonToggleTranslationText, "Alternar traducción");
        AddRibbonCommand(songs, toolStripButtonQA, "Control de calidad");
        AddRibbonButton(songs, "musicianView", "Vista de músicos", WorkspaceIcon.Audio, ShowMusicianView);
        homeRibbonPage.Groups.AddRange([projection, songs, setlists]);

        var library = new RibbonPageGroup("Biblioteca");
        AddRibbonCommands(library, dateiToolStripMenuItem.DropDownItems, _newSetlistMenuItem.OwnerItem,
            liedSuchenToolStripMenuItem, beendenToolStripMenuItem);
        var import = new RibbonPageGroup("Importación");
        AddRibbonCommand(import, importSongTextToolStripMenuItem, "Importar texto", icon: WorkspaceIcon.Import);
        AddRibbonButton(import, "downloadOnlineBible", "Descargar Biblias…", WorkspaceIcon.Globe, ShowBibleDownloads);
        AddRibbonCommand(import, importToolStripMenuItem, "Más opciones de importación", icon: WorkspaceIcon.Folder);
        libraryRibbonPage.Groups.AddRange([library, import]);

        InitializeTimedText();

        var displays = new RibbonPageGroup("Pantallas y capas");
        AddRibbonButton(displays, "chooseProjectionScreens", "Elegir pantallas…", WorkspaceIcon.Monitor, ChooseProjectionScreens);
        AddRibbonCommand(displays, toolStripButtonDisplaySettings, "Pantallas de Windows");
        AddRibbonCommand(displays, toolStripButtonChromaKeying, "Croma");
        AddRibbonCommands(displays, präsentationToolStripMenuItem.DropDownItems);
        AddRibbonCommands(displays, ansichtToolStripMenuItem.DropDownItems);

        var settings = new RibbonPageGroup("Preferencias y datos");
        AddRibbonCommand(settings, toolStripButton4, "Ajustes");
        AddRibbonCommand(settings, toolStripButtonDataFolder, "Carpeta de datos");
        AddDirectoryShortcut("sermonDirectory", "Sermons", () => SettingsUtil.GetSermonDirPath(Settings.Default));
        AddDirectoryShortcut("subtitleDirectory", "Subtitles", () => SettingsUtil.GetSubtitleDirPath(Settings.Default));
        AddRibbonCommands(settings, einstellungenToolStripMenuItem.DropDownItems);

        var appearance = new RibbonPageGroup("Apariencia");
        var skins = new SkinDropDownButtonItem { Name = "skinSelector", RibbonStyle = RibbonItemStyles.Large };
        var palettes = new SkinPaletteDropDownButtonItem { Name = "skinPaletteSelector", RibbonStyle = RibbonItemStyles.Large };
        SetRibbonIcon(skins, WorkspaceIcon.Image);
        SetRibbonIcon(palettes, WorkspaceIcon.ColorFilter);
        AddRibbonItem(appearance, skins);
        AddRibbonItem(appearance, palettes);
        settingsRibbonPage.Groups.AddRange([displays, settings, appearance]);
        void InitializeThemeSelectors(object sender, EventArgs args)
        {
            if (presenterRibbon.SelectedPage != settingsRibbonPage)
                return;
            presenterRibbon.SelectedPageChanged -= InitializeThemeSelectors;
            skins.Initialize();
            palettes.Initialize();
        }
        presenterRibbon.SelectedPageChanged += InitializeThemeSelectors;
        InitializeThemeSelectors(null, EventArgs.Empty);

        var help = new RibbonPageGroup("Recursos y diagnóstico");
        AddRibbonCommand(help, toolStripMenuItem2, "Guía de uso", icon: WorkspaceIcon.Document);
        AddRibbonButton(help, "openHosannaProReleases", "Versiones de HosannaPro", WorkspaceIcon.Globe,
            () => WindowsShell.Open(Settings.Default.Weburl.TrimEnd('/') + "/releases"));
        AddRibbonCommands(help, toolStripMenuItem1.DropDownItems, toolStripMenuItem2);
        AddRibbonCommand(help, beendenToolStripMenuItem);
        helpRibbonPage.Groups.Add(help);

        void UpdateThemeLabels()
        {
            var activeSkin = UserLookAndFeel.Default.ActiveSkinName;
            var activePalette = UserLookAndFeel.Default.ActiveSvgPaletteName;
            skins.Caption = $"Tema · {activeSkin}";
            palettes.Caption = string.IsNullOrWhiteSpace(activePalette) ? "Paleta predeterminada" : $"Paleta · {activePalette}";
            skins.Hint = $"Tema activo: {activeSkin}";
            palettes.Hint = palettes.Caption;
        }
        void RefreshRibbonSkin(object sender, EventArgs args)
        {
            WorkspaceStyle.UpdatePalette();
            foreach (var (item, icon) in _ribbonGlyphs)
                ApplyRibbonIcon(item, icon);
            UpdateThemeLabels();
        }
        UserLookAndFeel.Default.StyleChanged += RefreshRibbonSkin;
        Disposed += (_, _) => UserLookAndFeel.Default.StyleChanged -= RefreshRibbonSkin;
        UpdateThemeLabels();
    }

    private void AddDirectoryShortcut(string name, string caption, Func<string> directory)
    {
        var shortcut = new ToolStripMenuItem(caption) { Name = name };
        shortcut.Click += (_, _) =>
        {
            try
            {
                WindowsShell.Open(directory());
            }
            catch (Exception error)
            {
                log.Warning(error, "No se pudo abrir el directorio {Directorio}", caption);
                DevExpress.XtraEditors.XtraMessageBox.Show(this, "No se pudo abrir el directorio.", caption,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        datenverzeichnisÖffnenToolStripMenuItem.DropDownItems.Add(shortcut);
    }

    private BarButtonItem AddRibbonButton(RibbonPageGroup group, string name, string caption, WorkspaceIcon icon,
        System.Action action, RibbonItemStyles style = RibbonItemStyles.Default)
    {
        var button = new BarButtonItem { Name = name, Caption = caption, RibbonStyle = style };
        SetRibbonIcon(button, icon);
        button.ItemClick += (_, _) => action();
        AddRibbonItem(group, button);
        return button;
    }

    private void AddRibbonItem(RibbonPageGroup group, BarItem item)
    {
        Ribbon.Items.Add(item);
        group.ItemLinks.Add(item);
    }

    private void AddRibbonCommands(RibbonPageGroup group, ToolStripItemCollection commands, params ToolStripItem[] excluded)
    {
        foreach (ToolStripItem command in commands)
        {
            if (command is not ToolStripSeparator && System.Array.IndexOf(excluded, command) < 0)
                AddRibbonCommand(group, command);
        }
    }

    private void AddRibbonCommand(RibbonPageGroup group, ToolStripItem command, string caption = null,
        Keys shortcut = Keys.None, WorkspaceIcon? icon = null)
    {
        group.ItemLinks.Add(CreateRibbonCommand(command, caption, shortcut, icon));
    }

    private BarItem CreateRibbonCommand(ToolStripItem command, string caption = null,
        Keys shortcut = Keys.None, WorkspaceIcon? icon = null)
    {
        BarItem item;
        if (command is ToolStripDropDownItem { HasDropDownItems: true } dropDown)
        {
            var menu = new BarSubItem();
            bool beginGroup = false;
            foreach (ToolStripItem child in dropDown.DropDownItems)
            {
                if (child is ToolStripSeparator)
                    beginGroup = true;
                else
                {
                    menu.ItemLinks.Add(CreateRibbonCommand(child), beginGroup);
                    beginGroup = false;
                }
            }
            item = menu;
        }
        else
        {
            var checkable = command is ToolStripMenuItem { CheckOnClick: true } or ToolStripMenuItem { Checked: true }
                || command is ToolStripMenuItem { Tag: System.Enum }
                || command == vordergrundToolStripMenuItem || command == hintergrundToolStripMenuItem
                || command == toolStripButtonProjectionOn || command == toolStripButtonProjectionOff
                || command == toolStripButtonBlackout || command == toolStripButtonChromaKeying
                || command == toolStripButtonToggleTranslationText;
            item = checkable ? new BarCheckItem() : new BarButtonItem();
            item.ItemClick += (_, _) => command.PerformClick();
        }

        item.Name = string.IsNullOrEmpty(command.Name) ? "command" + Ribbon.Items.Count : command.Name;
        item.Caption = caption ?? command.Text;
        item.Hint = command.ToolTipText;
        SetRibbonIcon(item, icon ?? GetCommandIcon(command));
        item.ItemShortcut = new BarShortcut(shortcut != Keys.None ? shortcut : (command as ToolStripMenuItem)?.ShortcutKeys ?? Keys.None);
        Ribbon.Items.Add(item);

        void SyncState()
        {
            item.Enabled = command.Enabled;
            item.Visibility = command.Available ? BarItemVisibility.Always : BarItemVisibility.Never;
            if (item is BarCheckItem check)
                check.Checked = command is ToolStripMenuItem menu ? menu.Checked : ((ToolStripButton)command).Checked;
        }

        command.EnabledChanged += (_, _) => SyncState();
        command.AvailableChanged += (_, _) => SyncState();
        if (item is BarCheckItem)
        {
            if (command is ToolStripMenuItem checkMenu)
                checkMenu.CheckedChanged += (_, _) => SyncState();
            else if (command is ToolStripButton checkButton)
                checkButton.CheckedChanged += (_, _) => SyncState();
        }
        item.ItemClick += (_, _) => SyncState();
        SyncState();
        return item;
    }

    private void SetRibbonIcon(BarItem item, WorkspaceIcon icon)
    {
        if (_ribbonGlyphs.TryGetValue(item, out var previous) && previous == icon)
            return;
        _ribbonGlyphs[item] = icon;
        ApplyRibbonIcon(item, icon);
    }

    private static void ApplyRibbonIcon(BarItem item, WorkspaceIcon icon)
    {
        var dark = WorkspaceStyle.Canvas.GetBrightness() < .48f;
        var color = icon switch
        {
            WorkspaceIcon.Play or WorkspaceIcon.Check or WorkspaceIcon.Add => dark ? Color.PaleGreen : Color.SeaGreen,
            WorkspaceIcon.Stop or WorkspaceIcon.Close or WorkspaceIcon.Delete => dark ? Color.LightSalmon : Color.Firebrick,
            WorkspaceIcon.Folder or WorkspaceIcon.Clock or WorkspaceIcon.Alert => dark ? Color.Khaki : Color.SaddleBrown,
            WorkspaceIcon.Edit or WorkspaceIcon.Audio or WorkspaceIcon.ColorFilter or WorkspaceIcon.Translation =>
                dark ? Color.Plum : Color.DarkMagenta,
            _ => dark ? Color.SkyBlue : Color.SteelBlue
        };
        color = WorkspaceStyle.RibbonGlyphColor(color);
        item.ImageOptions.AllowGlyphSkinning = DefaultBoolean.False;
        item.ImageOptions.Image = WorkspaceIcons.Get(icon, color, 16);
        item.ImageOptions.LargeImage = WorkspaceIcons.Get(icon, color, 32);
    }

    private static WorkspaceIcon GetCommandIcon(ToolStripItem command)
    {
        if (command.Tag is Projection.ProjectionTransition transition)
            return transition switch
            {
                Projection.ProjectionTransition.Cut => WorkspaceIcon.Stop,
                Projection.ProjectionTransition.Slide => WorkspaceIcon.Up,
                Projection.ProjectionTransition.SlideHorizontal or Projection.ProjectionTransition.Wipe => WorkspaceIcon.Next,
                Projection.ProjectionTransition.Zoom or Projection.ProjectionTransition.Focus => WorkspaceIcon.Search,
                _ => WorkspaceIcon.Image
            };
        if (command.Tag is Projection.ProjectionBackgroundEffect effect)
            return effect switch
            {
                Projection.ProjectionBackgroundEffect.Dim => WorkspaceIcon.Blackout,
                Projection.ProjectionBackgroundEffect.Grayscale => WorkspaceIcon.ColorFilter,
                _ => WorkspaceIcon.Image
            };

        return command.Name switch
        {
            "toolStripButtonProjectionOn" => WorkspaceIcon.Play,
            "toolStripButtonProjectionOff" => WorkspaceIcon.Stop,
            "toolStripButtonBlackout" => WorkspaceIcon.Blackout,
            "toolStripButton5" => WorkspaceIcon.Edit,
            "toolStripButton1" => WorkspaceIcon.Search,
            "toolStripButton4" => WorkspaceIcon.Settings,
            "toolStripButtonDisplaySettings" => WorkspaceIcon.Monitor,
            "toolStripButtonChromaKeying" => WorkspaceIcon.ColorFilter,
            "toolStripButtonToggleTranslationText" => WorkspaceIcon.Translation,
            "toolStripButtonQA" or "libraryMaintenanceMenuItem" => WorkspaceIcon.Check,
            "toolStripButtonDataFolder" or "sermonDirectory" or "subtitleDirectory" => WorkspaceIcon.Folder,
            "newSetlist" or "newSongMenuItem" => WorkspaceIcon.Add,
            "openSetlist" or "datenverzeichnisÖffnenToolStripMenuItem" or "datenverzeichnisToolStripMenuItem1"
                or "liederToolStripMenuItem1" or "setlistenToolStripMenuItem1" => WorkspaceIcon.Folder,
            "saveSetlist" or "saveSetlistAs" or "backupConfigurationMenuItem" => WorkspaceIcon.Save,
            "toolStripMenuItemSongStatistics" => WorkspaceIcon.Chart,
            "toolStripMenuItemMetadataEditor" or "openSongEditorToolStripMenuItem" => WorkspaceIcon.Edit,
            "importSongFileToolStripMenuItem" or "importSongTextToolStripMenuItem" or "importPraiseBoxDatabaseToolStripMenuItem"
                or "importWorshipSystemDatabaseToolStripMenuItem" or "importBibleToolStripMenuItem" => WorkspaceIcon.Import,
            "projectionTransitionMenu" => WorkspaceIcon.Play,
            "projectionBackgroundEffectMenu" => WorkspaceIcon.ColorFilter,
            "bilderToolStripMenuItem1" or "importImageToolStripMenuItem" or "miniaturbilderPrüfenToolStripMenuItem" => WorkspaceIcon.Image,
            "vordergrundToolStripMenuItem" or "hintergrundToolStripMenuItem" or "bildschirmeSuchenToolStripMenuItem" => WorkspaceIcon.Monitor,
            "liederlisteNeuLadenToolStripMenuItem" or "bilderlisteNeuLadenToolStripMenuItem" => WorkspaceIcon.Search,
            "toolStripMenuItem2" or "infoToolStripMenuItem" => WorkspaceIcon.Info,
            "fehlerMeldenToolStripMenuItem" => WorkspaceIcon.Alert,
            "webToolStripMenuItem" or "reinaValeraOnlineMenuItem" => WorkspaceIcon.Globe,
            "beendenToolStripMenuItem" => WorkspaceIcon.Close,
            _ => WorkspaceIcon.Document
        };
    }

    private static void RememberAppearance(Settings settings)
    {
        settings.PresenterSkin = UserLookAndFeel.Default.ActiveSkinName;
        settings.PresenterSkinPalette = UserLookAndFeel.Default.ActiveSvgPaletteName ?? string.Empty;
    }
}
