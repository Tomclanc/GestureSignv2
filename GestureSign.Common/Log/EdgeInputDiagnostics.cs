using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using GestureSign.Foundation.Diagnostics;

namespace GestureSign.Common.Log
{
    // Opt-in portable diagnostic only. Never write files from the mouse hook.
    public static class EdgeInputDiagnostics
    {
        public static readonly bool Enabled = File.Exists(Path.Combine(AppContext.BaseDirectory, "edge-input-diagnostics.enabled"));
        private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "Diagnostics", "edge-input.log");
        private static long _sequence;
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();

        static EdgeInputDiagnostics()
        {
            if (Enabled)
            {
                Record("SESSION", $"EdgeInputDiagnostic-v1 PID={Environment.ProcessId}; non-injected does not identify the physical device; HookHandled is GestureSign's decision, not proof of game delivery.");
            }
        }

        public static void Record(string stage, string detail)
        {
            if (!Enabled) return;
            BoundedLog.Append(LogPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} Seq={Interlocked.Increment(ref _sequence)} Tick={Environment.TickCount64} Stage={stage} Shift={(GetAsyncKeyState(0x10) & 0x8000) != 0} Foreground=0x{GetForegroundWindow().ToInt64():X} {detail}\n",
                fileLimit: 1024 * 1024);
        }
    }
}
