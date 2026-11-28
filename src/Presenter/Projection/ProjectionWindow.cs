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
using System.Drawing;
using System.Windows.Forms;
using Presentador.Properties;

namespace Presentador.Projection
{
    public partial class ProjectionWindow : DevExpress.XtraEditors.XtraForm
    {
        private Bitmap _previewImage;
        private Bitmap _previewText;
        private ProjectionControl Control => (ProjectionControl)projectionControlHost?.Child;

        internal string DeviceName { get; private set; }
        internal bool IsShowingWebsite => Control.IsShowingWebsite;
        protected override bool ShowWithoutActivation => true;

        public ProjectionWindow(Screen screen)
        {
            InitializeComponent();
            projectionControlHost.Child = new ProjectionControl();
            AssignToScreen(screen);
        }

        internal bool AssignToScreen(Screen screen)
        {
            DeviceName = screen.DeviceName;
            if (Bounds == screen.Bounds)
            {
                return false;
            }
            Bounds = screen.Bounds;
            return true;
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            e.Cancel = true;
            base.OnDpiChanged(e);
        }

        public void SetBlackout(bool enable, bool animate)
        {
            Control.BlackOut(enable, animate ? Settings.Default.ProjectionFadeTime : 0);
        }

        public void DisplayImage(Bitmap bitmap, int fadeTime, ProjectionTransition? transition = null)
        {
            ReplaceFrame(ref _previewImage, bitmap, frame =>
                Control.SetProjectionImage(frame, fadeTime, transition ?? Settings.Default.ProjectionTransition));
        }

        public void HideImage(int fadeTime)
        {
            DisplayImage(null, fadeTime);
        }

        public void DisplayText(Bitmap bitmap, int fadeTime)
        {
            ReplaceFrame(ref _previewText, bitmap, frame => Control.SetProjectionText(frame, fadeTime, Settings.Default.ProjectionTransition));
        }

        public void HideText(int fadeTime)
        {
            DisplayText(null, fadeTime);
        }

        private static void ReplaceFrame(ref Bitmap previous, Bitmap next, Action<Bitmap> display)
        {
            try
            {
                display(next);
            }
            catch
            {
                next?.Dispose();
                throw;
            }

            previous?.Dispose();
            previous = next;
        }

        public void ShowWebsite(Uri uri)
        {
            Control.ShowWebsite(uri);
        }

        public void HideWebsite()
        {
            Control.HideWebsite();
        }

        public Image GetPreviewImage()
        {
            const int maxPreviewWidth = 640;
            const int maxPreviewHeight = 480;
            var scale = Math.Min(1d, Math.Min((double)maxPreviewWidth / ClientSize.Width,
                (double)maxPreviewHeight / ClientSize.Height));
            var frame = new Bitmap(Math.Max(1, (int)Math.Round(ClientSize.Width * scale)),
                Math.Max(1, (int)Math.Round(ClientSize.Height * scale)));

            using (var graphics = Graphics.FromImage(frame))
            {
                graphics.Clear(BackColor);
                if (!IsShowingWebsite)
                {
                    var bounds = new Rectangle(Point.Empty, frame.Size);
                    if (_previewImage != null)
                    {
                        Util.ImageUtils.DrawResampled(graphics, _previewImage, bounds);
                    }
                    if (_previewText != null)
                    {
                        Util.ImageUtils.DrawResampled(graphics, _previewText, bounds);
                    }
                }
            }
            return frame;
        }

        private void DisposeProjection()
        {
            Control?.Dispose();
            if (projectionControlHost != null)
            {
                projectionControlHost.Child = null;
            }
            _previewImage?.Dispose();
            _previewImage = null;
            _previewText?.Dispose();
            _previewText = null;
        }
    }
}
