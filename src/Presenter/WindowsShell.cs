using System.Diagnostics;

namespace Presentador
{
    internal static class WindowsShell
    {
        public static void Open(string target, string arguments = "")
        {
            Process.Start(new ProcessStartInfo(target, arguments) { UseShellExecute = true });
        }
    }
}
