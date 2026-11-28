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
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace Presentador.Projection
{
    public partial class ProjectionControl : UserControl
    {
        private bool _blackout;
        internal bool IsShowingWebsite { get; private set; }

        public ProjectionControl()
        {
            InitializeComponent();
        }

        private static BitmapSource LoadBitmap(System.Drawing.Bitmap bitmap)
        {
            if (bitmap == null)
            {
                return null;
            }

            var bounds = new System.Drawing.Rectangle(System.Drawing.Point.Empty, bitmap.Size);
            var bits = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try
            {
                var source = BitmapSource.Create(bitmap.Width, bitmap.Height, 96, 96, PixelFormats.Pbgra32,
                    null, bits.Scan0, bits.Stride * bitmap.Height, bits.Stride);
                source.Freeze();
                return source;
            }
            finally
            {
                bitmap.UnlockBits(bits);
            }
        }

        public void SetProjectionImage(System.Drawing.Bitmap bitmap, int fadeTime, ProjectionTransition transition = ProjectionTransition.Fade)
        {
            SetLayer(projectionImage, projectionImageBack, LoadBitmap(bitmap), fadeTime, transition, opaqueUnderlay: true);
        }

        public void SetProjectionText(System.Drawing.Bitmap bitmap, int fadeTime, ProjectionTransition transition = ProjectionTransition.Fade)
        {
            SetLayer(textImage, textImageBack, LoadBitmap(bitmap), fadeTime, transition);
        }

        private static void SetLayer(Image front, Image back, BitmapSource source, int fadeTime, ProjectionTransition transition,
            bool opaqueUnderlay = false)
        {
            var previous = front.Source ?? back.Source;
            var change = new object();
            back.Tag = change;
            back.BeginAnimation(OpacityProperty, null);
            front.BeginAnimation(OpacityProperty, null);
            front.RenderTransform = Transform.Identity;
            front.RenderTransformOrigin = new Point(0, 0);
            front.Clip = null;
            front.Effect = null;

            var animate = fadeTime > 0 && transition != ProjectionTransition.Cut;
            back.Source = animate ? previous : null;
            back.Opacity = 1;
            front.Source = source;
            front.Opacity = 1;

            if (!animate)
            {
                return;
            }

            var duration = TimeSpan.FromMilliseconds(Math.Min(fadeTime, 10000));
            if (back.Source != null)
            {
                var animation = CreateAnimation(1, opaqueUnderlay && source != null ? 1 : 0, duration);
                animation.Completed += (_, _) =>
                {
                    if (ReferenceEquals(back.Tag, change))
                        back.Source = null;
                };
                back.BeginAnimation(OpacityProperty, animation);
            }

            if (source == null)
                return;

            if (transition != ProjectionTransition.Wipe)
                front.BeginAnimation(OpacityProperty, CreateAnimation(0, 1, duration));
            switch (transition)
            {
                case ProjectionTransition.Slide:
                case ProjectionTransition.SlideHorizontal:
                    var translation = new TranslateTransform();
                    front.RenderTransform = translation;
                    bool horizontal = transition == ProjectionTransition.SlideHorizontal;
                    var distance = Math.Clamp((horizontal ? front.ActualWidth : front.ActualHeight) * 0.055, 18, 64);
                    translation.BeginAnimation(horizontal ? TranslateTransform.XProperty : TranslateTransform.YProperty,
                        CreateAnimation(distance, 0, duration));
                    break;
                case ProjectionTransition.Zoom:
                    var scale = new ScaleTransform(1, 1);
                    front.RenderTransformOrigin = new Point(0.5, 0.5);
                    front.RenderTransform = scale;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, CreateAnimation(0.94, 1, duration));
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, CreateAnimation(0.94, 1, duration));
                    break;
                case ProjectionTransition.Wipe:
                    RevealFromLeft(front, duration);
                    break;
                case ProjectionTransition.Focus:
                    var blur = new BlurEffect { Radius = 0, RenderingBias = RenderingBias.Performance };
                    front.Effect = blur;
                    var focus = CreateAnimation(10, 0, duration);
                    focus.Completed += (_, _) =>
                    {
                        if (front.Effect == blur)
                            front.Effect = null;
                    };
                    blur.BeginAnimation(BlurEffect.RadiusProperty, focus);
                    break;
            }
        }

        private static void RevealFromLeft(Image front, TimeSpan duration)
        {
            if (front.ActualWidth <= 0 || front.ActualHeight <= 0)
                return;

            var bounds = new Rect(0, 0, front.ActualWidth, front.ActualHeight);
            var clip = new RectangleGeometry(bounds);
            var sweep = new RectAnimation(new Rect(0, 0, 0, bounds.Height), bounds, duration)
            {
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            sweep.Completed += (_, _) =>
            {
                if (front.Clip == clip)
                    front.Clip = null;
            };
            front.Clip = clip;
            clip.BeginAnimation(RectangleGeometry.RectProperty, sweep);
        }

        private static DoubleAnimation CreateAnimation(double from, double to, TimeSpan duration) => new(from, to, duration)
        {
            FillBehavior = FillBehavior.Stop,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        internal void Dispose()
        {
            SetProjectionImage(null, 0);
            SetProjectionText(null, 0);
            webBrowser.Dispose();
        }

        public void ShowWebsite(Uri uri)
        {
            var embed = "<html><head>" +
                "<meta http-equiv=\"X-UA-Compatible\" content=\"IE=Edge\"/>" +
                "<style>html,body { height:100%; background:black; margin:0; overflow:hidden; }</style>" +
                "</head><body><iframe width=\"100%\" height=\"100%\" src=\"" +
                System.Net.WebUtility.HtmlEncode(uri.AbsoluteUri) +
                "\" frameborder=\"0\" allow=\"autoplay; encrypted-media\" allowfullscreen></iframe></body></html>";
            webBrowser.NavigateToString(embed);
            IsShowingWebsite = true;
            ApplyWebsiteVisibility();
        }

        public void HideWebsite()
        {
            IsShowingWebsite = false;
            ApplyWebsiteVisibility();
            webBrowser.Source = null;
        }

        public void BlackOut(bool enabled, int fadeTime)
        {
            _blackout = enabled;
            ApplyWebsiteVisibility();
            var previousOpacity = blackoutImage.Opacity;
            blackoutImage.BeginAnimation(OpacityProperty, null);
            blackoutImage.Opacity = enabled ? 1 : 0;
            if (fadeTime > 0)
            {
                blackoutImage.BeginAnimation(OpacityProperty, new DoubleAnimation(previousOpacity,
                    blackoutImage.Opacity, TimeSpan.FromMilliseconds(fadeTime))
                { FillBehavior = FillBehavior.Stop });
            }
        }

        private void ApplyWebsiteVisibility()
        {
            webBrowser.Visibility = IsShowingWebsite && !_blackout ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
