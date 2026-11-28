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
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Presentador.Properties;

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
        private BaseLayer _currentText;
        private Uri _currentWebsite;
        private object _timedTextOwner;
        private ImageLayer _timedTextBackground;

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
        internal event EventHandler ForegroundOwnerChanged;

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

        public void DisplayImage(ImageLayer layer, int fadeTime) => DisplayImage(layer, fadeTime, null);

        internal void DisplayImage(ImageLayer layer, int fadeTime, ProjectionTransition? transition)
        {
            var previousImage = _currentImage?.Image;
            _currentImage = layer;
            if (previousImage != layer?.Image)
            {
                previousImage?.Dispose();
            }

            ForEachScreen("presentar fondo", window =>
                RenderImage(window, fadeTime, transition ?? (IsShowingBible ? ProjectionTransition.Fade : null)));
            UpdatePreview();
        }

        public void DisplayText(TextLayer layer)
        {
            DisplayText(layer, Settings.Default.ProjectionFadeTime);
        }

        public void DisplayText(TextLayer layer, int fadeTime) => DisplayTextCore(layer, fadeTime, null);

        private readonly object _bibleForeground = new();
        private readonly object _songForeground = new();

        internal bool IsShowingBible => ReferenceEquals(_timedTextOwner, _bibleForeground);
        internal bool IsShowingSong => ReferenceEquals(_timedTextOwner, _songForeground);

        internal void DisplayBibleText(TextLayer layer) =>
            DisplayTextCore(layer, Settings.Default.ProjectionFadeTime, _bibleForeground);

        internal void DisplaySongText(TextLayer layer) =>
            DisplayTextCore(layer, Settings.Default.ProjectionFadeTime, _songForeground);

        internal bool OwnsTimedText(object owner) => ReferenceEquals(_timedTextOwner, owner);

        internal void DisplayTimedText(object owner, BaseLayer layer, ImageLayer background = null) =>
            DisplayTextCore(layer, 0, owner, background);

        internal void ReleaseTimedText(object owner)
        {
            if (OwnsTimedText(owner))
                DisplayTextCore(null, 0, null);
        }

        private void DisplayTextCore(BaseLayer layer, int fadeTime, object owner, ImageLayer background = null)
        {
            _currentText = layer;
            HideWebsiteOnAllScreens();
            UpdateTimedTextBackground(background);
            ForEachScreen("presentar texto", window => RenderText(window, fadeTime));
            SetForegroundOwner(owner);
            UpdatePreview();
        }

        private void UpdateTimedTextBackground(ImageLayer background)
        {
            if (ReferenceEquals(_timedTextBackground, background))
                return;

            _timedTextBackground = background;
            ForEachScreen("actualizar fondo de subtítulos", window => RenderImage(window, 0));
        }

        private void SetForegroundOwner(object owner)
        {
            if (ReferenceEquals(_timedTextOwner, owner))
                return;

            _timedTextOwner = owner;
            ForegroundOwnerChanged?.Invoke(this, EventArgs.Empty);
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
            DisplayTextCore(null, fadeTime, null);
        }

        public void DisplayWebsite(Uri uri)
        {
            if (_timedTextOwner != null && !IsShowingSong && !IsShowingBible)
            {
                _currentText = null;
                UpdateTimedTextBackground(null);
                ForEachScreen("ocultar texto sincronizado", window => window.HideText(0));
                SetForegroundOwner(null);
            }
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

        private void RenderImage(ProjectionWindow window, int fadeTime, ProjectionTransition? transition = null)
        {
            var selected = _timedTextBackground ?? _currentImage;
            var layer = ChromaKeyingEnabled && selected != null
                ? new ImageLayer(Settings.Default.ChromaKeyingColor)
                : selected;

            if (layer == null)
            {
                window.HideImage(fadeTime);
                return;
            }

            if (!ChromaKeyingEnabled && _timedTextBackground == null)
            {
                layer.ImageFit = Settings.Default.ProjectionBackgroundImageFit;
                layer.Effect = Settings.Default.ProjectionBackgroundEffect;
            }
            window.DisplayImage(Render(layer, window.ClientSize), fadeTime, transition);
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
            ForegroundOwnerChanged = null;
            _instance = null;
        }
    }
}
