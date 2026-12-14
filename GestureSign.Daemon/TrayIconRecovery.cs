using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GestureSign.Daemon
{
    // WinForms can report Visible after the shell declined the registration at startup.
    internal sealed class TrayIconRecovery : IDisposable
    {
        private readonly NotifyIcon _icon;
        private readonly Control _dispatcher;
        private readonly Func<bool> _shouldShow;
        private readonly Timer _timer = new Timer { Interval = 1000 };
        private int _remainingAttempts;

        internal TrayIconRecovery(NotifyIcon icon, Control dispatcher, Func<bool> shouldShow)
        {
            _icon = icon;
            _dispatcher = dispatcher;
            _shouldShow = shouldShow;
            _timer.Tick += OnRetry;
            SystemEvents.SessionSwitch += OnSessionSwitch;
        }

        internal void Schedule()
        {
            _timer.Stop();
            if (!_shouldShow()) return;

            _remainingAttempts = 30;
            _timer.Start();
        }

        private void OnRetry(object sender, EventArgs args)
        {
            if (!_shouldShow() || _remainingAttempts-- == 0)
            {
                _timer.Stop();
                return;
            }

            if (FindWindow("Shell_TrayWnd", null) == IntPtr.Zero) return;

            _timer.Stop();
            _icon.Visible = false;
            _icon.Visible = true;
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs args)
        {
            if (args.Reason is not (SessionSwitchReason.SessionLogon or SessionSwitchReason.SessionUnlock or
                SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect)) return;
            try { _dispatcher.BeginInvoke(new Action(Schedule)); }
            catch (InvalidOperationException) { } // The daemon may be closing.
        }

        public void Dispose()
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            _timer.Dispose();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);
    }
}
