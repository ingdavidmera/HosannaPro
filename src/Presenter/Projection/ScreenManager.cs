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
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using Presentador.Properties;

namespace Presentador.Projection
{
    public enum ProjectionScreenMode { Automatic, All, Selected }

    internal sealed class ScreenManager : IDisposable
    {
        private readonly Control _owner;
        private readonly Timer _refreshTimer = new Timer { Interval = 350 };

        public event EventHandler ScreensChanged;

        public ScreenManager(Control owner)
        {
            _owner = owner;
            _refreshTimer.Tick += RefreshTimer_Tick;
            SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
        }

        public static Screen[] GetProjectionScreens()
        {
            var screens = Screen.AllScreens.OrderBy(screen => screen.DeviceName, StringComparer.OrdinalIgnoreCase).ToArray();
            return SelectScreens(screens, Settings.Default.ProjectionScreenMode,
                Settings.Default.ProjectionScreenDevices.Split('|', StringSplitOptions.RemoveEmptyEntries),
                screen => screen.DeviceName, screen => screen.Primary);
        }

        internal static T[] SelectScreens<T>(T[] screens, ProjectionScreenMode mode, string[] selected,
            Func<T, string> deviceName, Func<T, bool> primary)
        {
            if (mode == ProjectionScreenMode.All)
                return screens;
            if (mode == ProjectionScreenMode.Selected)
                return screens.Where(screen => selected.Contains(deviceName(screen), StringComparer.OrdinalIgnoreCase)).ToArray();
            var secondary = screens.Where(screen => !primary(screen)).ToArray();
            return secondary.Length > 0 ? secondary : screens;
        }

        private void DisplaySettingsChanged(object sender, EventArgs e)
        {
            try
            {
                _owner.BeginInvoke((MethodInvoker)ScheduleRefresh);
            }
            catch (InvalidOperationException)
            {
                // La ventana se está cerrando y su identificador ya no está disponible.
            }
        }

        private void ScheduleRefresh()
        {
            if (ScreensChanged == null)
            {
                return;
            }
            _refreshTimer.Stop();
            _refreshTimer.Start();
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            _refreshTimer.Stop();
            ScreensChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
            ScreensChanged = null;
            _refreshTimer.Dispose();
        }
    }
}
