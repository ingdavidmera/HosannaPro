/*
 *   PraiseBase Presenter
 *   The open source lyrics and image projection software for churches
 *
 *   http://praisebase.org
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

using Presentador.Properties;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Presentador.Projection
{
    internal sealed class ProjectionManager : IDisposable
    {
        private static ProjectionManager _instance;
        public static ProjectionManager Instance => _instance ?? (_instance = new ProjectionManager());

        private readonly List<ProjectionWindow> _windows = new List<ProjectionWindow>();
        private static Serilog.ILogger Log => Serilog.Log.ForContext<ProjectionManager>();
        private ScreenManager _screenManager;
        private ProjectionState _state;
        private ImageLayer _currentImage;
        private TextLayer _currentText;
        private Uri _currentWebsite;

        private enum ProjectionState
        {
            Disabled,
            Blackout,
            Active
        }

        public bool ChromaKeyingEnabled { get; set; }

        public class ProjectionChangedEventArgs : EventArgs
        {
            public Image Image { get; set; }
        }

        public event EventHandler<ProjectionChangedEventArgs> ProjectionChanged;

        private ProjectionManager()
        {
            InitializeWindows();
        }

        public void MonitorScreens(Control owner)
        {
            _screenManager?.Dispose();
            _screenManager = new ScreenManager(owner);
            _screenManager.ScreensChanged += (sender, args) => InitializeWindows();
            InitializeWindows();
        }

        public bool InitializeWindows()
        {
            Screen[] screens;
            try
            {
                screens = ScreenManager.GetProjectionScreens();
            }
            catch (Exception error)
            {
                Log.Error(error, "No se pudieron detectar las pantallas de proyección");
                return false;
            }
            var existingWindows = _windows.ToDictionary(window => window.DeviceName, StringComparer.OrdinalIgnoreCase);
            _windows.Clear();
            bool changed = false;

            foreach (var screen in screens)
            {
                ProjectionWindow created = null;
                try
                {
                    if (existingWindows.TryGetValue(screen.DeviceName, out var window))
                    {
                        changed |= window.AssignToScreen(screen);
                        existingWindows.Remove(screen.DeviceName);
                    }
                    else
                    {
                        created = new ProjectionWindow(screen) { BackColor = Settings.Default.ProjectionBackColor };
                        window = created;
                        window.SetBlackout(_state == ProjectionState.Blackout, false);
                        changed = true;
                    }
                    _windows.Add(window);
                }
                catch (Exception error)
                {
                    Log.Error(error, "No se pudo preparar la pantalla {Pantalla}", screen.DeviceName);
                    if (created != null)
                        RunOnScreen(created, "liberar pantalla", item => item.Dispose());
                }
            }

            foreach (var window in existingWindows.Values)
            {
                RunOnScreen(window, "liberar pantalla", item => item.Dispose());
                changed = true;
            }

            if (changed)
            {
                ForEachScreen("actualizar el monitor conectado", window =>
                {
                    RenderLayers(window, 0);
                    if (_currentWebsite != null && !window.IsShowingWebsite)
                    {
                        window.ShowWebsite(_currentWebsite);
                    }
                    if (_state != ProjectionState.Disabled && !window.Visible)
                    {
                        window.Show();
                    }
                });
                Log.Information("Pantallas de proyección actualizadas: {Pantallas}", _windows.Count);
                UpdatePreview();
            }
            return screens.Any(screen => !screen.Primary);
        }

        public void HideProjectionWindow()
        {
            ForEachScreen("ocultar proyección", window => window.Hide());
            _state = ProjectionState.Disabled;
            Log.Information("Proyección oculta");
        }

        public void ShowBlackout()
        {
            ShowWindows(ProjectionState.Blackout);
        }

        public void ShowProjectionWindow()
        {
            ShowWindows(ProjectionState.Active);
        }

        private void ShowWindows(ProjectionState state)
        {
            if (_state == state)
            {
                return;
            }

            ForEachScreen("mostrar proyección", window =>
            {
                window.SetBlackout(state == ProjectionState.Blackout, window.Visible);
                if (!window.Visible)
                {
                    window.Show();
                }
            });
            _state = state;
            Log.Information("Estado de proyección {Estado} en {Pantallas} pantallas", state, _windows.Count);
        }

        public void DisplayImage(ImageLayer layer)
        {
            DisplayImage(layer, Settings.Default.ProjectionFadeTime);
        }

        public void DisplayImage(ImageLayer layer, int fadeTime)
        {
            var previousImage = _currentImage?.Image;
            _currentImage = layer;
            if (previousImage != layer?.Image)
            {
                previousImage?.Dispose();
            }

            ForEachScreen("presentar fondo", window => RenderImage(window, fadeTime));
            UpdatePreview();
        }

        public void DisplayText(TextLayer layer)
        {
            DisplayText(layer, Settings.Default.ProjectionFadeTime);
        }

        public void DisplayText(TextLayer layer, int fadeTime)
        {
            _currentText = layer;
            HideWebsiteOnAllScreens();
            ForEachScreen("presentar texto", window => RenderText(window, fadeTime));
            UpdatePreview();
        }

        public void HideImage()
        {
            HideImage(Settings.Default.ProjectionFadeTime);
        }

        public void HideImage(int fadeTime)
        {
            _currentImage?.Image?.Dispose();
            _currentImage = null;
            ForEachScreen("ocultar fondo", window => window.HideImage(fadeTime));
            UpdatePreview();
        }

        public void HideText()
        {
            HideText(Settings.Default.ProjectionFadeTime);
        }

        public void HideText(int fadeTime)
        {
            _currentText = null;
            HideWebsiteOnAllScreens();
            ForEachScreen("ocultar texto", window => window.HideText(fadeTime));
            UpdatePreview();
        }

        public void DisplayWebsite(Uri uri)
        {
            _currentWebsite = uri;
            ForEachScreen("presentar video web", window => window.ShowWebsite(uri));
            UpdatePreview();
        }

        public void HideWebsite()
        {
            HideWebsiteOnAllScreens();
            UpdatePreview();
        }

        private void HideWebsiteOnAllScreens()
        {
            if (_currentWebsite == null)
            {
                return;
            }

            _currentWebsite = null;
            ForEachScreen("ocultar video web", window => window.HideWebsite());
        }

        public void RedrawLayers()
        {
            ForEachScreen("redibujar proyección", window => RenderLayers(window, 0));
            UpdatePreview();
        }

        private void RenderLayers(ProjectionWindow window, int fadeTime)
        {
            RenderImage(window, fadeTime);
            RenderText(window, fadeTime);
        }

        private void RenderImage(ProjectionWindow window, int fadeTime)
        {
            var layer = ChromaKeyingEnabled && _currentImage != null
                ? new ImageLayer(Settings.Default.ChromaKeyingColor)
                : _currentImage;

            if (layer == null)
            {
                window.HideImage(fadeTime);
                return;
            }

            layer.ImageFit = Settings.Default.ProjectionBackgroundImageFit;
            window.DisplayImage(Render(layer, window.ClientSize), fadeTime);
        }

        private void RenderText(ProjectionWindow window, int fadeTime)
        {
            if (_currentText == null)
            {
                window.HideText(fadeTime);
                return;
            }

            window.DisplayText(Render(_currentText, window.ClientSize), fadeTime);
        }

        private static Bitmap Render(BaseLayer layer, Size size)
        {
            var bitmap = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try
            {
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    layer.WriteOut(graphics);
                }
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        private void UpdatePreview()
        {
            var changed = ProjectionChanged;
            if (changed == null)
                return;

            try
            {
                changed(this, new ProjectionChangedEventArgs { Image = _windows.FirstOrDefault()?.GetPreviewImage() });
            }
            catch (Exception error)
            {
                Log.Warning(error, "No se pudo actualizar la vista previa de proyección");
            }
        }

        private void ForEachScreen(string operation, Action<ProjectionWindow> action)
        {
            foreach (var window in _windows)
                RunOnScreen(window, operation, action);
        }

        private static void RunOnScreen(ProjectionWindow window, string operation, Action<ProjectionWindow> action)
        {
            try
            {
                action(window);
            }
            catch (Exception error)
            {
                Log.Error(error, "No se pudo {Operacion} en {Pantalla}", operation, window.DeviceName);
            }
        }

        public void Dispose()
        {
            _screenManager?.Dispose();
            ForEachScreen("liberar proyección", window => window.Dispose());
            _windows.Clear();
            _currentImage?.Image?.Dispose();
            ProjectionChanged = null;
            _instance = null;
        }
    }
}
