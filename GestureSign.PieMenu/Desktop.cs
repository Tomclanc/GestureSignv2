using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace GestureSign.PieMenu;

internal static partial class Desktop
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Point { internal int X, Y; }

    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(uint processId);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(Point point, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);

    internal static (RectInt32 Area, double Scale) MonitorAt(Point cursor)
    {
        var area = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest);
        var scale = GetDpiForMonitor(MonitorFromPoint(cursor, 2), 0, out var dpi, out _) == 0 ? dpi / 96d : 1d;
        return (area.WorkArea, scale);
    }

    internal static void Open(string value, bool command)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException("This action has no target.");
        if (command)
        {
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
            {
                UseShellExecute = false, CreateNoWindow = true
            };
            start.Arguments = "/d /s /c \"" + value + "\"";
            using var child = Process.Start(start);
            return;
        }
        using var shell = Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(value)) { UseShellExecute = true });
    }
}
