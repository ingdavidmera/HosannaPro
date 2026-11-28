/*
 *   HosannaPro
 *   The open source lyrics and image projection software for churches
 *
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.UserSkins;
using Presentador.Editor;
using Presentador.Forms;
using Presentador.Manager;
using Presentador.Persistence;
using Presentador.Persistence.Setlists;
using Presentador.Persistence.ZefaniaXML;
using Presentador.Properties;
using Presentador.Setlists;
using Serilog;

namespace Presentador
{
    internal static class Program
    {

        private static Serilog.ILogger log => Serilog.Log.ForContext(typeof(Program));

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        private static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            AppLogging.Initialize();
            Application.ThreadException += (_, eventArgs) =>
            {
                log.Error(eventArgs.Exception, "Error durante una acción de escritorio");
                ShowError("No se pudo completar la operación. Puedes consultar el registro desde Ayuda.");
            };
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            try
            {
                WindowsShell.SetTaskbarIdentity();
                Run(args);
            }
            catch (Exception error)
            {
                log.Fatal(error, "No se pudo iniciar o mantener abierta la aplicación");
                ShowError("Presentador se cerró debido a un error." + Environment.NewLine + error.Message);
                Environment.ExitCode = 1;
            }
            finally
            {
                log.Information("Presentador finalizó con código {Codigo}", Environment.ExitCode);
                Log.CloseAndFlush();
            }
        }

        private static void Run(string[] args)
        {
            var timer = Stopwatch.StartNew();

            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            var spanish = CultureInfo.GetCultureInfo("es-ES");
            CultureInfo.DefaultThreadCurrentUICulture = spanish;
            Thread.CurrentThread.CurrentUICulture = spanish;

            using var mutex = new Mutex(true, @"Global\Presentador.exe", out var firstInstance);
            if (!firstInstance)
            {
                var appTitle = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyProductAttribute>().Product;
                MessageBox.Show(StringResources.ProgramInstanceAlreadyRunning, appTitle, MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            log.Information("Presentador inició. Versión {Version}; runtime {Runtime}",
                Assembly.GetExecutingAssembly().GetName().Version, Environment.Version);
            IUserSettingsStore settingsStore = null;
            try
            {
                settingsStore = SettingsUtil.ConfigureSettingsStorage(Settings.Default);
                log.Information("Preferencias SQLite disponibles");
            }
            catch (Exception error)
            {
                log.Error(error, "No se pudo iniciar el almacenamiento SQLite de configuración.");
                Settings.Default.Reload();
                SettingsUtil.UpgradeUserSettings(Settings.Default);
                MessageBox.Show("No se pudo abrir la configuración SQLite. Presentador continuará con el perfil anterior." +
                    Environment.NewLine + error.Message, "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            SkinManager.EnableFormSkins();
            BonusSkins.Register();
            var savedSkin = Settings.Default.PresenterSkin;
            var skin = string.IsNullOrWhiteSpace(savedSkin) ? "WXI" : savedSkin;
            var palette = Settings.Default.PresenterSkinPalette;
            try
            {
                if (string.IsNullOrEmpty(palette))
                    UserLookAndFeel.Default.SetSkinStyle(skin);
                else
                    UserLookAndFeel.Default.SetSkinStyle(skin, palette);
            }
            catch (ArgumentException error)
            {
                log.Warning(error, "No se pudo restaurar el tema {Skin}", skin);
            }

            Presentador.Controls.WorkspaceStyle.FollowApplicationSkin();

            if (SettingsUtil.InitializeDataDirectory(Settings.Default, Environment.GetFolderPath(Environment.SpecialFolder.Personal)))
                Settings.Default.Save();

            var songFiles = new SongFiles();
            var songManager = new SongManager(SettingsUtil.GetSongDirPath(Settings.Default), songFiles, (message, error) => log.Error(error, "{Operacion}", message));
            ImageManager imgManager = new ImageManager(SettingsUtil.GetImageDirPath(Settings.Default), SettingsUtil.GetThumbDirPath(Settings.Default))
            {
                DefaultThumbSize = Settings.Default.ThumbSize,
                DefaultEmptyColor = Settings.Default.ProjectionBackColor
            };

            var bibleFiles = new ZefaniaBibleFiles(Path.Combine(AppContext.BaseDirectory, "Biblias"));
            var bibleManager = new BibleManager(SettingsUtil.GetBibleDirPath(Settings.Default), bibleFiles,
                (message, error) => log.Error(error, "{Operacion}", message));

            string setlistFile = null;
            string songFile = null;

            // Detect if program is called with a setlist file as argument
            if (args.Length == 1)
            {
                if (File.Exists((args[0])))
                {
                    if (SetlistFormats.Supports(args[0]))
                    {
                        setlistFile = args[0];
                    }
                    else
                    {
                        songFile = args[0];
                    }
                }
            }

            using var splash = Settings.Default.ShowLoadingScreen ? LoadingScreen.Begin() : null;
            Form mw;
            if (songFile != null)
            {
                mw = new SongEditor(Settings.Default, imgManager, songFiles, songFile);
            }
            else
            {
                mw = new MainWindow(songManager, imgManager, bibleManager, songFiles, new FileSetlistStore(), setlistFile,
                    settingsStore, prepareLibrariesOnStartup: true);
            }
            mw.Shown += (_, _) =>
            {
                splash?.Dispose();
                Application.Idle += LogFirstIdle;
            };
            mw.Disposed += (_, _) => Application.Idle -= LogFirstIdle;
            using (mw)
                Application.Run(mw);

            void LogFirstIdle(object sender, EventArgs e)
            {
                Application.Idle -= LogFirstIdle;
                log.Information("Interfaz de {Formulario} presentada en {Milisegundos} ms", mw.Name, timer.ElapsedMilliseconds);
            }
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            log.Fatal(e.ExceptionObject as Exception, "Error no controlado. Proceso en cierre: {Terminando}", e.IsTerminating);
            if (e.IsTerminating)
                Log.CloseAndFlush();
        }

        private static void ShowError(string message)
        {
            var directory = AppLogging.DirectoryPath;
            if (directory != null)
                message += Environment.NewLine + Environment.NewLine + "Registro: " + directory;

            MessageBox.Show(message, "Presentador", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
