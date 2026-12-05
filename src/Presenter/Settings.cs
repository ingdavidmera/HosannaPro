namespace Presentador.Properties
{


    // Diese Klasse ermöglicht die Behandlung bestimmter Ereignisse der Einstellungsklasse:
    //  Das SettingChanging-Ereignis wird ausgelöst, bevor der Wert einer Einstellung geändert wird.
    //  Das PropertyChanged-Ereignis wird ausgelöst, nachdem der Wert einer Einstellung geändert wurde.
    //  Das SettingsLoaded-Ereignis wird ausgelöst, nachdem die Einstellungswerte geladen wurden.
    //  Das SettingsSaving-Ereignis wird ausgelöst, bevor die Einstellungswerte gespeichert werden.
    public sealed partial class Settings
    {
        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("Automatic")]
        public Projection.ProjectionScreenMode ProjectionScreenMode
        {
            get => (Projection.ProjectionScreenMode)this[nameof(ProjectionScreenMode)];
            set => this[nameof(ProjectionScreenMode)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("")]
        public string ProjectionScreenDevices
        {
            get => (string)this[nameof(ProjectionScreenDevices)];
            set => this[nameof(ProjectionScreenDevices)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.SettingsSerializeAs(System.Configuration.SettingsSerializeAs.Xml)]
        public string[] SongFavorites
        {
            get => (string[])this[nameof(SongFavorites)];
            set => this[nameof(SongFavorites)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("Center")]
        public Projection.CaptionAlignment CaptionHorizontal
        {
            get => (Projection.CaptionAlignment)this[nameof(CaptionHorizontal)];
            set => this[nameof(CaptionHorizontal)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("Bottom")]
        public Model.VerticalOrientation CaptionVertical
        {
            get => (Model.VerticalOrientation)this[nameof(CaptionVertical)];
            set => this[nameof(CaptionVertical)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("5")]
        public int CaptionFontPercent
        {
            get => (int)this[nameof(CaptionFontPercent)];
            set => this[nameof(CaptionFontPercent)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("8")]
        public int CaptionMarginPercent
        {
            get => (int)this[nameof(CaptionMarginPercent)];
            set => this[nameof(CaptionMarginPercent)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("FullWidth")]
        public Projection.CaptionLayout CaptionLayout
        {
            get => (Projection.CaptionLayout)this[nameof(CaptionLayout)];
            set => this[nameof(CaptionLayout)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("40")]
        public int CaptionColumnWidthPercent
        {
            get => (int)this[nameof(CaptionColumnWidthPercent)];
            set => this[nameof(CaptionColumnWidthPercent)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("")]
        public string CaptionAppearanceProfile
        {
            get => (string)this[nameof(CaptionAppearanceProfile)];
            set => this[nameof(CaptionAppearanceProfile)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("true")]
        public bool PreferAccurateAudio
        {
            get => (bool)this[nameof(PreferAccurateAudio)];
            set => this[nameof(PreferAccurateAudio)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("auto")]
        public string AudioRecognitionLanguage
        {
            get => (string)this[nameof(AudioRecognitionLanguage)];
            set => this[nameof(AudioRecognitionLanguage)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("Original")]
        public Projection.ProjectionBackgroundEffect ProjectionBackgroundEffect
        {
            get => (Projection.ProjectionBackgroundEffect)this[nameof(ProjectionBackgroundEffect)];
            set => this[nameof(ProjectionBackgroundEffect)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("")]
        public string PresenterSkin
        {
            get => (string)this[nameof(PresenterSkin)];
            set => this[nameof(PresenterSkin)] = value;
        }

        [System.Configuration.UserScopedSetting]
        [System.Configuration.DefaultSettingValue("")]
        public string PresenterSkinPalette
        {
            get => (string)this[nameof(PresenterSkinPalette)];
            set => this[nameof(PresenterSkinPalette)] = value;
        }

        public Settings()
        {
            // // Heben Sie die Auskommentierung der unten angezeigten Zeilen auf, um Ereignishandler zum Speichern und Ändern von Einstellungen hinzuzufügen:
            //
            // this.SettingChanging += this.SettingChangingEventHandler;
            //
            // this.SettingsSaving += this.SettingsSavingEventHandler;
            //
        }

        private void SettingChangingEventHandler(object sender, System.Configuration.SettingChangingEventArgs e)
        {
            // Fügen Sie hier Code zum Behandeln des SettingChangingEvent-Ereignisses hinzu.
        }

        private void SettingsSavingEventHandler(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Fügen Sie hier Code zum Behandeln des SettingsSaving-Ereignisses hinzu.
        }
    }
}
