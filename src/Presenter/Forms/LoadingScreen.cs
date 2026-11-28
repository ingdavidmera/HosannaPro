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
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;

namespace Presentador.Forms
{
    public partial class LoadingScreen : SplashScreen
    {
        public LoadingScreen()
        {
            WindowsFormsSettings.LoadApplicationSettings();
            InitializeComponent();
        }

        internal static IDisposable Begin()
        {
            try
            {
                SplashScreenManager.ShowForm(typeof(LoadingScreen), false, false);
                return new StartupSplash();
            }
            catch (InvalidOperationException error)
            {
                Serilog.Log.Warning(error, "No se pudo mostrar la pantalla de carga");
                return null;
            }
        }

        private sealed class StartupSplash : IDisposable
        {
            private bool _closed;

            public void Dispose()
            {
                if (_closed)
                    return;
                _closed = true;
                SplashScreenManager.CloseForm(false);
            }
        }
    }
}
