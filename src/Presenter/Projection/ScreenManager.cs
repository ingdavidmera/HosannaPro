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

using System;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Presentador.Projection
{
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
            var screens = Screen.AllScreens;
            var secondaryScreens = screens.Where(screen => !screen.Primary)
                .OrderBy(screen => screen.DeviceName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return secondaryScreens.Length > 0 ? secondaryScreens : screens;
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
