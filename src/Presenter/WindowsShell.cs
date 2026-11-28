using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace Presentador
{
    internal static class WindowsShell
    {
        internal const string AppUserModelId = "iNextsoft.HosannaPro";

        [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

        internal static void SetTaskbarIdentity()
        {
            var result = SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
            if (result < 0)
                Serilog.Log.Warning("No se pudo registrar la identidad de HosannaPro en la barra de tareas ({HResult:X8})", result);
        }

        public static void Open(string target, string arguments = "")
        {
            Process.Start(new ProcessStartInfo(target, arguments) { UseShellExecute = true });
        }

        internal static void OpenUserGuide(IWin32Window owner)
        {
            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, "Ayuda", "Guia-de-uso.html");
                if (!File.Exists(path))
                    throw new FileNotFoundException("Falta el archivo de ayuda.", path);
                Open(path);
            }
            catch (Exception error) when (error is IOException or Win32Exception or UnauthorizedAccessException)
            {
                Serilog.Log.Warning(error, "No se pudo abrir la guía de uso");
                XtraMessageBox.Show(owner,
                    "No se pudo abrir la guía. Abre Ayuda\\Guia-de-uso.html desde la carpeta de HosannaPro.",
                    "Guía de uso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
