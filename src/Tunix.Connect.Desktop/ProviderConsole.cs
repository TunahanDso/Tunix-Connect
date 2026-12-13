using System.Runtime.InteropServices;

namespace Tunix.Connect.Desktop;

// Only attach to an owned child console. Refuse broadcast if another process shares it.
// All calls are serialized by the desktop UI thread; never use process-wide console APIs concurrently.
internal static class ProviderConsole
{
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool AttachConsole(uint processId);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool FreeConsole();
    [DllImport("kernel32.dll", SetLastError = true)] private static extern uint GetConsoleProcessList([Out] uint[] list, uint count);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool GenerateConsoleCtrlEvent(uint ctrlEvent, uint groupId);
    [DllImport("kernel32.dll")] private static extern IntPtr GetConsoleWindow();
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);

    // A GUI process normally has no console. AttachConsole fails safely if already attached.
    public static bool TrySignal(int childId, bool sendStop, bool show = false)
    {
        if (!AttachConsole((uint)childId)) return false;
        try
        {
            var ids = new uint[16];
            var count = GetConsoleProcessList(ids, (uint)ids.Length);
            if (count != 2 || !((ids[0] == (uint)childId && ids[1] == (uint)Environment.ProcessId) ||
                               (ids[1] == (uint)childId && ids[0] == (uint)Environment.ProcessId)))
                return false;
            if (show)
            {
                var handle = GetConsoleWindow();
                if (handle == IntPtr.Zero) return false;
                ShowWindow(handle, 5);
            }
            if (!sendStop) return true;
            // Ignore Ctrl+C in this GUI process only, not in the already-started provider.
            if (!SetConsoleCtrlHandler(IntPtr.Zero, true)) return false;
            return GenerateConsoleCtrlEvent(0, 0);
        }
        finally
        {
            // FreeConsole detaches the desktop and resets its console handler table.
            FreeConsole();
        }
    }
}
